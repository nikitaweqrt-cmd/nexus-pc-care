using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NexusPcCare
{
    // ---- State enum ----
    internal enum NikoState { Calm, Worried, Scanning, Sleeping }

    // ---- Navigate signal for bubble "Show me" button ----
    internal sealed class NikoNavigateEventArgs : EventArgs
    {
        public NikoAlertKind Kind { get; private set; }
        public NikoNavigateEventArgs(NikoAlertKind kind) { Kind = kind; }
    }

    // ----------------------------------------------------------------
    // NikoForm -- GDI+ drawn companion, 96x120 px default
    // ----------------------------------------------------------------
    internal sealed class NikoForm : Form
    {
        // ---- public events ----
        public event EventHandler<NikoNavigateEventArgs> NavigateRequested;

        // ---- colors ----
        private static readonly Color BodyColor   = Color.FromArgb(0x1a, 0x2d, 0x47);
        private static readonly Color FaceColor   = Color.FromArgb(0x0b, 0x15, 0x24);
        private static readonly Color AccentColor = Color.FromArgb(0x00, 0xe5, 0xff);

        // ---- sizing ----
        private const int FullHeight    = 120;
        private const int CompactHeight = 40;

        // ---- state ----
        private NikoState  state        = NikoState.Calm;
        private bool       compact;
        private bool       dragging;
        private Point      dragOffset;
        private readonly Timer animTimer  = new Timer();
        private int        animTick;

        // ---- bubble ----
        private string     bubbleText;
        private NikoAlertKind bubbleKind;
        private bool       bubbleMuted_Disk;
        private bool       bubbleMuted_Memory;
        private DateTime   bubbleSnoozedUntil_Disk   = DateTime.MinValue;
        private DateTime   bubbleSnoozedUntil_Memory = DateTime.MinValue;
        private bool       showBubble;

        // ---- drag-and-drop result panel ----
        private string     dropResult;

        // ---- monitor ----
        private readonly NikoMonitor monitor;

        // ---- P/Invoke for WS_EX_LAYERED transparent window ----
        private const int GWL_EXSTYLE      = -20;
        private const int WS_EX_LAYERED    = 0x00080000;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int LWA_COLORKEY     = 0x00000001;
        private static readonly Color TransKey = Color.FromArgb(1, 2, 3);

        public NikoForm()
        {
            Text            = "Niko";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar   = false;
            TopMost         = true;
            StartPosition   = FormStartPosition.Manual;
            Width           = 96;
            Height          = FullHeight;
            BackColor       = TransKey;
            TransparencyKey = TransKey;
            DoubleBuffered  = true;

            AllowDrop = true;

            // ---- place bottom-right of work area ----
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Right - Width - 20, area.Bottom - FullHeight - 20);

            monitor = new NikoMonitor();
            monitor.AlertRaised += OnAlertRaised;

            animTimer.Interval = 80;
            animTimer.Tick += delegate { animTick++; Invalidate(); };

            Shown       += delegate { monitor.Start(); animTimer.Start(); };
            FormClosed  += delegate { monitor.Stop(); monitor.Dispose(); animTimer.Stop(); animTimer.Dispose(); };

            DragEnter   += OnDragEnter;
            DragDrop    += OnDragDrop;
        }

        // ---- public API ----

        public NikoState NikoState
        {
            get { return state; }
            set { state = value; Invalidate(); }
        }

        public void ShowAlert(string text, NikoAlertKind kind)
        {
            if (kind == NikoAlertKind.Disk   && (bubbleMuted_Disk   || DateTime.UtcNow < bubbleSnoozedUntil_Disk))   return;
            if (kind == NikoAlertKind.Memory && (bubbleMuted_Memory || DateTime.UtcNow < bubbleSnoozedUntil_Memory)) return;

            bubbleText = text;
            bubbleKind = kind;
            showBubble = true;
            state      = NikoState.Worried;

            // expand if compact so the bubble is visible
            if (compact) ToggleCompact();
            Invalidate();
        }

        // ---- monitor event (arrives on timer thread -- marshal to UI) ----
        private void OnAlertRaised(object sender, NikoAlertEventArgs e)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
                Invoke(new Action(delegate { ShowAlert(e.Message, e.Kind); }));
            else
                ShowAlert(e.Message, e.Kind);
        }

        // ---- painting ----

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode     = SmoothingMode.AntiAlias;
            g.CompositingMode   = CompositingMode.SourceOver;

            // bubble above Niko
            if (showBubble && !String.IsNullOrEmpty(bubbleText))
                DrawBubble(g);

            // drop result above Niko (or below bubble)
            if (!String.IsNullOrEmpty(dropResult))
                DrawDropResult(g);

            int bodyTop = showBubble ? 70 : 0;
            if (compact) bodyTop = 0;

            DrawBody(g, bodyTop);
        }

        private void DrawBody(Graphics g, int topY)
        {
            int w = 96, h = compact ? CompactHeight : FullHeight;
            Rectangle bodyRect = new Rectangle(8, topY + 4, w - 16, h - 8);

            // ---- rounded body ----
            using (GraphicsPath body = RoundedRect(bodyRect, 14))
            using (SolidBrush fill = new SolidBrush(BodyColor))
                g.FillPath(fill, body);

            // ---- arms (small circles on sides) ----
            int armY   = topY + 55;
            int armR   = 9;
            using (SolidBrush arm = new SolidBrush(BodyColor))
            {
                g.FillEllipse(arm, bodyRect.Left - armR + 2,  armY, armR * 2, armR * 2);
                g.FillEllipse(arm, bodyRect.Right - armR - 2, armY, armR * 2, armR * 2);
            }

            if (!compact)
            {
                // ---- face panel ----
                Rectangle faceRect = new Rectangle(bodyRect.Left + 8, bodyRect.Top + 10, bodyRect.Width - 16, 48);
                using (GraphicsPath fp = RoundedRect(faceRect, 8))
                using (SolidBrush fill = new SolidBrush(FaceColor))
                    g.FillPath(fill, fp);

                // ---- face expression ----
                DrawFace(g, faceRect);
            }
        }

        private void DrawFace(Graphics g, Rectangle face)
        {
            switch (state)
            {
                case NikoState.Calm:     DrawCalm(g, face);     break;
                case NikoState.Worried:  DrawWorried(g, face);  break;
                case NikoState.Scanning: DrawScanning(g, face); break;
                case NikoState.Sleeping: DrawSleeping(g, face); break;
            }
        }

        // Calm: two oval eyes, slight arc mouth
        private void DrawCalm(Graphics g, Rectangle face)
        {
            using (SolidBrush eye = new SolidBrush(AccentColor))
            {
                g.FillEllipse(eye, face.Left + 8,  face.Top + 10, 12, 16);
                g.FillEllipse(eye, face.Right - 20, face.Top + 10, 12, 16);
            }
            using (Pen mouth = new Pen(AccentColor, 1.8F))
            {
                mouth.StartCap = LineCap.Round;
                mouth.EndCap   = LineCap.Round;
                g.DrawArc(mouth,
                    face.Left + 14, face.Top + 32, face.Width - 28, 10,
                    0, 180);
            }
        }

        // Worried: angled eyebrows (inner edge up), small frown
        private void DrawWorried(Graphics g, Rectangle face)
        {
            using (Pen brow = new Pen(AccentColor, 2F))
            {
                brow.StartCap = LineCap.Round;
                brow.EndCap   = LineCap.Round;
                // left brow: left-down -> right-up
                g.DrawLine(brow, face.Left + 8,  face.Top + 8, face.Left + 20,  face.Top + 4);
                // right brow: left-up -> right-down
                g.DrawLine(brow, face.Right - 20, face.Top + 4, face.Right - 8, face.Top + 8);
            }
            using (SolidBrush eye = new SolidBrush(AccentColor))
            {
                g.FillEllipse(eye, face.Left + 8,  face.Top + 14, 12, 14);
                g.FillEllipse(eye, face.Right - 20, face.Top + 14, 12, 14);
            }
            using (Pen mouth = new Pen(AccentColor, 1.8F))
            {
                mouth.StartCap = LineCap.Round;
                mouth.EndCap   = LineCap.Round;
                // frown = arc drawn upside-down
                g.DrawArc(mouth,
                    face.Left + 16, face.Top + 34, face.Width - 32, 8,
                    180, 180);
            }
        }

        // Scanning: animated progress ring replacing eyes
        private void DrawScanning(Graphics g, Rectangle face)
        {
            float angle = (animTick * 8) % 360;
            Rectangle ring = new Rectangle(face.Left + 10, face.Top + 8, face.Width - 20, face.Height - 16);
            using (Pen track = new Pen(Color.FromArgb(60, AccentColor), 3F))
            using (Pen arc   = new Pen(AccentColor, 3F))
            {
                arc.StartCap = LineCap.Round;
                arc.EndCap   = LineCap.Round;
                g.DrawArc(track, ring, 0, 360);
                g.DrawArc(arc,   ring, angle, 120);
            }
        }

        // Sleeping: closed flat-line eyes, two Z letters floating up
        private void DrawSleeping(Graphics g, Rectangle face)
        {
            using (Pen eye = new Pen(AccentColor, 2F))
            {
                eye.StartCap = LineCap.Round;
                eye.EndCap   = LineCap.Round;
                g.DrawLine(eye, face.Left + 8,  face.Top + 18, face.Left + 20,  face.Top + 18);
                g.DrawLine(eye, face.Right - 20, face.Top + 18, face.Right - 8, face.Top + 18);
            }
            // Z letters float upward on the animation tick
            float z1Y = face.Top - 10 - (animTick % 30) * 0.8F;
            float z2Y = face.Top - 20 - ((animTick + 15) % 30) * 0.8F;
            using (SolidBrush zBrush = new SolidBrush(Color.FromArgb(180, AccentColor)))
            using (Font zFont = new Font("Segoe UI", 9F, FontStyle.Bold))
            {
                g.DrawString("Z", zFont, zBrush, face.Right - 14, z1Y);
                g.DrawString("Z", zFont, zBrush, face.Right - 8,  z2Y);
            }
        }

        // ---- bubble (shown above body) ----
        private void DrawBubble(Graphics g)
        {
            Rectangle bubble = new Rectangle(0, 0, 220, 64);
            // expand form width temporarily if needed
            using (GraphicsPath path = RoundedRect(bubble, 10))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(230, BodyColor)))
            using (Pen border = new Pen(AccentColor, 1.4F))
            using (Font font  = new Font("Segoe UI", 7.5F))
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(238, 244, 252)))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
                g.DrawString(bubbleText, font, ink, new RectangleF(6, 4, 208, 36));

                // ---- three buttons ----
                DrawBubbleButton(g, "Show me",         4,  44, NikoBubbleAction.ShowMe);
                DrawBubbleButton(g, "Later",           80, 44, NikoBubbleAction.Later);
                DrawBubbleButton(g, "Stop reminding", 118, 44, NikoBubbleAction.Stop);
            }
        }

        private enum NikoBubbleAction { ShowMe, Later, Stop }

        private void DrawBubbleButton(Graphics g, string label, int x, int y, NikoBubbleAction action)
        {
            Rectangle btn = new Rectangle(x, y, label == "Show me" ? 72 : (label == "Later" ? 34 : 98), 16);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(80, AccentColor)))
            using (SolidBrush ink  = new SolidBrush(Color.FromArgb(238, 244, 252)))
            using (Font font       = new Font("Segoe UI", 6.5F))
            {
                g.FillRectangle(fill, btn);
                g.DrawString(label, font, ink, btn);
            }
        }

        // ---- drop result ----
        private void DrawDropResult(Graphics g)
        {
            Rectangle area = new Rectangle(0, 68, Width, 28);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(200, FaceColor)))
            using (SolidBrush ink  = new SolidBrush(Color.FromArgb(238, 244, 252)))
            using (Font font = new Font("Segoe UI", 7F))
                g.DrawString(dropResult, font, ink, new RectangleF(4, 70, Width - 8, 26));
        }

        // ---- mouse: drag, double-click (compact), bubble clicks ----

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            // hit-test bubble buttons
            if (showBubble)
            {
                if (HitButton(e.Location, 4,  44, 72))  { BubbleAction(NikoBubbleAction.ShowMe); return; }
                if (HitButton(e.Location, 80, 44, 34))  { BubbleAction(NikoBubbleAction.Later);  return; }
                if (HitButton(e.Location, 118, 44, 98)) { BubbleAction(NikoBubbleAction.Stop);   return; }
            }

            dragging   = true;
            dragOffset = e.Location;
            Capture    = true;
        }

        private static bool HitButton(Point pt, int x, int y, int w)
        {
            return pt.X >= x && pt.X <= x + w && pt.Y >= y && pt.Y <= y + 16;
        }

        private void BubbleAction(NikoBubbleAction action)
        {
            switch (action)
            {
                case NikoBubbleAction.ShowMe:
                    showBubble = false;
                    state      = NikoState.Calm;
                    Invalidate();
                    EventHandler<NikoNavigateEventArgs> nav = NavigateRequested;
                    if (nav != null) nav(this, new NikoNavigateEventArgs(bubbleKind));
                    break;

                case NikoBubbleAction.Later:
                    showBubble = false;
                    state      = NikoState.Calm;
                    // snooze 30 minutes
                    if (bubbleKind == NikoAlertKind.Disk)
                        bubbleSnoozedUntil_Disk   = DateTime.UtcNow.AddMinutes(30);
                    else
                        bubbleSnoozedUntil_Memory = DateTime.UtcNow.AddMinutes(30);
                    Invalidate();
                    break;

                case NikoBubbleAction.Stop:
                    showBubble = false;
                    state      = NikoState.Calm;
                    if (bubbleKind == NikoAlertKind.Disk)
                        bubbleMuted_Disk   = true;
                    else
                        bubbleMuted_Memory = true;
                    Invalidate();
                    break;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) Location = new Point(
                Cursor.Position.X - dragOffset.X,
                Cursor.Position.Y - dragOffset.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
            Capture  = false;
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left) ToggleCompact();
        }

        private void ToggleCompact()
        {
            compact = !compact;
            Screen screen = Screen.FromControl(this);
            int newH = compact ? CompactHeight : FullHeight;
            // pin to nearest screen edge
            if (Left + Width / 2 < screen.WorkingArea.Left + screen.WorkingArea.Width / 2)
                Location = new Point(screen.WorkingArea.Left, Top);
            else
                Location = new Point(screen.WorkingArea.Right - Width, Top);
            Height = newH;
            Invalidate();
        }

        // ---- drag and drop ----

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            string[] paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (paths == null || paths.Length == 0) return;

            state = NikoState.Scanning;
            Invalidate();

            // compute sizes on a background thread to keep UI alive
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    long total = 0;
                    string breakdown = "";
                    foreach (string path in paths)
                    {
                        if (System.IO.Directory.Exists(path))
                        {
                            long dirSize = DirectorySize(path);
                            total += dirSize;
                            // top-5 immediate sub-dirs
                            string[] subs = System.IO.Directory.GetDirectories(path);
                            System.Array.Sort(subs, delegate(string a, string b)
                            {
                                return DirectorySize(b).CompareTo(DirectorySize(a));
                            });
                            int show = Math.Min(5, subs.Length);
                            for (int i = 0; i < show; i++)
                                breakdown += System.IO.Path.GetFileName(subs[i]) + ": " + FormatBytes(DirectorySize(subs[i])) + "  ";
                        }
                        else if (System.IO.File.Exists(path))
                            total += new System.IO.FileInfo(path).Length;
                    }
                    string result = "Total: " + FormatBytes(total);
                    if (!String.IsNullOrEmpty(breakdown))
                        result += "\n" + breakdown.TrimEnd();
                    string captured = result;
                    if (!IsDisposed)
                        Invoke(new Action(delegate
                        {
                            dropResult = captured;
                            state      = NikoState.Calm;
                            Invalidate();
                        }));
                }
                catch
                {
                    if (!IsDisposed)
                        Invoke(new Action(delegate
                        {
                            dropResult = "Could not read size";
                            state      = NikoState.Calm;
                            Invalidate();
                        }));
                }
            });
        }

        // ---- helpers ----

        private static long DirectorySize(string path)
        {
            long total = 0;
            try
            {
                foreach (string f in System.IO.Directory.GetFiles(path, "*", System.IO.SearchOption.AllDirectories))
                    try { total += new System.IO.FileInfo(f).Length; } catch { }
            }
            catch { }
            return total;
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("F1") + " GB";
            if (bytes >= 1048576L)   return (bytes / 1048576.0).ToString("F1") + " MB";
            return (bytes / 1024.0).ToString("F1") + " KB";
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.Left,          r.Top,           d, d, 180, 90);
            path.AddArc(r.Right - d,     r.Top,           d, d, 270, 90);
            path.AddArc(r.Right - d,     r.Bottom - d,    d, d,   0, 90);
            path.AddArc(r.Left,          r.Bottom - d,    d, d,  90, 90);
            path.CloseFigure();
            return path;
        }

        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, int crKey, byte bAlpha, int dwFlags);
    }
}
