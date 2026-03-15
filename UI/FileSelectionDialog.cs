using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GerenciadorArquivos.UI
{
    /// <summary>
    /// Dialog para seleção de arquivo ao criar subpasta.
    /// Exibe diretório de projeto com opção de procurar em outras pastas.
    /// </summary>
    public class FileSelectionDialog : Form
    {
        private OpenFileDialog _fileDialog = null!;
        private Label _lblContext = null!;
        private Label _lblSelectedFile = null!;
        private Button _btnBrowse = null!;
        private Button _btnCancel = null!;
        private Button _btnSelect = null!;
        private string? _selectedFilePath;

        /// <summary>
        /// Caminho do arquivo selecionado
        /// </summary>
        public string? SelectedFilePath => _selectedFilePath;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="baseDir">Diretório base do projeto (onde procurar arquivos)</param>
        /// <param name="subfolderName">Nome da subpasta sendo criada (para contexto)</param>
        /// <param name="parentName">Nome da pasta pai (para contexto)</param>
        public FileSelectionDialog(string baseDir, string subfolderName, string parentName)
        {
            _fileDialog = new OpenFileDialog
            {
                Title = "Selecionar arquivo para adicionar",
                InitialDirectory = baseDir,
                Filter = "Todos os arquivos (*.*)|*.*|PDF files (*.pdf)|*.pdf|Word documents (*.docx)|*.docx|Excel spreadsheets (*.xlsx)|*.xlsx",
                Multiselect = false,
                CheckFileExists = true,
                CheckPathExists = true
            };

            InitializeForm(baseDir, subfolderName, parentName);
        }

        private void InitializeForm(string baseDir, string subfolderName, string parentName)
        {
            this.Text = $"Selecionar arquivo para \"{subfolderName}\"";
            this.Size = new Size(650, 400);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            AppTheme.ApplyDialogChrome(this);

            // Painel principal
            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(16, 16, 16, 14),
                ColumnCount = 1,
                RowCount = 4,
                AutoSize = false
            };
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32)); // Contexto
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46)); // Browse button
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Status
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 54)); // Botões

            // Linha 0: Contexto
            _lblContext = new Label
            {
                Text = $"📍 {parentName} > {subfolderName}",
                AutoSize = false,
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(9f),
                Height = 30
            };
            mainPanel.Controls.Add(_lblContext, 0, 0);

            // Linha 1: Browse button (ícone pasta amarela)
            _btnBrowse = new Button
            {
                Image = CriarIconePasta(30),
                ImageAlign = ContentAlignment.MiddleCenter,
                Text = "",
                Dock = DockStyle.Fill,
                Cursor = Cursors.Hand
            };
            AppTheme.StyleSecondaryButton(_btnBrowse);
            _btnBrowse.Click += BtnBrowse_Click;
            mainPanel.Controls.Add(_btnBrowse, 0, 1);

            // Linha 2: Status/Selected file
            _lblSelectedFile = new Label
            {
                Text = "Nenhum arquivo selecionado",
                AutoSize = false,
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(10f),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft,
                Padding = new Padding(12, 12, 12, 12),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = AppTheme.Surface
            };
            mainPanel.Controls.Add(_lblSelectedFile, 0, 2);

            // Linha 3: Botões
            var pnlButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = AppTheme.SurfaceMuted,
                Padding = new Padding(0, 7, 10, 0)
            };

            _btnCancel = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Width = 120,
                Height = 40,
                Margin = new Padding(0, 0, 8, 0)
            };
            AppTheme.StyleSecondaryButton(_btnCancel);

            _btnSelect = new Button
            {
                Text = "Usar este arquivo",
                Width = 130,
                Height = 40,
                Enabled = false,
                Margin = new Padding(0)
            };
            AppTheme.StylePrimaryButton(_btnSelect);
            _btnSelect.Click += BtnSelect_Click;

            pnlButtons.Controls.Add(_btnSelect);  // Rightmost (RightToLeft flow)
            pnlButtons.Controls.Add(_btnCancel);  // À esquerda do Select

            mainPanel.Controls.Add(pnlButtons, 0, 3);
            this.Controls.Add(mainPanel);

            this.CancelButton = _btnCancel;
        }

        private void BtnBrowse_Click(object? sender, EventArgs e)
        {
            if (_fileDialog.ShowDialog(this) == DialogResult.OK)
            {
                _selectedFilePath = _fileDialog.FileName;
                var fileInfo = new FileInfo(_selectedFilePath);
                string displayText = $"✓ Selecionado: {fileInfo.Name}\n" +
                                    $"   Tamanho: {FormatFileSize(fileInfo.Length)}\n" +
                                    $"   Caminho: {_selectedFilePath}";
                _lblSelectedFile.Text = displayText;
                _lblSelectedFile.ForeColor = AppTheme.Success;
                _btnSelect.Enabled = true;
            }
        }

        private void BtnSelect_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedFilePath))
            {
                MessageBox.Show("Selecione um arquivo primeiro.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private static Image CriarIconePasta(int size = 30)
        {
            var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.Transparent);

            // Windows-style yellow folder
            var tabColor  = Color.FromArgb(255, 212, 64);
            var bodyColor = Color.FromArgb(255, 186, 28);
            var edgeColor = Color.FromArgb(198, 145, 10);

            int bodyTop = size * 6 / 16;
            int bodyH   = size - bodyTop - 2;

            // Shadow strip
            using var shadowBrush = new SolidBrush(edgeColor);
            g.FillRectangle(shadowBrush, 2, bodyTop + 2, size - 4, bodyH);
            // Main body
            using var bodyBrush = new SolidBrush(bodyColor);
            g.FillRectangle(bodyBrush, 2, bodyTop, size - 4, bodyH);
            // Tab (flap on top-left)
            int tabW   = size * 5 / 12;
            int tabTop = size * 3 / 16;
            int tabH   = bodyTop - tabTop + 2;
            using var tabBrush = new SolidBrush(tabColor);
            g.FillRectangle(tabBrush, 2, tabTop, tabW, tabH);

            return bmp;
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024)
                return $"{bytes} B";
            else if (bytes < 1024 * 1024)
                return $"{bytes / 1024.0:F1} KB";
            else if (bytes < 1024 * 1024 * 1024)
                return $"{bytes / (1024.0 * 1024):F1} MB";
            else
                return $"{bytes / (1024.0 * 1024 * 1024):F1} GB";
        }
    }
}
