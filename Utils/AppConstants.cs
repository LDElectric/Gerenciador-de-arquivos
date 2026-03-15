// AppConstants.cs
// Espelho do constants.py — Mantém caminhos globais, versão e dados de ícones base64.

using System;
using System.IO;
using System.Xml.Linq;

namespace GerenciadorArquivos.Utils
{
    public static class AppConstants
    {
        // --- Versão do aplicativo ---
        public const string VERSION = "3.7";

        // --- Diretório base: onde o .xml reside ou onde o script roda ---
        public static string BASE_DIR { get; set; } =
            AppContext.BaseDirectory;

        // --- Caminho do XML (detectado automaticamente ao iniciar) ---
        // Será atribuído por XmlManager.DetectarXmlProjeto()
        public static string? XML_FILE { get; set; } = null;

        // --- Ícones codificados em Base64 ---
        // Equivalente ao dicionário ICONES_BASE64 do Python
        public static class Icones
        {
            public const string Doc =
                "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAIAAACQkWg2AAABOklEQVR4nI2RMUoDURCGZ92ITR" +
                "BZsNhGCFgoQSRHyDH2AikkYu8BcgpTJM021lbeYYsUqxY2aSJa583uzPzP4sGyhk3wr/6ZNx/" +
                "/DC/y3hNRlmW0R3met8te42azWfvh8331tMjH43GWZW2m1x4aDAaN7/f75y+vk8kk5DfMH6Ct" +
                "JEniOC6KIjCj0agoikNAHMdpmi6Xy/l8XpZl90o7up9Of76/PsrV5UW6yJ9D8+gAcNyLkrPT" +
                "4fXV7c2wIyGKosZ77612puzNnZzE4E0HED6EiLyH1g7KJhWhgnA7dvcGwEwY4kwqKEOZbEtW" +
                "dQNmCmUImzCUUTtTJmWyuhtA2ETZhCEMbRaTPQniTCuIgzLEQTiUexMszCmjZmiAGeIIXTds" +
                "1m+bNUG3XpwXB3XBeHEE6wDuHh7pH/oFfPjnIfRf5OAAAAAASUVORK5CYII=";

            public const string Pasta =
                "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQBAMAAADt3eJSAAAAMFBMVEUAAACAAAAAgACAgAAAAICA" +
                "AIAAgIDAwMCAgID/AAAA/wD//wAAAP//AP8A//////9PEyZJAAAAQklEQVR4nGP4DwUM/zs6+sGM" +
                "H9XVFWBG+/bt2zs6Ov4zgMX//+Bn6N8OAjuAjGoQqCBRpAMC+Bk+MIABPwPCdigAANCuU5pF7Dn7AAAAAElFTkSuQCC=";

            public const string PastaAberta =
                "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQBAMAAADt3eJSAAAAMFBMVEUAAACAAAAAgACAgAAAAICA" +
                "AIAAgIDAwMCAgID/AAAA/wD//wAAAP//AP8A//////9PEyZJAAAAVklEQVR4nEWNsQ6AQAhDu+nn" +
                "ujPISOJwn3N+lpskDhW4M74wNE1LwQnoZkM05hF+9x5mgz8iO6nlBAorDkUG6UsISdYvo1otkU3j" +
                "YTonwFELcWHwr09eD8FbfehUbLMAAAAASUVORK5CYII=";
        }
    }
}
