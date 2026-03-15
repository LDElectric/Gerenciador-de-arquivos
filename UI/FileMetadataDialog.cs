using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GerenciadorArquivos.Models;

namespace GerenciadorArquivos.UI
{
    public class FileMetadataDialog : Form
    {
        private readonly ToolTip _toolTip = new();
        private readonly TextBox _txtFile;
        private readonly TextBox _txtDocName;
        private readonly Label _lblDocNameStatus;
        private readonly TextBox _txtDocCode;
        private readonly Label _lblDocCodeStatus;
        private readonly TextBox _txtComment;
        private readonly TextBox _txtRevision;
        private readonly TextBox _txtDocType;
        private readonly Button _btnSave;
        private readonly Button _btnSaveAdd;
        private readonly Button _btnToggleExtras;
        private readonly TableLayoutPanel _extrasPanel;
        private readonly TableLayoutPanel _mainPanel;

        private readonly FileInfo _fileInfo;
        private readonly List<string> _existingDocNames;
        private readonly List<string> _existingDocCodes;
        private readonly string _defaultDocCode;
        private bool _extrasExpanded;

        public FolderFileAttachment Attachment { get; private set; } = new();

        public bool AddMore { get; private set; }

        public FileMetadataDialog(
            FileInfo fileInfo,
            FolderFileAttachment? existing = null,
            List<string>? existingDocNames = null,
            List<string>? existingDocCodes = null,
            bool allowAddMore = false,
            string? suggestedCode = null,
            List<string>? addedFilesDisplay = null)
        {
            _fileInfo = fileInfo;
            _existingDocNames = existingDocNames ?? new List<string>();
            _existingDocCodes = existingDocCodes ?? new List<string>();

            if (string.IsNullOrWhiteSpace(suggestedCode))
            {
                int nextCodeNum = _existingDocCodes.Count > 0
                    ? _existingDocCodes.Select(ExtractCodeNumber).DefaultIfEmpty(0).Max() + 1
                    : 1;
                suggestedCode = $"DocCode_{nextCodeNum:D3}";
            }
            _defaultDocCode = suggestedCode;

            Text = "Metadados do arquivo";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(900, 390);
            AppTheme.ApplyDialogChrome(this);

            _mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(18, 14, 18, 10),
                ColumnCount = 2,
                RowCount = 8
            };
            _mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            _mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            int queueHeight = (addedFilesDisplay?.Count > 0) ? 30 : 0;
            _mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, queueHeight)); // Fila
            _mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // Arquivo
            _mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // Nome
            _mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24)); // Status nome
            _mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // Toggle extras
            _mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));  // Extras colapsado
            _mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Espaço
            _mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));

            var lblQueue = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = AppTheme.Info,
                Font = AppTheme.UiFont(8.75f, FontStyle.Bold),
                Visible = addedFilesDisplay != null && addedFilesDisplay.Count > 0,
                Text = (addedFilesDisplay != null && addedFilesDisplay.Count > 0)
                    ? $"Ja na fila: {string.Join(", ", addedFilesDisplay)}"
                    : string.Empty
            };
            _mainPanel.Controls.Add(lblQueue, 0, 0);
            _mainPanel.SetColumnSpan(lblQueue, 2);

            _txtFile = new TextBox
            {
                ReadOnly = true,
                Dock = DockStyle.Fill
            };
            AppTheme.StyleTextBox(_txtFile, readOnly: true);

            _txtDocName = new TextBox
            {
                Dock = DockStyle.Fill
            };
            AppTheme.StyleTextBox(_txtDocName);
            _txtDocName.TextChanged += TxtDocName_TextChanged;

            _lblDocNameStatus = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(8.75f),
                TextAlign = ContentAlignment.MiddleLeft
            };

            AddField(_mainPanel, 1, "Arquivo selecionado:", _txtFile);
            AddField(_mainPanel, 2, "Nome do arquivo*:", _txtDocName);
            _mainPanel.Controls.Add(_lblDocNameStatus, 1, 3);

            _btnToggleExtras = new Button
            {
                Text = "Informacoes complementares ▸",
                Height = 34,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0)
            };
            AppTheme.StyleTertiaryButton(_btnToggleExtras);
            _btnToggleExtras.Click += (_, _) => ToggleExtras();
            _mainPanel.Controls.Add(_btnToggleExtras, 0, 4);
            _mainPanel.SetColumnSpan(_btnToggleExtras, 2);

            _extrasPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                BackColor = AppTheme.SurfaceMuted,
                Padding = new Padding(8, 8, 8, 6),
                Visible = false
            };
            _extrasPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 212));
            _extrasPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _extrasPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // Codigo
            _extrasPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22)); // Status codigo
            _extrasPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // Comentario
            _extrasPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // Revisao
            _extrasPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // Tipo
            _extrasPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _txtDocCode = new TextBox
            {
                Dock = DockStyle.Fill
            };
            AppTheme.StyleTextBox(_txtDocCode);
            _txtDocCode.TextChanged += TxtDocCode_TextChanged;

            _lblDocCodeStatus = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(8.75f),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _txtComment = new TextBox { Dock = DockStyle.Fill };
            AppTheme.StyleTextBox(_txtComment);

            _txtRevision = new TextBox { Dock = DockStyle.Fill };
            AppTheme.StyleTextBox(_txtRevision);

            _txtDocType = new TextBox { Dock = DockStyle.Fill };
            AppTheme.StyleTextBox(_txtDocType);

            AddField(_extrasPanel, 0, "Codigo do documento:", _txtDocCode);
            _extrasPanel.Controls.Add(_lblDocCodeStatus, 1, 1);
            AddField(_extrasPanel, 2, "Comentario:", _txtComment);
            AddField(_extrasPanel, 3, "Revisao:", _txtRevision);
            AddField(_extrasPanel, 4, "Tipo do documento:", _txtDocType);

            _mainPanel.Controls.Add(_extrasPanel, 0, 5);
            _mainPanel.SetColumnSpan(_extrasPanel, 2);

            var pnlButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 68,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = AppTheme.SurfaceMuted,
                Padding = new Padding(0, 12, 16, 0)
            };

            var btnCancel = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Width = 120,
                Height = 40,
                Margin = new Padding(0, 0, 8, 0)
            };
            AppTheme.StyleSecondaryButton(btnCancel);

            _btnSave = new Button
            {
                Text = "Salvar e finalizar",
                Width = 155,
                Height = 40,
                Margin = new Padding(0)
            };
            AppTheme.StylePrimaryButton(_btnSave);
            _btnSave.Click += BtnSave_Click;

            _btnSaveAdd = new Button
            {
                Text = "Salvar e adicionar outro",
                Width = 200,
                Height = 40,
                Visible = allowAddMore,
                Margin = new Padding(0, 0, 8, 0)
            };
            AppTheme.StylePrimaryButton(_btnSaveAdd);
            _btnSaveAdd.Click += BtnSaveAdd_Click;

            pnlButtons.Controls.Add(_btnSave);
            if (allowAddMore)
                pnlButtons.Controls.Add(_btnSaveAdd);
            pnlButtons.Controls.Add(btnCancel);

            Controls.Add(_mainPanel);
            Controls.Add(pnlButtons);

            AcceptButton = _btnSave;
            CancelButton = btnCancel;

            string suggestedDocName = Path.GetFileName(fileInfo.Name);
            _txtFile.Text = fileInfo.Name;
            _toolTip.SetToolTip(_txtFile, fileInfo.FullName);
            _txtDocName.Text = existing?.DocumentName ?? suggestedDocName;
            _txtDocCode.Text = existing?.DocumentCode ?? _defaultDocCode;
            _txtComment.Text = existing?.Comment ?? "";
            _txtRevision.Text = existing?.Revision ?? "1";
            _txtDocType.Text = existing?.DocTypeRef ?? "Doctype_9803";

            TxtDocName_TextChanged(null, EventArgs.Empty);
            TxtDocCode_TextChanged(null, EventArgs.Empty);
        }

        private static int ExtractCodeNumber(string code)
        {
            var parts = code.Split('_');
            if (parts.Length > 1 && int.TryParse(parts[^1], out int num))
                return num;
            return 0;
        }

        private void ToggleExtras()
        {
            _extrasExpanded = !_extrasExpanded;
            _extrasPanel.Visible = _extrasExpanded;
            _mainPanel.RowStyles[5].Height = _extrasExpanded ? 190 : 0;
            _btnToggleExtras.Text = _extrasExpanded
                ? "Informacoes complementares ▼"
                : "Informacoes complementares ▸";

            ClientSize = _extrasExpanded ? new Size(900, 560) : new Size(900, 390);
        }

        private void TxtDocName_TextChanged(object? sender, EventArgs e)
        {
            string name = _txtDocName.Text.Trim();

            if (string.IsNullOrEmpty(name))
            {
                _lblDocNameStatus.Text = "Digite o nome do arquivo";
                _lblDocNameStatus.ForeColor = AppTheme.TextSecondary;
                _btnSave.Enabled = false;
                _btnSaveAdd.Enabled = false;
                return;
            }

            if (_existingDocNames.Any(n => n.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                _lblDocNameStatus.Text = "Nome de arquivo ja existe nesta pasta";
                _lblDocNameStatus.ForeColor = AppTheme.Danger;
                _btnSave.Enabled = false;
                _btnSaveAdd.Enabled = false;
                return;
            }

            _lblDocNameStatus.Text = "OK";
            _lblDocNameStatus.ForeColor = AppTheme.Success;
            UpdateButtonState();
        }

        private void TxtDocCode_TextChanged(object? sender, EventArgs e)
        {
            string code = _txtDocCode.Text.Trim();

            if (string.IsNullOrEmpty(code))
            {
                _lblDocCodeStatus.Text = "Opcional (sera preenchido automaticamente)";
                _lblDocCodeStatus.ForeColor = AppTheme.TextSecondary;
                return;
            }

            if (_existingDocCodes.Any(c => c.Equals(code, StringComparison.OrdinalIgnoreCase)))
            {
                _lblDocCodeStatus.Text = "Codigo ja existe nesta pasta";
                _lblDocCodeStatus.ForeColor = AppTheme.Danger;
                return;
            }

            _lblDocCodeStatus.Text = "OK";
            _lblDocCodeStatus.ForeColor = AppTheme.Success;
        }

        private void UpdateButtonState()
        {
            bool isNameOk = !string.IsNullOrEmpty(_txtDocName.Text.Trim()) &&
                            !_existingDocNames.Any(n => n.Equals(_txtDocName.Text.Trim(), StringComparison.OrdinalIgnoreCase));

            _btnSave.Enabled = isNameOk;
            _btnSaveAdd.Enabled = isNameOk;
        }

        private static void AddField(TableLayoutPanel pnl, int row, string label, Control field)
        {
            var lbl = new Label
            {
                Text = label,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = AppTheme.TextPrimary,
                Font = AppTheme.UiFont(9.5f, FontStyle.Bold)
            };

            field.Dock = DockStyle.Fill;
            pnl.Controls.Add(lbl, 0, row);
            pnl.Controls.Add(field, 1, row);
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (!SaveMetadata())
                return;

            AddMore = false;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void BtnSaveAdd_Click(object? sender, EventArgs e)
        {
            if (!SaveMetadata())
                return;

            AddMore = true;
            DialogResult = DialogResult.OK;
            Close();
        }

        private bool SaveMetadata()
        {
            string docName = _txtDocName.Text.Trim();
            string docCode = _txtDocCode.Text.Trim();

            if (string.IsNullOrWhiteSpace(docName))
            {
                MessageBox.Show("Preencha o nome do arquivo.", "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (_existingDocNames.Any(n => n.Equals(docName, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("Arquivo com este nome ja existe nesta pasta.", "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!string.IsNullOrWhiteSpace(docCode) &&
                _existingDocCodes.Any(c => c.Equals(docCode, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("Codigo do documento ja existe nesta pasta.", "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            string revision = string.IsNullOrWhiteSpace(_txtRevision.Text) ? "1" : _txtRevision.Text.Trim();
            if (!int.TryParse(revision, out int rev) || rev <= 0)
            {
                MessageBox.Show("Revisao deve ser um numero inteiro positivo.", "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            Attachment = new FolderFileAttachment
            {
                FilePath = _fileInfo.FullName,
                DocumentName = docName,
                DocumentCode = string.IsNullOrWhiteSpace(docCode) ? _defaultDocCode : docCode,
                Comment = _txtComment.Text.Trim(),
                Revision = rev.ToString(),
                DocTypeRef = string.IsNullOrWhiteSpace(_txtDocType.Text) ? "Doctype_9803" : _txtDocType.Text.Trim()
            };

            return true;
        }
    }
}
