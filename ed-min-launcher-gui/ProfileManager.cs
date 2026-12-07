// Legacy v0.1 code: remove these lines when this file is rewritten (v0.2 plan).
#nullable disable

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ed_min_launcher_gui
{
    internal class ProfileManager
    {
        private ConfigManager _configManager;
        private CmdrManager _cmdrManager;

        public ProfileManager(ConfigManager configManager)
        {
            _configManager = configManager;
            _cmdrManager = new CmdrManager(configManager);
        }

        public List<Profile> GetProfiles()
        {
            List<Profile> profiles = new List<Profile>();

            string fileData = this._configManager.getProfilesData();

            JArray parsedProfiles = JArray.Parse(fileData);

            foreach (JObject profile in parsedProfiles)
            {
                Profile parsedProfile = profile.ToObject<Profile>();
                profiles.Add(parsedProfile);

            }

            return profiles;
        }

        public Profile getProfileById(int id)
        {
            List<Profile> profiles = GetProfiles();

            foreach (Profile profile in profiles)
            {
                if (profile.id == id)
                {
                    return profile;
                }
            }

            return null;
        }

        public void setProfilesConfig(List<Profile> profiles)
        {
            profiles = profiles.OrderBy(p => p.id).ToList();

            string json = JsonConvert.SerializeObject(profiles, Formatting.Indented);

            this._configManager.setProfilesData(json);
        }

        public void deleteProfile(Profile profile)
        {
            List<Profile> profiles = this.GetProfiles();

            int forIndex = 0;
            foreach (Profile profileObj in profiles)
            {
                if (profileObj.id == profile.id)
                {
                    profiles.RemoveAt(forIndex);
                    break;
                }

                forIndex++;
            }

            setProfilesConfig(profiles);
        }

        public void addProfile(Profile profile)
        {
            List<Profile> profiles = this.GetProfiles();

            if (profile.id == null)
            {
                profile.id = profiles.Count;
            }

            if (getProfileById(profile.id.Value) != null)
            {
                deleteProfile(profile);
                profiles = this.GetProfiles();
            }

            profiles.Add(profile);
            this.setProfilesConfig(profiles);
        }
    }

    public class Profile
    {
        public Profile()
        {
            this.vr = false;
            this.AutoRestart = false;
            this.RestartDelay = 5;
        }

        public int? id;

        public string name;
        public int? CmdrIndex;

        public string product;

        public bool vr;

        public bool AutoRestart;
        public int? RestartDelay;

        //todo additional programs?
    }
}
