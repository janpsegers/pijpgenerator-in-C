namespace OrganPipeApp
{
    partial class OrganPipeForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.txtLog = new System.Windows.Forms.TextBox
            {
                Multiline = true,
                Dock = System.Windows.Forms.DockStyle.Bottom,
                Height = 150,
                ReadOnly = true,
                ScrollBars = System.Windows.Forms.ScrollBars.Vertical,
                BackColor = System.Drawing.Color.Black,
                ForeColor = System.Drawing.Color.LimeGreen
            };

            this.btnCreate = new System.Windows.Forms.Button
            {
                Text = "CREATE ORGAN PIPE",
                Height = 50,
                Dock = System.Windows.Forms.DockStyle.Bottom,
                BackColor = System.Drawing.Color.LightBlue,
                Font = new System.Drawing.Font("Arial", 12, System.Drawing.FontStyle.Bold)
            };
            this.btnCreate.Click += new System.EventHandler(this.BtnCreate_Click);

            this.btnChooseDir = new System.Windows.Forms.Button
            {
                Text = "Kies output map...",
                Height = 30,
                Width = 130,
                BackColor = System.Drawing.Color.LightGray
            };
            this.btnChooseDir.Click += new System.EventHandler(this.BtnChooseDir_Click);

            this.chkRoundHandle = new System.Windows.Forms.CheckBox
            {
                Text = "Ronde stemgreep",
                AutoSize = true
            };
            this.chkRoundHandle.CheckedChanged += new System.EventHandler(this.ChkRoundHandle_CheckedChanged);

            // Let op: deze is nu true zodat de deellijst initieel verborgen is
            this.chkMakePartsOnly = new System.Windows.Forms.CheckBox
            {
                Text = "Alle onderdelen meenemen",
                Checked = true,
                AutoSize = true
            };
            this.chkMakePartsOnly.CheckedChanged += new System.EventHandler(this.ChkMakePartsOnly_CheckedChanged);

            this.Text = "Organ Pipe Generator";
            this.Size = new System.Drawing.Size(820, 1000);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.AutoScroll = true;

            this.Controls.Add(this.txtLog);
            this.Controls.Add(this.btnCreate);
        }

        private System.Windows.Forms.TextBox txtLog;
        private System.Windows.Forms.Button btnCreate;
        private System.Windows.Forms.Button btnChooseDir;
        private System.Windows.Forms.CheckBox chkRoundHandle;

        // Let op: de variabele naam is behouden, maar de betekenis in de UI is nu "Alle onderdelen meenemen"
        private System.Windows.Forms.CheckBox chkMakePartsOnly;
    }
}