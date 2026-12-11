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

            string? problem = InputRules.Cmdr(username, alias, store.Cmdrs.Select(c => c.Alias));
            if (problem != null)
            {
                Ui.Info(this, problem, this.Text);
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
                // InputRules checked this already; the store refuses a duplicate too.
                Ui.Info(this, "A CMDR with the alias '" + alias + "' already exists.", this.Text);
                return;
            }

            Close();
        }
    }
}
