// Legacy v0.1 code: remove these lines when this file is rewritten (v0.2 plan).
#nullable disable
#pragma warning disable WFO1000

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
    public partial class Form_credentials : Form
    {
        public string username { get; set; }
        public string password { get; set; }

        public Form_credentials()
        {
            InitializeComponent();
        }

        private void button_ok_Click(object sender, EventArgs e)
        {
            this.username = this.textBox_username.Text;
            this.password = this.textBox_password.Text;

            this.DialogResult = DialogResult.OK;

            this.Close();
        }
    }
}
