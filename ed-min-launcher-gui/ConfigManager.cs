// Legacy v0.1 code: remove these lines when this file is rewritten (v0.2 plan).
#nullable disable
#pragma warning disable CS0168, CS0649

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
        public string configFolder = "\\AppData\\Local\\min-ed-launcher";
        public string configName = "gui_settings.json";
        public string launcherConfigName = "settings.json";

        public string cmdrsName = "gui_cmdrs.json";
        public string profilesName = "gui_profiles.json";


        public ConfigManager()
        {
            // Add user path to config folder path
            configFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + configFolder;

            // Make sure the config folder exists
            System.IO.Directory.CreateDirectory(configFolder);

            string[] files = { configName, launcherConfigName, cmdrsName, profilesName };


            // Make sure all the files exist
            foreach (string file in files)
            {
                string path = Path.Combine(configFolder, file);
                if (!File.Exists(path))
                {
                    File.WriteAllText(path, "[]");
                }
            }

            // Make sure the settings are populated
            Config conf = getLauncherConfig();

            if (conf.gameDir.Length < 1)
            {
                //Attempt to detect game dir
                string gameDir = detectGameDirectory();

                if (gameDir.Length > 0)
                {
                    conf.gameDir = gameDir;

                    if (File.Exists(gameDir + "\\MinEdLauncher.exe"))
                    {
                        conf.minEdLauncherExecutable = "MinEdLauncher.exe";
                    }

                    setLauncherConfig(conf);
                }
            }

        }

        protected string detectGameDirectory()
        {
            //Try default steam install location
            string steamPath = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) + "\\Steam\\steamapps\\common\\Elite Dangerous";

            if (Directory.Exists(steamPath))
            {
                return steamPath;
            }


            return "";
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

        public Config getLauncherConfig(bool is_recursive = false)
        {
            Config conf = new Config();

            string data = this.getLauncherConfigData();

            try
            {
                JObject parsed = JObject.Parse(data);

                if (parsed.Count != 7)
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

                conf.gameDir = (string)parsed["gameDir"];


            }
            catch (Exception e)
            {
                //Write new config
                setLauncherConfig(conf);

                //Attempt to parse again
                if (!is_recursive)
                {
                    return getLauncherConfig(true);
                }
            }

            return conf;
        }

        public void setLauncherConfig(Config config)
        {
            string json = JsonConvert.SerializeObject(config, Formatting.Indented);

            this.setLauncherConfigData(json);
        }

        public string getCmdrsData()
        {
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
            this.gameDir = "";

            this.autoRun = false;
            this.autoClose = false;

            this.autoRunDelay = 5;
        }

        public bool dryRun;
        public string minEdLauncherExecutable;
        public string gameDir;

        public bool autoRun;
        public bool autoClose;

        public int? lastProfileId;
        public int autoRunDelay;
    }
}
