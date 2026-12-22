namespace ed_min_launcher_gui
{
    public partial class AddCmdr : Form
    {
        private readonly AppStore store;

        /// <summary>The CMDR being edited (v0.14); null when adding a new one.</summary>
        private readonly Cmdr? existing;

        /// <param name="existing">The CMDR to edit; null for a new one.</param>
        internal AddCmdr(AppStore store, Cmdr? existing = null)
        {
            this.store = store;
            this.existing = existing;
            InitializeComponent();
            if (existing != null)
            {
                this.Text = "Edit CMDR";
                this.button_add_cmdr.Text = "Save";
                this.textBox_cmdr_username.Text = existing.Username;
                this.textBox_cmdr_alias.Text = existing.Alias;
                this.label_alias_help.Text = "Each alias has its own login in min-ed-launcher. With a new alias, log in again.";
            }
        }

        private void button_add_cmdr_Click(object? sender, EventArgs e)
        {
            string username = textBox_cmdr_username.Text.Trim();
            string alias = textBox_cmdr_alias.Text.Trim();

            string? problem = InputRules.Cmdr(username, alias, store.Cmdrs.Where(c => c.Index != this.existing?.Index).Select(c => c.Alias),
                this.existing?.Alias);
            if (problem != null)
            {
                Ui.Info(this, problem, this.Text);
                return;
            }

            bool saved;
            try
            {
                saved = this.existing == null ? store.TryAddCmdr(username, alias) : store.TryEditCmdr(this.existing.Index, username, alias);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Nothing was saved; the dialog stays open.
                MessageBox.Show(this, ex.Message, this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!saved)
            {
                // InputRules checked this already; the store refuses a duplicate too.
                Ui.Info(this, "A CMDR with the alias '" + alias + "' already exists.", this.Text);
                return;
            }

            Close();
        }
    }
}
