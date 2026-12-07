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
    public partial class AddCmdr : Form
    {
        ConfigManager configManager;
        CmdrManager cmdrManager;

        public AddCmdr()
        {
            configManager = new ConfigManager();
            cmdrManager = new CmdrManager(configManager);

            InitializeComponent();
        }

        private void button_add_cmdr_Click(object sender, EventArgs e)
        {
            if (this.textBox_cmdr_alias.Text == "" || this.textBox_cmdr_username.Text == "")
            {
                MessageBox.Show("Please fill all text boxes...", "Error");
                return;
            }

            Cmdr newCmdr = new Cmdr();
            newCmdr.username = this.textBox_cmdr_username.Text;
            newCmdr.alias = this.textBox_cmdr_alias.Text;

            this.cmdrManager.addCommander(newCmdr);
            this.Close();
        }
    }
}
