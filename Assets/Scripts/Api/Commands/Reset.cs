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
    class Reset : IDistributedCommand
    {
        public string Name => "simulator/reset";

        public void Execute(JSONNode args)
        {
            var api = ApiManager.Instance;
            api.Reset();
            ApiManager.Instance.SendResult(this);
        }
    }
}
