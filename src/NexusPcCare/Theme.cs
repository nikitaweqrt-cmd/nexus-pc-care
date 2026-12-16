using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(8, 15, 28);
        public static readonly Color Sidebar = Color.FromArgb(10, 20, 36);
        public static readonly Color Card = Color.FromArgb(17, 29, 49);
        public static readonly Color CardAlt = Color.FromArgb(21, 37, 60);
        public static readonly Color Cyan = Color.FromArgb(54, 218, 232);
        public static readonly Color Blue = Color.FromArgb(83, 143, 255);
        public static readonly Color Text = Color.FromArgb(238, 244, 252);
        public static readonly Color Muted = Color.FromArgb(151, 169, 193);
        public static readonly Color Good = Color.FromArgb(97, 220, 169);
        public static readonly Color Warning = Color.FromArgb(255, 197, 99);
        public static readonly Color Danger = Color.FromArgb(255, 116, 133);

        public static void StyleButton(Button button, bool primary)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = primary ? Cyan : Color.FromArgb(47, 68, 96);
            button.BackColor = primary ? Color.FromArgb(17, 62, 82) : CardAlt;
            button.ForeColor = Text;
            button.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.Height = Math.Max(button.Height, 38);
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
            using (LinearGradientBrush brush = new LinearGradientBrush(rect, Theme.CardAlt, Theme.Card, 15F))
                e.Graphics.FillRectangle(brush, rect);
            using (Pen pen = new Pen(Color.FromArgb(44, Theme.Cyan), 1F))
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
            using (Pen track = new Pen(Color.FromArgb(62, 94, 123), 6F))
            using (Pen active = new Pen(Theme.Cyan, 6F))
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
