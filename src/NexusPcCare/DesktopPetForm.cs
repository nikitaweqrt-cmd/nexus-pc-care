using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal static class PetArtwork
    {
        public static Image LoadOpenFrame() { return Load("NexusPcCare.Assets.nexus-companion-open.png"); }
        public static Image LoadBlinkFrame() { return Load("NexusPcCare.Assets.nexus-companion-blink.png"); }

        private static Image Load(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (stream == null) throw new InvalidOperationException("The desktop companion artwork is missing from this build.");
                using (Image source = Image.FromStream(stream)) return new Bitmap(source);
            }
        }
    }

    internal sealed class DesktopPetForm : Form
    {
        private const int WindowExLayered = 0x00080000;
        private const int UpdateAlpha = 0x00000002;
        private const byte AlphaPerPixel = 0x01;
        private readonly Image openFrame;
        private readonly Image blinkFrame;
        private readonly Timer animation = new Timer();
        private readonly Random random = new Random();
        private readonly Action openNexus;
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly string[] tips = new string[]
        {
            "Quick Check scans first. Nothing is cleaned without your choice.",
            "Review large files in Explorer before deciding what to remove.",
            "Startup apps can be restored from the Startup apps page.",
            "Open Task Manager for more detail about running apps."
        };
        private bool dragging;
        private Point dragOffset;
        private int frameNumber;
        private int blinkUntil;
        private int nextBlink;
        private string bubbleText;
        private DateTime bubbleExpires;

        public DesktopPetForm(Action openNexus)
        {
            this.openNexus = openNexus;
            openFrame = PetArtwork.LoadOpenFrame();
            blinkFrame = PetArtwork.LoadBlinkFrame();
            Text = "Niko desktop companion";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(250, 280);
            BackColor = Color.Black;
            DoubleBuffered = true;

            menu.Items.Add("Open Nexus PC Care", null, delegate { if (this.openNexus != null) this.openNexus(); });
            menu.Items.Add("Tell me a PC tip", null, delegate { ShowTip(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Hide Niko", null, delegate { Hide(); });
            ContextMenuStrip = menu;

            animation.Interval = 80;
            animation.Tick += delegate
            {
                frameNumber++;
                if (frameNumber >= nextBlink)
                {
                    blinkUntil = frameNumber + 3;
                    nextBlink = frameNumber + random.Next(65, 115);
                }
                if (!String.IsNullOrEmpty(bubbleText) && DateTime.Now >= bubbleExpires) bubbleText = null;
                RenderLayer();
            };
            Shown += delegate
            {
                Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
                Location = new Point(area.Right - Width - 24, area.Bottom - Height - 18);
                nextBlink = random.Next(35, 70);
                animation.Start();
                RenderLayer();
            };
            FormClosed += delegate
            {
                animation.Stop();
                openFrame.Dispose();
                blinkFrame.Dispose();
                menu.Dispose();
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= WindowExLayered;
                return parameters;
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        public void ShowTip()
        {
            bubbleText = tips[random.Next(tips.Length)];
            bubbleExpires = DateTime.Now.AddSeconds(7);
            if (!Visible) Show();
            RenderLayer();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                dragOffset = e.Location;
                Capture = true;
                ShowTip();
            }
            else if (e.Button == MouseButtons.Right)
            {
                menu.Show(Cursor.Position);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) Location = new Point(Cursor.Position.X - dragOffset.X, Cursor.Position.Y - dragOffset.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
            Capture = false;
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && openNexus != null) openNexus();
        }

        private void RenderLayer()
        {
            if (!IsHandleCreated || IsDisposed) return;
            using (Bitmap surface = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
            using (Graphics graphics = Graphics.FromImage(surface))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                if (!String.IsNullOrEmpty(bubbleText)) DrawBubble(graphics, bubbleText);

                int bob = (int)Math.Round(Math.Sin(frameNumber * 0.13) * 3.0);
                Image sprite = frameNumber < blinkUntil ? blinkFrame : openFrame;
                graphics.DrawImage(sprite, new Rectangle(17, 60 + bob, 216, 216));
                UpdateLayeredBitmap(surface);
            }
        }

        private static void DrawBubble(Graphics graphics, string text)
        {
            Rectangle bounds = new Rectangle(10, 8, 230, 48);
            using (GraphicsPath path = RoundedRectangle(bounds, 12))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(242, 18, 34, 54)))
            using (Pen edge = new Pen(Color.FromArgb(230, Theme.Cyan), 1.4F))
            using (Font font = new Font("Segoe UI", 8.2F, FontStyle.Regular))
            using (SolidBrush ink = new SolidBrush(Theme.Text))
            {
                graphics.FillPath(fill, path);
                graphics.DrawPath(edge, path);
                RectangleF textBounds = new RectangleF(19, 13, 212, 38);
                graphics.DrawString(text, font, ink, textBounds);
            }
        }

        private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void UpdateLayeredBitmap(Bitmap image)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memoryDc = CreateCompatibleDC(screenDc);
            IntPtr bitmapHandle = image.GetHbitmap(Color.FromArgb(0));
            IntPtr previous = SelectObject(memoryDc, bitmapHandle);
            Point destination = new Point(Left, Top);
            Point source = new Point(0, 0);
            NativeSize size = new NativeSize(Width, Height);
            BlendFunction blend = new BlendFunction();
            blend.SourceConstantAlpha = 255;
            blend.AlphaFormat = AlphaPerPixel;
            UpdateLayeredWindow(Handle, screenDc, ref destination, ref size, memoryDc, ref source, 0, ref blend, UpdateAlpha);
            SelectObject(memoryDc, previous);
            DeleteObject(bitmapHandle);
            DeleteDC(memoryDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize { public int Width; public int Height; public NativeSize(int width, int height) { Width = width; Height = height; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BlendFunction { public byte BlendOp; public byte BlendFlags; public byte SourceConstantAlpha; public byte AlphaFormat; }

        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll", SetLastError = true)] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationDc, ref Point destination, ref NativeSize size, IntPtr sourceDc, ref Point source, int colorKey, ref BlendFunction blend, int flags);
        [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll", SetLastError = true)] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll", SetLastError = true)] private static extern bool DeleteObject(IntPtr obj);
    }
}
