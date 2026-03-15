// MainForm.cs — Janela principal da aplicação.
// Visual moderno espelhando a versão Python (Tkinter).
// Lazy Loading na árvore, pesquisa fiel ao search_engine.py.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using GerenciadorArquivos.Models;
using GerenciadorArquivos.Services;
using GerenciadorArquivos.Utils;

namespace GerenciadorArquivos.UI
{
    public partial class MainForm : Form
    {
        // ── Serviços ──────────────────────────────────────────────────────────
        private readonly XmlManager _xml = new();

        // ── Ícones ────────────────────────────────────────────────────────────
        private readonly ImageList _treeIcons = new() { ImageSize = new Size(18, 18), ColorDepth = ColorDepth.Depth32Bit };
        private readonly ImageList _listIcons  = new() { ImageSize = new Size(18, 18), ColorDepth = ColorDepth.Depth32Bit };

        // ── Widgets ───────────────────────────────────────────────────────────
        private SplitContainer _splitMain       = null!;
        private TreeView       _treeView        = null!;
        private TabControl     _tabControl      = null!;
        private ListView       _listFiles       = null!;
        private TextBox        _searchBox       = null!;
        private Button         _btnSearch       = null!;
        private ListView       _listSearch      = null!;
        private Label          _lblSearchStatus = null!;
        private Label          _lblFooterLeft   = null!;
        private Label          _lblFooterRight  = null!;

        // Lazy Loading — cache de nós já expandidos
        private readonly HashSet<string> _loadedNodes = new();

        // Motor de Pesquisa
        private SearchEngine _searchEngine = null!;
        private bool _syncInProgress;

        // ── Construtor ────────────────────────────────────────────────────────
        public MainForm()
        {
            InitializeComponent();
            CarregarIcones();
            ConstruirInterface();
            this.Load += async (_, _) =>
            {
                _splitMain.SplitterDistance = 270;
                await Task.Delay(50); // Permite o form renderizar antes de carregar XML
                CarregarXmlInicial();
            };
        }

        // =====================================================================
        // ÍCONES DO TEMA
        // =====================================================================
        private void CarregarIcones()
        {
            _treeIcons.Images.Add("pasta", AppTheme.CreateFolderIcon(18));
            _treeIcons.Images.Add("pasta_aberta", AppTheme.CreateFolderIcon(18, open: true));
            _treeIcons.Images.Add("doc", AppTheme.CreateDocumentIcon(18));
            _listIcons.Images.Add("doc", AppTheme.CreateDocumentIcon(18));

            // Ícone da janela — carrega o gerenciador_verde.ico da pasta do executável
            string icoPath = Path.Combine(AppContext.BaseDirectory, "gerenciador_verde.ico");
            if (File.Exists(icoPath))
                this.Icon = new Icon(icoPath);

        }

        // =====================================================================
        // CONSTRUÇÃO DA INTERFACE
        // =====================================================================
        private void ConstruirInterface()
        {
            this.Text            = $"Gerenciador de Arquivos v{AppConstants.VERSION}";
            this.Size            = new Size(1200, 700);
            this.WindowState     = FormWindowState.Maximized;
            this.MinimumSize     = new Size(800, 500);
            this.BackColor       = AppTheme.WindowBackground;
            this.Font            = AppTheme.UiFont(9.25f);

            ConstruirMenu();
            ConstruirRodape();
            ConstruirCorpoForms();
        }

        // ── Menu ──────────────────────────────────────────────────────────────
        private void ConstruirMenu()
        {
            var menu = new MenuStrip();
            AppTheme.StyleMenuStrip(menu);

            ToolStripMenuItem MakeMenu(string label, Color fg)
            {
                var m = new ToolStripMenuItem(label) { ForeColor = fg };
                return m;
            }

            // Arquivo
            var mnuArq = MakeMenu("Arquivo", Color.White);
            mnuArq.DropDownItems.Add("Novo Projeto...", null, (_, _) => NovoProjeto());
            mnuArq.DropDownItems.Add("Escanear Diretório Atual...", null, (_, _) => EscanearDiretorio());
            mnuArq.DropDownItems.Add("Sincronizar com Disco", null, async (_, _) => await SincronizarComDiscoAsync());
            mnuArq.DropDownItems.Add(new ToolStripSeparator());
            mnuArq.DropDownItems.Add("Sair", null, (_, _) => Application.Exit());

            // Sobre
            var mnuSob = MakeMenu("Sobre", Color.White);
            mnuSob.DropDownItems.Add("Instrucoes...", null, (_, _) => ExibirInstrucoes());
            mnuSob.DropDownItems.Add(new ToolStripSeparator());
            mnuSob.DropDownItems.Add("Info...", null, (_, _) => ExibirInfo());

            menu.Items.AddRange(new ToolStripItem[] { mnuArq, mnuSob });
            this.Controls.Add(menu);
            this.MainMenuStrip = menu;
        }

        // ── Rodapé ────────────────────────────────────────────────────────────
        private void ConstruirRodape()
        {
            var pnl = new Panel { Dock = DockStyle.Bottom, Height = 28, BackColor = AppTheme.FooterBackground, Padding = new Padding(10, 5, 10, 0) };
            // lblFooterLeft também serve de barra de status (mensagens de carregamento)
            _lblFooterLeft  = new Label { Text = $"Gerenciador de arquivos v{AppConstants.VERSION}", Font = AppTheme.UiFont(8f), ForeColor = AppTheme.FooterText, Dock = DockStyle.Left,  AutoSize = true };
            _lblFooterRight = new Label { Text = "Desenvolvido por Leonam Dias",                   Font = AppTheme.UiFont(8f), ForeColor = AppTheme.FooterMuted, Dock = DockStyle.Right, AutoSize = true };
            pnl.Controls.Add(_lblFooterLeft);
            pnl.Controls.Add(_lblFooterRight);
            this.Controls.Add(pnl);
        }

        // ── Corpo ────────────────────────────────────────────────────────────
        private void ConstruirCorpoForms()
        {
            _splitMain = new SplitContainer
            {
                Dock          = DockStyle.Fill,
                Orientation   = Orientation.Vertical,
                Panel1MinSize = 50,
                Panel2MinSize = 50,
                BackColor     = AppTheme.Divider,
                Padding       = new Padding(14, 14, 14, 12)
            };
            this.Controls.Add(_splitMain);
            _splitMain.BringToFront(); // Evita que o TabControl nasça atrás do MenuStrip no Docking nativo do Windows

            ConstruirPainelArvore();
            ConstruirPainelAbas();
        }

        // ── Painel Esquerdo: Árvore ───────────────────────────────────────────
        private void ConstruirPainelArvore()
        {
            var container = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(0)
            };

            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 54,
                BackColor = AppTheme.SurfaceMuted,
                Padding = new Padding(14, 10, 14, 8)
            };

            var header = new Label
            {
                Text      = "Árvore de arquivos",
                Dock      = DockStyle.Top,
                Height    = 22,
                BackColor = Color.Transparent,
                ForeColor = AppTheme.TextPrimary,
                Font      = AppTheme.UiFont(10f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(0)
            };

            var subHeader = new Label
            {
                Text = "Navegação rápida da estrutura do projeto",
                Dock = DockStyle.Bottom,
                Height = 18,
                BackColor = Color.Transparent,
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(8.5f),
                TextAlign = ContentAlignment.MiddleLeft
            };
            headerPanel.Controls.Add(subHeader);
            headerPanel.Controls.Add(header);

            _treeView = new TreeView
            {
                Dock              = DockStyle.Fill,
                ImageList         = _treeIcons,
                ImageIndex        = 0,
                SelectedImageIndex = 1,
                ShowLines         = true,
                ShowPlusMinus     = true,
                HideSelection     = false,
                Font              = AppTheme.UiFont(9.25f),
                BorderStyle       = BorderStyle.None,
                Indent            = 20,
                ItemHeight        = 24
            };
            AppTheme.StyleTreeView(_treeView);

            _treeView.AfterExpand    += TreeView_AfterExpand;
            _treeView.AfterCollapse  += TreeView_AfterCollapse;
            _treeView.AfterSelect    += TreeView_AfterSelect;
            _treeView.NodeMouseClick += TreeView_NodeMouseClick;
            _treeView.MouseClick     += TreeView_MouseClick;
            header.MouseClick        += PainelArvoreVazio_MouseClick;
            _splitMain.Panel1.MouseClick += PainelArvoreVazio_MouseClick;

            var treePadding = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(12, 8, 12, 12)
            };
            treePadding.Controls.Add(_treeView);
            container.Controls.Add(treePadding);
            container.Controls.Add(headerPanel);

            _splitMain.Panel1.BackColor = AppTheme.WindowBackground;
            _splitMain.Panel1.Padding = new Padding(0, 0, 10, 0);
            _splitMain.Panel1.Controls.Add(container);
        }

        // ── Painel Direito: Abas ──────────────────────────────────────────────
        private void ConstruirPainelAbas()
        {
            _tabControl = new TabControl
            {
                Dock      = DockStyle.Fill,
                Font      = AppTheme.UiFont(9.25f),
                Padding   = new Point(12, 6), // Tamanho idêntico ao da aba ttk.Notebook
                DrawMode  = TabDrawMode.OwnerDrawFixed,
                Appearance = TabAppearance.Normal,
                SizeMode = TabSizeMode.Normal,
                ItemSize = new Size(165, 34)
            };
            _tabControl.DrawItem += TabControl_DrawItem;
            
            _splitMain.Panel2.BackColor = AppTheme.WindowBackground;
            _splitMain.Panel2.Padding = new Padding(10, 0, 0, 0);
            _splitMain.Panel2.Controls.Add(_tabControl);

            ConstruirAbaArquivos();
            ConstruirAbaPesquisa();

            _tabControl.SelectedIndexChanged += TabControl_SelectedIndexChanged;

            if (_searchEngine == null)
            {
                _searchEngine = new SearchEngine(_xml);
                _searchEngine.SearchCompleted += SearchEngine_SearchCompleted;
                _searchEngine.ProgressUpdated += SearchEngine_ProgressUpdated;
            }
        }

        private void ConstruirAbaArquivos()
        {
            var tab = new TabPage(" Arquivos da Pasta ") { BackColor = AppTheme.Surface };

            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = AppTheme.SurfaceMuted,
                Padding = new Padding(16, 10, 16, 8)
            };
            var title = new Label
            {
                Text = "Arquivos do acervo",
                Dock = DockStyle.Top,
                Height = 22,
                ForeColor = AppTheme.TextPrimary,
                Font = AppTheme.UiFont(10f, FontStyle.Bold)
            };
            var subtitle = new Label
            {
                Text = "Documentos vinculados à pasta selecionada na árvore",
                Dock = DockStyle.Bottom,
                Height = 18,
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(8.5f)
            };
            headerPanel.Controls.Add(subtitle);
            headerPanel.Controls.Add(title);

            var listContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(14, 10, 14, 14)
            };

            _listFiles = new ListView
            {
                Dock            = DockStyle.Fill,
                View            = View.Details,
                FullRowSelect   = true,
                GridLines       = false,
                SmallImageList  = _listIcons,
                BorderStyle     = BorderStyle.None,
                MultiSelect     = false,
                OwnerDraw       = false,
                HeaderStyle     = ColumnHeaderStyle.Nonclickable
            };
            AppTheme.StyleListView(_listFiles);
            _listFiles.Columns.Add("Documento", 380);
            _listFiles.Columns.Add("Código", 180);
            _listFiles.Columns.Add("Status", 130);
            _listFiles.Columns.Add("Tamanho", 110);
            _listFiles.DoubleClick += ListFiles_DoubleClick;
            _listFiles.MouseClick  += ListFiles_MouseClick;
            _listFiles.Resize += (_, _) => AjustarColunasListaArquivos();

            listContainer.Controls.Add(_listFiles);
            tab.Controls.Add(listContainer);
            tab.Controls.Add(headerPanel);
            _tabControl.TabPages.Add(tab);
        }

        private void ConstruirAbaPesquisa()
        {
            var tab = new TabPage(" Pesquisa ") { BackColor = AppTheme.Surface };

            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = AppTheme.SurfaceMuted,
                Padding = new Padding(16, 10, 16, 8)
            };
            var title = new Label
            {
                Text = "Pesquisa no acervo",
                Dock = DockStyle.Top,
                Height = 22,
                ForeColor = AppTheme.TextPrimary,
                Font = AppTheme.UiFont(10f, FontStyle.Bold)
            };
            var subtitle = new Label
            {
                Text = "Busque por nome, conteúdo ou localização física",
                Dock = DockStyle.Bottom,
                Height = 18,
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(8.5f)
            };
            headerPanel.Controls.Add(subtitle);
            headerPanel.Controls.Add(title);

            var pnlBar = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = AppTheme.Surface, Padding = new Padding(14, 12, 14, 10) };

            _btnSearch = new Button
            {
                Text      = "Pesquisar",
                Dock      = DockStyle.Right,
                Width     = 122,
                Font      = AppTheme.UiFont(9.5f, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            AppTheme.StylePrimaryButton(_btnSearch);
            _btnSearch.Click += (_, _) => ExecutarPesquisa();

            _searchBox = new TextBox
            {
                Dock            = DockStyle.Fill,
                BorderStyle     = BorderStyle.FixedSingle,
                PlaceholderText = "Digite o termo e pressione Enter..."
            };
            AppTheme.StyleTextBox(_searchBox);
            _searchBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Return) { e.SuppressKeyPress = true; ExecutarPesquisa(); } };

            pnlBar.Controls.Add(_btnSearch);
            pnlBar.Controls.Add(_searchBox);
            _searchBox.BringToFront();

            var resultsContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(14, 0, 14, 14)
            };

            _listSearch = new ListView
            {
                Dock           = DockStyle.Fill,
                View           = View.Details,
                FullRowSelect  = true,
                GridLines      = false,
                SmallImageList = _listIcons,
                BorderStyle    = BorderStyle.None,
                HeaderStyle    = ColumnHeaderStyle.Nonclickable
            };
            AppTheme.StyleListView(_listSearch);
            _listSearch.Columns.Add("Item encontrado", 340);
            _listSearch.Columns.Add("Correspondência", 180);
            _listSearch.Columns.Add("Localização", 280);
            _listSearch.DoubleClick += ListSearch_DoubleClick;
            _listSearch.Resize += (_, _) => AjustarColunasListaPesquisa();

            _lblSearchStatus = new Label
            {
                Dock      = DockStyle.Bottom,
                Height    = 30,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(8, 0, 0, 0),
                Font      = AppTheme.UiFont(8.75f),
                ForeColor = AppTheme.TextSecondary,
                BackColor = AppTheme.SurfaceMuted
            };

            resultsContainer.Controls.Add(_listSearch);
            tab.Controls.Add(resultsContainer);
            tab.Controls.Add(_lblSearchStatus);
            tab.Controls.Add(pnlBar);
            tab.Controls.Add(headerPanel);
            
            _tabControl.TabPages.Add(tab);
        }

        private void AjustarColunasListaArquivos()
        {
            if (_listFiles.Columns.Count < 4)
                return;

            int total = _listFiles.ClientSize.Width;
            if (total <= 0)
                return;

            _listFiles.Columns[0].Width = Math.Max(260, total - 420);
            _listFiles.Columns[1].Width = 170;
            _listFiles.Columns[2].Width = 130;
            _listFiles.Columns[3].Width = 100;
        }

        private void AjustarColunasListaPesquisa()
        {
            if (_listSearch.Columns.Count < 3)
                return;

            int total = _listSearch.ClientSize.Width;
            if (total <= 0)
                return;

            _listSearch.Columns[0].Width = Math.Max(260, total - 470);
            _listSearch.Columns[1].Width = 180;
            _listSearch.Columns[2].Width = 260;
        }

        // =====================================================================
        // EVENTOS DE PESQUISA
        // =====================================================================
        private void ExecutarPesquisa()
        {
            string query = _searchBox.Text.Trim();
            if (string.IsNullOrEmpty(query))
            {
                _lblSearchStatus.Text = "Digite um termo de pesquisa.";
                _lblSearchStatus.ForeColor = AppTheme.Warning;
                return;
            }

            _listSearch.Items.Clear();
            _lblSearchStatus.Text = "Iniciando pesquisa...";
            _lblSearchStatus.ForeColor = AppTheme.Info;
            _searchBox.Enabled = false;
            _btnSearch.Enabled = false;

            _searchEngine.PerformSearch(query);
        }

        private void SearchEngine_ProgressUpdated(object? sender, SearchProgressEventArgs e)
        {
            this.Invoke(() =>
            {
                _lblSearchStatus.Text = $"[{e.Percent}%] {e.Message}";
                _lblSearchStatus.ForeColor = AppTheme.Info;
            });
        }

        private void SearchEngine_SearchCompleted(object? sender, SearchResultsEventArgs e)
        {
            this.Invoke(() =>
            {
                _searchBox.Enabled = true;
                _btnSearch.Enabled = true;

                _listSearch.BeginUpdate();
                _listSearch.Items.Clear();

                if (e.Results.Count == 0)
                {
                    _lblSearchStatus.Text = $"Nenhum resultado para '{e.Query}'.";
                    _lblSearchStatus.ForeColor = AppTheme.Danger;
                }
                else
                {
                    foreach (var res in e.Results)
                    {
                        var matchesStr = string.Join(", ", res.Matches);
                        bool isContentMatch = res.Matches.Contains("Conteúdo");

                        var item = new ListViewItem(res.Name) { ImageIndex = 2 }; // icone doc
                        item.SubItems.Add(matchesStr);
                        item.SubItems.Add(res.Location);
                        item.Tag = res.FileId; // Guaradar o ID para o Double Click

                        if (isContentMatch)
                        {
                            item.UseItemStyleForSubItems = true;
                            item.ForeColor = AppTheme.Info;
                        }

                        _listSearch.Items.Add(item);

                        // Mimetizando o comportamento do "Snippet" (Sub-item hierárquico da TreeView do Python)
                        if (!string.IsNullOrEmpty(res.Snippet))
                        {
                            var snippetItem = new ListViewItem($"📄 {res.Snippet}")
                            {
                                IndentCount = 1, // Desloca para a direita simulando árvore
                                ForeColor = AppTheme.TextMuted,
                                Font = new Font(_listSearch.Font, FontStyle.Italic)
                            };
                            snippetItem.SubItems.Add("Trecho");
                            snippetItem.SubItems.Add("");
                            // Usa a mesma tag caso cliquem no snippet
                            snippetItem.Tag = res.FileId; 
                            _listSearch.Items.Add(snippetItem);
                        }
                    }

                    _lblSearchStatus.Text = $"Sucesso: {e.Results.Count} resultados para '{e.Query}'.";
                    _lblSearchStatus.ForeColor = AppTheme.Success;
                }

                _listSearch.EndUpdate();
            });
        }

        private void ListSearch_DoubleClick(object? sender, EventArgs e)
        {
            if (_listSearch.SelectedItems.Count == 0) return;
            var tag = _listSearch.SelectedItems[0].Tag as string;
            AbrirDocumento(tag);
        }

        private void TabControl_SelectedIndexChanged(object? sender, EventArgs e)
        {
            // Se o usuário entrar na aba Pesquisa, limpamos o campo para uma nova busca
            if (_tabControl.SelectedTab?.Text.Trim() == "Pesquisa")
            {
                _searchBox.Text = "";
                _listSearch.Items.Clear();
                SetSearchStatus("Digite um termo para começar a busca.", Color.Gray);
            }
        }
        // =====================================================================
        private void CarregarXmlInicial()
        {
            string? xmlPath = XmlManager.DetectarXmlProjeto();
            AppConstants.XML_FILE = xmlPath;

            if (xmlPath == null)
            {
                SetStatus("Nenhum arquivo .xml encontrado no diretório.", AppTheme.Danger);
                return;
            }

            // Atualiza o BASE_DIR para o diretório do XML detectado
            string? xmlDir = Path.GetDirectoryName(xmlPath);
            if (!string.IsNullOrEmpty(xmlDir))
                AppConstants.BASE_DIR = xmlDir;

            bool ok = _xml.CarregarXml(xmlPath);
            if (!ok)
            {
                SetStatus("Falha ao carregar o arquivo XML.", AppTheme.Danger);
                return;
            }

            this.Text = $"{_xml.ProjectName} — Gerenciador de Arquivos v{AppConstants.VERSION}";
            // Status no rodapé (não há StatusStrip — exibe no lblFooterLeft)
            _lblFooterLeft.Text = $"  Projeto: {_xml.ProjectName}  |  v{AppConstants.VERSION}";
            _lblFooterLeft.ForeColor = AppTheme.Success;
            PopularArvore();
        }

        // =====================================================================
        // ÁRVORE (Lazy Loading — equivalente ao tree_manager.py)
        // =====================================================================
        private void PopularArvore()
        {
            _treeView.BeginUpdate();
            _treeView.Nodes.Clear();
            _loadedNodes.Clear();

            if (!_xml.XmlFound || _xml.Root == null || _xml.PrincipalParentNodeId == null)
            {
                _treeView.EndUpdate();
                return;
            }

            // Raiz = nome do projeto
            var rootUi = new TreeNode(_xml.ProjectName)
            {
                Name             = "project_root",
                ImageKey         = "pasta_aberta",
                SelectedImageKey = "pasta_aberta"
            };
            _treeView.Nodes.Add(rootUi);

            // Nó principal
            if (_xml.NodesByID.TryGetValue(_xml.PrincipalParentNodeId, out var principalElem))
            {
                string nomePrincipal = principalElem.Element("PBS_part")?.Value
                                       ?? principalElem.Element("Description")?.Value
                                       ?? "Projeto Principal";
                var principalUi = new TreeNode(nomePrincipal)
                {
                    Name             = _xml.PrincipalParentNodeId,
                    ImageKey         = "pasta",
                    SelectedImageKey = "pasta_aberta"
                };
                rootUi.Nodes.Add(principalUi);

                // Dummy para mostrar seta expansora se tiver filhos
                InserirDummySePreciso(principalUi, _xml.PrincipalParentNodeId);
            }

            rootUi.Expand();
            _treeView.EndUpdate();
        }

        private void InserirDummySePreciso(TreeNode parentUi, string nodeId)
        {
            bool temFilhos = _xml.FilhosPorNode.TryGetValue(nodeId, out var filhos) && filhos.Count > 0;
            if (temFilhos)
                parentUi.Nodes.Add(new TreeNode("") { Name = $"_dummy_{nodeId}" });
        }

        private void CarregarFilhosLazy(TreeNode parentUi, string nodeId)
        {
            if (_loadedNodes.Contains(nodeId)) return;

            // Remove dummy
            var dummy = parentUi.Nodes.Cast<TreeNode>().FirstOrDefault(n => n.Name == $"_dummy_{nodeId}");
            if (dummy != null) parentUi.Nodes.Remove(dummy);

            // Buscar filhos no cache
            if (!_xml.FilhosPorNode.TryGetValue(nodeId, out var filhosIds)) return;

            var filhos = filhosIds
                .Select(id => _xml.NodesByID.TryGetValue(id, out var el) ? el : null)
                .Where(el => el != null)
                .OrderBy(el => (el!.Element("PBS_part")?.Value ?? "").ToLower())
                .ToList();

            _treeView.BeginUpdate();
            foreach (var filhoElem in filhos)
            {
                string filhoId   = filhoElem!.Attribute("ID")?.Value ?? "";
                string filhoNome = filhoElem.Element("PBS_part")?.Value
                                   ?? filhoElem.Element("Description")?.Value
                                   ?? filhoId;
                var filhoUi = new TreeNode(filhoNome)
                {
                    Name             = filhoId,
                    ImageKey         = "pasta",
                    SelectedImageKey = "pasta_aberta"
                };
                parentUi.Nodes.Add(filhoUi);
                InserirDummySePreciso(filhoUi, filhoId);
            }
            _treeView.EndUpdate();
            _loadedNodes.Add(nodeId);
        }

        private void TreeView_AfterExpand(object? sender, TreeViewEventArgs e)
        {
            var node = e.Node;
            if (node == null || node.Name == "project_root") return;
            node.ImageKey = node.SelectedImageKey = "pasta_aberta";
            CarregarFilhosLazy(node, node.Name);
        }

        private void TreeView_AfterCollapse(object? sender, TreeViewEventArgs e)
        {
            var node = e.Node;
            if (node == null || node.Name == "project_root") return;
            node.ImageKey = node.SelectedImageKey = "pasta";
        }

        private void TreeView_AfterSelect(object? sender, TreeViewEventArgs e)
        {
            string? nodeId = e.Node?.Name;
            if (string.IsNullOrEmpty(nodeId) || nodeId == "project_root" || nodeId.StartsWith("_dummy_")) return;
            PopularListaArquivos(nodeId);
        }

        private void TreeView_NodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
        {
            // O winforms NodeMouseClick só ocorre em nós.
            // Para o botão direito, marcamos o nó como selecionado.
            if (e.Button == MouseButtons.Right)
            {
                _treeView.SelectedNode = e.Node;
                ExibirContextoArvore(e.Node, e.Location);
            }
        }

        private void TreeView_MouseClick(object? sender, MouseEventArgs e)
        {
            // Se clicar com botão direito e NÃO for em um nó (espaço vazio), mostramos o menu de "vazio"
            if (e.Button == MouseButtons.Right)
            {
                var hit = _treeView.HitTest(e.Location);
                if (hit.Node == null)
                {
                    ExibirContextoArvore(null, e.Location);
                }
            }
        }

        private void PainelArvoreVazio_MouseClick(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right || !_xml.XmlFound) return;
            ExibirContextoArvore(null, Point.Empty);
        }

        // =====================================================================
        // LISTA DE ARQUIVOS (Aba 1)
        // =====================================================================
        private void PopularListaArquivos(string nodeId)
        {
            _listFiles.Items.Clear();
            if (_xml.Root == null) return;

            var docs = _xml.Root.Descendants("Doc")
                .Where(d => d.Elements("Parent").Any(p => p.Attribute("IDREF")?.Value == nodeId));

            foreach (var doc in docs)
            {
                string docId     = doc.Attribute("ID")?.Value ?? "";
                string docName   = doc.Element("Document-name")?.Value ?? "";
                string code      = doc.Element("Document-code")?.Value ?? "";
                
                // Em UI Components do Python, Status e Data-Version interagem. status fallback.
                string status    = doc.Element("Data-version")?.Value ??
                                   doc.Element("Status")?.Attribute("IDREF")?.Value ?? "";

                // Buscar o File associado
                var fileElem = _xml.Root.Descendants("File")
                    .FirstOrDefault(f => f.Element("Parent-id")?.Attribute("IDREF")?.Value == docId);

                // O Python exibe o tamanho baseado no Node File. Se nulo, vazio
                string sizeStr = fileElem != null ? AppUtils.FormatarTamanho(fileElem.Element("Sizes")?.Value ?? "") : "-";

                // Item 1: O DOC (Metadata Visual - NÃO Clicável)
                var docItem = new ListViewItem(docName, "doc");
                docItem.SubItems.Add(code);
                docItem.SubItems.Add(status);
                docItem.SubItems.Add(sizeStr);
                docItem.Tag = "DOC|" + docId; // Marca para não abrir
                _listFiles.Items.Add(docItem);

                // Item 2: O FILE (Físico - Clicável)
                if (fileElem != null)
                {
                    string fileId   = fileElem.Attribute("ID")?.Value ?? "";
                    string fileName = fileElem.Element("Name")?.Value ?? "-";

                    var fileItem = new ListViewItem(fileName, "doc"); // usar mesmo ícone doc ou vazio
                    fileItem.SubItems.Add("");
                    fileItem.SubItems.Add("");
                    fileItem.SubItems.Add("");
                    fileItem.Tag = "FILE|" + fileId;
                    fileItem.ForeColor = AppTheme.Info; // O Python aplica tags('blue_text')
                    _listFiles.Items.Add(fileItem);
                }
            }
        }

        private void ListFiles_DoubleClick(object? sender, EventArgs e)
        {
            if (_listFiles.SelectedItems.Count == 0) return;
            string? tag = _listFiles.SelectedItems[0].Tag?.ToString();
            
            // Só executa a ação de sistema operacional (abrir) se for um Arquivo Físico
            if (!string.IsNullOrEmpty(tag) && tag.StartsWith("FILE|"))
            {
                string fileId = tag.Split('|')[1];
                AbrirDocumento(fileId);
            }
        }

        private void ListFiles_MouseClick(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                var hit = _listFiles.HitTest(e.Location);
                if (hit.Item != null)
                {
                    string? tag = hit.Item.Tag?.ToString();
                    if (!string.IsNullOrEmpty(tag) && tag.StartsWith("FILE|"))
                    {
                        hit.Item.Selected = true;
                        string fileId = tag.Split('|')[1];
                        ExibirContextoListaArquivos(fileId, e.Location);
                    }
                }
            }
        }

        private void ExibirContextoListaArquivos(string fileId, Point loc)
        {
            if (string.IsNullOrEmpty(fileId) || _xml.Root == null) return;

            var fileElem = _xml.Root.Descendants("File").FirstOrDefault(f => f.Attribute("ID")?.Value == fileId);
            if (fileElem == null) return;
            
            string docId = fileElem.Element("Parent-id")?.Attribute("IDREF")?.Value ?? "";

            var ctx = CriarContextMenuEstilizado();
            ctx.Items.Add("Abrir Arquivo", null, (_, _) => AbrirDocumento(fileId));
            ctx.Items.Add("Abrir Local do Arquivo", null, (_, _) => AbrirLocalDocumento(docId));
            ctx.Items.Add(new ToolStripSeparator());
            ctx.Items.Add("Remover Arquivo", null, (_, _) => RemoverDocumento(docId));

            ctx.Show(_listFiles.PointToScreen(loc));
        }

        private void AbrirLocalDocumento(string docId)
        {
            var fileElem = _xml.Root?.Descendants("File")
                .FirstOrDefault(f => f.Element("Parent-id")?.Attribute("IDREF")?.Value == docId);
            if (fileElem != null)
                AppUtils.AbrirPastaDoArquivo(fileElem, AppContext.BaseDirectory);
        }

        private void RemoverDocumento(string docId)
        {
            if (_xml.Root == null) return;
            var docElem = _xml.Root.Descendants("Doc").FirstOrDefault(d => d.Attribute("ID")?.Value == docId);
            if (docElem == null) return;

            string docName = docElem.Element("Document-name")?.Value ?? "desconhecido";
            var res = MessageBox.Show($"Deseja remover o arquivo '{docName}' do projeto?", "Confirmação", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (res == DialogResult.Yes)
            {
                // Remove o Doc
                docElem.Remove();

                // Remove o File associado
                var fileElem = _xml.Root.Descendants("File").FirstOrDefault(f => f.Element("Parent-id")?.Attribute("IDREF")?.Value == docId);
                if (fileElem != null) fileElem.Remove();

                _xml.SalvarXml();
                _xml.AtualizarCaches();

                // Atualiza lista atual (sem perder foco da árvore)
                if (_treeView.SelectedNode != null)
                    PopularListaArquivos(_treeView.SelectedNode.Name);
            }
        }

        // =====================================================================
        // ABRIR ARQUIVO
        // =====================================================================
        /// <summary>
        /// Abre um arquivo físico a partir do seu ID de File no XML.
        /// Equivalente ao comportamento do Python, que usa diretamente o ID do &lt;File&gt;.
        /// </summary>
        private void AbrirDocumento(string? fileId)
        {
            if (string.IsNullOrEmpty(fileId) || _xml.Root == null) return;

            // No Python: root.find(f".//File[@ID='{file_id}']")
            var fileElem = _xml.Root.Descendants("File")
                .FirstOrDefault(f => f.Attribute("ID")?.Value == fileId);

            string? path = ObterPathCompletoFile(fileElem);
            if (path != null && File.Exists(path))
            {
                try
                {
                    System.Diagnostics.Process.Start(
                        new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erro ao abrir: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Arquivo não encontrado no disco:\n" + (path ?? "<desconhecido>"),
                    "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // =====================================================================
        // MENU CONTEXTO ÁRVORE E DIÁLOGOS
        // =====================================================================
        private void GerenciarPastas(string? initialParentId = null, bool? isPrincipal = null)
        {
            if (!_xml.XmlFound)
            {
                MessageBox.Show("Carregue um projeto primeiro para gerenciar suas pastas.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var frm = new FolderDialogsForm(_xml, _treeView, () => PopularArvore(), initialParentId, isPrincipal);
            frm.ShowDialog(this);
        }

        private void ExibirContextoArvore(TreeNode? node, Point loc)
        {
            if (!_xml.XmlFound) return;
            var ctx = CriarContextMenuEstilizado();
            bool isProjectNode = node?.Name == "project_root";
            bool isOperationalRoot = node != null && node.Name == _xml.PrincipalParentNodeId;

            if (node == null)
            {
                // Clique em espaço vazio
                ctx.Items.Add("Criar Nova Pasta Principal", null, (_, _) => CriarPastaRapida(null, isPrincipal: true));
                ctx.Items.Add(new ToolStripSeparator());
                ctx.Items.Add("Gerenciar Pastas (Avancado)...", null, (_, _) => GerenciarPastas());
            }
            else if (isProjectNode)
            {
                ctx.Items.Add("Renomear Projeto",      null, (_, _) => RenomearProjeto());
            }
            else if (isOperationalRoot)
            {
                ctx.Items.Add("Renomear Pasta", null, (_, _) => RenomearPasta(node));
                ctx.Items.Add("Excluir Pasta",  null, (_, _) => ExcluirPasta(node));
                ctx.Items.Add(new ToolStripSeparator());
                ctx.Items.Add("Criar Pasta Principal", null, (_, _) => CriarPastaRapida(node, isPrincipal: true));
                ctx.Items.Add("Gerenciar Pastas (Avancado)...", null, (_, _) => GerenciarPastas(node.Name, true));
            }
            else
            {
                ctx.Items.Add("Renomear Pasta", null, (_, _) => RenomearPasta(node));
                ctx.Items.Add("Excluir Pasta",  null, (_, _) => ExcluirPasta(node));
                ctx.Items.Add(new ToolStripSeparator());
                ctx.Items.Add("Inserir Arquivo(s) nesta Pasta", null, (_, _) => InserirArquivosNaPasta(node));
                ctx.Items.Add("Criar Subpasta", null, (_, _) => CriarPastaRapida(node, isPrincipal: false));
                ctx.Items.Add("Gerenciar Pastas (Avancado)...", null, (_, _) => GerenciarPastas(node.Name, false));
            }
            // Usa a posição atual do cursor para funcionar também em cliques no cabeçalho/painel.
            ctx.Show(Cursor.Position);
        }

        // =====================================================================
        // AÇÕES
        // =====================================================================
        private void NovoProjeto()
        {
            using var dlg = new NewProjectDialog();
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            if (_xml.CriarNovoXml(dlg.ProjectName, dlg.MainFolderName))
            {
                PopularArvore();
                SetStatus($"Projeto '{dlg.ProjectName}' criado.", AppTheme.Success);
            }
        }

        private void EscanearDiretorio()
        {
            using var dlg = new FolderBrowserDialog { Description = "Selecione o diretório para escanear" };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            using var input = new ModernTextInputDialog("Escanear diretório", "Nome do projeto:", Path.GetFileName(dlg.SelectedPath));
            if (input.ShowDialog(this) != DialogResult.OK) return;
            string nomeProjeto = input.ValueText;

            // Define o BASE_DIR como a pasta selecionada para garantir que caminhos relativos
            // no XML fiquem curtos e vinculados à raiz do projeto scanneado.
            AppConstants.BASE_DIR = dlg.SelectedPath;

            var progress = new ProgressLoadingForm("Escaneando diretório...");
            progress.Show(this);
            Task.Run(() =>
            {
                _xml.IniciarXmlIncremental(nomeProjeto);
                EscanearRecursivo(dlg.SelectedPath);
                _xml.FinalizarXmlIncremental();
            }).ContinueWith(_ => this.Invoke(() =>
            {
                progress.Close();
                PopularArvore();
                SetStatus($"Escaneamento concluído: {nomeProjeto}", AppTheme.Success);
            }));
        }

        private void EscanearRecursivo(string dir)
        {
            _xml.AdicionarPastaIncremental(Path.GetFileName(dir));
            foreach (string f in Directory.EnumerateFiles(dir))   _xml.AdicionarArquivoIncremental(new FileInfo(f));
            foreach (string s in Directory.EnumerateDirectories(dir)) EscanearRecursivo(s);
            _xml.FecharPastaIncremental();
        }

        private async Task SincronizarComDiscoAsync()
        {
            if (!_xml.XmlFound || _xml.Root == null)
            {
                MessageBox.Show("Carregue um projeto antes de sincronizar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_syncInProgress)
            {
                MessageBox.Show("Uma sincronização já está em andamento.", "Sincronização", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _syncInProgress = true;
            var progress = new ProgressLoadingForm("Sincronizando com o disco...");
            progress.AtualizarMensagem("Comparando estrutura física com o XML...");
            progress.Show(this);

            try
            {
                var summary = await Task.Run(() => _xml.SincronizarComDiscoSeguro());

                PopularArvore();
                if (_treeView.SelectedNode != null)
                    PopularListaArquivos(_treeView.SelectedNode.Name);

                string msg =
                    "Sincronização concluída.\n\n" +
                    $"- Pastas adicionadas: {summary.AddedFolders}\n" +
                    $"- Arquivos adicionados: {summary.AddedFiles}\n" +
                    $"- Arquivos atualizados: {summary.UpdatedFiles}\n" +
                    $"- Registros órfãos (pastas): {summary.OrphanNodes}\n" +
                    $"- Registros órfãos (arquivos): {summary.OrphanFiles}\n\n" +
                    "Observação: itens órfãos não são removidos automaticamente nesta sincronização segura.";

                MessageBox.Show(msg, "Sincronização com Disco", MessageBoxButtons.OK, MessageBoxIcon.Information);
                SetStatus("Sincronização com disco concluída.", AppTheme.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Falha na sincronização:\n{ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetStatus("Falha ao sincronizar com disco.", AppTheme.Danger);
            }
            finally
            {
                progress.Close();
                _syncInProgress = false;
            }
        }

        private void RenomearProjeto()
        {
            if (!_xml.XmlFound || _xml.Root == null) return;
            string atual = _xml.ProjectName;
            using var input = new ModernTextInputDialog("Renomear projeto", "Novo nome para o projeto:", atual);
            if (input.ShowDialog(this) != DialogResult.OK) return;

            string novoNome = input.ValueText;
            if (string.IsNullOrWhiteSpace(novoNome) || novoNome == atual) return;

            _xml.SetProjectName(novoNome, renameFile: true);
            _xml.SalvarXml();
            SetStatus($"Projeto renomeado para '{novoNome}'.", AppTheme.Info);
        }

        private void RenomearPasta(TreeNode node)
        {
            if (!_xml.XmlFound || _xml.Root == null || node == null) return;
            var nodeElem = _xml.Root.Descendants("Node").FirstOrDefault(n => n.Attribute("ID")?.Value == node.Name);
            if (nodeElem == null) return;

            string atual = nodeElem.Element("PBS_part")?.Value ?? "";
            using var input = new ModernTextInputDialog("Renomear pasta", "Novo nome da pasta:", atual);
            if (input.ShowDialog(this) != DialogResult.OK) return;

            string novoNome = input.ValueText;
            if (string.IsNullOrWhiteSpace(novoNome) || novoNome == atual) return;

            string parentId = nodeElem.Elements("Parent").FirstOrDefault()?.Attribute("IDREF")?.Value ?? "";
            if (!string.IsNullOrEmpty(parentId) && _xml.ExisteNodeComMesmoNomeNoPai(parentId, novoNome))
            {
                MessageBox.Show("Ja existe uma pasta com esse nome no mesmo nivel.", "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            nodeElem.Element("PBS_part")?.SetValue(novoNome);
            nodeElem.Element("Description")?.SetValue(novoNome);
            _xml.SalvarXml();
            node.Text = novoNome;
            SetStatus($"Pasta renomeada para '{novoNome}'.", AppTheme.Info);
        }

        private void ExcluirPasta(TreeNode node)
        {
            if (!_xml.XmlFound || _xml.Root == null || node == null) return;

            if (node.Name == _xml.PrincipalParentNodeId)
            {
                MessageBox.Show("A pasta principal do projeto nao pode ser excluida.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var stats = _xml.ObterEstatisticasSubarvore(node.Name);
            string msg =
                $"Deseja excluir a pasta '{node.Text}'?\n\n" +
                $"Impacto:\n" +
                $"- Pastas: {stats.totalPastas}\n" +
                $"- Documentos: {stats.totalDocs}\n" +
                $"- Arquivos: {stats.totalFiles}\n\n" +
                "Esta acao nao pode ser desfeita.";

            if (MessageBox.Show(msg, "Confirmacao de Exclusao", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            _xml.RemoverNodeRecursivo(node.Name);
            _xml.SalvarXml();
            _xml.AtualizarCaches();

            string nomeRemovido = node.Text;
            var parent = node.Parent;
            node.Remove();

            if (parent != null && parent.Name != "project_root")
            {
                bool paiSemFilhos = !_xml.FilhosPorNode.TryGetValue(parent.Name, out var filhos) || filhos.Count == 0;
                if (paiSemFilhos)
                {
                    parent.Nodes.Clear();
                    _loadedNodes.Remove(parent.Name);
                }
            }

            _listFiles.Items.Clear();
            SetStatus($"Pasta '{nomeRemovido}' excluida.", AppTheme.Danger);
        }

        private void CriarPasta(string? parentId, bool isPrincipal) 
        {
            GerenciarPastas(parentId, isPrincipal);
        }

        private void CriarPastaRapida(TreeNode? parentNode, bool isPrincipal)
        {
            if (!_xml.XmlFound || _xml.Root == null) return;

            string? targetParentId = isPrincipal
                ? _xml.PrincipalParentNodeId
                : parentNode?.Name;

            if (string.IsNullOrEmpty(targetParentId))
            {
                MessageBox.Show("Nao foi possivel determinar a pasta pai.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // =====================================================================
            // FLUXO PASTA PRINCIPAL (Super simples, só nome)
            // =====================================================================
            if (isPrincipal)
            {
                using var dlgNome = new SimpleFolderNameDialog("Principal", null);
                if (dlgNome.ShowDialog(this) != DialogResult.OK) 
                    return;

                string nomePrincipal = dlgNome.FolderName;
                if (_xml.ExisteNodeComMesmoNomeNoPai(targetParentId, nomePrincipal))
                {
                    MessageBox.Show("Ja existe uma pasta com este nome dentro do mesmo pai.", "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string novoPrincipalId = _xml.GerarProximoIdSequencial(targetParentId);
                _xml.CriarNovoNode(novoPrincipalId, targetParentId, nomePrincipal, nomePrincipal);
                _xml.SalvarXml();
                _xml.AtualizarCaches();

                AtualizarArvoreAposCriacao(targetParentId, novoPrincipalId, nomePrincipal, parentNode);
                SetStatus($"Pasta principal '{nomePrincipal}' criada.", AppTheme.Success);
                return;
            }

            // =====================================================================
            // FLUXO SUBPASTA (Wizard com arquivo OBRIGATÓRIO + ROLLBACK)
            // =====================================================================
            
            string parentName = parentNode?.Text ?? "(nao selecionada)";
            
            // PASSO 1: Pedir nome da subpasta
            using var dlgSubpasta = new SimpleFolderNameDialog("Subpasta", parentName);
            if (dlgSubpasta.ShowDialog(this) != DialogResult.OK) 
                return;

            string nomeSubpasta = dlgSubpasta.FolderName;
            if (_xml.ExisteNodeComMesmoNomeNoPai(targetParentId, nomeSubpasta))
            {
                MessageBox.Show("Ja existe uma pasta com este nome dentro do mesmo pai.", "Validacao", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // PASSO 2: Abrir dialog de seleção de arquivo (OBRIGATÓRIO)
            using var dlgArquivo = new FileSelectionDialog(AppConstants.BASE_DIR, nomeSubpasta, parentName);
            if (dlgArquivo.ShowDialog(this) != DialogResult.OK) 
            {
                // ROLLBACK: Usuário cancelou, não cria nada
                SetStatus("Criação de subpasta cancelada.", AppTheme.TextSecondary);
                return;
            }

            if (string.IsNullOrEmpty(dlgArquivo.SelectedFilePath))
            {
                MessageBox.Show("Nenhum arquivo foi selecionado. Operação cancelada.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // PASSO 3: Loop de adição de arquivos com metadados
            var arquivosAdicionados = new List<FolderFileAttachment>();
            string ultimoArquivoSelecionado = dlgArquivo.SelectedFilePath!;

            while (true)
            {
                // Obter informações do arquivo
                var fileInfo = new FileInfo(ultimoArquivoSelecionado);
                
                // Nomes/códigos já adicionados
                var nomesExistentes = arquivosAdicionados.Select(a => a.DocumentName).ToList();
                var codigosExistentes = arquivosAdicionados.Select(a => a.DocumentCode).ToList();
                
                // Gerar código sequencial para este arquivo
                int nextCodeNum = codigosExistentes.Count > 0
                    ? codigosExistentes.Select(c => ExtractCodeNumber(c)).Max() + 1
                    : 1;
                string suggestedCode = $"DocCode_{nextCodeNum:D3}";

                // Abrir dialog de metadados com pré-preenchimento
                var jaAdicionados = arquivosAdicionados
                    .Select(a => Path.GetFileName(a.FilePath)).ToList();

                using var dlgMetadados = new FileMetadataDialog(
                    fileInfo,
                    existing: null,
                    existingDocNames: nomesExistentes,
                    existingDocCodes: codigosExistentes,
                    allowAddMore: true,
                    suggestedCode: suggestedCode,
                    addedFilesDisplay: jaAdicionados.Count > 0 ? jaAdicionados : null);

                if (dlgMetadados.ShowDialog(this) != DialogResult.OK)
                {
                    // ROLLBACK: Usuário cancelou os metadados, não cria nada (nem pasta)
                    SetStatus("Criação de subpasta cancelada.", AppTheme.TextSecondary);
                    return;
                }

                // Adicionar este arquivo à lista
                arquivosAdicionados.Add(dlgMetadados.Attachment);

                // Se não quer adicionar mais, sai do loop
                if (!dlgMetadados.AddMore)
                    break;

                // Quer adicionar mais arquivo: abrir seleção novamente
                using var dlgOutroArquivo = new FileSelectionDialog(AppConstants.BASE_DIR, nomeSubpasta, parentName);
                if (dlgOutroArquivo.ShowDialog(this) != DialogResult.OK)
                    break; // Para de adicionar

                ultimoArquivoSelecionado = dlgOutroArquivo.SelectedFilePath;
            }

            // =====================================================================
            // AGORA SIM: Criar tudo no XML (pasta + todos os arquivos)
            // =====================================================================
            
            string novoNodeId = _xml.GerarProximoIdSequencial(targetParentId);
            if (string.IsNullOrEmpty(novoNodeId))
            {
                MessageBox.Show("Falha ao gerar ID sequencial.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Criar node da pasta
            _xml.CriarNovoNode(novoNodeId, targetParentId, nomeSubpasta, nomeSubpasta);

            // Adicionar todos os arquivos
            bool inseriuTodos = true;
            foreach (var attachment in arquivosAdicionados)
            {
                bool ok = _xml.CriarDocFileComMetadados(
                    novoNodeId,
                    new FileInfo(attachment.FilePath),
                    attachment.DocumentName,
                    attachment.DocumentCode,
                    attachment.Comment,
                    attachment.Revision,
                    attachment.DocTypeRef);

                if (!ok)
                {
                    inseriuTodos = false;
                    break;
                }
            }

            if (!inseriuTodos)
            {
                MessageBox.Show("Falha ao adicionar um ou mais arquivos no XML. A pasta nao foi persistida.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _xml.RemoverNodeRecursivo(novoNodeId);
                return;
            }

            // Salvar tudo
            _xml.SalvarXml();
            _xml.AtualizarCaches();

            // Atualizar árvore visual
            AtualizarArvoreAposCriacao(targetParentId, novoNodeId, nomeSubpasta, parentNode);
            SetStatus($"Subpasta '{nomeSubpasta}' criada com {arquivosAdicionados.Count} arquivo(s).", AppTheme.Success);
        }

        private static int ExtractCodeNumber(string code)
        {
            // Extrai número de strings como "DocCode_001" -> 1
            var parts = code.Split('_');
            if (parts.Length > 1 && int.TryParse(parts[^1], out int num))
                return num;
            return 0;
        }

        private void InserirArquivosNaPasta(TreeNode? targetNode)
        {
            if (!_xml.XmlFound || _xml.Root == null || targetNode == null)
                return;

            string nodeId = targetNode.Name;
            string nodeName = targetNode.Text;

            using var dlgArquivo = new FileSelectionDialog(AppConstants.BASE_DIR, nodeName, nodeName);
            if (dlgArquivo.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(dlgArquivo.SelectedFilePath))
                return;

            // Base de validação: docs já existentes na pasta destino
            var docsExistentes = _xml.Root.Descendants("Doc")
                .Where(d => d.Elements("Parent").Any(p => p.Attribute("IDREF")?.Value == nodeId))
                .ToList();

            var nomesExistentes = docsExistentes
                .Select(d => d.Element("Document-name")?.Value ?? "")
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();

            var codigosExistentes = docsExistentes
                .Select(d => d.Element("Document-code")?.Value ?? "")
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();

            int maxCodigo = codigosExistentes.Count > 0
                ? codigosExistentes.Select(ExtractCodeNumber).DefaultIfEmpty(0).Max()
                : 0;

            var anexosNovos = new List<FolderFileAttachment>();
            string ultimoArquivoSelecionado = dlgArquivo.SelectedFilePath;

            while (true)
            {
                var fileInfo = new FileInfo(ultimoArquivoSelecionado);

                var nomesValidados = nomesExistentes
                    .Concat(anexosNovos.Select(a => a.DocumentName))
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList();

                var codigosValidados = codigosExistentes
                    .Concat(anexosNovos.Select(a => a.DocumentCode))
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList();

                maxCodigo++;
                string suggestedCode = $"DocCode_{maxCodigo:D3}";

                var jaAdicionadosInserir = anexosNovos
                    .Select(a => Path.GetFileName(a.FilePath)).ToList();

                using var dlgMetadados = new FileMetadataDialog(
                    fileInfo,
                    existing: null,
                    existingDocNames: nomesValidados,
                    existingDocCodes: codigosValidados,
                    allowAddMore: true,
                    suggestedCode: suggestedCode,
                    addedFilesDisplay: jaAdicionadosInserir.Count > 0 ? jaAdicionadosInserir : null);

                if (dlgMetadados.ShowDialog(this) != DialogResult.OK)
                    break;

                anexosNovos.Add(dlgMetadados.Attachment);

                if (!dlgMetadados.AddMore)
                    break;

                using var dlgOutroArquivo = new FileSelectionDialog(AppConstants.BASE_DIR, nodeName, nodeName);
                if (dlgOutroArquivo.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(dlgOutroArquivo.SelectedFilePath))
                    break;

                ultimoArquivoSelecionado = dlgOutroArquivo.SelectedFilePath;
            }

            if (anexosNovos.Count == 0)
                return;

            bool inseriuTodos = true;
            foreach (var attachment in anexosNovos)
            {
                bool ok = _xml.CriarDocFileComMetadados(
                    nodeId,
                    new FileInfo(attachment.FilePath),
                    attachment.DocumentName,
                    attachment.DocumentCode,
                    attachment.Comment,
                    attachment.Revision,
                    attachment.DocTypeRef);

                if (!ok)
                {
                    inseriuTodos = false;
                    break;
                }
            }

            if (!inseriuTodos)
            {
                MessageBox.Show("Falha ao inserir um ou mais arquivos na pasta selecionada.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _xml.SalvarXml();
            _xml.AtualizarCaches();

            if (_treeView.SelectedNode != null && _treeView.SelectedNode.Name == nodeId)
                PopularListaArquivos(nodeId);

            SetStatus($"{anexosNovos.Count} arquivo(s) inserido(s) em '{nodeName}'.", AppTheme.Success);
        }

        private void ExibirInfo() =>
            MessageBox.Show(
                $"Gerenciador de Arquivos — Versão {AppConstants.VERSION}\n\n" +
                "Desenvolvido por: Leonam Dias\n\n" +
                "• Gerenciamento hierárquico de pastas e documentos\n" +
                "• Sistema de pesquisa avançada em arquivos\n" +
                "• Interface nativa Windows — Executável portátil\n\n" +
                "Desenvolvido sem fins comerciais.\n" +
                "Copyright © 2025 — Todos os direitos reservados.",
                "Sobre", MessageBoxButtons.OK, MessageBoxIcon.Information);

        private void ExibirInstrucoes()
        {
            using var dlg = new InstructionsDialog();
            dlg.ShowDialog(this);
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        private string? ObterPathCompletoFile(XElement? fileElem)
        {
            if (fileElem == null) return null;
            string? name = fileElem.Element("Name")?.Value;
            if (name == null) return null;

            string? xmlPathField = fileElem.Element("Path")?.Value;
            string fullPath;

            if (string.IsNullOrEmpty(xmlPathField))
            {
                fullPath = Path.Combine(AppConstants.BASE_DIR, name);
            }
            else
            {
                var parts = xmlPathField.Split('\\', StringSplitOptions.RemoveEmptyEntries);
                fullPath = Path.Combine(new[] { AppConstants.BASE_DIR }.Concat(parts).Append(name).ToArray());
            }

            return Path.GetFullPath(fullPath);
        }

        private string ObterNomeNodePai(XElement docElem, XElement root)
        {
            string? parentId = docElem.Element("Parent")?.Attribute("IDREF")?.Value;
            if (parentId == null) return "Desconhecido";
            return root.Descendants("Node").FirstOrDefault(n => n.Attribute("ID")?.Value == parentId)
                       ?.Element("PBS_part")?.Value ?? "Desconhecido";
        }

        private string ObterLocalizacaoFile(XElement fileElem, XElement root)
        {
            string? docId = fileElem.Element("Parent-id")?.Attribute("IDREF")?.Value;
            if (docId == null) return "Desconhecido";
            var docElem = root.Descendants("Doc").FirstOrDefault(d => d.Attribute("ID")?.Value == docId);
            if (docElem == null) return "Desconhecido";
            return $"{ObterNomeNodePai(docElem, root)} / {docElem.Element("Document-name")?.Value ?? ""}";
        }

        private static string? ExtrairTexto(string path)
        {
            try
            {
                string ext = Path.GetExtension(path).ToLower();
                if (ext is ".txt" or ".md" or ".log" or ".csv" or ".xml" or ".html" or ".py" or ".json" or ".js" or ".css")
                    return File.ReadAllText(path);
                return null;
            }
            catch { return null; }
        }

        private static string ExtrairSnippet(string text, string termNorm, int ctx = 40)
        {
            string textNorm = AppUtils.RemoverAcentos(text);
            int pos = textNorm.IndexOf(termNorm, StringComparison.Ordinal);
            if (pos == -1) return "";
            int start = Math.Max(0, pos - ctx);
            int end   = Math.Min(text.Length, pos + termNorm.Length + ctx);
            string snippet = text[start..end];
            if (start > 0)        snippet = "..." + snippet;
            if (end < text.Length) snippet += "...";
            return snippet.Trim();
        }

        private static int Pct(int current, int total) => total > 0 ? (int)((double)current / total * 100) : 0;

        private void SetStatus(string msg, Color color)
        {
            // Exibe no rodapé (sem StatusStrip)
            if (_lblFooterLeft != null)
            {
                _lblFooterLeft.Text      = $"  {msg}";
                _lblFooterLeft.ForeColor = color;
            }
        }

        private void SetSearchStatus(string msg, Color color)
        {
            _lblSearchStatus.Text      = msg;
            _lblSearchStatus.ForeColor = color;
        }

        private ContextMenuStrip CriarContextMenuEstilizado()
        {
            return AppTheme.CreateContextMenu();
        }

        private void TabControl_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _tabControl.TabPages.Count) return;

            TabPage page = _tabControl.TabPages[e.Index];
            Rectangle rect = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            using var bg = new SolidBrush(selected ? AppTheme.TabActive : AppTheme.TabInactive);
            using var border = new Pen(AppTheme.Border);
            using var textBrush = new SolidBrush(selected ? AppTheme.TextPrimary : AppTheme.TextSecondary);

            e.Graphics.FillRectangle(bg, rect);
            e.Graphics.DrawRectangle(border, rect);

            TextRenderer.DrawText(
                e.Graphics,
                page.Text,
                _tabControl.Font,
                rect,
                textBrush.Color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void AtualizarArvoreAposCriacao(string parentId, string novoNodeId, string novoNome, TreeNode? parentNode)
        {
            TreeNode? parentUi = parentNode;
            if (parentUi == null)
            {
                parentUi = EncontrarTreeNodePorId(_treeView.Nodes, parentId);
            }

            if (parentUi == null)
            {
                PopularArvore();
                return;
            }

            var dummy = parentUi.Nodes.Cast<TreeNode>().FirstOrDefault(n => n.Name == $"_dummy_{parentId}");
            if (dummy != null)
                parentUi.Nodes.Remove(dummy);

            var novoNodeUi = new TreeNode(novoNome)
            {
                Name = novoNodeId,
                ImageKey = "pasta",
                SelectedImageKey = "pasta_aberta"
            };

            parentUi.Nodes.Add(novoNodeUi);

            var ordenados = parentUi.Nodes.Cast<TreeNode>()
                .Where(n => !n.Name.StartsWith("_dummy_"))
                .OrderBy(n => n.Text, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            parentUi.Nodes.Clear();
            parentUi.Nodes.AddRange(ordenados.ToArray());

            _loadedNodes.Add(parentId);
            parentUi.Expand();
            _treeView.SelectedNode = novoNodeUi;
            _treeView.Focus();
        }

        private TreeNode? EncontrarTreeNodePorId(TreeNodeCollection nodes, string id)
        {
            foreach (TreeNode n in nodes)
            {
                if (n.Name == id) return n;
                var filho = EncontrarTreeNodePorId(n.Nodes, id);
                if (filho != null) return filho;
            }
            return null;
        }

        // =====================================================================
        // InitializeComponent
        // =====================================================================
        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize    = new Size(1200, 700);
            this.Name          = "MainForm";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        // =====================================================================
        // MODELO INTERNO PARA BUSCA
        // =====================================================================
        private class SearchItem
        {
            public string          FileId   { get; set; } = "";
            public string          Name     { get; set; } = "";
            public HashSet<string> Matches  { get; set; } = new();
            public string          Location { get; set; } = "";
            public string?         Snippet  { get; set; }
        }

        private sealed class ProfissionalThemeRenderer : ToolStripProfessionalRenderer
        {
            private readonly Color _bg;
            private readonly Color _hover;
            private readonly Color _border;

            public ProfissionalThemeRenderer(Color bg, Color hover, Color border)
                : base(new ProfissionalColorTable(bg, hover, border))
            {
                _bg = bg;
                _hover = hover;
                _border = border;
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                Rectangle rect = new Rectangle(Point.Empty, e.Item.Size);
                bool selected = e.Item.Selected && e.Item.Enabled;

                using var brush = new SolidBrush(selected ? _hover : _bg);
                e.Graphics.FillRectangle(brush, rect);

                if (selected)
                {
                    using var pen = new Pen(_border);
                    var borderRect = new Rectangle(0, 0, e.Item.Width - 1, e.Item.Height - 1);
                    e.Graphics.DrawRectangle(pen, borderRect);
                }
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (!e.Item.Enabled)
                {
                    e.TextColor = Color.FromArgb(165, 165, 165);
                }
                else if (e.Item.Selected)
                {
                    e.TextColor = Color.White;
                }
                else
                {
                    e.TextColor = Color.White;
                }
                base.OnRenderItemText(e);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                var y = e.Item.ContentRectangle.Top + 3;
                e.Graphics.DrawLine(new Pen(_border), 4, y, e.Item.Width - 4, y);
            }
        }

        private sealed class ProfissionalColorTable : ProfessionalColorTable
        {
            private readonly Color _bg;
            private readonly Color _hover;
            private readonly Color _border;

            public ProfissionalColorTable(Color bg, Color hover, Color border)
            {
                _bg = bg;
                _hover = hover;
                _border = border;
            }

            public override Color MenuBorder => _border;
            public override Color MenuItemBorder => _hover;
            public override Color MenuItemSelected => _hover;
            public override Color MenuItemSelectedGradientBegin => _hover;
            public override Color MenuItemSelectedGradientEnd => _hover;
            public override Color MenuItemPressedGradientBegin => _bg;
            public override Color MenuItemPressedGradientMiddle => _bg;
            public override Color MenuItemPressedGradientEnd => _bg;
            public override Color ToolStripDropDownBackground => _bg;
            public override Color ImageMarginGradientBegin => _bg;
            public override Color ImageMarginGradientMiddle => _bg;
            public override Color ImageMarginGradientEnd => _bg;
            public override Color MenuStripGradientBegin => _bg;
            public override Color MenuStripGradientEnd => _bg;
        }
    }
}
