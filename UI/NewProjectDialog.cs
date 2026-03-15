using System;
using System.Drawing;
using System.Windows.Forms;

namespace GerenciadorArquivos.UI
{
    public class NewProjectDialog : Form
    {
        private readonly TextBox _txtProjeto;
        private readonly TextBox _txtPastaPrincipal;

        public string ProjectName => _txtProjeto.Text.Trim();
        public string MainFolderName => _txtPastaPrincipal.Text.Trim();

        public NewProjectDialog()
        {
            Text = "Novo projeto";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(660, 250);
            AppTheme.ApplyDialogChrome(this);

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(14, 14, 14, 10),
                ColumnCount = 2,
                RowCount = 4
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _txtProjeto = new TextBox { Dock = DockStyle.Fill };
            _txtPastaPrincipal = new TextBox { Dock = DockStyle.Fill };
            AppTheme.StyleTextBox(_txtProjeto);
            AppTheme.StyleTextBox(_txtPastaPrincipal);

            var help = new Label
            {
                Text = "Preencha os campos obrigatórios para criar o projeto.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = false,
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(8.75f)
            };
            table.Controls.Add(help, 0, 0);
            table.SetColumnSpan(help, 2);

            table.Controls.Add(new Label { Text = "Nome do projeto*:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoSize = false, ForeColor = AppTheme.TextPrimary, Font = AppTheme.UiFont(9.5f, FontStyle.Bold) }, 0, 1);
            table.Controls.Add(_txtProjeto, 1, 1);
            table.Controls.Add(new Label { Text = "Pasta principal*:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoSize = false, ForeColor = AppTheme.TextPrimary, Font = AppTheme.UiFont(9.5f, FontStyle.Bold) }, 0, 2);
            table.Controls.Add(_txtPastaPrincipal, 1, 2);

            var pnlButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = AppTheme.SurfaceMuted, Padding = new Padding(0, 11, 12, 0) };
            var btnCancel = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Width = 110,
                Height = 36,
                Margin = new Padding(0, 0, 8, 0)
            };
            AppTheme.StyleSecondaryButton(btnCancel);

            var btnCreate = new Button
            {
                Text = "Criar projeto",
                Width = 130,
                Height = 36,
                Margin = new Padding(0)
            };
            AppTheme.StylePrimaryButton(btnCreate);
            btnCreate.Click += BtnCreate_Click;

            pnlButtons.Controls.Add(btnCreate);
            pnlButtons.Controls.Add(btnCancel);

            Controls.Add(table);
            Controls.Add(pnlButtons);

            AcceptButton = btnCreate;
            CancelButton = btnCancel;
            Shown += (_, _) => _txtProjeto.Focus();
        }

        private void BtnCreate_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ProjectName) || string.IsNullOrWhiteSpace(MainFolderName))
            {
                MessageBox.Show("Preencha nome do projeto e pasta principal.", "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
