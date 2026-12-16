using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal static class ChatPalette
    {
        public static readonly Color Window = Color.FromArgb(20, 18, 26);
        public static readonly Color Sidebar = Color.FromArgb(16, 14, 21);
        public static readonly Color Surface = Color.FromArgb(29, 26, 37);
        public static readonly Color Bubble = Color.FromArgb(36, 32, 45);
        public static readonly Color Hover = Color.FromArgb(47, 41, 58);
        public static readonly Color Border = Color.FromArgb(53, 47, 65);
        public static readonly Color Text = Color.FromArgb(241, 237, 248);
        public static readonly Color Muted = Color.FromArgb(164, 157, 178);
        public static readonly Color Accent = Color.FromArgb(183, 145, 255);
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

    internal sealed class BrandMark : Control
    {
        public BrandMark()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(2, 2, Width - 5, Height - 5);
            using (GraphicsPath path = ShapeDrawing.RoundedRectangle(bounds, Math.Max(4, Width / 4)))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(42, 33, 60)))
            using (Pen border = new Pen(Color.FromArgb(112, ChatPalette.Accent), 1.2F))
            using (Pen mark = new Pen(ChatPalette.Accent, Math.Max(1.7F, Width / 12F)))
            {
                mark.StartCap = LineCap.Round;
                mark.EndCap = LineCap.Round;
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
                e.Graphics.DrawLines(mark, new Point[]
                {
                    new Point(Width * 29 / 100, Height * 69 / 100),
                    new Point(Width * 29 / 100, Height * 31 / 100),
                    new Point(Width * 70 / 100, Height * 69 / 100),
                    new Point(Width * 70 / 100, Height * 31 / 100)
                });
            }
        }
    }

    internal sealed class OrbitGraphic : Control
    {
        private double progress = 1.0;

        public OrbitGraphic()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public double Progress
        {
            get { return progress; }
            set { progress = Math.Max(0.0, Math.Min(1.0, value)); Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int outerX = Scale(18) + (int)(Scale(18) * (1.0 - progress));
            int outerY = Scale(8) + (int)(Scale(8) * (1.0 - progress));
            int innerX = Scale(30) + (int)(Scale(10) * (1.0 - progress));
            int innerY = Scale(17) + (int)(Scale(8) * (1.0 - progress));
            int alpha = (int)(20 + 35 * progress);
            Rectangle orbit = new Rectangle(outerX, outerY, Math.Max(1, Width - outerX * 2), Math.Max(1, Height - outerY * 2));
            using (Pen faint = new Pen(Color.FromArgb(alpha, ChatPalette.Accent), 1F))
            using (Pen near = new Pen(Color.FromArgb((int)(30 + 55 * progress), ChatPalette.Accent), 1.2F))
            using (SolidBrush glow = new SolidBrush(Color.FromArgb((int)(12 + 16 * progress), ChatPalette.Accent)))
            using (SolidBrush star = new SolidBrush(Color.FromArgb((int)(100 + 155 * progress), ChatPalette.Accent)))
            {
                e.Graphics.DrawEllipse(faint, orbit);
                Rectangle secondOrbit = new Rectangle(innerX, innerY, Math.Max(1, Width - innerX * 2), Math.Max(1, Height - innerY * 2));
                e.Graphics.DrawEllipse(near, secondOrbit);
                Rectangle center = new Rectangle((Width - Scale(48)) / 2, (Height - Scale(48)) / 2, Scale(48), Scale(48));
                e.Graphics.FillEllipse(glow, Rectangle.Inflate(center, Scale(9), Scale(9)));
                using (GraphicsPath path = ShapeDrawing.RoundedRectangle(center, Scale(12)))
                using (SolidBrush tile = new SolidBrush(Color.FromArgb(43, 34, 62)))
                using (Pen edge = new Pen(Color.FromArgb(110, ChatPalette.Accent), 1F))
                using (Pen mark = new Pen(ChatPalette.Accent, Scale(2)))
                {
                    mark.StartCap = LineCap.Round;
                    mark.EndCap = LineCap.Round;
                    e.Graphics.FillPath(tile, path);
                    e.Graphics.DrawPath(edge, path);
                    e.Graphics.DrawLines(mark, new Point[]
                    {
                        new Point(center.Left + Scale(15), center.Top + Scale(33)),
                        new Point(center.Left + Scale(15), center.Top + Scale(15)),
                        new Point(center.Left + Scale(33), center.Top + Scale(33)),
                        new Point(center.Left + Scale(33), center.Top + Scale(15))
                    });
                }
                e.Graphics.FillEllipse(star, Scale(6), Scale(54), Scale(4), Scale(4));
                e.Graphics.FillEllipse(star, Width - Scale(11), Scale(31), Scale(4), Scale(4));
                e.Graphics.FillEllipse(glow, Width / 2 - Scale(3), Scale(2), Scale(6), Scale(6));
            }
        }

        private int Scale(int value)
        {
            return (int)(value * DeviceDpi / 96.0);
        }
    }

    internal sealed class QuickCheckCard : Control
    {
        private string title = "";
        private string description = "";
        private string icon = "";
        private Color iconBackground = ChatPalette.Surface;
        private Color iconForeground = ChatPalette.Accent;
        private bool hovering;
        private bool pressed;

        public QuickCheckCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        public string Title { get { return title; } set { title = value ?? ""; AccessibleName = title; Invalidate(); } }
        public string Description { get { return description; } set { description = value ?? ""; Invalidate(); } }
        public string Icon { get { return icon; } set { icon = value ?? ""; Invalidate(); } }
        public Color IconBackground { get { return iconBackground; } set { iconBackground = value; Invalidate(); } }
        public Color IconForeground { get { return iconForeground; } set { iconForeground = value; Invalidate(); } }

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

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent == null ? ChatPalette.Window : Parent.BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = pressed ? Color.FromArgb(51, 43, 65) : hovering ? Color.FromArgb(39, 34, 49) : ChatPalette.Surface;
            Color border = hovering ? Color.FromArgb(103, 79, 143) : ChatPalette.Border;
            using (GraphicsPath path = ShapeDrawing.RoundedRectangle(bounds, Scale(10)))
            using (SolidBrush background = new SolidBrush(fill))
            using (Pen outline = new Pen(border, 1F))
            using (GraphicsPath iconPath = ShapeDrawing.RoundedRectangle(new Rectangle(Scale(13), Scale(16), Scale(42), Scale(42)), Scale(10)))
            using (SolidBrush iconTile = new SolidBrush(iconBackground))
            using (SolidBrush iconBrush = new SolidBrush(iconForeground))
            {
                e.Graphics.FillPath(background, path);
                e.Graphics.DrawPath(outline, path);
                e.Graphics.FillPath(iconTile, iconPath);
                using (Font iconFont = new Font("Segoe UI Symbol", 17F, FontStyle.Regular))
                    TextRenderer.DrawText(e.Graphics, icon, iconFont, new Rectangle(Scale(13), Scale(16), Scale(42), Scale(42)), iconBrush.Color,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            using (Font titleFont = new Font("Segoe UI Semibold", 9.3F, FontStyle.Bold))
            using (Font descriptionFont = new Font("Segoe UI", 8.3F))
            using (Font arrowFont = new Font("Segoe UI", 18F))
            {
                TextRenderer.DrawText(e.Graphics, title, titleFont,
                    new Rectangle(Scale(68), Scale(15), Width - Scale(103), Scale(22)), ChatPalette.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, description, descriptionFont,
                    new Rectangle(Scale(68), Scale(38), Width - Scale(103), Scale(20)), ChatPalette.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, "›", arrowFont,
                    new Rectangle(Width - Scale(32), 0, Scale(22), Height), hovering ? ChatPalette.Accent : ChatPalette.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -4, -4));
        }

        private int Scale(int value)
        {
            return (int)(value * DeviceDpi / 96.0);
        }
    }

    internal sealed class StatusPill : RoundedPanel
    {
        private string icon = "";

        public StatusPill()
        {
            FillColor = ChatPalette.Bubble;
            BorderColor = ChatPalette.Border;
            CornerRadius = 15;
            ForeColor = ChatPalette.Text;
            Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            Size = new Size(96, 32);
            TextAlign = ContentAlignment.MiddleLeft;
        }

        public string Icon { get { return icon; } set { icon = value ?? ""; Invalidate(); } }
        public ContentAlignment TextAlign { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (String.IsNullOrEmpty(icon))
            {
                if (TextAlign == ContentAlignment.MiddleLeft) flags |= TextFormatFlags.Left;
                else flags |= TextFormatFlags.HorizontalCenter;
                TextRenderer.DrawText(e.Graphics, Text, Font, Rectangle.Inflate(ClientRectangle, -6, 0), ForeColor, flags);
                return;
            }

            using (Font iconFont = new Font("Segoe UI Symbol", 12F, FontStyle.Regular))
                TextRenderer.DrawText(e.Graphics, icon, iconFont, new Rectangle(Scale(14), 0, Scale(24), Height), ChatPalette.Accent, flags | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(Scale(42), 0, Width - Scale(50), Height), ForeColor, flags | TextFormatFlags.Left);
        }

        private int Scale(int value)
        {
            return (int)(value * DeviceDpi / 96.0);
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
        private string iconGlyph = "";
        private bool iconAboveText;
        public Color FillColor { get { return fillColor; } set { fillColor = value; Invalidate(); } }
        public Color AccentColor { get { return accentColor; } set { accentColor = value; Invalidate(); } }
        public bool Primary { get { return primary; } set { primary = value; Invalidate(); } }
        public bool UseCyan { get { return useCyan; } set { useCyan = value; Invalidate(); } }
        public Color BorderColor { get { return borderColor; } set { borderColor = value; Invalidate(); } }
        public int CornerRadius { get { return radius; } set { radius = Math.Max(2, value); Invalidate(); } }
        public string IconGlyph { get { return iconGlyph; } set { iconGlyph = value ?? ""; Invalidate(); } }
        public bool IconAboveText { get { return iconAboveText; } set { iconAboveText = value; Invalidate(); } }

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
            Color resting = useCyan ? Color.FromArgb(69, 54, 95) : Color.FromArgb(101, 72, 153);
            Color hoverFill = useCyan ? Color.FromArgb(87, 67, 117) : Color.FromArgb(122, 88, 184);
            Color pressFill = useCyan ? Color.FromArgb(54, 42, 75) : Color.FromArgb(81, 57, 123);
            Color accent = ChatPalette.Accent;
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
            if (iconAboveText && !String.IsNullOrEmpty(iconGlyph))
            {
                using (Font iconFont = new Font("Segoe UI Symbol", 22F, FontStyle.Regular))
                {
                    TextRenderer.DrawText(e.Graphics, iconGlyph, iconFont, new Rectangle(0, Scale(5), Width, Scale(38)), Enabled ? AccentColor : ChatPalette.Muted, flags | TextFormatFlags.HorizontalCenter);
                    TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, Scale(49), Width, Math.Max(Scale(18), Height - Scale(53))), Enabled ? ForeColor : ChatPalette.Muted, flags | TextFormatFlags.HorizontalCenter);
                }
            }
            else if (String.IsNullOrEmpty(iconGlyph))
                TextRenderer.DrawText(e.Graphics, Text, Font, textBounds, Enabled ? ForeColor : ChatPalette.Muted, flags);
            else
            {
                using (Font iconFont = new Font("Segoe UI Symbol", Font.Size + 1F, FontStyle.Regular))
                {
                    Size iconSize = TextRenderer.MeasureText(iconGlyph, iconFont, Size.Empty, TextFormatFlags.NoPadding);
                    Size textSize = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
                    int gap = 8;
                    int totalWidth = iconSize.Width + gap + textSize.Width;
                    int left = Math.Max(Scale(12), (Width - totalWidth) / 2);
                    Rectangle iconBounds = new Rectangle(left, 0, iconSize.Width, Height);
                    Rectangle labelBounds = new Rectangle(left + iconSize.Width + gap, 0, Math.Max(Scale(40), Width - left - iconSize.Width - gap - Scale(10)), Height);
                    TextRenderer.DrawText(e.Graphics, iconGlyph, iconFont, iconBounds, Enabled ? AccentColor : ChatPalette.Muted, flags | TextFormatFlags.HorizontalCenter);
                    TextRenderer.DrawText(e.Graphics, Text, Font, labelBounds, Enabled ? ForeColor : ChatPalette.Muted, flags | TextFormatFlags.Left);
                }
            }
            if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -3, -3));
            base.OnPaint(e);
        }

        public ContentAlignment TextAlign { get; set; }

        private int Scale(int value)
        {
            return (int)(value * DeviceDpi / 96.0);
        }
    }

    internal sealed class CheckmarkIcon : Control
    {
        public CheckmarkIcon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle circle = new Rectangle(2, 2, Width - 5, Height - 5);
            using (Pen pen = new Pen(ChatPalette.Accent, Math.Max(1.5F, Width / 17F)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                e.Graphics.DrawEllipse(pen, circle);
                e.Graphics.DrawLines(pen, new Point[]
                {
                    new Point(Width / 4, Height / 2),
                    new Point(Width * 2 / 5, Height * 2 / 3),
                    new Point(Width * 3 / 4, Height / 3)
                });
            }
        }
    }

    internal sealed class PixelNikoIcon : Control
    {
        public PixelNikoIcon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            float scale = Math.Min(Width / 64F, Height / 72F);
            int offsetX = (int)((Width - 64 * scale) / 2);
            int offsetY = (int)((Height - 72 * scale) / 2);
            e.Graphics.SmoothingMode = SmoothingMode.None;

            using (SolidBrush outline = new SolidBrush(Color.FromArgb(5, 7, 7)))
            using (SolidBrush shell = new SolidBrush(Color.FromArgb(37, 42, 39)))
            using (SolidBrush metal = new SolidBrush(Color.FromArgb(82, 91, 83)))
            using (SolidBrush highlight = new SolidBrush(ChatPalette.Accent))
            using (SolidBrush eye = new SolidBrush(Color.FromArgb(218, 255, 170)))
            {
                Block(e.Graphics, outline, offsetX, offsetY, scale, 31, 7, 3, 10);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 28, 2, 8, 5);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 30, 0, 4, 3);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 49, 9, 3, 2);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 53, 5, 2, 3);

                Block(e.Graphics, outline, offsetX, offsetY, scale, 14, 19, 36, 31);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 10, 24, 4, 20);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 50, 24, 4, 20);
                Block(e.Graphics, shell, offsetX, offsetY, scale, 18, 22, 28, 25);
                Block(e.Graphics, metal, offsetX, offsetY, scale, 21, 25, 22, 18);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 24, 27, 16, 14);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 26, 29, 3, 9);
                Block(e.Graphics, eye, offsetX, offsetY, scale, 27, 30, 1, 5);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 36, 29, 3, 9);
                Block(e.Graphics, eye, offsetX, offsetY, scale, 37, 30, 1, 5);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 28, 43, 3, 2);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 34, 43, 3, 2);

                Block(e.Graphics, outline, offsetX, offsetY, scale, 21, 51, 22, 13);
                Block(e.Graphics, shell, offsetX, offsetY, scale, 24, 52, 16, 8);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 28, 55, 3, 3);
                Block(e.Graphics, highlight, offsetX, offsetY, scale, 34, 55, 3, 3);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 17, 61, 11, 8);
                Block(e.Graphics, outline, offsetX, offsetY, scale, 36, 61, 11, 8);
                Block(e.Graphics, metal, offsetX, offsetY, scale, 20, 62, 6, 3);
                Block(e.Graphics, metal, offsetX, offsetY, scale, 38, 62, 6, 3);
                Block(e.Graphics, shell, offsetX, offsetY, scale, 7, 31, 5, 10);
                Block(e.Graphics, shell, offsetX, offsetY, scale, 52, 31, 5, 10);
            }
        }

        private static void Block(Graphics graphics, Brush brush, int offsetX, int offsetY, float scale, int x, int y, int width, int height)
        {
            graphics.FillRectangle(brush, offsetX + x * scale, offsetY + y * scale, width * scale, height * scale);
        }
    }

    internal sealed class MiniTrendLine : Control
    {
        private readonly List<float> values = new List<float>();

        public MiniTrendLine()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void AddSample(float value)
        {
            values.Add(Math.Max(0, Math.Min(100, value)));
            if (values.Count > 30) values.RemoveAt(0);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 2 || Height < 2) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (values.Count < 2)
            {
                using (Pen idle = new Pen(Color.FromArgb(110, ChatPalette.Accent), 1.4F))
                    e.Graphics.DrawLine(idle, 0, Height / 2, Width, Height / 2);
                return;
            }

            PointF[] points = new PointF[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                float x = (float)i * (Width - 1) / Math.Max(1, values.Count - 1);
                float y = Height - 1 - values[i] * (Height - 2) / 100F;
                points[i] = new PointF(x, y);
            }
            using (Pen line = new Pen(ChatPalette.Accent, 1.5F))
            {
                line.StartCap = LineCap.Round;
                line.EndCap = LineCap.Round;
                line.LineJoin = LineJoin.Round;
                e.Graphics.DrawLines(line, points);
            }
        }
    }
}
