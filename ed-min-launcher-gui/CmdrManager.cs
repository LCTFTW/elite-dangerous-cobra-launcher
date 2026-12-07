// Legacy v0.1 code: remove these lines when this file is rewritten (v0.2 plan).
#nullable disable

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace ed_min_launcher_gui
{
    internal class CmdrManager
    {
        private ConfigManager _configManager;

        public CmdrManager(ConfigManager configManager)
        {
            this._configManager = configManager;
        }

        public List<Cmdr> getCmdrs()
        {
            List<Cmdr> cmdrs = new List<Cmdr>();

            string fileData = this._configManager.getCmdrsData();

            JArray cmdrData = JArray.Parse(fileData);

            foreach (JObject cmdrObj in cmdrData)
            {
                Cmdr cmdr = cmdrObj.ToObject<Cmdr>();
                cmdrs.Add(cmdr);
            }

            return cmdrs;
        }

        public void setCmdrsConfig(List<Cmdr> cmdrList)
        {
            string json = JsonConvert.SerializeObject(cmdrList, Formatting.Indented);

            this._configManager.setCmdrsData(json);
        }

        public Cmdr getCmdrByName(string name)
        {
            List<Cmdr> cmdrs = this.getCmdrs();

            foreach (Cmdr cmdrObj in cmdrs)
            {
                if (cmdrObj.username == name)
                {
                    return cmdrObj;
                }
            }

            return null;
        }

        public Cmdr getCmdrByIndex(int index)
        {
            List<Cmdr> cmdrs = this.getCmdrs();

            foreach (Cmdr cmdrObj in cmdrs)
            {
                if (cmdrObj.index == index)
                {
                    return cmdrObj;
                }
            }

            return null;
        }

        public void deleteCmdr(Cmdr cmdr)
        {
            List<Cmdr> cmdrs = this.getCmdrs();

            int forIndex = 0;
            foreach (Cmdr cmdrObj in cmdrs)
            {
                if (cmdrObj.alias == cmdr.alias)
                {
                    cmdrs.RemoveAt(forIndex);
                    break;
                }

                forIndex++;
            }

            setCmdrsConfig(cmdrs);
        }

        public void addCommander(Cmdr cmdr)
        {
            List<Cmdr> cmdrsList = this.getCmdrs();

            if (cmdr.index == null)
            {
                cmdr.index = cmdrsList.Count;
            }

            cmdrsList.Add(cmdr);
            this.setCmdrsConfig(cmdrsList);
        }

        //deleteCommander

        //mod?

        //getCommanders
    }

    public class Cmdr
    {
        public int? index;
        public string username;
        public string alias;
    }
}
