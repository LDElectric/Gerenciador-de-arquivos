// Program.cs — Ponto de entrada da aplicação.
// Equivalente ao bloco if __name__ == "__main__": do Python.

using GerenciadorArquivos.UI;

namespace GerenciadorArquivos;

static class Program
{
    [STAThread]
    static void Main()
    {
        // DPI Awareness nativo do .NET 8 WinForms (equivalente ao SetProcessDpiAwareness do Python)
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
