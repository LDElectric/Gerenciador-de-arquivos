// XmlManager.cs
// Espelho completo do xml_manager.py.
// Gerencia leitura, escrita e manipulação da estrutura hierárquica XML do projeto.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using GerenciadorArquivos.Utils;

namespace GerenciadorArquivos.Services
{
    public class XmlManager
    {
        public class SyncSummary
        {
            public int AddedFolders { get; set; }
            public int AddedFiles { get; set; }
            public int UpdatedFiles { get; set; }
            public int OrphanNodes { get; set; }
            public int OrphanFiles { get; set; }
        }

        // --- Estado ---
        public XDocument? Document { get; private set; }
        public XElement? Root { get; private set; }
        public bool XmlFound { get; private set; }
        public string ProjectName { get; private set; } = "";
        public string XmlFilePath { get; private set; } = "";
        public string? PrincipalParentNodeId { get; private set; }

        // --- Caches (O(1) lookup) ---
        public Dictionary<string, XElement> NodesByID { get; private set; } = new();
        public Dictionary<string, List<string>> FilhosPorNode { get; private set; } = new();

        // Pilha para importação incremental (equivalente ao node_stack do Python)
        private Stack<string> _nodeStack = new();
        private Dictionary<string, int> _totalStats = new();

        // =====================================================================
        // DETECÇÃO DO XML
        // =====================================================================

        /// <summary>
        /// Detecta automaticamente o arquivo XML válido do projeto no diretório base.
        /// Equivalente a detectar_xml_projeto() do Python.
        /// </summary>
        public static string? DetectarXmlProjeto()
        {
            string baseDir = AppConstants.BASE_DIR;
            if (!Directory.Exists(baseDir)) return null;

            foreach (string xmlPath in Directory.EnumerateFiles(baseDir, "*.xml", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    XDocument doc = XDocument.Load(xmlPath);
                    if (doc.Root?.Name.LocalName == "Project" &&
                        doc.Root.Element("Meta")?.Element("Project-name") != null)
                    {
                        return xmlPath;
                    }
                }
                catch { /* Ignora XMLs inválidos e tenta o próximo */ }
            }
            return null;
        }

        // =====================================================================
        // CARGA
        // =====================================================================

        /// <summary>
        /// Carrega o arquivo XML e popula todos os caches.
        /// Equivalente a carregar_xml() do Python.
        /// </summary>
        public bool CarregarXml(string? xmlPath = null)
        {
            string? path = xmlPath ?? AppConstants.XML_FILE;
            if (path == null || !File.Exists(path))
            {
                ResetarStatus();
                return false;
            }

            try
            {
                XmlFilePath = path;
                Document = XDocument.Load(path);
                Root = Document.Root;
                XmlFound = true;
                CarregarNomeProjeto();
                EncontrarPrincipalParentNode();
                return true;
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(
                    $"O arquivo XML está corrompido ou inválido.\nErro: {ex.Message}",
                    "Erro de Leitura XML",
                    System.Windows.Forms.MessageBoxButtons.OK,
                    System.Windows.Forms.MessageBoxIcon.Error);
                ResetarStatus();
                return false;
            }
        }

        private void CarregarNomeProjeto()
        {
            ProjectName = Root?.Element("Meta")?.Element("Project-name")?.Value
                          ?? "(Nome não definido)";
        }

        private void ResetarStatus()
        {
            XmlFound = false;
            PrincipalParentNodeId = null;
            ProjectName = "";
            NodesByID = new();
            FilhosPorNode = new();
        }

        // =====================================================================
        // HIERARQUIA / CACHES
        // =====================================================================

        /// <summary>
        /// Reconstrói os caches de nós e relações pai-filho.
        /// Equivalente a _encontrar_principal_parent_node() do Python.
        /// </summary>
        public void EncontrarPrincipalParentNode()
        {
            if (Root == null) return;

            NodesByID = new();
            FilhosPorNode = new();
            var nodeIds = new HashSet<string>();
            var referenciadoComoFilho = new HashSet<string>();

            // Passo 1: Mapear todos os nodes
            foreach (XElement node in Root.Descendants("Node"))
            {
                string? nodeId = node.Attribute("ID")?.Value;
                if (nodeId == null) continue;
                NodesByID[nodeId] = node;
                FilhosPorNode[nodeId] = new List<string>();
                nodeIds.Add(nodeId);
            }

            // Passo 2: Relações pai-filho
            foreach (XElement node in Root.Descendants("Node"))
            {
                string? nodeId = node.Attribute("ID")?.Value;
                if (nodeId == null) continue;

                foreach (XElement parentElem in node.Elements("Parent"))
                {
                    string? idref = parentElem.Attribute("IDREF")?.Value;
                    if (idref != null && FilhosPorNode.ContainsKey(idref))
                    {
                        FilhosPorNode[idref].Add(nodeId);
                        referenciadoComoFilho.Add(nodeId);
                    }
                }
            }

            // Candidatos: nós que não são filhos de ninguém
            var candidatos = nodeIds.Except(referenciadoComoFilho).ToList();
            if (!candidatos.Any())
                candidatos = nodeIds.OrderByDescending(id => FilhosPorNode[id].Count).ToList();

            PrincipalParentNodeId = candidatos.FirstOrDefault();
        }

        public void AtualizarCaches()
        {
            if (XmlFound && Root != null)
                EncontrarPrincipalParentNode();
        }

        // =====================================================================
        // GERAÇÃO DE IDs
        // =====================================================================

        /// <summary>
        /// Gera o próximo ID sequencial compatível com o padrão do XML existente.
        /// Equivalente a _gerar_proximo_id_sequencial() do Python.
        /// </summary>
        public string GerarProximoIdSequencial(string parentId, string tipo = "Node")
        {
            if (Root == null) return tipo == "Node" ? "01" : $"{tipo}_01";

            bool sistemaNumerico = DetectarPadraoNumerico();

            if (sistemaNumerico)
            {
                // Sistema numérico simples (ex: 3225941)
                int maiorId = 0;

                IEnumerable<XElement> elementos = tipo switch
                {
                    "Doc" => Root.Descendants("Doc"),
                    "File" => Root.Descendants("File"),
                    _ => Root.Descendants("Node")
                };

                string prefixo = tipo == "Node" ? "Node_" : tipo == "Doc" ? "Doc_" : "File_";

                foreach (XElement el in elementos)
                {
                    string rawId = el.Attribute("ID")?.Value?.Replace(prefixo, "") ?? "";
                    if (int.TryParse(rawId, out int num))
                        maiorId = Math.Max(maiorId, num);
                }

                return $"{prefixo}{maiorId + 1}";
            }

            // Sistema hierárquico (ex: 01, 0101)
            if (string.IsNullOrEmpty(parentId))
            {
                int max = 0;
                foreach (XElement n in Root.Descendants("Node"))
                {
                    string? eid = n.Attribute("ID")?.Value;
                    if (eid != null && eid.Length == 2 && int.TryParse(eid, out int v))
                        max = Math.Max(max, v);
                }
                string newId = $"{max + 1:D2}";
                return tipo == "Node" ? newId : $"{tipo}_{newId}";
            }

            // Filhos do pai
            var sequencias = new List<int>();
            foreach (XElement el in Root.Descendants())
            {
                string? cid = el.Attribute("ID")?.Value;
                if (cid == null) continue;
                string cidClean = cid.Replace("Node_", "").Replace("Doc_", "").Replace("File_", "");
                if (cidClean.StartsWith(parentId) && cidClean.Length == parentId.Length + 2)
                {
                    string part = cidClean[parentId.Length..];
                    if (int.TryParse(part, out int seq)) sequencias.Add(seq);
                }
            }

            int proximo = sequencias.Any() ? sequencias.Max() + 1 : 1;
            string novoNum = $"{parentId}{proximo:D2}";
            return tipo == "Node" ? novoNum : $"{tipo}_{novoNum}";
        }

        private bool DetectarPadraoNumerico()
        {
            if (Root == null) return false;
            var ids = Root.Descendants("Node")
                .Select(n => n.Attribute("ID")?.Value?.Replace("Node_", ""))
                .Where(id => id != null && int.TryParse(id, out _))
                .Select(id => id!.Length)
                .ToList();
            return ids.Any() && ids.All(len => len >= 6);
        }

        // =====================================================================
        // CRIAÇÃO DE DOCS/FILES
        // =====================================================================

        public bool CriarDocFile(string nodeId, string nomePasta, string comentario, FileInfo arquivoInfo)
        {
            return CriarDocFileComMetadados(
                nodeId,
                arquivoInfo,
                arquivoInfo.Name,
                null,
                string.IsNullOrEmpty(comentario) ? $"Documento vinculado à pasta {nomePasta}" : comentario,
                "1",
                "Doctype_9803");
        }

        public bool CriarDocFileComMetadados(
            string nodeId,
            FileInfo arquivoInfo,
            string documentName,
            string? documentCode,
            string comentario,
            string revision,
            string doctypeIdRef)
        {
            if (!XmlFound || Root == null || string.IsNullOrEmpty(nodeId)) return false;

            try
            {
                // Doc
                string docId = GerarProximoIdSequencial(nodeId, "Doc");
                string docStorageId = docId.Replace("Doc_", "");
                string docCodeFinal = string.IsNullOrWhiteSpace(documentCode)
                    ? $"DocCode_{docStorageId}"
                    : documentCode.Trim();

                XElement doc = new XElement("Doc",
                    new XAttribute("ID", docId),
                    new XAttribute("StorageID", docStorageId),
                    new XElement("Parent", new XAttribute("IDREF", nodeId)),
                    new XElement("Document-name", string.IsNullOrWhiteSpace(documentName) ? arquivoInfo.Name : documentName.Trim()),
                    new XElement("Document-code", docCodeFinal),
                    new XElement("Doctype", new XAttribute("IDREF", string.IsNullOrWhiteSpace(doctypeIdRef) ? "Doctype_9803" : doctypeIdRef.Trim())),
                    new XElement("Comment", string.IsNullOrEmpty(comentario)
                        ? "Documento vinculado automaticamente" : comentario),
                    new XElement("Revision", string.IsNullOrWhiteSpace(revision) ? "1" : revision.Trim())
                );
                Root.Add(doc);

                // File
                string fileId = GerarProximoIdSequencial(docStorageId, "File");
                string pathRelativo = ObterPathRelativo(arquivoInfo.DirectoryName ?? "");

                XElement file = new XElement("File",
                    new XAttribute("ID", fileId),
                    new XAttribute("StorageID", fileId.Replace("File_", "")),
                    new XElement("Parent-id", new XAttribute("IDREF", docId)),
                    new XElement("Name", arquivoInfo.Name),
                    new XElement("Path", pathRelativo),
                    new XElement("Suffixes", arquivoInfo.Extension.TrimStart('.')),
                    new XElement("Sizes", arquivoInfo.Length.ToString())
                );
                Root.Add(file);

                return true;
            }
            catch { return false; }
        }

        private string ObterPathRelativo(string dirAbs)
        {
            if (string.IsNullOrEmpty(dirAbs) || dirAbs == AppConstants.BASE_DIR) return "";
            try
            {
                return Path.GetRelativePath(AppConstants.BASE_DIR, dirAbs).Replace("/", "\\");
            }
            catch { return Path.GetFileName(dirAbs); }
        }

        // =====================================================================
        // CRIAÇÃO E REMOÇÃO DE PASTAS (NODES)
        // =====================================================================

        public void CriarNovoNode(string nodeId, string parentId, string nome, string descricao)
        {
            if (!XmlFound || Root == null || string.IsNullOrEmpty(nodeId)) return;

            XElement node = new XElement("Node",
                new XAttribute("ID", nodeId),
                new XAttribute("StorageID", nodeId)
            );

            if (!string.IsNullOrEmpty(parentId))
                node.Add(new XElement("Parent", new XAttribute("IDREF", parentId)));

            node.Add(
                new XElement("PBS_part", nome),
                new XElement("PBS_part_code", "1"),
                new XElement("Description", descricao),
                new XElement("OwnerPermissions"),
                new XElement("GuestPermissions"),
                new XElement("NodeviewDocmeta"),
                new XElement("NodeviewExtmeta"),
                new XElement("NodeviewDocrole")
            );

            Root.Add(node);
        }

        public void RemoverNodeRecursivo(string nodeId)
        {
            if (Root == null || !XmlFound || string.IsNullOrEmpty(nodeId)) return;

            // Encontrar filhos recursivamente
            var idsParaRemover = new HashSet<string> { nodeId };
            bool encontrouNovo;
            do
            {
                encontrouNovo = false;
                var childNodes = Root.Descendants("Node")
                    .Where(n => n.Elements("Parent").Any(p => idsParaRemover.Contains(p.Attribute("IDREF")?.Value ?? "")))
                    .Select(n => n.Attribute("ID")?.Value)
                    .Where(id => id != null)
                    .ToList();

                foreach (var cid in childNodes)
                {
                    if (idsParaRemover.Add(cid!)) encontrouNovo = true;
                }
            } while (encontrouNovo);

            // 1. Remover Docs e Files
            var docsParaRemover = Root.Descendants("Doc")
                .Where(d => d.Elements("Parent").Any(p => idsParaRemover.Contains(p.Attribute("IDREF")?.Value ?? "")))
                .ToList();

            foreach (var doc in docsParaRemover)
            {
                string? docId = doc.Attribute("ID")?.Value;
                if (docId != null)
                {
                    var file = Root.Descendants("File").FirstOrDefault(f => f.Element("Parent-id")?.Attribute("IDREF")?.Value == docId);
                    file?.Remove();
                }
                doc.Remove();
            }

            // 2. Remover Nodes
            var nodesParaRemover = Root.Descendants("Node")
                .Where(n => idsParaRemover.Contains(n.Attribute("ID")?.Value ?? ""))
                .ToList();

            foreach (var n in nodesParaRemover) n.Remove();
        }

        public bool ExisteNodeComMesmoNomeNoPai(string parentId, string nome)
        {
            if (Root == null || string.IsNullOrWhiteSpace(nome)) return false;

            string nomeNorm = nome.Trim();

            return Root.Descendants("Node")
                .Where(n => n.Elements("Parent").Any(p => (p.Attribute("IDREF")?.Value ?? "") == parentId))
                .Any(n => string.Equals(
                    n.Element("PBS_part")?.Value?.Trim(),
                    nomeNorm,
                    StringComparison.OrdinalIgnoreCase));
        }

        public (int totalPastas, int totalDocs, int totalFiles) ObterEstatisticasSubarvore(string nodeId)
        {
            if (Root == null || !XmlFound || string.IsNullOrEmpty(nodeId))
                return (0, 0, 0);

            var idsNodes = new HashSet<string> { nodeId };
            bool encontrouNovo;
            do
            {
                encontrouNovo = false;
                var filhos = Root.Descendants("Node")
                    .Where(n => n.Elements("Parent").Any(p => idsNodes.Contains(p.Attribute("IDREF")?.Value ?? "")))
                    .Select(n => n.Attribute("ID")?.Value)
                    .Where(id => !string.IsNullOrEmpty(id))
                    .Cast<string>()
                    .ToList();

                foreach (string id in filhos)
                {
                    if (idsNodes.Add(id)) encontrouNovo = true;
                }
            } while (encontrouNovo);

            var docs = Root.Descendants("Doc")
                .Where(d => d.Elements("Parent").Any(p => idsNodes.Contains(p.Attribute("IDREF")?.Value ?? "")))
                .Select(d => d.Attribute("ID")?.Value)
                .Where(id => !string.IsNullOrEmpty(id))
                .Cast<string>()
                .ToHashSet();

            int files = Root.Descendants("File")
                .Count(f => docs.Contains(f.Element("Parent-id")?.Attribute("IDREF")?.Value ?? ""));

            return (idsNodes.Count, docs.Count, files);
        }

        // =====================================================================
        // SALVAR
        // =====================================================================

        /// <summary>Salva o XML com formatação Pretty Print.</summary>
        public bool SalvarXml()
        {
            if (!XmlFound || Root == null) return false;
            try
            {
                var settings = new System.Xml.XmlWriterSettings
                {
                    Indent = true,
                    IndentChars = "  ",
                    Encoding = new UTF8Encoding(false),
                    OmitXmlDeclaration = false
                };

                using var writer = System.Xml.XmlWriter.Create(XmlFilePath, settings);
                Document!.Save(writer);
                return true;
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(
                    $"Erro ao salvar XML:\n{ex.Message}", "Erro",
                    System.Windows.Forms.MessageBoxButtons.OK,
                    System.Windows.Forms.MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>Salva o XML sem formatação (mais rápido).</summary>
        public bool SalvarXmlRapido()
        {
            if (!XmlFound || Root == null) return false;
            try
            {
                Document!.Save(XmlFilePath);
                return true;
            }
            catch { return false; }
        }

        // =====================================================================
        // CRIAÇÃO DE NOVO XML
        // =====================================================================

        public bool CriarNovoXml(string projectName, string mainFolderName)
        {
            try
            {
                ProjectName = projectName;
                AtualizarCaminhoXml(projectName);

                Root = new XElement("Project",
                    new XElement("Meta",
                        new XElement("Project-name", projectName),
                        new XElement("Version", AppConstants.VERSION)
                    )
                );

                string nodeId = GerarProximoIdSequencial("", "Node");
                XElement nodePrincipal = new XElement("Node",
                    new XAttribute("ID", nodeId),
                    new XAttribute("StorageID", nodeId),
                    new XElement("PBS_part", mainFolderName),
                    new XElement("PBS_part_code", "1"),
                    new XElement("Description", mainFolderName),
                    new XElement("OwnerPermissions"),
                    new XElement("GuestPermissions"),
                    new XElement("NodeviewDocmeta"),
                    new XElement("NodeviewExtmeta"),
                    new XElement("NodeviewDocrole")
                );
                Root.Add(nodePrincipal);

                Document = new XDocument(new XDeclaration("1.0", "utf-8", null), Root);
                XmlFound = true;
                PrincipalParentNodeId = nodeId;

                return SalvarXml();
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show($"Erro ao criar novo XML:\n{ex.Message}");
                XmlFound = false;
                Root = null;
                return false;
            }
        }

        // =====================================================================
        // IMPORTAÇÃO INCREMENTAL (Varredura de pastas)
        // =====================================================================

        public void IniciarXmlIncremental(string projectName)
        {
            ProjectName = projectName;
            AtualizarCaminhoXml(projectName);

            Root = new XElement("Project",
                new XElement("Meta",
                    new XElement("Project-name", projectName),
                    new XElement("Version", AppConstants.VERSION)
                )
            );
            Document = new XDocument(new XDeclaration("1.0", "utf-8", null), Root);

            _nodeStack = new Stack<string>();
            PrincipalParentNodeId = null;
            _totalStats = new Dictionary<string, int> { ["folders"] = 0, ["files"] = 0 };
        }

        public string AdicionarPastaIncremental(string name)
        {
            string parentId = _nodeStack.Any() ? _nodeStack.Peek() : "";
            string nodeId = GerarProximoIdSequencial(parentId, "Node");

            XElement node = new XElement("Node",
                new XAttribute("ID", nodeId),
                new XAttribute("StorageID", nodeId)
            );
            if (!string.IsNullOrEmpty(parentId))
                node.Add(new XElement("Parent", new XAttribute("IDREF", parentId)));

            node.Add(
                new XElement("PBS_part", name),
                new XElement("PBS_part_code", "1"),
                new XElement("Description", name),
                new XElement("OwnerPermissions"),
                new XElement("GuestPermissions"),
                new XElement("NodeviewDocmeta"),
                new XElement("NodeviewExtmeta"),
                new XElement("NodeviewDocrole")
            );

            Root!.Add(node);
            _nodeStack.Push(nodeId);
            _totalStats["folders"]++;
            PrincipalParentNodeId ??= nodeId;
            return nodeId;
        }

        public void AdicionarArquivoIncremental(FileInfo fi)
        {
            if (!_nodeStack.Any()) return;
            string nodeId = _nodeStack.Peek();

            string docId = GerarProximoIdSequencial(nodeId, "Doc");
            string docStorageId = docId.Replace("Doc_", "");

            Root!.Add(new XElement("Doc",
                new XAttribute("ID", docId),
                new XAttribute("StorageID", docStorageId),
                new XElement("Parent", new XAttribute("IDREF", nodeId)),
                new XElement("Document-name", fi.Name),
                new XElement("Document-code", $"DocCode_{docStorageId}"),
                new XElement("Doctype", new XAttribute("IDREF", "Doctype_9803")),
                new XElement("Comment", "Escaneado automaticamente"),
                new XElement("Revision", "1")
            ));

            string fileId = GerarProximoIdSequencial(docStorageId, "File");
            Root.Add(new XElement("File",
                new XAttribute("ID", fileId),
                new XAttribute("StorageID", fileId.Replace("File_", "")),
                new XElement("Parent-id", new XAttribute("IDREF", docId)),
                new XElement("Name", fi.Name),
                new XElement("Path", ObterPathRelativo(fi.DirectoryName ?? "")),
                new XElement("Suffixes", fi.Extension.TrimStart('.')),
                new XElement("Sizes", fi.Length.ToString())
            ));

            _totalStats["files"]++;
        }

        public void FecharPastaIncremental()
        {
            if (_nodeStack.Any()) _nodeStack.Pop();
        }

        public bool FinalizarXmlIncremental()
        {
            XmlFound = true;
            bool ok = SalvarXmlRapido();
            if (ok) AtualizarCaches();
            return ok;
        }

        // =====================================================================
        // RENOMEAR PROJETO
        // =====================================================================

        public SyncSummary SincronizarComDiscoSeguro()
        {
            var summary = new SyncSummary();

            if (!XmlFound || Root == null)
                return summary;

            string baseDir = AppConstants.BASE_DIR;
            if (!Directory.Exists(baseDir))
                return summary;

            var syncFolderMap = BuildSyncFolderMap();

            var diskDirs = Directory
                .EnumerateDirectories(baseDir, "*", SearchOption.TopDirectoryOnly)
                .Select(d => NormalizeRel(Path.GetRelativePath(baseDir, d)))
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var diskFiles = Directory
                .EnumerateFiles(baseDir, "*", SearchOption.AllDirectories)
                .Where(f => !string.Equals(Path.GetFullPath(f), Path.GetFullPath(XmlFilePath), StringComparison.OrdinalIgnoreCase))
                .ToDictionary(
                    f => NormalizeRel(Path.GetRelativePath(baseDir, f)),
                    f => new FileInfo(f),
                    StringComparer.OrdinalIgnoreCase);

            foreach (string dirRel in diskDirs.OrderBy(p => p.Count(c => c == '\\')).ThenBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                if (!syncFolderMap.ContainsKey(dirRel))
                {
                    var ensured = EnsureNodePath(dirRel, syncFolderMap);
                    summary.AddedFolders += ensured.createdCount;
                }
            }

            var xmlFileMap = new Dictionary<string, (XElement fileElem, XElement? docElem)>(StringComparer.OrdinalIgnoreCase);
            foreach (var fileElem in Root.Descendants("File"))
            {
                string name = fileElem.Element("Name")?.Value ?? string.Empty;
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                string pathPart = fileElem.Element("Path")?.Value ?? string.Empty;
                string rel = NormalizeRel(Path.Combine(pathPart, name));

                string docId = fileElem.Element("Parent-id")?.Attribute("IDREF")?.Value ?? string.Empty;
                XElement? docElem = string.IsNullOrEmpty(docId)
                    ? null
                    : Root.Descendants("Doc").FirstOrDefault(d => (d.Attribute("ID")?.Value ?? string.Empty) == docId);

                if (!xmlFileMap.ContainsKey(rel))
                    xmlFileMap.Add(rel, (fileElem, docElem));
            }

            foreach (var kv in diskFiles)
            {
                string rel = kv.Key;
                FileInfo fi = kv.Value;

                if (xmlFileMap.TryGetValue(rel, out var existing))
                {
                    bool changed = false;
                    string suffix = fi.Extension.TrimStart('.');

                    if ((existing.fileElem.Element("Sizes")?.Value ?? string.Empty) != fi.Length.ToString())
                    {
                        existing.fileElem.Element("Sizes")?.SetValue(fi.Length.ToString());
                        changed = true;
                    }

                    if ((existing.fileElem.Element("Suffixes")?.Value ?? string.Empty) != suffix)
                    {
                        existing.fileElem.Element("Suffixes")?.SetValue(suffix);
                        changed = true;
                    }

                    string relDir = NormalizeRel(Path.GetDirectoryName(rel) ?? string.Empty);
                    if ((existing.fileElem.Element("Path")?.Value ?? string.Empty) != relDir)
                    {
                        existing.fileElem.Element("Path")?.SetValue(relDir);
                        changed = true;
                    }

                    if (changed)
                        summary.UpdatedFiles++;

                    continue;
                }

                string parentDirRel = NormalizeRel(Path.GetDirectoryName(rel) ?? string.Empty);
                string parentNodeId;

                if (!string.IsNullOrWhiteSpace(parentDirRel))
                {
                    string topDir = parentDirRel.Split('\\', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
                    parentNodeId = EnsureNodePath(topDir, syncFolderMap).nodeId;
                }
                else
                {
                    parentNodeId = PrincipalParentNodeId ?? string.Empty;
                }

                if (string.IsNullOrWhiteSpace(parentNodeId))
                    continue;

                bool inserted = CriarDocFileComMetadados(
                    parentNodeId,
                    fi,
                    fi.Name,
                    null,
                    "Sincronizado automaticamente",
                    "1",
                    "Doctype_9803");

                if (inserted)
                    summary.AddedFiles++;
            }

            foreach (var rel in xmlFileMap.Keys)
            {
                if (!diskFiles.ContainsKey(rel))
                    summary.OrphanFiles++;
            }

            foreach (var topFolder in syncFolderMap.Keys.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(topFolder))
                    continue;
                if (!diskDirs.Contains(topFolder))
                    summary.OrphanNodes++;
            }

            SalvarXml();
            AtualizarCaches();
            return summary;
        }

        private Dictionary<string, string> BuildSyncFolderMap()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (Root == null)
                return result;

            var nodes = Root.Descendants("Node")
                .Select(n => new
                {
                    Id = n.Attribute("ID")?.Value ?? string.Empty,
                    StorageId = (n.Attribute("StorageID")?.Value ?? string.Empty).Trim(),
                    Name = (n.Element("PBS_part")?.Value ?? string.Empty).Trim()
                })
                .Where(n => !string.IsNullOrWhiteSpace(n.Id))
                .ToList();

            foreach (var node in nodes)
            {
                string numericId = node.Id.StartsWith("Node_", StringComparison.OrdinalIgnoreCase)
                    ? node.Id[5..]
                    : string.Empty;

                if (!string.IsNullOrWhiteSpace(node.StorageId) && IsNumericFolderName(node.StorageId) && !result.ContainsKey(node.StorageId))
                    result[node.StorageId] = node.Id;

                if (!string.IsNullOrWhiteSpace(numericId) && IsNumericFolderName(numericId) && !result.ContainsKey(numericId))
                    result[numericId] = node.Id;
            }

            var uniqueNamedFolders = nodes
                .Where(n => !string.IsNullOrWhiteSpace(n.Name) && !IsNumericFolderName(n.Name))
                .GroupBy(n => n.Name, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() == 1)
                .Select(g => g.First());

            foreach (var node in uniqueNamedFolders)
            {
                if (!result.ContainsKey(node.Name))
                    result[node.Name] = node.Id;
            }

            return result;
        }

        private (string nodeId, int createdCount) EnsureNodePath(string relativePath, Dictionary<string, string> pathToNodeId)
        {
            string rel = NormalizeRel(relativePath);
            if (string.IsNullOrWhiteSpace(rel))
                return (PrincipalParentNodeId ?? string.Empty, 0);

            if (pathToNodeId.TryGetValue(rel, out string? existingId))
                return (existingId, 0);

            string[] segments = rel.Split('\\', StringSplitOptions.RemoveEmptyEntries);
            string currentPath = string.Empty;
            string currentParent = PrincipalParentNodeId ?? string.Empty;
            int createdCount = 0;

            foreach (string segment in segments)
            {
                currentPath = string.IsNullOrEmpty(currentPath) ? segment : $"{currentPath}\\{segment}";

                if (pathToNodeId.TryGetValue(currentPath, out string? idFound))
                {
                    currentParent = idFound;
                    continue;
                }

                string newId;
                if (string.IsNullOrEmpty(currentParent))
                {
                    newId = GerarProximoIdSequencial(string.Empty, "Node");
                    CriarNovoNode(newId, string.Empty, segment, segment);
                    PrincipalParentNodeId ??= newId;
                }
                else
                {
                    newId = GerarProximoIdSequencial(currentParent, "Node");
                    CriarNovoNode(newId, currentParent, segment, segment);
                }

                pathToNodeId[currentPath] = newId;
                if (!pathToNodeId.ContainsKey(segment))
                    pathToNodeId[segment] = newId;
                currentParent = newId;
                createdCount++;
            }

            return (currentParent, createdCount);
        }

        private static string NormalizeRel(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || path == ".")
                return string.Empty;

            return path.Replace('/', '\\').Trim('\\').Trim();
        }

        private static bool IsNumericFolderName(string value)
        {
            return !string.IsNullOrWhiteSpace(value) && value.All(char.IsDigit);
        }

        public void SetProjectName(string newName, bool renameFile = true)
        {
            string oldPath = XmlFilePath;
            ProjectName = newName;

            Root?.Element("Meta")?.Element("Project-name")?.SetValue(newName);

            if (renameFile && File.Exists(oldPath))
            {
                try
                {
                    string newFilename = GerarNomeArquivoXml(newName);
                    string newPath = Path.Combine(AppConstants.BASE_DIR, newFilename);
                    if (oldPath != newPath)
                    {
                        File.Move(oldPath, newPath);
                        XmlFilePath = newPath;
                        AppConstants.XML_FILE = newPath;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Erro ao renomear XML: {ex.Message}");
                }
            }
        }

        // =====================================================================
        // HELPERS PRIVADOS
        // =====================================================================

        private void AtualizarCaminhoXml(string projectName)
        {
            string filename = GerarNomeArquivoXml(projectName);
            XmlFilePath = Path.Combine(AppConstants.BASE_DIR, filename);
            AppConstants.XML_FILE = XmlFilePath;
        }

        private static string GerarNomeArquivoXml(string projectName)
        {
            string safe = Regex.Replace(projectName, @"[<>:""/\\|?*]", "");
            safe = string.Join(" ", safe.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (safe.Length > 50) safe = safe[..50];
            if (string.IsNullOrEmpty(safe)) safe = "Projeto";
            return $"{safe}.xml";
        }
    }
}
