// AppUtils.cs
// Espelho do utils.py — Conversão de ícone base64, formatação de tamanho de arquivo.

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Xml.Linq;

namespace GerenciadorArquivos.Utils
{
    public static class AppUtils
    {
        /// <summary>
        /// Carrega um ícone a partir de uma string Base64.
        /// Equivalente a carregar_icone() do Python.
        /// </summary>
        public static Image CarregarIconeBase64(string base64, int tamanho = 16)
        {
            byte[] bytes = Convert.FromBase64String(base64);
            using var ms = new MemoryStream(bytes);
            var original = Image.FromStream(ms);
            return original.GetThumbnailImage(tamanho, tamanho, null, IntPtr.Zero);
        }

        /// <summary>
        /// Formata o tamanho de um arquivo em B, KB ou MB.
        /// Equivalente a formatar_tamanho_em_kb_mb() do Python.
        /// </summary>
        public static string FormatarTamanho(string tamanhoBytesStr)
        {
            if (!long.TryParse(tamanhoBytesStr, out long tamanho))
                return "-";

            if (tamanho < 1024)
                return $"{tamanho} B";
            else if (tamanho < 1024 * 1024)
                return $"{tamanho / 1024.0:F1} KB";
            else
                return $"{tamanho / (1024.0 * 1024.0):F1} MB";
        }

        /// <summary>
        /// Remove acentos de uma string para normalização em pesquisas.
        /// Equivalente a remover_acentos() do Python (unicodedata.normalize NFD).
        /// </summary>
        public static string RemoverAcentos(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return "";

            string normalized = texto.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();

            foreach (char c in normalized)
            {
                var category = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
                if (category != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }

            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC).ToLower();
        }

        /// <summary>
        /// Abre a pasta no Windows Explorer com base no elemento <File> do XML.
        /// </summary>
        public static void AbrirPastaDoArquivo(XElement fileElem, string baseDir)
        {
            if (fileElem == null) return;
            string? filePathXml = fileElem.Element("Path")?.Value;
            if (string.IsNullOrEmpty(filePathXml)) return;

            string fullPathDir = Path.GetFullPath(Path.Combine(baseDir, filePathXml));
            if (Directory.Exists(fullPathDir))
            {
                try { Process.Start(new ProcessStartInfo() { FileName = fullPathDir, UseShellExecute = true }); }
                catch { }
            }
        }

        /// <summary>
        /// Abre o arquivo físico associado ao elemento <File> do XML.
        /// </summary>
        public static void AbrirNoSistema(XElement fileElem, string baseDir)
        {
            if (fileElem == null) return;
            string? fileName = fileElem.Element("Name")?.Value;
            string? filePathXml = fileElem.Element("Path")?.Value;
            
            if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(filePathXml)) return;

            string fullPathDir = Path.GetFullPath(Path.Combine(baseDir, filePathXml));
            string fullFile = Path.Combine(fullPathDir, fileName);

            if (File.Exists(fullFile))
            {
                try { Process.Start(new ProcessStartInfo() { FileName = fullFile, UseShellExecute = true }); }
                catch { }
            }
        }
    }
}
