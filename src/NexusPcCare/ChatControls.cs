using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal static class ChatPalette
    {
        public static readonly Color Window = Color.FromArgb(19, 21, 20);
        public static readonly Color Sidebar = Color.FromArgb(15, 17, 16);
        public static readonly Color Surface = Color.FromArgb(29, 32, 30);
        public static readonly Color Bubble = Color.FromArgb(35, 38, 36);
        public static readonly Color Hover = Color.FromArgb(43, 47, 44);
        public static readonly Color Border = Color.FromArgb(55, 60, 56);
        public static readonly Color Text = Color.FromArgb(235, 237, 233);
        public static readonly Color Muted = Color.FromArgb(158, 164, 155);
        public static readonly Color Accent = Color.FromArgb(157, 195, 132);
    }

    internal static class ShapeDrawing
    {
        public static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Max(2, radius * 2);
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal class RoundedPanel : Panel
    {
        private Color fillColor = ChatPalette.Surface;
        private Color borderColor = ChatPalette.Border;
        private int radius = 16;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Padding = new Padding(16);
        }

        public Color FillColor { get { return fillColor; } set { fillColor = value; Invalidate(); } }
        public Color BorderColor { get { return borderColor; } set { borderColor = value; Invalidate(); } }
        public int CornerRadius { get { return radius; } set { radius = Math.Max(2, value); Invalidate(); } }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color background = Parent == null ? ChatPalette.Window : Parent.BackColor;
            RoundedPanel roundedParent = Parent as RoundedPanel;
            if (roundedParent != null) background = roundedParent.FillColor;
            e.Graphics.Clear(background);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = ShapeDrawing.RoundedRectangle(bounds, radius))
            using (SolidBrush fill = new SolidBrush(fillColor))
            using (Pen border = new Pen(borderColor, 1F))
            {
                e.Graphics.FillPath(fill, path);
                if (borderColor.A > 0) e.Graphics.DrawPath(border, path);
            }
            base.OnPaint(e);
        }
    }

    internal sealed class StatusPill : RoundedPanel
    {
        public StatusPill()
        {
            FillColor = ChatPalette.Bubble;
            BorderColor = ChatPalette.Border;
            CornerRadius = 15;
            ForeColor = ChatPalette.Text;
            Font = new Font("Segoe UI", 7.8F);
            Size = new Size(96, 32);
            TextAlign = ContentAlignment.MiddleCenter;
        }

        public ContentAlignment TextAlign { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            if (TextAlign == ContentAlignment.MiddleLeft) flags |= TextFormatFlags.Left;
            else flags |= TextFormatFlags.HorizontalCenter;
            TextRenderer.DrawText(e.Graphics, Text, Font, Rectangle.Inflate(ClientRectangle, -6, 0), ForeColor, flags);
        }
    }

    internal sealed class RoundedButton : Control
    {
        private bool hovering;
        private bool pressed;
        private int radius = 14;
        private Color borderColor = Color.Transparent;
        private Color fillColor;
        private Color accentColor;
        private bool primary;
        private bool useCyan;
        public Color FillColor { get { return fillColor; } set { fillColor = value; Invalidate(); } }
        public Color AccentColor { get { return accentColor; } set { accentColor = value; Invalidate(); } }
        public bool Primary { get { return primary; } set { primary = value; Invalidate(); } }
        public bool UseCyan { get { return useCyan; } set { useCyan = value; Invalidate(); } }
        public Color BorderColor { get { return borderColor; } set { borderColor = value; Invalidate(); } }
        public int CornerRadius { get { return radius; } set { radius = Math.Max(2, value); Invalidate(); } }

        public RoundedButton()
        {
            FillColor = ChatPalette.Bubble;
            AccentColor = ChatPalette.Accent;
            ForeColor = ChatPalette.Text;
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            TextAlign = ContentAlignment.MiddleCenter;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                pressed = true;
                Capture = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool click = pressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
            pressed = false;
            Capture = false;
            Invalidate();
            if (click && Enabled) OnClick(EventArgs.Empty);
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
            {
                pressed = true;
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            bool click = pressed && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space);
            pressed = false;
            Invalidate();
            if (click && Enabled) OnClick(EventArgs.Empty);
            base.OnKeyUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color background = Parent == null ? ChatPalette.Window : Parent.BackColor;
            RoundedPanel roundedParent = Parent as RoundedPanel;
            if (roundedParent != null) background = roundedParent.FillColor;
            e.Graphics.Clear(background);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Color resting = useCyan ? Color.FromArgb(17, 72, 82) : Color.FromArgb(41, 91, 72);
            Color hoverFill = useCyan ? Color.FromArgb(22, 96, 108) : Color.FromArgb(52, 111, 88);
            Color pressFill = useCyan ? Color.FromArgb(14, 58, 66) : Color.FromArgb(34, 77, 61);
            Color accent = useCyan ? Theme.Cyan : AccentColor;
            Color fill = Primary ? resting : FillColor;
            if (hovering) fill = Primary ? hoverFill : ChatPalette.Hover;
            if (pressed) fill = Primary ? pressFill : ChatPalette.Surface;
            if (!Enabled) fill = Color.FromArgb(39, 39, 39);
            using (GraphicsPath path = ShapeDrawing.RoundedRectangle(bounds, radius))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                e.Graphics.FillPath(brush, path);
                if (Primary) using (Pen pen = new Pen(Color.FromArgb(140, accent), 1F)) e.Graphics.DrawPath(pen, path);
                else if (borderColor.A > 0) using (Pen pen = new Pen(borderColor, 1F)) e.Graphics.DrawPath(pen, path);
            }
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (TextAlign == ContentAlignment.MiddleLeft) flags |= TextFormatFlags.Left;
            else flags |= TextFormatFlags.HorizontalCenter;
            Rectangle textBounds = Rectangle.Inflate(bounds, -10, 0);
            if (TextAlign == ContentAlignment.MiddleLeft) textBounds = new Rectangle(bounds.Left + Padding.Left, bounds.Top, bounds.Width - Padding.Horizontal, bounds.Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, textBounds, Enabled ? ForeColor : ChatPalette.Muted, flags);
            if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -3, -3));
            base.OnPaint(e);
        }

        public ContentAlignment TextAlign { get; set; }
    }
}
