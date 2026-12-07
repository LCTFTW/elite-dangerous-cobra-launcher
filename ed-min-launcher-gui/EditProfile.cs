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
        private readonly AppStore store;

        // null when adding a new profile.
        private readonly Profile existing;

        internal EditProfile(AppStore store, Dictionary<int?, string> cmdrs, Profile profile = null)
        {
            this.store = store;
            this.existing = profile;
            profile ??= new Profile();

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

            this.textBox_name.Text = profile.Name;

            Dictionary<string, string> products = getProducts();
            this.comboBox_game.DataSource = new BindingSource(products, null);
            this.comboBox_game.ValueMember = "Key";
            this.comboBox_game.DisplayMember = "Value";

            if (profile.Product != null)
            {
                int loopIndex = 0;
                foreach (KeyValuePair<string, string> product in products)
                {
                    if (profile.Product == product.Key)
                    {
                        this.comboBox_game.SelectedIndex = loopIndex;
                    }

                    loopIndex++;
                }
            }

            this.checkBox_vr.Checked = profile.Vr;
            this.checkBox_auto_restart.Checked = profile.AutoRestart;
            this.numericUpDown_restart_delay.Value = profile.RestartDelay;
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

            Profile edited = (this.existing ?? new Profile()) with
            {
                Name = textBox_name.Text,
                CmdrIndex = Int32.Parse(comboBox_cmdr.GetItemText(comboBox_cmdr.SelectedValue)),
                Product = comboBox_game.GetItemText(comboBox_game.SelectedValue),
                Vr = checkBox_vr.Checked,
                AutoRestart = checkBox_auto_restart.Checked,
                RestartDelay = (int)numericUpDown_restart_delay.Value,
            };

            if (this.existing == null)
            {
                this.store.AddProfile(edited);
            }
            else
            {
                this.store.UpdateProfile(edited);
            }

            this.Close();
        }

        private void checkBox_vr_CheckedChanged(object sender, EventArgs e)
        {

        }
    }
}
