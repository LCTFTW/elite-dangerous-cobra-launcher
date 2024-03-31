using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ed_min_launcher_gui
{
    internal class ConfigManager
    {
        public string configFolder = "C:\\Users\\lucas\\AppData\\Local\\min-ed-launcher";
        public string configName = "gui_settings.json";
        public string launcherConfigName = "settings.json";

        public string cmdrsName = "gui_cmdrs.json";
        public string profilesName = "gui_profiles.json";


        public ConfigManager()
        {
            string[] files = { configName, launcherConfigName, cmdrsName, profilesName };

            foreach (string file in files) {
                string path = Path.Combine(configFolder, file);
                if (!File.Exists(path))
                {
                    File.WriteAllText(path, "[]");
                }
            }
        }

        protected string getLauncherConfigData()
        {
            string path = configFolder + "\\" + configName;

            return File.ReadAllText(path);
        }

        protected void setLauncherConfigData(string data)
        {
            string path = configFolder + "\\" + configName;

            File.WriteAllText(path, data);
        }

        public Config getLauncherConfig()
        {
            Config conf = new Config();

            string data = this.getLauncherConfigData();

            try
            {
                JObject parsed = JObject.Parse(data);

                if (parsed.Count != 6)
                {
                    throw new Exception();
                }

                //there is a better way to do this
                conf.dryRun = (bool)parsed["dryRun"];
                conf.minEdLauncherExecutable = (string)parsed["minEdLauncherExecutable"];
                conf.autoRun = (bool)parsed["autoRun"];
                conf.autoClose = (bool)parsed["autoClose"];
                conf.lastProfileId = (int?)parsed["lastProfileId"];
                conf.autoRunDelay = (int)parsed["autoRunDelay"];


            } catch (Exception e)
            {
                setLauncherConfig(conf);

                return conf;
            }

            return conf;
        }

        public void setLauncherConfig(Config config)
        {
            string json = JsonConvert.SerializeObject(config, Formatting.Indented);

            this.setLauncherConfigData(json);
        }

        public string getCmdrsData() {
            string path = configFolder + "\\" + cmdrsName;

            return File.ReadAllText(path);
        }

        public void setCmdrsData(string data)
        {
            string path = configFolder + "\\" + cmdrsName;

            File.WriteAllText(path, data);
        }

        public string getProfilesData()
        {
            string path = configFolder + "\\" + profilesName;

            return File.ReadAllText(path);
        }

        public void setProfilesData(string data)
        {
            string path = configFolder + "\\" + profilesName;

            File.WriteAllText(path, data);
        }
   
    }

    internal class LauncherConfig
    {
        public string apiUri;
        public bool watchForCrashes;
        public string gameLocation;
        public string language;
        public bool autoUpdate;
        //etc: https://github.com/rfvgyhn/min-ed-launcher?tab=readme-ov-file#settings
    }

    internal class Config
    {
        public Config()
        {
            this.dryRun = false;
            this.minEdLauncherExecutable = "";

            this.autoRun = false;
            this.autoClose = false;

            this.autoRunDelay = 5;
        }

        public bool dryRun;
        public string minEdLauncherExecutable;

        public bool autoRun;
        public bool autoClose;

        public int? lastProfileId;
        public int autoRunDelay;
    }
}
