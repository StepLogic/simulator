/**
 * Copyright (c) 2019-2021 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 *
 */

using SimpleJSON;
using UnityEngine;

namespace Simulator.Api.Commands
{
    class SimulatorTimescale : IDistributedCommand
    {
        public string Name => "simulator/set_time_scale";

        public void Execute(JSONNode args)
        {
            var api = ApiManager.Instance;
            var sim = SimulatorManager.Instance;

            var timeScale = args["scale"];
            if (timeScale == null || timeScale.IsNull)
            {
                api.TimeScale = 10f;
            }
            else
            {
                api.TimeScale = timeScale.AsFloat;
            }
            SimulatorManager.SetTimeScale(api.TimeScale);
            
        }
    }
}
