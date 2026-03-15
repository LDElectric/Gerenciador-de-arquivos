// SearchEngine.cs
// Espelho completo do search_engine.py.
// Motor de busca assíncrono que pesquisa em metadados XML e conteúdo de arquivos.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using GerenciadorArquivos.Models;
using GerenciadorArquivos.Utils;

namespace GerenciadorArquivos.Services
{
    public class SearchEngine
    {
        private readonly XmlManager _xmlManager;
        private CancellationTokenSource? _cts;
        public bool IsSearching { get; private set; }

        // Evento disparado quando os resultados estão prontos
        public event EventHandler<SearchResultsEventArgs>? SearchCompleted;
        // Evento disparado para atualizar o progresso
        public event EventHandler<SearchProgressEventArgs>? ProgressUpdated;

        public SearchEngine(XmlManager xmlManager)
        {
            _xmlManager = xmlManager;
        }

        // =====================================================================
        // PONTO DE ENTRADA
        // =====================================================================

        /// <summary>
        /// Inicia a pesquisa em uma Task separada (não bloqueia a UI).
        /// Equivalente a perform_search() do Python (com threading.Thread).
        /// </summary>
        public void PerformSearch(string query)
        {
            // Cancela pesquisa anterior se ainda estiver rodando
            if (IsSearching)
            {
                _cts?.Cancel();
                return;
            }

            if (!_xmlManager.XmlFound || _xmlManager.Root == null)
                throw new InvalidOperationException("Nenhum projeto XML carregado.");

            if (string.IsNullOrWhiteSpace(query))
                return;

            IsSearching = true;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            Task.Run(() => SearchWorker(query, token), token)
                .ContinueWith(t =>
                {
                    IsSearching = false;
                    if (t.IsFaulted)
                        ProgressUpdated?.Invoke(this, new SearchProgressEventArgs($"Erro: {t.Exception?.InnerException?.Message}", 0));
                });
        }

        public void CancelarPesquisa()
        {
            _cts?.Cancel();
        }

        // =====================================================================
        // WORKER (roda fora da UI Thread)
        // =====================================================================

        private void SearchWorker(string query, CancellationToken token)
        {
            string queryNorm = AppUtils.RemoverAcentos(query);
            var foundItems = new Dictionary<string, SearchResult>();

            var docs = _xmlManager.Root!.Descendants("Doc").ToList();
            var files = _xmlManager.Root!.Descendants("File").ToList();
            int total = docs.Count + files.Count;
            int processed = 0;

            // --- PESQUISA EM DOCS ---
            foreach (XElement docElem in docs)
            {
                if (token.IsCancellationRequested) break;

                string docId = docElem.Attribute("ID")?.Value ?? "";
                string docStorageId = docElem.Attribute("StorageID")?.Value ?? "";
                string docName = docElem.Element("Document-name")?.Value ?? "";
                string docComment = docElem.Element("Comment")?.Value ?? "";

                var matchTypes = new HashSet<string>();
                if (AppUtils.RemoverAcentos(docName).Contains(queryNorm)) matchTypes.Add("Título");
                if (AppUtils.RemoverAcentos(docComment).Contains(queryNorm)) matchTypes.Add("Comentário");

                if (matchTypes.Any())
                {
                    XElement? fileElem = EncontrarFilePorDoc(docId);
                    if (fileElem != null)
                    {
                        string fileId = fileElem.Attribute("ID")?.Value ?? docId;
                        if (foundItems.ContainsKey(fileId))
                        {
                            foreach (var m in matchTypes) foundItems[fileId].Matches.Add(m);
                        }
                        else
                        {
                            foundItems[fileId] = new SearchResult
                            {
                                FileId = fileId,
                                Name = fileElem.Element("Name")?.Value ?? docName,
                                Matches = matchTypes,
                                Location = ObterNomeNodePai(docElem)
                            };
                        }
                    }
                }

                processed++;
                if (processed % 10 == 0)
                    ReportarProgresso(processed, total, "Analisando metadados...");
            }

            // --- PESQUISA EM FILES (nome e conteúdo) ---
            foreach (XElement fileElem in files)
            {
                if (token.IsCancellationRequested) break;

                string fileId = fileElem.Attribute("ID")?.Value ?? "";
                string fileName = fileElem.Element("Name")?.Value ?? "";

                var matchTypes = new HashSet<string>();
                string? snippet = null;

                if (AppUtils.RemoverAcentos(fileName).Contains(queryNorm))
                    matchTypes.Add("Nome do Arquivo");

                // Pesquisa no conteúdo do arquivo
                string? fullPath = ObterPathCompleto(fileElem);
                if (fullPath != null && File.Exists(fullPath))
                {
                    string? content = ExtrairTextoArquivo(fullPath);
                    if (content != null && AppUtils.RemoverAcentos(content).Contains(queryNorm))
                    {
                        matchTypes.Add("Conteúdo");
                        snippet = ExtrairSnippet(content, queryNorm, 40);
                    }
                }

                if (matchTypes.Any())
                {
                    if (foundItems.ContainsKey(fileId))
                    {
                        foreach (var m in matchTypes) foundItems[fileId].Matches.Add(m);
                        if (snippet != null) foundItems[fileId].Snippet = snippet;
                    }
                    else
                    {
                        foundItems[fileId] = new SearchResult
                        {
                            FileId = fileId,
                            Name = fileName,
                            Matches = matchTypes,
                            Location = ObterLocalizacaoFile(fileElem),
                            Snippet = snippet
                        };
                    }
                }

                processed++;
                if (processed % 5 == 0)
                    ReportarProgresso(processed, total, $"Lendo: {fileName}");
            }

            if (!token.IsCancellationRequested)
            {
                var sorted = foundItems.Values.OrderBy(r => r.Name.ToLower()).ToList();
                SearchCompleted?.Invoke(this, new SearchResultsEventArgs(sorted, query));
            }
        }

        // =====================================================================
        // HELPERS
        // =====================================================================

        private XElement? EncontrarFilePorDoc(string docId)
        {
            return _xmlManager.Root?.Descendants("File")
                .FirstOrDefault(f => f.Element("Parent-id")?.Attribute("IDREF")?.Value == docId);
        }

        private string ObterNomeNodePai(XElement docElem)
        {
            string? parentId = docElem.Element("Parent")?.Attribute("IDREF")?.Value;
            if (parentId == null) return "Desconhecido";
            return _xmlManager.Root?.Descendants("Node")
                .FirstOrDefault(n => n.Attribute("ID")?.Value == parentId)
                ?.Element("PBS_part")?.Value ?? "Desconhecido";
        }

        private string ObterLocalizacaoFile(XElement fileElem)
        {
            string? docId = fileElem.Element("Parent-id")?.Attribute("IDREF")?.Value;
            if (docId == null) return "Desconhecido";
            XElement? docElem = _xmlManager.Root?.Descendants("Doc")
                .FirstOrDefault(d => d.Attribute("ID")?.Value == docId);
            if (docElem == null) return "Desconhecido";
            string nodeName = ObterNomeNodePai(docElem);
            string docName = docElem.Element("Document-name")?.Value ?? "";
            return $"{nodeName} / {docName}";
        }

        private string? ObterPathCompleto(XElement fileElem)
        {
            string? name = fileElem.Element("Name")?.Value;
            if (name == null) return null;
            string? xmlPath = fileElem.Element("Path")?.Value;
            if (string.IsNullOrEmpty(xmlPath))
                return Path.Combine(AppConstants.BASE_DIR, name);
            var parts = xmlPath.Split('\\');
            return Path.Combine(new[] { AppConstants.BASE_DIR }.Concat(parts).Append(name).ToArray());
        }

        private static string? ExtrairTextoArquivo(string path)
        {
            try
            {
                string ext = Path.GetExtension(path).ToLower();
                if (ext is ".txt" or ".md" or ".log" or ".csv" or ".xml" or ".html")
                    return File.ReadAllText(path);
                // Para PDFs e DOCXs, retorna null por enquanto (sem dependências externas)
                return null;
            }
            catch { return null; }
        }

        private static string ExtrairSnippet(string texto, string termoNorm, int contexto = 40)
        {
            string textoNorm = AppUtils.RemoverAcentos(texto);
            int pos = textoNorm.IndexOf(termoNorm, StringComparison.Ordinal);
            if (pos == -1) return "";

            int inicio = Math.Max(0, pos - contexto);
            int fim = Math.Min(texto.Length, pos + termoNorm.Length + contexto);
            string snippet = texto[inicio..fim];

            if (inicio > 0) snippet = "..." + snippet;
            if (fim < texto.Length) snippet += "...";
            return snippet.Trim();
        }

        private void ReportarProgresso(int current, int total, string msg)
        {
            int percent = total > 0 ? (int)((current / (double)total) * 100) : 0;
            ProgressUpdated?.Invoke(this, new SearchProgressEventArgs(msg, percent));
        }
    }

    // =====================================================================
    // EVENT ARGS
    // =====================================================================

    public class SearchResultsEventArgs : EventArgs
    {
        public List<SearchResult> Results { get; }
        public string Query { get; }
        public SearchResultsEventArgs(List<SearchResult> results, string query)
        { Results = results; Query = query; }
    }

    public class SearchProgressEventArgs : EventArgs
    {
        public string Message { get; }
        public int Percent { get; }
        public SearchProgressEventArgs(string message, int percent)
        { Message = message; Percent = percent; }
    }
}
