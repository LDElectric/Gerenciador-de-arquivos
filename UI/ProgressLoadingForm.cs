// ProgressLoadingForm.cs
// Janela modal de loading exibida durante operações longas (scan, importação).
// Equivalente ao Toplevel + ttk.Progressbar do Python (ui_components.py).

using System;
using System.Drawing;
using System.Windows.Forms;

namespace GerenciadorArquivos.UI
{
    public class ProgressLoadingForm : Form
    {
        private readonly Label _lblMessage;
        private readonly ProgressBar _progressBar;
        private readonly Label _lblSubMessage;

        public ProgressLoadingForm(string titulo = "Processando...")
        {
            // Janela sem borda, centralizada, modal
            this.Text = titulo;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Size = new Size(400, 160);
            this.ControlBox = false;
            AppTheme.ApplyDialogChrome(this);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Surface,
                Padding = new Padding(20),
                RowCount = 3,
                ColumnCount = 1
            };

            _lblMessage = new Label
            {
                Text = titulo,
                Font = AppTheme.UiFont(10f, FontStyle.Bold),
                ForeColor = AppTheme.TextPrimary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Fill,
                Style = ProgressBarStyle.Marquee, // Animação infinita
                MarqueeAnimationSpeed = 30,
                Height = 22
            };

            _lblSubMessage = new Label
            {
                Text = "Aguarde...",
                ForeColor = AppTheme.TextSecondary,
                Font = AppTheme.UiFont(9f),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            layout.Controls.Add(_lblMessage);
            layout.Controls.Add(_progressBar);
            layout.Controls.Add(_lblSubMessage);
            this.Controls.Add(layout);
        }

        /// <summary>
        /// Atualiza a mensagem exibida na janela de loading (thread-safe).
        /// </summary>
        public void AtualizarMensagem(string mensagem)
        {
            if (this.InvokeRequired)
                this.Invoke(() => _lblSubMessage.Text = mensagem);
            else
                _lblSubMessage.Text = mensagem;
        }

        /// <summary>
        /// Alterna para barra de progresso determinada (com percentual).
        /// </summary>
        public void AtualizarProgresso(int percent)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(() => AtualizarProgresso(percent));
                return;
            }
            _progressBar.Style = ProgressBarStyle.Continuous;
            _progressBar.Value = Math.Clamp(percent, 0, 100);
        }
    }
}
