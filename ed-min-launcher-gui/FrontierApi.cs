// Legacy v0.1 code: remove these lines when this file is rewritten (v0.2 plan).
#nullable disable

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;

namespace ed_min_launcher_gui
{
    internal class FrontierApi
    {
        protected OrderedDictionary endpoints = new OrderedDictionary();

        private HttpClient client = new HttpClient();
        

        public FrontierApi()
        {
            endpoints.Add("server_status", "https://ed-server-status.orerve.net/");
        }

        public async Task<string> getGameServerStatusStr()
        {
            string endpoint = this.endpoints["server_status"].ToString();
            var json = await this.client.GetStringAsync(endpoint);

            if (json == null) return "No response...";

            dynamic result = JsonConvert.DeserializeObject(json);

            if (result.message == null || result.message == "") return result.status;

            return result.status + " - " + result.message;
        }
    }
}
