using System;
using System.Drawing;
using System.Windows.Forms;

namespace GerenciadorArquivos.UI
{
    public class ModernTextInputDialog : Form
    {
        private readonly TextBox _txtValue;

        public string ValueText => _txtValue.Text.Trim();

        public ModernTextInputDialog(string title, string label, string initialValue = "")
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(580, 190);
            AppTheme.ApplyDialogChrome(this);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(14, 18, 14, 10),
                ColumnCount = 1,
                RowCount = 2
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            var lbl = new Label
            {
                Text = label,
                Dock = DockStyle.Fill,
                AutoSize = false,
                ForeColor = AppTheme.TextPrimary,
                Font = AppTheme.UiFont(9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _txtValue = new TextBox { Dock = DockStyle.Fill, Text = initialValue };
            AppTheme.StyleTextBox(_txtValue);

            layout.Controls.Add(lbl, 0, 0);
            layout.Controls.Add(_txtValue, 0, 1);

            var pnlButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 58, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = AppTheme.SurfaceMuted, Padding = new Padding(0, 11, 12, 0) };

            var btnCancel = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Width = 110,
                Height = 34,
                Margin = new Padding(0, 0, 8, 0)
            };
            AppTheme.StyleSecondaryButton(btnCancel);

            var btnOk = new Button
            {
                Text = "Confirmar",
                Width = 110,
                Height = 34,
                Margin = new Padding(0)
            };
            AppTheme.StylePrimaryButton(btnOk);
            btnOk.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(ValueText))
                {
                    MessageBox.Show("Informe um valor valido.", "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            pnlButtons.Controls.Add(btnOk);
            pnlButtons.Controls.Add(btnCancel);

            Controls.Add(layout);
            Controls.Add(pnlButtons);

            AcceptButton = btnOk;
            CancelButton = btnCancel;
            Shown += (_, _) => _txtValue.Focus();
        }
    }
}
