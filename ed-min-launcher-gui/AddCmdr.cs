namespace ed_min_launcher_gui
{
    public partial class AddCmdr : Form
    {
        private readonly AppStore store;

        internal AddCmdr(AppStore store)
        {
            this.store = store;
            InitializeComponent();
        }

        private void button_add_cmdr_Click(object? sender, EventArgs e)
        {
            string username = textBox_cmdr_username.Text.Trim();
            string alias = textBox_cmdr_alias.Text.Trim();

            if (username.Length == 0 || alias.Length == 0)
            {
                MessageBox.Show("Please fill all text boxes...", "Error");
                return;
            }

            if (!store.TryAddCmdr(username, alias))
            {
                MessageBox.Show($"A CMDR with the alias '{alias}' already exists.", "Duplicate alias",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Close();
        }
    }
}
