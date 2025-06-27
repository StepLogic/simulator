/**
 * Copyright (c) 2019-2021 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 *
 */

using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Simulator;
using Simulator.Utilities;
using Simulator.Components;
using Simulator.Network.Core;
using Simulator.Network.Core.Messaging;
using Simulator.Network.Shared;
using Simulator.Bridge;
using System.IO;
using Simulator.Web;
using VirtualFileSystem;

/// <summary>
/// The AgentManager class is responsible for managing agents within the simulation environment. It provides
/// functionality to spawn, control, and track active agents as well as manage their configurations and states.
/// </summary>
public class AgentManager : MonoBehaviour
{
    /// <summary>
    /// Represents the manager for handling network messages within the simulation framework.
    /// Provides functionality to manage incoming and outgoing messages by interacting with
    /// the connection manager and associated messaging protocols.
    /// </summary>
    private MessagesManager networkMessagesManager;

    /// <summary>
    /// Gets a unique identifier string for the AgentManager instance.
    /// </summary>
    /// <remarks>
    /// This property is used to identify the AgentManager instance uniquely within the system.
    /// It is set to "AgentManager" by default and is immutable.
    /// </remarks>
    public string Key { get; } = "AgentManager";

    /// <summary>
    /// Gets or sets the currently active agent in the simulation.
    /// This property represents the GameObject that is currently designated
    /// as active within the agent management system. The active agent can be changed
    /// programmatically using the methods provided in the <see cref="AgentManager"/> class.
    /// </summary>
    public GameObject CurrentActiveAgent { get; private set; } = null;

    /// <summary>
    /// Gets the currently active agent's controller.
    /// This property holds a reference to the controller implementing the <see cref="IAgentController"/> interface
    /// for the agent that is currently set as active.
    /// </summary>
    /// <remarks>
    /// The current active agent's controller will be updated whenever the active agent is changed.
    /// If no agent is active, this property will return null.
    /// </remarks>
    public IAgentController CurrentActiveAgentController { get; private set; } = null;

    /// <summary>
    /// A collection of currently active agent configurations managed by the AgentManager.
    /// </summary>
    /// <remarks>
    /// - Each element in the list represents an agent configuration, which includes details
    /// such as name, unique identifier (GTID), asset references, sensor data, and transformation data.
    /// - The ActiveAgents list is updated as agents are spawned or destroyed by the AgentManager.
    /// - Configurations in this list include both runtime and non-serialized data, such as linked GameObjects
    /// and their associated controllers.
    /// </remarks>
    public List<AgentConfig> ActiveAgents { get; private set; } = new List<AgentConfig>();

    /// <summary>
    /// Provides access to the network messages manager responsible for handling
    /// messaging operations, such as incoming and outgoing messages, in the simulation.
    /// This property ensures lazy initialization of the MessagesManager instance
    /// via the Loader singleton and the SimulationNetwork class.
    /// </summary>
    /// <remarks>
    /// The NetworkMessagesManager property retrieves an instance of the MessagesManager
    /// associated with the current simulation setup. It integrates with the Loader to
    /// fetch the necessary network components, ensuring centralized and efficient message handling
    /// within the simulation framework.
    /// </remarks>
    public MessagesManager NetworkMessagesManager
    {
        get
        {
            if (networkMessagesManager == null) 
                networkMessagesManager = Loader.Instance.Network.MessagesManager;
            return networkMessagesManager;
        }
    }

    /// <summary>
    /// Event triggered whenever the current active agent changes.
    /// </summary>
    /// <remarks>
    /// Subscribing to this event allows other components to respond to changes
    /// in the active agent within the simulation, such as updating associated
    /// UI elements or camera perspectives.
    /// </remarks>
    /// <param name="agent">
    /// The new active agent represented as a GameObject. This parameter provides
    /// the necessary reference to the agent that was set as the current active agent.
    /// </param>
    public event Action<GameObject> AgentChanged;

    /// <summary>
    /// Spawns an agent GameObject based on the provided configuration, initializes its components,
    /// and sets its position and rotation in the scene.
    /// </summary>
    /// <param name="config">The configuration object defining the properties and initialization parameters for the agent, including the prefab, position, rotation, and sensors.</param>
    /// <returns>A reference to the spawned GameObject with all required components initialized and ready for simulation.</returns>
    public GameObject SpawnAgent(AgentConfig config)
    {
        var go = Instantiate(config.Prefab, transform);
        go.name = config.Name;
        // set it inactive until we can be sure setting up sensors etc worked without exceptions and it AgentController was initialized
        go.SetActive(false);
        var controller = go.GetComponent<IAgentController>();
        if (controller == null)
        {
            Debug.LogWarning($"{nameof(IAgentController)} implementation not found on the {config.Name} vehicle. This vehicle can't be used as an ego vehicle.");
        }
        else
        {
            controller.Config = config;
            controller.Config.AgentGO = go;
            ActiveAgents.Add(controller.Config);
            controller.GTID = ++SimulatorManager.Instance.GTIDs;
            controller.Config.GTID = controller.GTID;
        }

        var lane = go.AddComponent<VehicleLane>();

        var baseLink = go.GetComponentInChildren<BaseLink>();
        if (baseLink == null)
        {
            baseLink = new GameObject("BaseLink").AddComponent<BaseLink>();
            baseLink.transform.SetParent(go.transform, false);
        }

        var sensorsController = go.GetComponent<ISensorsController>() ?? go.AddComponent<SensorsController>();
        if (controller != null)
        {
            controller.AgentSensorsController = sensorsController;
        }
        
        BridgeClient bridgeClient = null;
        if (config.BridgeData != null)
        {
            var dir = Path.Combine(Simulator.Web.Config.PersistentDataPath, "Bridges");
            var vfs = VfsEntry.makeRoot(dir);
            Simulator.Web.Config.CheckDir(vfs.GetChild(config.BridgeData.AssetGuid), Simulator.Web.Config.LoadBridgePlugin);

            bridgeClient = go.AddComponent<BridgeClient>();
            config.Bridge = BridgePlugins.Get(config.BridgeData.Name);
            bridgeClient.Init(config.Bridge);

            if (!String.IsNullOrEmpty(config.Connection))
            {
                bridgeClient.Connect(config.Connection);
            }
        }

        go.transform.SetPositionAndRotation(config.Position, config.Rotation);
        sensorsController.SetupSensors(config.Sensors);
        
        controller?.Init();

        if (SimulatorManager.Instance.IsAPI)
        {
            SimulatorManager.Instance.EnvironmentEffectsManager.InitRainVFX(go.transform);
        }

        if (controller != null)
        {
            SimulatorManager.Instance.UpdateSegmentationColors(go, controller.GTID);
        }

        // Add components for auto light layers change
        var triggerCollider = go.AddComponent<SphereCollider>();
        if (triggerCollider != null)
        {
            triggerCollider.radius = 0.3f;
            triggerCollider.isTrigger = true;
        }
        // go.AddComponent<AgentZoneController>();

        go.SetActive(true);
        return go;
    }

    public void  AddSensorsToAgent(GameObject agent,List<SensorData> sensors)
    {

        var controller = agent.GetComponent<IAgentController>();
        // if (controller == null)
        // {
        //     Debug.LogWarning($"{nameof(IAgentController)} implementation not found on the {config.Name} vehicle. This vehicle can't be used as an ego vehicle.");
        // }
        // else
        // {
        //     controller.Config = config;
        //     controller.Config.AgentGO = go;
        //     ActiveAgents.Add(controller.Config);
        //     controller.GTID = ++SimulatorManager.Instance.GTIDs;
        //     controller.Config.GTID = controller.GTID;
        // }
        //
        // var lane = go.AddComponent<VehicleLane>();
        //
        // var baseLink = go.GetComponentInChildren<BaseLink>();
        // if (baseLink == null)
        // {
        //     baseLink = new GameObject("BaseLink").AddComponent<BaseLink>();
        //     baseLink.transform.SetParent(go.transform, false);
        // }

        var sensorsController = agent.AddComponent<SensorsController>();
        if (controller != null)
        {
            controller.AgentSensorsController = sensorsController;
        }
        // Debug.Log(sensorsController);
        // Debug.Log(sensors);
        sensorsController.SetupSensors(sensors.ToArray());
        // controller?.Init();
    }

    
    
    /// <summary>
    /// Spawns multiple agents in the simulation environment based on the provided configurations.
    /// </summary>
    /// <param name="agentConfigs">An array of <see cref="AgentConfig"/> objects containing the configurations for the agents to be spawned.</param>
    public void SpawnAgents(AgentConfig[] agentConfigs)
    {
        CreateAgentsFromConfigs(agentConfigs);

        if (ActiveAgents.Count > 0)
        {
            SetCurrentActiveAgent(0);
        }
    }

    /// <summary>
    /// Sets the specified GameObject as the current active agent.
    /// Updates relevant properties and notifies listeners of the active agent change.
    /// </summary>
    /// <param name="agent">The GameObject to set as the current active agent. Must be non-null and present in the ActiveAgents list.</param>
    public void SetCurrentActiveAgent(GameObject agent)
    {
        Debug.Assert(agent != null);
        for (int i = 0; i < ActiveAgents.Count; i++)
        {
            if (ActiveAgents[i].AgentGO == agent)
            {
                SetCurrentActiveAgent(i);
                break;
            }
        }
    }

    /// <summary>
    /// Sets the currently active agent to the specified agent.
    /// </summary>
    /// <param name="agent">The GameObject of the agent to set as the currently active agent.</param>
    public void SetCurrentActiveAgent(int index)
    {
        if (ActiveAgents.Count == 0)
            return;

        if (index < 0 || index > ActiveAgents.Count - 1)
            return;

        if (ActiveAgents[index] == null)
            return;

        CurrentActiveAgent = ActiveAgents[index].AgentGO;
        CurrentActiveAgentController = CurrentActiveAgent.GetComponent<IAgentController>();

        foreach (var config in ActiveAgents)
        {
            config.AgentGO.GetComponent<IAgentController>().Active = (config.AgentGO == CurrentActiveAgent);
        }
        ActiveAgentChanged(CurrentActiveAgent);
    }

    /// <summary>
    /// Advances the current active agent to the next one in the list of active agents.
    /// If the current active agent is the last in the list, it wraps around to the first agent.
    /// </summary>
    public void SetNextCurrentActiveAgent()
    {
        var index = GetCurrentActiveAgentIndex();
        index = index < ActiveAgents.Count - 1 ? index + 1 : 0;
        SetCurrentActiveAgent(index);
    }

    /// <summary>
    /// Checks whether the specified agent is the current active agent.
    /// </summary>
    /// <param name="agent">The agent to check against the current active agent.</param>
    /// <returns>Returns true if the specified agent is the current active agent; otherwise, false.</returns>
    public bool GetIsCurrentActiveAgent(GameObject agent)
    {
        return agent == CurrentActiveAgent;
    }

    /// <summary>
    /// Retrieves the index of the currently active agent from the ActiveAgents list.
    /// If no agent is currently active, returns 0.
    /// </summary>
    /// <returns>The index of the currently active agent in the ActiveAgents list.</returns>
    public int GetCurrentActiveAgentIndex()
    {
        int index = 0;
        for (int i = 0; i < ActiveAgents.Count; i++)
        {
            if (ActiveAgents[i].AgentGO == CurrentActiveAgent)
            {
                index = i;
            }
        }

        return index;
    }

    /// <summary>
    /// Calculates the distance between a specified position and the current active agent in the scene.
    /// </summary>
    /// <param name="pos">The position to calculate the distance from.</param>
    /// <returns>The distance as a float between the given position and the current active agent's position.</returns>
    public float GetDistanceToActiveAgent(Vector3 pos)
    {
        return Vector3.Distance(CurrentActiveAgent.transform.position, pos);
    }

    /// <summary>
    /// Invokes the AgentChanged event to notify subscribers about a change in the current active agent.
    /// </summary>
    /// <param name="agent">The newly set active agent as a GameObject.</param>
    private void ActiveAgentChanged(GameObject agent)
    {
        AgentChanged?.Invoke(agent);
    }

    /// <summary>
    /// Resets the position of the currently active agent in the simulation environment.
    /// This method retrieves the <see cref="IAgentController"/> component of the current active agent
    /// and triggers its <c>ResetPosition</c> method.
    /// If there is no active agent or the <see cref="IAgentController"/> component is missing, the operation is skipped.
    /// </summary>
    public void ResetAgent()
    {
        CurrentActiveAgent?.GetComponent<IAgentController>()?.ResetPosition();
    }

    /// Destroys the specified agent GameObject, removes it from the active agents list,
    /// and manages changes to the simulation environment based on the removal process.
    /// If all agents are removed, switches the camera to the free camera state;
    /// otherwise, sets the next agent as the current active agent.
    /// <param name="go">The GameObject of the agent to be destroyed.</param>
    public void DestroyAgent(GameObject go)
    {
        if (SimulatorManager.Instance.IsAPI)
        {
            SimulatorManager.Instance.EnvironmentEffectsManager.ClearRainVFX(go.transform);
        }

        var controller = go.GetComponent<IAgentController>();
        if (controller != null)
        {
            SimulatorManager.Instance.SegmentationIdMapping.RemoveSegmentationId(controller.GTID);
        }

        ActiveAgents.RemoveAll(config => config.AgentGO == go);
        Destroy(go);

        if (ActiveAgents.Count == 0)
        {
            SimulatorManager.Instance.CameraManager.SetFreeCameraState();
        }
        else
        {
            SetCurrentActiveAgent(0);
        }
    }

    /// <summary>
    /// Resets the state of the AgentManager by removing all currently active agents
    /// and clearing the list of active agent configurations.
    /// </summary>
    public void Reset()
    {
        List<AgentConfig> configs = new List<AgentConfig>(ActiveAgents);
        foreach (var config in configs)
        {
            DestroyAgent(config.AgentGO);
        }

        ActiveAgents.Clear();
    }

    /// <summary>
    /// Instantiates agents based on the provided configurations and sets their positions and rotations.
    /// </summary>
    /// <param name="agentConfigs">An array of <see cref="AgentConfig"/> objects that contain the configuration data for each agent.</param>
    private void CreateAgentsFromConfigs(AgentConfig[] agentConfigs)
    {
        var spawns = FindObjectsOfType<SpawnInfo>();
        var positions = spawns.OrderBy(spawn => spawn.name).Select(s => s.transform.position).ToArray();
        var rotations = spawns.OrderBy(spawn => spawn.name).Select(s => s.transform.rotation).ToArray();

        // TODO: In case of spawn point absense on the map
        // we have to do educated guess about default spawn point.
        //
        // The best would be to take meshes tagged as Road and
        // find any point on the surface regarless of the altitude.
        // But for now we use zero.
        int count = positions.Length;
        if (count == 0)
        {
            count = 1;
            positions = new [] { Vector3.zero };
            rotations = new [] { Quaternion.identity };
        }

        var renderers = new List<Renderer>();

        for (int current = 0; current < agentConfigs.Length; current++)
        {
            var config = agentConfigs[current];
            config.Position = positions[current % count];
            config.Rotation = rotations[current % count];

            var agent = SpawnAgent(config);

            // offset current spawn point by agent boundaries
            // in order to place next agent on top of current one
            agent.GetComponentsInChildren(renderers);
            var bounds = new Bounds(config.Position, Vector3.zero);
            renderers.ForEach(renderer => bounds.Encapsulate(renderer.bounds));

            positions[current % count] += Vector3.up * bounds.size.y;
        }
    }
}
