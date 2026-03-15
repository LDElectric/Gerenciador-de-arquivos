using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GerenciadorArquivos.UI
{
    internal static class AppTheme
    {
        public static readonly Color WindowBackground = Color.FromArgb(244, 247, 244);
        public static readonly Color Surface = Color.White;
        public static readonly Color SurfaceMuted = Color.FromArgb(236, 242, 238);
        public static readonly Color SurfaceStrong = Color.FromArgb(225, 233, 228);
        public static readonly Color Accent = Color.FromArgb(33, 110, 82);
        public static readonly Color AccentDark = Color.FromArgb(24, 82, 61);
        public static readonly Color AccentSoft = Color.FromArgb(221, 236, 228);
        public static readonly Color Border = Color.FromArgb(208, 216, 211);
        public static readonly Color Divider = Color.FromArgb(220, 226, 222);
        public static readonly Color TextPrimary = Color.FromArgb(26, 32, 38);
        public static readonly Color TextSecondary = Color.FromArgb(92, 104, 113);
        public static readonly Color TextMuted = Color.FromArgb(126, 136, 145);
        public static readonly Color Success = Color.FromArgb(37, 132, 90);
        public static readonly Color Danger = Color.FromArgb(187, 74, 66);
        public static readonly Color Info = Color.FromArgb(38, 102, 168);
        public static readonly Color Warning = Color.FromArgb(184, 116, 32);
        public static readonly Color FooterBackground = Color.FromArgb(31, 40, 36);
        public static readonly Color FooterText = Color.FromArgb(220, 226, 222);
        public static readonly Color FooterMuted = Color.FromArgb(148, 160, 153);
        public static readonly Color MenuBackground = Color.FromArgb(31, 40, 36);
        public static readonly Color MenuHover = Color.FromArgb(48, 92, 73);
        public static readonly Color MenuBorder = Color.FromArgb(64, 79, 72);
        public static readonly Color TabActive = Color.FromArgb(255, 255, 255);
        public static readonly Color TabInactive = Color.FromArgb(232, 239, 235);
        public static readonly Color FolderBase = Color.FromArgb(214, 168, 78);
        public static readonly Color FolderTop = Color.FromArgb(232, 192, 108);
        public static readonly Color FolderShade = Color.FromArgb(176, 131, 53);

        public static Font UiFont(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Segoe UI", size, style);
        }

        public static void ApplyDialogChrome(Form form)
        {
            form.BackColor = WindowBackground;
            form.ForeColor = TextPrimary;
            form.Font = UiFont(9.25f);
            form.AutoScaleMode = AutoScaleMode.Dpi;
        }

        public static void StylePrimaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Accent;
            button.ForeColor = Color.White;
            button.Font = UiFont(9.75f, FontStyle.Bold);
            button.FlatAppearance.BorderSize = 0;
            button.UseVisualStyleBackColor = false;
        }

        public static void StyleSecondaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Surface;
            button.ForeColor = TextPrimary;
            button.Font = UiFont(9.75f);
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Border;
            button.UseVisualStyleBackColor = false;
        }

        public static void StyleTertiaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = SurfaceMuted;
            button.ForeColor = TextPrimary;
            button.Font = UiFont(9.5f, FontStyle.Bold);
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Border;
            button.UseVisualStyleBackColor = false;
        }

        public static void StyleTextBox(TextBox textBox, bool readOnly = false)
        {
            textBox.BorderStyle = BorderStyle.FixedSingle;
            textBox.BackColor = readOnly ? SurfaceMuted : Surface;
            textBox.ForeColor = TextPrimary;
            textBox.Font = UiFont(10f);
        }

        public static void StyleComboBox(ComboBox comboBox)
        {
            comboBox.BackColor = Surface;
            comboBox.ForeColor = TextPrimary;
            comboBox.Font = UiFont(10f);
            comboBox.FlatStyle = FlatStyle.Flat;
        }

        public static void StyleLabel(Label label, bool strong = false)
        {
            label.ForeColor = TextPrimary;
            label.Font = UiFont(strong ? 9.5f : 9.25f, strong ? FontStyle.Bold : FontStyle.Regular);
        }

        public static void StyleMutedLabel(Label label)
        {
            label.ForeColor = TextSecondary;
            label.Font = UiFont(8.75f);
        }

        public static void StyleInfoLabel(Label label)
        {
            label.ForeColor = Info;
            label.Font = UiFont(8.75f, FontStyle.Bold);
        }

        public static void StyleTreeView(TreeView treeView)
        {
            treeView.BackColor = Surface;
            treeView.ForeColor = TextPrimary;
            treeView.BorderStyle = BorderStyle.None;
            treeView.Font = UiFont(9.25f);
            treeView.HideSelection = false;
        }

        public static void StyleListView(ListView listView)
        {
            listView.BackColor = Surface;
            listView.ForeColor = TextPrimary;
            listView.BorderStyle = BorderStyle.None;
            listView.Font = UiFont(9.25f);
        }

        public static void StyleMenuStrip(MenuStrip menuStrip)
        {
            menuStrip.BackColor = MenuBackground;
            menuStrip.ForeColor = Color.White;
            menuStrip.RenderMode = ToolStripRenderMode.Professional;
            menuStrip.Renderer = CreateMenuRenderer();
        }

        public static ContextMenuStrip CreateContextMenu()
        {
            return new ContextMenuStrip
            {
                BackColor = MenuBackground,
                ForeColor = Color.White,
                ShowImageMargin = false,
                Renderer = CreateMenuRenderer()
            };
        }

        public static ToolStripProfessionalRenderer CreateMenuRenderer()
        {
            return new ModernToolStripRenderer(MenuBackground, MenuHover, MenuBorder);
        }

        public static Bitmap CreateFolderIcon(int size, bool open = false)
        {
            var bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            int bodyY = open ? size / 2 : size * 7 / 16;
            int bodyH = open ? size * 5 / 16 : size * 6 / 16;
            int tabW = size * 7 / 16;
            int tabH = size * 4 / 16;
            int bodyX = 1;
            int bodyW = size - 2;

            using var bodyBrush = new SolidBrush(FolderBase);
            using var topBrush = new SolidBrush(FolderTop);
            using var shadeBrush = new SolidBrush(FolderShade);
            using var pen = new Pen(FolderShade);

            if (open)
            {
                g.FillPolygon(topBrush, new[]
                {
                    new Point(2, bodyY - 3),
                    new Point(size / 3, bodyY - 3),
                    new Point(size / 2, bodyY - 6),
                    new Point(size - 2, bodyY - 6),
                    new Point(size - 4, bodyY),
                    new Point(1, bodyY)
                });
                g.FillRectangle(bodyBrush, bodyX, bodyY, bodyW, bodyH);
                g.FillRectangle(shadeBrush, bodyX, bodyY + bodyH - 3, bodyW, 3);
                g.DrawRectangle(pen, bodyX, bodyY, bodyW - 1, bodyH - 1);
            }
            else
            {
                g.FillRectangle(topBrush, 2, size * 4 / 16, tabW, tabH);
                g.FillRectangle(bodyBrush, bodyX, bodyY, bodyW, bodyH);
                g.FillRectangle(shadeBrush, bodyX, bodyY + bodyH - 3, bodyW, 3);
                g.DrawRectangle(pen, bodyX, bodyY, bodyW - 1, bodyH - 1);
            }

            return bmp;
        }

        public static Bitmap CreateDocumentIcon(int size)
        {
            var bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            int margin = size / 8;
            var rect = new Rectangle(margin, 1, size - (margin * 2), size - 3);
            var fold = size / 4;

            using var paperBrush = new SolidBrush(Color.White);
            using var foldBrush = new SolidBrush(SurfaceStrong);
            using var lineBrush = new SolidBrush(AccentSoft);
            using var pen = new Pen(Border);
            using var accentPen = new Pen(Accent, 1.6f);

            g.FillRectangle(paperBrush, rect);
            g.DrawRectangle(pen, rect);
            g.FillPolygon(foldBrush, new[]
            {
                new Point(rect.Right - fold, rect.Top),
                new Point(rect.Right, rect.Top),
                new Point(rect.Right, rect.Top + fold)
            });
            g.DrawLine(pen, rect.Right - fold, rect.Top, rect.Right - fold, rect.Top + fold);
            g.DrawLine(pen, rect.Right - fold, rect.Top + fold, rect.Right, rect.Top + fold);

            int lineX = rect.X + 3;
            int lineW = rect.Width - 6;
            g.DrawLine(accentPen, lineX, rect.Y + 6, lineX + lineW - 5, rect.Y + 6);
            g.FillRectangle(lineBrush, lineX, rect.Y + 10, lineW, 2);
            g.FillRectangle(lineBrush, lineX, rect.Y + 14, lineW - 4, 2);
            g.FillRectangle(lineBrush, lineX, rect.Y + 18, lineW - 8, 2);

            return bmp;
        }

        private sealed class ModernToolStripRenderer : ToolStripProfessionalRenderer
        {
            private readonly Color _background;
            private readonly Color _hover;
            private readonly Color _border;

            public ModernToolStripRenderer(Color background, Color hover, Color border)
                : base(new ModernColorTable(background, hover, border))
            {
                _background = background;
                _hover = hover;
                _border = border;
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                Rectangle rect = new Rectangle(Point.Empty, e.Item.Size);
                bool selected = e.Item.Selected && e.Item.Enabled;

                using var brush = new SolidBrush(selected ? _hover : _background);
                e.Graphics.FillRectangle(brush, rect);

                if (selected)
                {
                    using var pen = new Pen(_border);
                    e.Graphics.DrawRectangle(pen, 0, 0, e.Item.Width - 1, e.Item.Height - 1);
                }
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? Color.White : Color.FromArgb(155, 165, 160);
                base.OnRenderItemText(e);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                using var pen = new Pen(_border);
                int y = e.Item.ContentRectangle.Top + 3;
                e.Graphics.DrawLine(pen, 6, y, e.Item.Width - 6, y);
            }
        }

        private sealed class ModernColorTable : ProfessionalColorTable
        {
            private readonly Color _background;
            private readonly Color _hover;
            private readonly Color _border;

            public ModernColorTable(Color background, Color hover, Color border)
            {
                _background = background;
                _hover = hover;
                _border = border;
            }

            public override Color MenuBorder => _border;
            public override Color MenuItemBorder => _hover;
            public override Color MenuItemSelected => _hover;
            public override Color MenuItemSelectedGradientBegin => _hover;
            public override Color MenuItemSelectedGradientEnd => _hover;
            public override Color MenuItemPressedGradientBegin => _background;
            public override Color MenuItemPressedGradientMiddle => _background;
            public override Color MenuItemPressedGradientEnd => _background;
            public override Color ToolStripDropDownBackground => _background;
            public override Color ImageMarginGradientBegin => _background;
            public override Color ImageMarginGradientMiddle => _background;
            public override Color ImageMarginGradientEnd => _background;
        }
    }
}