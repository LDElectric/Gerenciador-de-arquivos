// SearchResult.cs
// Modelo de dados para um resultado de pesquisa. Equivalente ao dict found_items do Python.

using System.Collections.Generic;

namespace GerenciadorArquivos.Models
{
    public class SearchResult
    {
        public string FileId { get; set; } = "";
        public string Name { get; set; } = "";
        public HashSet<string> Matches { get; set; } = new();
        public string Location { get; set; } = "";
        public string? Snippet { get; set; }

        public string MatchesStr => string.Join(", ", Matches);
    }
}
