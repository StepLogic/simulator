/**
 * Copyright (c) 2019 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 *
 */

using SimpleJSON;
using System.Threading.Tasks;

namespace Simulator.Api.Commands
{
    class Start : IDistributedCommand
    {
        public string Name => "simulator/start";


        public void Execute(JSONNode args)
        {
            SimulatorManager.Instance.UIManager.ContinueSimulation();
            ApiManager.Instance.SendResult(this);
        }
    }
}
