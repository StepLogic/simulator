/**
 * Copyright (c) 2019-2021 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 */

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using SimpleJSON;
using UnityEngine;
using Simulator.Sensors;
using Simulator.Web;
using Simulator.StaticAssets;
using Simulator.Database;
using ICSharpCode.SharpZipLib.Zip;
using Newtonsoft.Json;
using Simulator.Database.Services;

namespace Simulator.Api.Commands
{
    class AddSensor : IDistributedCommand, ILockingCommand
    {
        public string Name => "simulator/add_sensor";
        public event Action<ILockingCommand> Executed;

        public async void Execute(JSONNode args)
        {
            var sim = SimulatorManager.Instance;
            var api = ApiManager.Instance;

            try
            {
                ValidateSimulatorState(sim);
                
                var sensorName = args["name"].Value;
                var position = args["transform"]["position"].ReadVector3();
                var rotation = args["transform"]["rotation"].ReadVector3();

                var manifest = LoadSensorManifest(sensorName, api);
                if (manifest == null) return;

                var sensors = CreateSensorData(manifest, position, rotation);
                var agents = SimulatorManager.Instance.AgentManager;
                
                agents.AddSensorsToAgent(agents.CurrentActiveAgent, sensors);
                AssignSensorUids(agents.CurrentActiveAgent);

                // var assetPath = AssetsManager.GetAssetByName(sensorName)?.LocalPath;
                api.SendResult(this, new JSONString(string.Empty));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                api.SendError(this, e.Message);
            }
            finally
            {
                Executed?.Invoke(this);
            }
        }

        private void ValidateSimulatorState(SimulatorManager sim)
        {
            if (sim == null)
            {
                throw new Exception("SimulatorManager not found! Is scene loaded?");
            }
        }

        private Manifest LoadSensorManifest(string sensorName, ApiManager api)
        {

            var results = AssetsManager.GetAssetByName(sensorName);
            if (results == null)
            {
                api.SendError(this, "Sensor not found");
                return null;
            }

            using (var assetZip = new ZipFile(results.LocalPath))
            {
                var entry = assetZip.GetEntry("manifest.json");
                if (entry == null)
                {
                    api.SendError(this, "Manifest not found in sensor asset");
                    return null;
                }

                using (var stream = assetZip.GetInputStream(entry))
                {
                    var buffer = new byte[entry.Size];
                    stream.Read(buffer, 0, (int)entry.Size);
                    var manifestJson = Encoding.UTF8.GetString(buffer);
                    return JsonConvert.DeserializeObject<Manifest>(manifestJson);
                }
            }
        }

        private List<SensorData> CreateSensorData(Manifest manifest, Vector3 position, Vector3 rotation)
        {
            var sensors = new List<SensorData>
            {
                new SensorData
                {
                    Name = manifest.assetName,
                    Type = manifest.assetName,
                    Transform = new TransformData
                    {
                        pitch = rotation.x,
                        yaw = rotation.y,
                        roll = rotation.z,
                        x = position.x,
                        y = position.y,
                        z = position.z,
                    },
                    Plugin = new SensorPlugin
                    {
                        AssetGuid = manifest.assetGuid,
                        Id = manifest.assetGuid
                    }
                }
            };

            return sensors;
        }

        private void AssignSensorUids(GameObject agentGameObject)
        {
            if (agentGameObject == null) return;

            var spawnedSensors = agentGameObject.GetComponentsInChildren<SensorBase>(true);
            foreach (var sensor in spawnedSensors)
            {
                var sensorUid = Guid.NewGuid().ToString();
                if (SimulatorManager.InstanceAvailable)
                {
                    SimulatorManager.Instance.Sensors.AppendUid(sensor, sensorUid);
                }
            }
        }
    }
}