using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GerenciadorArquivos.Models;
using GerenciadorArquivos.Services;

namespace GerenciadorArquivos.UI
{
    public class FolderDialogsForm : Form
    {
        private readonly XmlManager _xml;
        private readonly TreeView _mainTreeRef;
        private readonly Action _onFolderChanged;

        private TabControl _tabControl = null!;
        
        // Tab: Criar Pasta
        private ComboBox _cboTipo = null!;
        private TextBox _txtNome = null!;
        private TextBox _txtDescricao = null!;
        private Label _lblDescricao = null!;
        private TreeView _treePai = null!;
        private Label _lblPaiSelecionado = null!;
        private ListView _lstArquivos = null!;
        private Button _btnAddArquivo = null!;
        private Button _btnRemoverArquivo = null!;
        private Button _btnCriar = null!;
        private Panel _pnlPaiContainer = null!;
        private Panel _pnlArquivosContainer = null!;

        private readonly ImageList _icons = new();
        private readonly List<ArquivoSelecao> _arquivosSelecionados = new();

        private string? _forcedParentId;
        private bool? _forcedIsPrincipal;

        public FolderDialogsForm(XmlManager xml, TreeView mainTreeRef, Action onFolderChanged, string? forcedParentId = null, bool? forcedIsPrincipal = null)
        {
            _xml = xml;
            _mainTreeRef = mainTreeRef;
            _onFolderChanged = onFolderChanged;
            _forcedParentId = forcedParentId;
            _forcedIsPrincipal = forcedIsPrincipal;

            ConstruirUI();
            PopularArvores();

            // Aplicar pré-seleção se injetado via contexto
            if (_forcedParentId != null)
            {
                if (_forcedIsPrincipal == true)
                {
                    _cboTipo.Text = "Principal";
                }
                else
                {
                    _cboTipo.Text = "Secundária";
                    SelecionarNoPelaId(_treePai, _forcedParentId);
                }
                
                // Travar campos se for automático
                _cboTipo.Enabled = false;
                _pnlPaiContainer.Enabled = false;
            }
        }

        private void SelecionarNoPelaId(TreeView tv, string id)
        {
            foreach (TreeNode node in tv.Nodes)
            {
                if (node.Name == id) { tv.SelectedNode = node; return; }
                if (SelecionarNoRecursivo(node, id)) return;
            }
        }

        private bool SelecionarNoRecursivo(TreeNode parent, string id)
        {
            foreach (TreeNode node in parent.Nodes)
            {
                if (node.Name == id) { parent.TreeView.SelectedNode = node; return true; }
                if (SelecionarNoRecursivo(node, id)) return true;
            }
            return false;
        }

        private void ConstruirUI()
        {
            this.Text = "Gerenciar Pastas (Avancado)";
            this.Size = new Size(860, 680);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            AppTheme.ApplyDialogChrome(this);

            if (_mainTreeRef.ImageList != null)
            {
                _icons.ImageSize = new Size(16, 16);
                var pasta = _mainTreeRef.ImageList.Images["pasta"];
                var pastaAberta = _mainTreeRef.ImageList.Images["pasta_aberta"];
                var doc = _mainTreeRef.ImageList.Images["doc"];

                if (pasta != null) _icons.Images.Add("pasta", pasta);
                if (pastaAberta != null) _icons.Images.Add("pasta_aberta", pastaAberta);
                if (doc != null) _icons.Images.Add("doc", doc);
            }

            _tabControl = new TabControl { Dock = DockStyle.Fill, Padding = new Point(10, 5), Font = AppTheme.UiFont(9.25f) };
            this.Controls.Add(_tabControl);

            ConstruirTabCriar();
        }

        // =======================================================================
        // TAB: CRIAR PASTA
        // =======================================================================
        private void ConstruirTabCriar()
        {
            var tab = new TabPage("Criar Pasta") { Padding = new Padding(15), BackColor = AppTheme.WindowBackground };
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                ColumnCount = 2,
                RowCount = 7,
                ColumnStyles = { new ColumnStyle(SizeType.Absolute, 170), new ColumnStyle(SizeType.Percent, 100) }
            };
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 220));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

            // Linha 0: Tipo
            table.Controls.Add(new Label { Text = "Tipo de Pasta:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
            _cboTipo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            AppTheme.StyleComboBox(_cboTipo);
            _cboTipo.Items.AddRange(new[] { "Principal", "Secundária" });
            _cboTipo.SelectedIndex = 0;
            _cboTipo.SelectedIndexChanged += Tipo_SelectedIndexChanged;
            table.Controls.Add(_cboTipo, 1, 0);

            // Linha 1: Nome
            table.Controls.Add(new Label { Text = "Nome da Pasta:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
            _txtNome = new TextBox { Dock = DockStyle.Fill };
            AppTheme.StyleTextBox(_txtNome);
            table.Controls.Add(_txtNome, 1, 1);

            // Linha 2: Descrição (somente para pasta principal)
            _lblDescricao = new Label { Text = "Descrição:", AutoSize = true, Anchor = AnchorStyles.Left };
            table.Controls.Add(_lblDescricao, 0, 2);
            _txtDescricao = new TextBox { Dock = DockStyle.Fill };
            AppTheme.StyleTextBox(_txtDescricao);
            table.Controls.Add(_txtDescricao, 1, 2);

            // Linha 3: Seleção do Pai (Container)
            _pnlPaiContainer = new Panel { Dock = DockStyle.Fill, Height = 160 };
            _treePai = new TreeView
            {
                Dock = DockStyle.Fill,
                ImageList = _icons,
                ImageIndex = 0,
                SelectedImageIndex = 1,
                BorderStyle = BorderStyle.FixedSingle
            };
            AppTheme.StyleTreeView(_treePai);
            _treePai.AfterSelect += TreePai_AfterSelect;
            _pnlPaiContainer.Controls.Add(_treePai);
            table.Controls.Add(new Label { Text = "Selecione a pasta pai:", AutoSize = true, Margin = new Padding(0, 6, 0, 0), Anchor = AnchorStyles.Top | AnchorStyles.Left }, 0, 3);
            table.Controls.Add(_pnlPaiContainer, 1, 3);

            // Linha 4: Ações de arquivos e item selecionado
            var pnlActions = new Panel { Dock = DockStyle.Fill, Height = 34 };
            _btnAddArquivo = new Button
            {
                Text = "Adicionar arquivo",
                Width = 160,
                Height = 30,
                Left = 0,
                Top = 2,
                FlatStyle = FlatStyle.Flat
            };
            AppTheme.StyleSecondaryButton(_btnAddArquivo);

            _btnRemoverArquivo = new Button
            {
                Text = "Remover selecionado",
                Width = 170,
                Height = 30,
                Left = 170,
                Top = 2,
                FlatStyle = FlatStyle.Flat
            };
            AppTheme.StyleSecondaryButton(_btnRemoverArquivo);

            _btnAddArquivo.Click += BtnAddArquivo_Click;
            _btnRemoverArquivo.Click += BtnRemoverArquivo_Click;
            pnlActions.Controls.Add(_btnAddArquivo);
            pnlActions.Controls.Add(_btnRemoverArquivo);

            _lblPaiSelecionado = new Label
            {
                Text = "Selecionado: (nenhum)",
                ForeColor = AppTheme.Info,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Left = 360,
                Top = 2,
                Width = 420,
                Height = 30
            };
            pnlActions.Controls.Add(_lblPaiSelecionado);

            // Linha 5: Lista de arquivos da pasta
            _pnlArquivosContainer = new Panel { Dock = DockStyle.Fill };
            _lstArquivos = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                SmallImageList = _icons,
                BorderStyle = BorderStyle.FixedSingle,
                FullRowSelect = true,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                MultiSelect = false
            };
            AppTheme.StyleListView(_lstArquivos);
            _lstArquivos.Columns.Add("Arquivo", 420);
            _lstArquivos.Columns.Add("Tamanho", 120);
            _pnlArquivosContainer.Controls.Add(_lstArquivos);
            table.Controls.Add(new Label { Text = "Arquivos da pasta:", AutoSize = true, Margin = new Padding(0, 6, 0, 0), Anchor = AnchorStyles.Top | AnchorStyles.Left }, 0, 4);
            table.Controls.Add(pnlActions, 1, 4);
            table.Controls.Add(_pnlArquivosContainer, 1, 5);

            // Linha 6: Botão Criar
            _btnCriar = new Button { Text = "Criar Pasta", Height = 42, Dock = DockStyle.Fill };
            AppTheme.StylePrimaryButton(_btnCriar);
            _btnCriar.Click += BtnCriar_Click;
            table.Controls.Add(_btnCriar, 0, 6);
            table.SetColumnSpan(_btnCriar, 2);

            tab.Controls.Add(table);
            _tabControl.TabPages.Add(tab);

            Tipo_SelectedIndexChanged(null, EventArgs.Empty);
        }

        private void Tipo_SelectedIndexChanged(object? sender, EventArgs e)
        {
            bool isSecundaria = _cboTipo.Text == "Secundária";
            _pnlPaiContainer.Visible = isSecundaria;
            _lblPaiSelecionado.Visible = isSecundaria;
            _pnlArquivosContainer.Visible = isSecundaria;

            // Para subpastas, a descrição deve ser informada por arquivo (metadado), não por pasta.
            _lblDescricao.Visible = !isSecundaria;
            _txtDescricao.Visible = !isSecundaria;
        }

        // =======================================================================
        // EVENTOS CRIAR
        // =======================================================================
        private void TreePai_AfterSelect(object? sender, TreeViewEventArgs e)
        {
            if (e.Node != null)
                _lblPaiSelecionado.Text = $"Selecionado: {e.Node.Text}";
            else
                _lblPaiSelecionado.Text = "Selecionado: (nenhum)";
        }

        private void BtnAddArquivo_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog { Title = "Selecione arquivo para adicionar", Multiselect = false };
            if (ofd.ShowDialog() != DialogResult.OK) return;

            string filePath = ofd.FileName;
            string baseDir = Path.GetFullPath(AppContext.BaseDirectory);
            string fileFullInfo = Path.GetFullPath(filePath);

            if (!fileFullInfo.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show($"O arquivo selecionado deve estar dentro do diretório do projeto:\n{baseDir}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var arq = new ArquivoSelecao
            {
                PathAbsoluto = filePath,
                Nome = Path.GetFileName(filePath),
                TamanhoBytes = new FileInfo(filePath).Length.ToString(),
                DocumentName = Path.GetFileName(filePath),
                DocumentCode = "",
                Comment = "",
                Revision = "1",
                DocTypeRef = "Doctype_9803"
            };

            using var metaDlg = new FileMetadataDialog(new FileInfo(filePath), new FolderFileAttachment
            {
                FilePath = arq.PathAbsoluto,
                DocumentName = arq.DocumentName,
                DocumentCode = arq.DocumentCode,
                Comment = arq.Comment,
                Revision = arq.Revision,
                DocTypeRef = arq.DocTypeRef
            });

            if (metaDlg.ShowDialog(this) != DialogResult.OK) return;

            arq.DocumentName = metaDlg.Attachment.DocumentName;
            arq.DocumentCode = metaDlg.Attachment.DocumentCode;
            arq.Comment = metaDlg.Attachment.Comment;
            arq.Revision = metaDlg.Attachment.Revision;
            arq.DocTypeRef = metaDlg.Attachment.DocTypeRef;

            _arquivosSelecionados.Add(arq);
            var item = new ListViewItem(arq.Nome, "doc") { Tag = arq };
            item.SubItems.Add(new FileInfo(arq.PathAbsoluto).Length.ToString());
            _lstArquivos.Items.Add(item);
        }

        private void BtnRemoverArquivo_Click(object? sender, EventArgs e)
        {
            if (_lstArquivos.SelectedItems.Count == 0) return;
            var item = _lstArquivos.SelectedItems[0];
            _arquivosSelecionados.Remove((ArquivoSelecao)item.Tag!);
            item.Remove();
        }

        private void BtnCriar_Click(object? sender, EventArgs e)
        {
            string nome = _txtNome.Text.Trim();
            string tipo = _cboTipo.Text;

            if (string.IsNullOrEmpty(nome))
            {
                MessageBox.Show("O nome da pasta é obrigatório.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string targetParentId;
            if (tipo == "Principal")
            {
                targetParentId = _xml.PrincipalParentNodeId ?? "";
            }
            else
            {
                if (_treePai.SelectedNode == null)
                {
                    MessageBox.Show("Selecione a pasta pai para criar subpasta.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                targetParentId = _treePai.SelectedNode.Name;
            }

            bool isSecundaria = tipo == "Secundária";
            if (isSecundaria && _arquivosSelecionados.Count == 0)
            {
                MessageBox.Show("Nao e permitido criar pasta vazia. Selecione ao menos 1 arquivo.", "Regra de Qualidade", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Deseja criar a pasta '{nome}'?", "Confirmação", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            string? novoNodeId = _xml.GerarProximoIdSequencial(targetParentId);
            if (novoNodeId == null) { MessageBox.Show("Erro ao gerar ID sequencial."); return; }

            // Lógica isolada para adicionar <Node> ao _xml -> (delegaremos ao XmlManager na próxima fase)
            // Aqui fazemos a criação básica (mesma do folder_dialogs.py)
            string descricaoNode = isSecundaria ? nome : (string.IsNullOrWhiteSpace(_txtDescricao.Text) ? nome : _txtDescricao.Text.Trim());
            _xml.CriarNovoNode(novoNodeId, targetParentId, nome, descricaoNode);

            // Criar arquivos (Docs/Files)
            if (_arquivosSelecionados.Count > 0)
            {
                foreach (var arq in _arquivosSelecionados)
                {
                    _xml.CriarDocFileComMetadados(
                        novoNodeId,
                        new FileInfo(arq.PathAbsoluto),
                        arq.DocumentName,
                        arq.DocumentCode,
                        arq.Comment,
                        arq.Revision,
                        arq.DocTypeRef);
                }
            }

            _xml.SalvarXml();
            _xml.AtualizarCaches();
            _onFolderChanged(); // Recarrega árvore principal

            MessageBox.Show($"Pasta '{nome}' criada com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.Close();
        }

        // =======================================================================
        // HELPERS
        // =======================================================================
        private void PopularArvores()
        {
            _treePai.Nodes.Clear();

            // Clona a árvore principal pulando a raiz do projeto (Project_root)
            foreach (TreeNode n in _mainTreeRef.Nodes)
            {
                if (n.Name == "project_root")
                {
                    foreach (TreeNode sub in n.Nodes)
                    {
                        if (!sub.Name.StartsWith("_dummy_"))
                        {
                            _treePai.Nodes.Add((TreeNode)sub.Clone());
                        }
                    }
                }
            }
        }
    }

    public class ArquivoSelecao
    {
        public string PathAbsoluto { get; set; } = "";
        public string Nome { get; set; } = "";
        public string TamanhoBytes { get; set; } = "";
        public string DocumentName { get; set; } = "";
        public string DocumentCode { get; set; } = "";
        public string Comment { get; set; } = "";
        public string Revision { get; set; } = "1";
        public string DocTypeRef { get; set; } = "Doctype_9803";
    }
}
