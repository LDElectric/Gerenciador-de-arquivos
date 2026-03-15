using System;
using System.Drawing;
using System.Windows.Forms;

namespace GerenciadorArquivos.UI
{
    public class InstructionsDialog : Form
    {
        public InstructionsDialog()
        {
            Text = "Instrucoes de uso";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(760, 560);
            AppTheme.ApplyDialogChrome(this);

            var root = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(16, 16, 16, 10)
            };

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 82,
                BackColor = AppTheme.SurfaceMuted,
                Padding = new Padding(14, 10, 14, 10)
            };

            var title = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Text = "Guia rapido - principais funcoes",
                Font = AppTheme.UiFont(12f, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };

            var subtitle = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Passo a passo essencial para trabalhar com XML, arvore e pesquisa.",
                Font = AppTheme.UiFont(8.75f),
                ForeColor = AppTheme.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };

            header.Controls.Add(subtitle);
            header.Controls.Add(title);

            var content = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(0, 12, 0, 0)
            };

            var txt = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = AppTheme.Surface,
                ForeColor = AppTheme.TextPrimary,
                DetectUrls = false,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Font = AppTheme.UiFont(9.5f),
                Text =
                    "ESCANEAR\n" +
                    "Use Arquivo > Escanear Diretorio Atual para ler a pasta base e gerar/atualizar o XML com a estrutura atual do disco.\n\n" +
                    "SINCRONIZAR\n" +
                    "Use Arquivo > Sincronizar com Disco quando houver mudancas no Windows Explorer. O sistema compara e atualiza o XML sem perder metadados existentes.\n\n" +
                    "NOVO PROJETO\n" +
                    "Use Arquivo > Novo Projeto para iniciar uma estrutura do zero. Informe o nome do projeto e da pasta principal para criar o XML base.\n\n" +
                    "PASTAS E ARQUIVOS\n" +
                    "Na arvore da esquerda: botao direito para criar, renomear e remover pastas/documentos.\n" +
                    "Na aba Arquivos: selecione uma pasta para visualizar anexos e abrir o menu de acoes.\n\n" +
                    "DICA RAPIDA\n" +
                    "Use a aba Pesquisa para localizar conteudo em arquivos e navegar rapidamente para o item encontrado."
            };

            content.Controls.Add(txt);

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = AppTheme.SurfaceMuted,
                Padding = new Padding(0, 11, 12, 0)
            };

            var btnClose = new Button
            {
                Text = "Fechar",
                DialogResult = DialogResult.OK,
                Width = 110,
                Height = 34,
                Margin = new Padding(0)
            };
            AppTheme.StylePrimaryButton(btnClose);

            footer.Controls.Add(btnClose);

            root.Controls.Add(content);
            root.Controls.Add(header);

            Controls.Add(root);
            Controls.Add(footer);

            AcceptButton = btnClose;
            CancelButton = btnClose;
        }
    }
}