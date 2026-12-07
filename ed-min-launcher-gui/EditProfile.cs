// Legacy v0.1 code: remove these lines when this file is rewritten (v0.2 plan).
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ed_min_launcher_gui
{
    public partial class EditProfile : Form
    {
        private ConfigManager configManager;
        private ProfileManager profileManager;

        private Profile profile = new Profile();

        public EditProfile(Dictionary<int?, string> cmdrs, Profile profile = null)
        {
            this.configManager = new ConfigManager();
            this.profileManager = new ProfileManager(this.configManager);

            if (profile == null)
            {
                profile = new Profile();
            }

            InitializeComponent();

            this.comboBox_cmdr.DataSource = new BindingSource(cmdrs, null);
            this.comboBox_cmdr.ValueMember = "Key";
            this.comboBox_cmdr.DisplayMember = "Value";

            if (profile.CmdrIndex != null)
            {
                int loopIndex = 0;
                foreach (KeyValuePair<int?, string> cmdr in cmdrs)
                {
                    if (profile.CmdrIndex == cmdr.Key)
                    {
                        this.comboBox_cmdr.SelectedIndex = loopIndex;
                    }

                    loopIndex++;
                }
            }

            this.profile = profile;

            this.textBox_name.Text = profile.name;

            Dictionary<string, string> products = getProducts();
            this.comboBox_game.DataSource = new BindingSource(products, null);
            this.comboBox_game.ValueMember = "Key";
            this.comboBox_game.DisplayMember = "Value";

            if (profile.product != null)
            {
                int loopIndex = 0;
                foreach (KeyValuePair<string, string> product in products)
                {
                    if (profile.product == product.Key)
                    {
                        this.comboBox_game.SelectedIndex = loopIndex;
                    }

                    loopIndex++;
                }
            }

            this.checkBox_vr.Checked = profile.vr;
            this.checkBox_auto_restart.Checked = profile.AutoRestart;
            this.numericUpDown_restart_delay.Value = (decimal) profile.RestartDelay;
        }

        private Dictionary<string, string> getProducts()
        {
            Dictionary<string, string> products = new Dictionary<string, string>();
            products.Add("edo", "Odyssey");
            products.Add("edh4", "Horizons");
            products.Add("edh", "Horizons (legacy)");

            return products;
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        
        }

        private void EditProfile_Load(object sender, EventArgs e)
        {

        }

        private void label_cmdr_Click(object sender, EventArgs e)
        {

        }

        private void button_save_Click(object sender, EventArgs e)
        {
            //todo validate

            List<Profile> profiles = this.profileManager.GetProfiles();

            if (this.profile.id == null)
            {
                this.profile.id = profiles.Count;
            }

            this.profile.name = textBox_name.Text;
            this.profile.CmdrIndex = Int32.Parse(comboBox_cmdr.GetItemText(comboBox_cmdr.SelectedValue));
            this.profile.product = comboBox_game.GetItemText(comboBox_game.SelectedValue);

            this.profile.vr = checkBox_vr.Checked;
            this.profile.AutoRestart = checkBox_auto_restart.Checked;

            this.profile.RestartDelay = (int) numericUpDown_restart_delay.Value;

            this.profileManager.addProfile(this.profile);
            this.Close();
        }

        private void checkBox_vr_CheckedChanged(object sender, EventArgs e)
        {

        }
    }
}
