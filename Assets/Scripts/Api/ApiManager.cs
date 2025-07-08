
/**
 * Copyright (c) 2019-2020 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 *
 */

using SimpleJSON;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using System.Net;
using System.Collections.Concurrent;
using Simulator.Controllable;
using Simulator.Network.Core.Connection;
using Simulator.Network.Core.Messaging;
using Simulator.Network.Core.Messaging.Data;
using Simulator.Network.Core.Threading;
using System.IO.Pipes;
using System.IO;
using System.Threading;
using System.Text;
using Simulator.Web;
using Debug = System.Diagnostics.Debug;

namespace Simulator.Api
{
    public class ApiManager : MonoBehaviour, IMessageSender, IMessageReceiver
    {
        private enum MessageType
        {
            Command = 0,
            Result = 1,
            Error = 2
        }

        [NonSerialized]
        public string CurrentSceneId;

        [NonSerialized]
        public string CurrentSceneName;

        [NonSerialized]
        public string CurrentScene;

        [NonSerialized]
        public double CurrentTime;

        [NonSerialized]
        public int CurrentFrame;

        [NonSerialized]
        public int FrameLimit;

        [NonSerialized]
        public float TimeScale;

        // Named Pipes components
        private NamedPipeServerStream pipeServer;
        private Thread pipeListenerThread;
        // private StreamReader pipeReader; // No longer needed for byte mode
        // private StreamWriter pipeWriter; // No longer needed for byte mode
        private readonly object pipeLock = new object();
        private bool isServerRunning = false;
        private CancellationTokenSource cancellationTokenSource;

        public static Dictionary<string, ICommand> Commands = new Dictionary<string, ICommand>();

        public Dictionary<string, GameObject> CachedVehicles = new Dictionary<string, GameObject>();

        public Dictionary<string, GameObject> Agents = new Dictionary<string, GameObject>();
        public Dictionary<GameObject, string> AgentUID = new Dictionary<GameObject, string>();

        private List<GameObject> AgentFollowingWaypoints = new List<GameObject>();

        // events
        public HashSet<GameObject> Collisions = new HashSet<GameObject>();
        public HashSet<GameObject> Waypoints = new HashSet<GameObject>();
        public HashSet<GameObject> StopLine = new HashSet<GameObject>();
        public HashSet<GameObject> LaneChange = new HashSet<GameObject>();
        public HashSet<GameObject> Destinations = new HashSet<GameObject>();
        public List<JSONObject> Events = new List<JSONObject>();

        public string Key { get; } = "ApiManager";

        struct ClientAction
        {
            public ICommand Command;
            public JSONNode Arguments;
        }

        private bool clientConnected = false;
        ConcurrentQueue<ClientAction> Actions = new ConcurrentQueue<ClientAction>();

        int roadLayer;

        public static ApiManager Instance { get; private set; }

        private ApiLockingSemaphore ApiLock { get; } = new ApiLockingSemaphore();

        // Named pipe configuration
        private string pipeName = "SimulatorApiPipe";
        private const int MaxClients = 1; // Only allow one client connection

        static ApiManager()
        {
            foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
            {
                if (typeof(ICommand).IsAssignableFrom(type) && !type.IsAbstract)
                {
                    var cmd = Activator.CreateInstance(type) as ICommand;
                    Commands.Add(cmd.Name, cmd);
                }
            }
        }

        private void StartPipeServer()
        {
            try
            {
                cancellationTokenSource = new CancellationTokenSource();

                // Create the named pipe server
                pipeServer = new NamedPipeServerStream(
                    pipeName,
                    PipeDirection.InOut,
                    MaxClients,
                    PipeTransmissionMode.Byte, // Changed from Message to Byte
                    PipeOptions.Asynchronous);

                isServerRunning = true;

                // Start listening thread
                pipeListenerThread = new Thread(PipeListenerLoop)
                {
                    IsBackground = true,
                    Name = "PipeListener"
                };
                pipeListenerThread.Start();

                UnityEngine.Debug.Log($"Named pipe server started on pipe: {pipeName}");
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"Failed to start pipe server: {ex.Message}");
                isServerRunning = false;
            }
        }

        private void PipeListenerLoop()
        {
            while (isServerRunning && !cancellationTokenSource.Token.IsCancellationRequested)
            {
                try
                {
                    UnityEngine.Debug.Log("Waiting for client connection...");

                    // Wait for client connection
                    var connectTask = Task.Run(() => pipeServer.WaitForConnection(), cancellationTokenSource.Token);
                    connectTask.Wait(cancellationTokenSource.Token);

                    if (cancellationTokenSource.Token.IsCancellationRequested)
                        break;

                    lock (pipeLock)
                    {
                        clientConnected = true;
                        // pipeReader = new StreamReader(pipeServer, Encoding.UTF8); // Not needed for byte mode
                        // pipeWriter = new StreamWriter(pipeServer, Encoding.UTF8) { AutoFlush = true }; // Not needed for byte mode
                    }

                    UnityEngine.Debug.Log("Client connected to pipe");

                    // Handle client messages
                    HandleClientMessages();
                }
                catch (OperationCanceledException)
                {
                    // Expected when cancelling
                    break;
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogError($"Pipe server error: {ex.Message}");

                    // Clean up current connection
                    CleanupPipeConnection();

                    // Wait a bit before trying to accept new connections
                    if (isServerRunning)
                    {
                        Thread.Sleep(1000);

                        // Create a new pipe server for the next connection
                        try
                        {
                            pipeServer?.Dispose();
                            pipeServer = new NamedPipeServerStream(
                                pipeName,
                                PipeDirection.InOut,
                                MaxClients,
                                PipeTransmissionMode.Byte, // Changed from Message to Byte
                                PipeOptions.Asynchronous);
                        }
                        catch (Exception createEx)
                        {
                            UnityEngine.Debug.LogError($"Failed to recreate pipe server: {createEx.Message}");
                            break;
                        }
                    }
                }
            }
        }

        private void HandleClientMessages()
        {
            try
            {
                while (clientConnected && pipeServer.IsConnected && !cancellationTokenSource.Token.IsCancellationRequested)
                {
                    byte[] messageBytes = ReadMessageBytes(); // Use the new read method
                    if (messageBytes == null || messageBytes.Length == 0)
                    {
                        // Client disconnected or read error
                        break;
                    }

                    string message = Encoding.UTF8.GetString(messageBytes);
                    // UnityEngine. Debug.Log($"Received message: {message}");
                    ProcessMessage(message);
                }
            }
            catch (Exception ex)
            {
                // UnityEngine.Debug.LogError($"Error handling client messages: {ex.Message}");
            }
            finally
            {
                CleanupPipeConnection();
                // UnityEngine.Debug.Log("Client disconnected from pipe");
            }
        }

        private byte[] ReadMessageBytes()
        {
            try
            {
                // First, read the length of the incoming message (e.g., as a 4-byte integer)
                byte[] lengthBytes = new byte[4];
                int totalBytesRead = 0;
                int bytesRead;

                while (totalBytesRead < lengthBytes.Length && pipeServer.IsConnected)
                {
                    bytesRead = pipeServer.Read(lengthBytes, totalBytesRead, lengthBytes.Length - totalBytesRead);
                    if (bytesRead == 0) // End of stream, client disconnected
                    {
                        // UnityEngine.Debug.LogWarning("Pipe read 0 bytes, client likely disconnected during length read.");
                        return null;
                    }
                    totalBytesRead += bytesRead;
                }

                if (totalBytesRead != lengthBytes.Length)
                {
                    UnityEngine.Debug.LogError("Failed to read complete message length.");
                    return null;
                }

                int messageLength = BitConverter.ToInt32(lengthBytes, 0);
                if (messageLength <= 0)
                {
                    UnityEngine.Debug.LogWarning($"Received invalid message length: {messageLength}");
                    return null;
                }

                // Then, read the actual message bytes
                byte[] messageBytes = new byte[messageLength];
                totalBytesRead = 0;
                while (totalBytesRead < messageLength && pipeServer.IsConnected)
                {
                    bytesRead = pipeServer.Read(messageBytes, totalBytesRead, messageLength - totalBytesRead);
                    if (bytesRead == 0) // End of stream, client disconnected
                    {
                        UnityEngine.Debug.LogWarning("Pipe read 0 bytes, client likely disconnected during message content read.");
                        return null;
                    }
                    totalBytesRead += bytesRead;
                }

                if (totalBytesRead != messageLength)
                {
                    UnityEngine.Debug.LogError("Failed to read complete message content.");
                    return null;
                }

                return messageBytes;
            }
            catch (IOException ex)
            {
                // This can happen if the client disconnects unexpectedly
                UnityEngine.Debug.LogWarning($"IOException during pipe read: {ex.Message}");
                return null;
            }
            catch (ObjectDisposedException ex)
            {
                // This can happen if the pipe is disposed while reading
                UnityEngine.Debug.LogWarning($"Pipe object disposed during read: {ex.Message}");
                return null;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"Error in ReadMessageBytes: {ex.Message}");
                return null;
            }
        }


        private void ProcessMessage(string messageData)
        {
            try
            {
                var json = JSONNode.Parse(messageData);
                var command = json["command"].Value;

                if (Commands.ContainsKey(command))
                {
                    var arguments = json["arguments"];

                    Actions.Enqueue(new ClientAction
                    {
                        Command = Commands[command],
                        Arguments = arguments,
                    });
                }
                else
                {
                    SendError($"Ignoring unknown command '{command}'");
                }
            }
            catch (Exception ex)
            {
                SendError($"Error processing message: {ex.Message}");
            }
        }

        private void CleanupPipeConnection()
        {
            lock (pipeLock)
            {
                clientConnected = false;

                try
                {
                    // pipeReader?.Dispose(); // Not needed for byte mode
                    // pipeWriter?.Dispose(); // Not needed for byte mode
                    
                    pipeServer?.Disconnect(); // Disconnect the pipe to allow a new connection
                    // Reset();
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogError($"Error cleaning up pipe connection: {ex.Message}");
                }

                // pipeReader = null; // Not needed for byte mode
                // pipeWriter = null; // Not needed for byte mode
            }
        }

        private void SendJson(JSONObject json)
        {
            lock (pipeLock)
            {
                if (clientConnected && pipeServer != null && pipeServer.IsConnected)
                {
                    try
                    {
                        string jsonString = json.ToString();
                        byte[] messageBytes = Encoding.UTF8.GetBytes(jsonString);

                        // Get message length as bytes (4 bytes for integer)
                        byte[] lengthBytes = BitConverter.GetBytes(messageBytes.Length);

                        // Write length, then message content
                        pipeServer.Write(lengthBytes, 0, lengthBytes.Length);
                        pipeServer.Write(messageBytes, 0, messageBytes.Length);
                        pipeServer.Flush(); // Ensure data is sent immediately
                    }
                    catch (IOException ex)
                    {
                        UnityEngine.Debug.LogError($"IOException sending JSON (client likely disconnected): {ex.Message}");
                        CleanupPipeConnection();
                    }
                    catch (ObjectDisposedException ex)
                    {
                        UnityEngine.Debug.LogError($"Pipe object disposed while sending JSON: {ex.Message}");
                        CleanupPipeConnection();
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogError($"Error sending JSON: {ex.Message}");
                        CleanupPipeConnection();
                    }
                }
            }
        }

        public void SendResult(ICommand source, JSONNode data = null)
        {
            // if (Loader.Instance.Network.IsClient)
            // {
            //     // if (!(source is IDelegatedCommand)) return;
            //
            //     var dataString = data?.ToString();
            //     var message = MessagesPool.Instance.GetMessage(4 + BytesStack.GetMaxByteCount(dataString));
            //     message.AddressKey = Key;
            //     message.Content.PushString(dataString);
            //     message.Content.PushEnum<MessageType>((int)MessageType.Result);
            //     message.Type = DistributedMessageType.ReliableOrdered;
            //     BroadcastMessage(message);
            //     return;
            // }

            SendResult(data);
        }
        public void SendRawImageData(byte[] imageData)
        {
            lock (pipeLock)
            {
                if (clientConnected && pipeServer != null && pipeServer.IsConnected)
                {
                    try
                    {
                        // Optionally send a "message type" byte first, indicating raw image data
                        // For simplicity here, just sending length + data
                        byte[] lengthBytes = BitConverter.GetBytes(imageData.Length);
                        pipeServer.Write(lengthBytes, 0, lengthBytes.Length);
                        pipeServer.Write(imageData, 0, imageData.Length);
                        pipeServer.Flush();
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogError($"Error sending raw image data: {ex.Message}");
                        CleanupPipeConnection();
                    }
                }
            }
        }
        private void SendResult(JSONNode data = null)
        {
            if (data == null)
            {
                data = JSONNull.CreateOrGet();
            }

            var json = new JSONObject();
            json.Add("result", data);
            SendJson(json);
        }

        public void SendError(ICommand source, string message)
        {
            // if (Loader.Instance.Network.IsClient)
            // {
            //     var distributedMessage = MessagesPool.Instance.GetMessage(4 + BytesStack.GetMaxByteCount(message));
            //     distributedMessage.AddressKey = Key;
            //     distributedMessage.Content.PushString(message);
            //     distributedMessage.Content.PushEnum<MessageType>((int)MessageType.Error);
            //     distributedMessage.Type = DistributedMessageType.ReliableOrdered;
            //     BroadcastMessage(distributedMessage);
            //     return;
            // }

            SendError(message);
        }

        private void SendError(string message)
        {
            if (Loader.Instance.Network.IsClient)
                return;

            var json = new JSONObject();
            json.Add("error", new JSONString(message));
            SendJson(json);
        }

        void Awake()
        {
            roadLayer = LayerMask.NameToLayer("Default");

            DontDestroyOnLoad(gameObject);
            Instance = this;

            var network = Loader.Instance.Network;
            if (!network.IsClusterSimulation || network.IsMaster)
            {
                // Configure pipe name from config if available
                if (!string.IsNullOrEmpty(Config.ApiHost) && Config.ApiHost != "*" && Config.ApiHost != "localhost")
                {
                    pipeName = $"SimulatorApiPipe_{Config.ApiHost}";
                }
                else
                {
                    pipeName = "SimulatorApiPipe";
                }

                StartPipeServer();
            }

            network.MessagesManager?.RegisterObject(this);
            ApiLock.Initialize();
        }

        void OnDestroy()
        {
            StopPipeServer();
            Instance = null;
            SimulatorManager.SetTimeScale(1.0f);
            Loader.Instance.Network.MessagesManager?.UnregisterObject(this);
            ApiLock.Deinitialize();
        }

        private void StopPipeServer()
        {
            isServerRunning = false;

            try
            {
                cancellationTokenSource?.Cancel();

                CleanupPipeConnection(); // Ensure the pipe is disconnected

                pipeServer?.Close(); // Close the pipe stream
                pipeServer?.Dispose(); // Dispose the pipe server
                pipeServer = null;

                if (pipeListenerThread != null && pipeListenerThread.IsAlive)
                {
                    // Wait for the thread to finish, give it a reasonable timeout
                    if (!pipeListenerThread.Join(2000)) // Wait up to 2 seconds
                    {
                        // If thread doesn't stop, consider it a problem, but don't Abort() in .NET Core/.NET 5+
                        // For .NET Framework, Thread.Abort() could be used, but it's generally discouraged.
                        UnityEngine.Debug.LogWarning("Pipe listener thread did not terminate within the timeout.");
                    }
                }

                cancellationTokenSource?.Dispose();
                cancellationTokenSource = null;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"Error stopping pipe server: {ex.Message}");
            }
        }

        public void Reset()
        {
            // await SimulatorManager.Instance.AnalysisManager.AnalysisSave();

            Events.Clear();
            Agents.Clear();
            AgentUID.Clear();
            if (SimulatorManager.InstanceAvailable)
                SimulatorManager.Instance.Sensors.ClearSensorsRegistry();
            AgentFollowingWaypoints.Clear();

            Collisions.Clear();
            Waypoints.Clear();
            StopLine.Clear();
            LaneChange.Clear();
            Destinations.Clear();

            StopAllCoroutines();

            var sim = SimulatorManager.Instance;
            sim.AgentManager.Reset();
            sim.NPCManager.Reset();
            sim.PedestrianManager.Reset();
            sim.EnvironmentEffectsManager.Reset();
            sim.ControllableManager.Reset();
            sim.MapManager.Reset();
            sim.CameraManager.Reset();
            sim.UIManager.Reset();

            sim.CurrentFrame = 0;
            sim.GTIDs = 0;
            sim.SignalIDs = 0;

            FrameLimit = 0;
            CurrentTime = 0.0;
            CurrentFrame = 0;

            // SimulatorManager.SetTimeScale(0.0f);

            Resources.UnloadUnusedAssets();
#if UNITY_EDITOR
            UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate();
#endif
            // SimulatorManager.SetTimeScale(this.TimeScale);
        }

        public void AddCollision(GameObject obj, GameObject other, Collision collision = null)
        {
            // !Collisions.Contains(obj) || 
            if ((collision != null && collision.gameObject.layer == roadLayer))
            {
                return;
            }

            string uid1, uid2;
            if (AgentUID.TryGetValue(obj, out uid1))
            {
                var j = new JSONObject();
                j.Add("type", new JSONString("collision"));
                j.Add("agent", new JSONString(uid1));
                if (AgentUID.TryGetValue(other, out uid2))
                {
                    j.Add("other", new JSONString(uid2));
                }
                else
                {
                    j.Add("other", JSONNull.CreateOrGet());
                }
                if (collision != null)
                {
                    j.Add("contact", collision.contacts[0].point);
                }
                else
                {
                    j.Add("contact", JSONNull.CreateOrGet());
                }

                Events.Add(j);
            }
        }

        public void AddCustom(GameObject obj, string kind, JSONObject context)
        {
            string uid;
            if (AgentUID.TryGetValue(obj, out uid))
            {
                var j = new JSONObject();
                j.Add("agent", uid);
                j.Add("type", "custom");
                j.Add("kind", kind);
                j.Add("context", context);
                Events.Add(j);
            }
        }

        public void AddWaypointReached(GameObject obj, int index)
        {
            if (!Waypoints.Contains(obj))
            {
                return;
            }

            string uid;
            if (AgentUID.TryGetValue(obj, out uid))
            {
                var j = new JSONObject();
                j.Add("type", new JSONString("waypoint_reached"));
                j.Add("agent", new JSONString(uid));
                j.Add("index", new JSONNumber(index));

                Events.Add(j);
            }
        }

        public void AddDestinationReached(GameObject obj)
        {
            if (!Destinations.Contains(obj))
            {
                return;
            }

            string uid;
            if (AgentUID.TryGetValue(obj, out uid))
            {
                var j = new JSONObject();
                j.Add("type", new JSONString("destination_reached"));
                j.Add("agent", new JSONString(uid));

                Events.Add(j);
            }
        }

        public void RegisterAgentWithWaypoints(GameObject obj)
        {
            if (AgentFollowingWaypoints.Contains(obj))
                return;
            AgentFollowingWaypoints.Add(obj);
        }

        public void AgentTraversedWaypoints(GameObject obj)
        {
            if (!AgentFollowingWaypoints.Contains(obj))
                return;
            AgentFollowingWaypoints.Remove(obj);
            if (AgentFollowingWaypoints.Count == 0)
            {
                var j = new JSONObject();
                j.Add("type", new JSONString("agents_traversed_waypoints"));

                Events.Add(j);
            }
        }

        public void AddStopLine(GameObject obj)
        {
            if (!StopLine.Contains(obj))
            {
                return;
            }

            string uid;
            if (AgentUID.TryGetValue(obj, out uid))
            {
                var j = new JSONObject();
                j.Add("type", new JSONString("stop_line"));
                j.Add("agent", new JSONString(uid));

                Events.Add(j);
            }
        }

        public void AddLaneChange(GameObject obj)
        {
            if (!LaneChange.Contains(obj))
            {
                return;
            }

            string uid;
            if (AgentUID.TryGetValue(obj, out uid))
            {
                var j = new JSONObject();
                j.Add("type", new JSONString("lane_change"));
                j.Add("agent", new JSONString(uid));

                Events.Add(j);
            }
        }

        void Update()
        {
            while (ApiLock.IsUnlocked && Actions.TryDequeue(out var action))
            {
                try
                {
                    var isMasterSimulation = Loader.Instance.Network.IsMaster;
                    if (action.Command is ILockingCommand lockingCommand)
                        ApiLock.RegisterNewCommand(lockingCommand);
                    if (action.Command is IDelegatedCommand delegatedCommand && isMasterSimulation)
                    {
                        // var endpoint = delegatedCommand.TargetNodeEndPoint(action.Arguments);
                        // //If there is a connection to this endpoint forward the command, otherwise execute it locally
                        // if (Loader.Instance.Network.Master.IsConnectedToClient(endpoint))
                        // {
                        //     var message = MessagesPool.Instance.GetMessage(
                        //         BytesStack.GetMaxByteCount(action.Arguments) +
                        //         BytesStack.GetMaxByteCount(action.Command.Name) +
                        //         ByteCompression.RequiredBytes<MessageType>());
                        //     message.AddressKey = Key;
                        //     message.Content.PushString(action.Arguments.ToString());
                        //     message.Content.PushString(action.Command.Name);
                        //     message.Content.PushEnum<MessageType>((int) MessageType.Command);
                        //     UnicastMessage(endpoint, message);
                        // }
                        // else
                        action.Command.Execute(action.Arguments);
                    }
                    else
                    {
                        action.Command.Execute(action.Arguments);
                        // if (action.Command is IDistributedCommand && isMasterSimulation)
                        // {
                        //     var message = MessagesPool.Instance.GetMessage(
                        //         BytesStack.GetMaxByteCount(action.Arguments) +
                        //         BytesStack.GetMaxByteCount(action.Command.Name) +
                        //         ByteCompression.RequiredBytes<MessageType>());
                        //     message.AddressKey = Key;
                        //     message.Content.PushString(action.Arguments.ToString());
                        //     message.Content.PushString(action.Command.Name);
                        //     message.Content.PushEnum<MessageType>((int) MessageType.Command);
                        //     message.Type = DistributedMessageType.ReliableOrdered;
                        //     BroadcastMessage(message);
                        // }
                    }
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogException(ex);

                    var st = new StackTrace(ex, true);
                    StackFrame frame = null;
                    int i = 0;
                    while (i < st.FrameCount)
                    {
                        frame = st.GetFrame(i++);
                        if (frame.GetFileLineNumber() != 0)
                        {
                            break;
                        }
                        frame = null;
                    }

                    if (frame == null)
                    {
                        SendError(ex.Message);
                    }
                    else
                    {
                        var fname = frame.GetFileName();
                        var line = frame.GetFileLineNumber();
                        SendError($"{ex.Message} at {fname}@{line}");
                    }
                    ApiLock.ForceUnlock();
                }
            }
        }

        void FixedUpdate()
        {
            if (Events.Count != 0)
            {
                var events = new JSONArray();
                for (int i = 0; i < Events.Count; i++)
                {
                    events[i] = Events[i];
                }
                Events.Clear();

                var msg = new JSONObject();
                msg["events"] = events;



                SendJson(msg);
                // SendResult(msg);
                //
                // SimulatorManager.SetTimeScale(0.0f);
                // return;
            }

            if (ApiLock.IsUnlocked && Time.timeScale != 0.0f)
            {
                // if (FrameLimit != 0 && CurrentFrame >= FrameLimit)
                // {
                //     SimulatorManager.SetTimeScale(0.0f);
                //     SendResult();
                // }
                // else
                // {
                CurrentTime += Time.fixedDeltaTime;
                CurrentFrame += 1;
                //
                if (!String.IsNullOrEmpty(CurrentSceneId))
                {
                        SimulatorManager.Instance.PhysicsUpdate();
                }
            }
        }

        public void ReceiveMessage(IPeerManager sender, DistributedMessage distributedMessage)
        {
            var messageType = distributedMessage.Content.PopEnum<MessageType>();
            switch (messageType)
            {
                case MessageType.Command:
                    var command = distributedMessage.Content.PopString();
                    var arguments = JSONNode.Parse(distributedMessage.Content.PopString());
                    Actions.Enqueue(new ClientAction
                    {
                        Command = Commands[command],
                        Arguments = arguments,
                    });
                    break;
                case MessageType.Result:
                    var resultValue = distributedMessage.Content.PopString();
                    if (resultValue == null)
                        SendResult();
                    else
                    {
                        var result = JSONNode.Parse(resultValue);
                        SendResult(result);
                    }
                    break;
                case MessageType.Error:
                    SendError(distributedMessage.Content.PopString());
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        public void UnicastMessage(IPEndPoint endPoint, DistributedMessage distributedMessage)
        {
            Loader.Instance.Network.MessagesManager?.UnicastMessage(endPoint, distributedMessage);
        }

        public void BroadcastMessage(DistributedMessage distributedMessage)
        {
            Loader.Instance.Network.MessagesManager?.BroadcastMessage(distributedMessage);
        }

        public void UnicastInitialMessages(IPEndPoint endPoint)
        {
            //TODO support reconnection
        }
    }
}
