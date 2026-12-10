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

            bool added;
            try
            {
                added = store.TryAddCmdr(username, alias);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Nothing was saved; the dialog stays open.
                MessageBox.Show(this, ex.Message, this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!added)
            {
                MessageBox.Show($"A CMDR with the alias '{alias}' already exists.", "Duplicate alias",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Close();
        }
    }
}
