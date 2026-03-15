using System;
using System.Drawing;
using System.Windows.Forms;

namespace GerenciadorArquivos.UI
{
    /// <summary>
    /// Dialog minimalista para criar pasta principal ou subpasta.
    /// Pede apenas o nome, sem complicações.
    /// </summary>
    public class SimpleFolderNameDialog : Form
    {
        private TextBox _txtNome = null!;
        private Label _lblStatus = null!;
        private Button _btnCancelar = null!;
        private Button _btnOK = null!;

        /// <summary>
        /// Nome da pasta digitado pelo usuário
        /// </summary>
        public string FolderName => _txtNome.Text.Trim();

        /// <summary>
        /// Tipo de pasta sendo criada (para mensagens)
        /// </summary>
        public bool IsPrincipal { get; private set; }

        /// <summary>
        /// Construtor: Cria dialog para criar pasta
        /// </summary>
        /// <param name="folderType">"Principal" ou "Subpasta"</param>
        /// <param name="contextMessage">Mensagem de contexto (ex: "Fardo 01")</param>
        public SimpleFolderNameDialog(string folderType, string? contextMessage = null)
        {
            IsPrincipal = folderType == "Principal";
            InitializeForm(folderType, contextMessage);
        }

        private void InitializeForm(string folderType, string? contextMessage)
        {
            // Configuração básica da janela
            this.Text = folderType == "Principal" ? "Criar Pasta Principal" : "Criar Subpasta";
            this.Size = new Size(560, 280);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            AppTheme.ApplyDialogChrome(this);

            // Painel principal com TableLayoutPanel
            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(20, 18, 20, 14),
                ColumnCount = 1,
                RowCount = 5,
                AutoSize = false
            };
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); // Contexto
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 26)); // Label
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // TextBox
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); // Status
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Botões

            // Linha 0: Contexto (opcional)
            if (!string.IsNullOrEmpty(contextMessage))
            {
                var lblContext = new Label
                {
                    Text = $"📍 {contextMessage}",
                    AutoSize = false,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft,
                    ForeColor = AppTheme.TextSecondary,
                    Font = AppTheme.UiFont(8.75f)
                };
                mainPanel.Controls.Add(lblContext, 0, 0);
            }

            // Linha 1: Label
            var lblNome = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Nome da pasta:*",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = AppTheme.TextPrimary,
                Font = AppTheme.UiFont(9.5f, FontStyle.Bold)
            };
            mainPanel.Controls.Add(lblNome, 0, 1);

            _txtNome = new TextBox
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(4)
            };
            AppTheme.StyleTextBox(_txtNome);
            _txtNome.TextChanged += TxtNome_TextChanged;
            _txtNome.KeyDown += TxtNome_KeyDown;

            mainPanel.Controls.Add(_txtNome, 0, 2);

            // Linha 3: Status (validação visual)
            _lblStatus = new Label
            {
                Text = "Digite o nome da pasta",
                AutoSize = false,
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(8.75f),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            mainPanel.Controls.Add(_lblStatus, 0, 3);

            // Linha 4: Painel de botões
            var pnlButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = AppTheme.SurfaceMuted,
                Padding = new Padding(0, 9, 10, 0)
            };

            _btnCancelar = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Width = 110,
                Height = 38,
                Margin = new Padding(0, 0, 8, 0)
            };
            AppTheme.StyleSecondaryButton(_btnCancelar);

            _btnOK = new Button
            {
                Text = "OK",
                Width = 110,
                Height = 38,
                Margin = new Padding(0)
            };
            AppTheme.StylePrimaryButton(_btnOK);
            _btnOK.Click += BtnOK_Click;
            _btnOK.Enabled = false; // Desabilita até digitar algo

            pnlButtons.Controls.Add(_btnOK);       // Rightmost (RightToLeft flow)
            pnlButtons.Controls.Add(_btnCancelar); // À esquerda do OK

            mainPanel.Controls.Add(pnlButtons, 0, 4);
            this.Controls.Add(mainPanel);

            // Set accept button
            this.AcceptButton = _btnOK;
            this.CancelButton = _btnCancelar;

            // Focus na TextBox ao abrir
            this.Shown += (_, _) => _txtNome.Focus();
        }

        private void TxtNome_TextChanged(object? sender, EventArgs e)
        {
            string nome = _txtNome.Text.Trim();

            if (string.IsNullOrEmpty(nome))
            {
                _lblStatus.Text = "Digite o nome da pasta";
                _lblStatus.ForeColor = AppTheme.TextSecondary;
                _btnOK.Enabled = false;
            }
            else if (nome.Length > 255)
            {
                _lblStatus.Text = "❌ Nome muito longo (máx. 255 caracteres)";
                _lblStatus.ForeColor = AppTheme.Danger;
                _btnOK.Enabled = false;
            }
            else if (ContainsInvalidCharacters(nome))
            {
                _lblStatus.Text = "❌ Nome contém caracteres inválidos (< > : \" / \\ | ? *)";
                _lblStatus.ForeColor = AppTheme.Danger;
                _btnOK.Enabled = false;
            }
            else
            {
                _lblStatus.Text = $"✓ Nome OK: \"{nome}\"";
                _lblStatus.ForeColor = AppTheme.Success;
                _btnOK.Enabled = true;
            }
        }

        private bool ContainsInvalidCharacters(string name)
        {
            // Caracteres inválidos para nomes de pasta em Windows/Unix
            char[] invalidChars = { '<', '>', ':', '"', '/', '\\', '|', '?', '*' };
            foreach (char c in invalidChars)
            {
                if (name.Contains(c))
                    return true;
            }
            return false;
        }

        private void TxtNome_KeyDown(object? sender, KeyEventArgs e)
        {
            // Permite Ctrl+A, Ctrl+C, Ctrl+X, Ctrl+V
            if (e.Control && (e.KeyCode == Keys.A || e.KeyCode == Keys.C || 
                             e.KeyCode == Keys.X || e.KeyCode == Keys.V))
            {
                e.SuppressKeyPress = false;
            }
        }

        private void BtnOK_Click(object? sender, EventArgs e)
        {
            string nome = _txtNome.Text.Trim();

            // Dupla validação (por segurança)
            if (string.IsNullOrEmpty(nome) || ContainsInvalidCharacters(nome))
            {
                MessageBox.Show("Nome de pasta inválido.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtNome.Focus();
                return;
            }

            // Se tudo está OK, fecha com DialogResult.OK
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
