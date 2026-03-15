namespace GerenciadorArquivos.Models
{
    /// <summary>
    /// DTO que armazena metadados de um arquivo a ser adicionado a uma subpasta.
    /// Transfere dados entre o FileMetadataDialog e MainForm CriarPastaRapida.
    /// </summary>
    public class FolderFileAttachment
    {
        public string FilePath { get; set; } = "";
        public string DocumentName { get; set; } = "";
        public string DocumentCode { get; set; } = "";
        public string Comment { get; set; } = "";
        public string Revision { get; set; } = "1";
        public string DocTypeRef { get; set; } = "Doctype_9803";
    }
}
