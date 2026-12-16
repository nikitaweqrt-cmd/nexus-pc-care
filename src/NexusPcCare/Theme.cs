using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal static class Theme
    {
        public static readonly Color Background = ChatPalette.Window;
        public static readonly Color Sidebar = ChatPalette.Sidebar;
        public static readonly Color Card = ChatPalette.Surface;
        public static readonly Color CardAlt = ChatPalette.Bubble;
        public static readonly Color Cyan = ChatPalette.Accent;
        public static readonly Color Blue = ChatPalette.Metal;
        public static readonly Color Text = ChatPalette.Text;
        public static readonly Color Muted = ChatPalette.Muted;
        public static readonly Color Good = ChatPalette.Success;
        public static readonly Color Warning = ChatPalette.Warning;
        public static readonly Color Danger = ChatPalette.Error;

        public static void StyleButton(Button button, bool primary)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = primary ? Cyan : ChatPalette.Border;
            button.BackColor = primary ? ChatPalette.Surface : CardAlt;
            button.ForeColor = Text;
            button.Font = UiTypography.ButtonFont;
            button.Cursor = Cursors.Hand;
            button.Height = Math.Max(button.Height, 32);
        }

        public static Label MakeLabel(string text, float size, Color color, bool bold)
        {
            Label label = new Label();
            label.Text = text;
            label.ForeColor = color;
            label.Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
            label.AutoSize = true;
            return label;
        }
    }

    internal sealed class GlowPanel : Panel
    {
        public GlowPanel()
        {
            DoubleBuffered = true;
            BackColor = Theme.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Rectangle rect = ClientRectangle;
            if (rect.Width < 2 || rect.Height < 2) return;
            using (SolidBrush brush = new SolidBrush(Theme.Card))
                e.Graphics.FillRectangle(brush, rect);
            using (Pen pen = new Pen(ChatPalette.Border, 1F))
                e.Graphics.DrawRectangle(pen, 0, 0, rect.Width - 1, rect.Height - 1);
        }
    }

    internal sealed class ProgressRing : Control
    {
        private double progress;

        public ProgressRing()
        {
            Size = new Size(66, 66);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public double Progress
        {
            get { return progress; }
            set { progress = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(6, 6, Width - 12, Height - 12);
            using (Pen track = new Pen(ChatPalette.Border, 4F))
            using (Pen active = new Pen(Theme.Cyan, 4F))
            {
                track.StartCap = LineCap.Round;
                track.EndCap = LineCap.Round;
                active.StartCap = LineCap.Round;
                active.EndCap = LineCap.Round;
                e.Graphics.DrawArc(track, bounds, -90, 360);
                if (progress > 0.1) e.Graphics.DrawArc(active, bounds, -90, (float)(360 * progress / 100.0));
            }
        }
    }
}
