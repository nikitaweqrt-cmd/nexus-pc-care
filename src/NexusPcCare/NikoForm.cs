using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private static readonly Color BodyColor   = ChatPalette.Surface;
        private static readonly Color FaceColor   = ChatPalette.Window;
        private static readonly Color AccentColor = ChatPalette.Accent;

        // ---- sizing ----
        private const int BodyWidth     = 96;
        private const int BubbleWidth   = 220;
        private const int FullHeight    = 120;
        private const int CompactHeight = 40;
        private const int BubbleHeight  = 70;

        // ---- state ----
        private NikoState  state        = NikoState.Calm;
        private bool       compact;
        private bool       dragging;
        private Point      dragOffset;
        private readonly Timer animTimer  = new Timer();
        private readonly Timer resultTimer = new Timer();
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
            monitor.MonitoringError += OnMonitoringError;

            animTimer.Interval = 80;
            animTimer.Tick += delegate
            {
                if (!Visible || WindowState == FormWindowState.Minimized)
                {
                    animTimer.Stop();
                    return;
                }
                animTick++;
                Invalidate();
            };
            resultTimer.Interval = 7000;
            resultTimer.Tick += delegate
            {
                resultTimer.Stop();
                if (!showBubble)
                {
                    dropResult = null;
                    ResizeForBubble(false);
                    Invalidate();
                }
            };

            Shown       += delegate { monitor.Start(); UpdateAnimationTimer(); };
            VisibleChanged += delegate { UpdateAnimationTimer(); };
            Resize      += delegate { UpdateAnimationTimer(); };
            FormClosed  += delegate { monitor.Stop(); monitor.Dispose(); animTimer.Stop(); animTimer.Dispose(); resultTimer.Stop(); resultTimer.Dispose(); };

            DragEnter   += OnDragEnter;
            DragDrop    += OnDragDrop;
        }

        // ---- public API ----

        public NikoState NikoState
        {
            get { return state; }
            set { SetState(value); }
        }

        private void SetState(NikoState value)
        {
            state = value;
            UpdateAnimationTimer();
            Invalidate();
        }

        private void UpdateAnimationTimer()
        {
            if (animTimer == null || IsDisposed || Disposing) return;
            bool animate = UiAnimation.IsEnabled() && Visible && WindowState != FormWindowState.Minimized
                && (state == NikoState.Scanning || state == NikoState.Sleeping);
            if (animate)
            {
                if (!animTimer.Enabled) animTimer.Start();
            }
            else if (animTimer.Enabled) animTimer.Stop();
        }

        public void ShowAlert(string text, NikoAlertKind kind)
        {
            if (kind == NikoAlertKind.Disk   && (bubbleMuted_Disk   || DateTime.UtcNow < bubbleSnoozedUntil_Disk))   return;
            if (kind == NikoAlertKind.Memory && (bubbleMuted_Memory || DateTime.UtcNow < bubbleSnoozedUntil_Memory)) return;

            bubbleText = text;
            bubbleKind = kind;
            showBubble = true;
            dropResult = null;
            resultTimer.Stop();
            SetState(NikoState.Worried);
            compact = false;
            ResizeForBubble(true);
            Invalidate();
        }

        // ---- monitor event (arrives on timer thread -- marshal to UI) ----
        private void OnAlertRaised(object sender, NikoAlertEventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    if (!IsDisposed) ShowAlert(e.Message, e.Kind);
                }));
            }
            catch (InvalidOperationException) { }
        }

        private void OnMonitoringError(object sender, NikoMonitorErrorEventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    if (IsDisposed) return;
                    showBubble = false;
                    SetState(NikoState.Calm);
                    dropResult = "Niko monitor unavailable: " + e.Message;
                    ResizeForBubble(true);
                    resultTimer.Stop();
                    resultTimer.Start();
                    Invalidate();
                }));
            }
            catch (InvalidOperationException) { }
        }

        // ---- painting ----

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode     = SmoothingMode.None;
            g.CompositingMode   = CompositingMode.SourceOver;

            // bubble above Niko
            if (showBubble && !String.IsNullOrEmpty(bubbleText))
                DrawBubble(g);

            // drop result above Niko (or below bubble)
            if (!String.IsNullOrEmpty(dropResult))
                DrawDropResult(g);

            int bodyTop = showBubble || !String.IsNullOrEmpty(dropResult) ? BubbleHeight : 0;
            if (compact) bodyTop = 0;

            DrawBody(g, bodyTop);
        }

        private void DrawBody(Graphics g, int topY)
        {
            int h = compact ? CompactHeight : FullHeight;
            int bodyLeft = (Width - BodyWidth) / 2;
            Rectangle bodyRect = new Rectangle(bodyLeft + 8, topY + 4, BodyWidth - 16, h - 8);

            using (SolidBrush outline = new SolidBrush(ChatPalette.Outline))
            using (SolidBrush fill = new SolidBrush(BodyColor))
            {
                g.FillRectangle(outline, bodyRect);
                g.FillRectangle(fill, Rectangle.Inflate(bodyRect, -1, -1));
            }
            int armY   = topY + 55;
            using (SolidBrush outline = new SolidBrush(ChatPalette.Outline))
            using (SolidBrush arm = new SolidBrush(BodyColor))
            {
                g.FillRectangle(outline, bodyRect.Left - 5, armY, 8, 14);
                g.FillRectangle(outline, bodyRect.Right - 3, armY, 8, 14);
                g.FillRectangle(arm, bodyRect.Left - 4, armY + 1, 6, 12);
                g.FillRectangle(arm, bodyRect.Right - 2, armY + 1, 6, 12);
            }

            if (!compact)
            {
                Rectangle faceRect = new Rectangle(bodyRect.Left + 8, bodyRect.Top + 10, bodyRect.Width - 16, 48);
                using (SolidBrush outline = new SolidBrush(ChatPalette.Outline))
                using (SolidBrush fill = new SolidBrush(FaceColor))
                {
                    g.FillRectangle(outline, faceRect);
                    g.FillRectangle(fill, Rectangle.Inflate(faceRect, -1, -1));
                }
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

        private void DrawCalm(Graphics g, Rectangle face)
        {
            using (SolidBrush accent = new SolidBrush(AccentColor))
            {
                g.FillRectangle(accent, face.Left + 9, face.Top + 10, 6, 12);
                g.FillRectangle(accent, face.Right - 15, face.Top + 10, 6, 12);
                g.FillRectangle(accent, face.Left + 17, face.Top + 34, 3, 2);
                g.FillRectangle(accent, face.Left + 20, face.Top + 36, 8, 2);
                g.FillRectangle(accent, face.Left + 28, face.Top + 34, 3, 2);
            }
        }

        private void DrawWorried(Graphics g, Rectangle face)
        {
            using (SolidBrush accent = new SolidBrush(AccentColor))
            {
                g.FillRectangle(accent, face.Left + 8, face.Top + 7, 7, 2);
                g.FillRectangle(accent, face.Left + 15, face.Top + 9, 4, 2);
                g.FillRectangle(accent, face.Right - 19, face.Top + 9, 4, 2);
                g.FillRectangle(accent, face.Right - 15, face.Top + 7, 7, 2);
                g.FillRectangle(accent, face.Left + 9, face.Top + 14, 6, 11);
                g.FillRectangle(accent, face.Right - 15, face.Top + 14, 6, 11);
                g.FillRectangle(accent, face.Left + 18, face.Top + 34, 3, 2);
                g.FillRectangle(accent, face.Left + 21, face.Top + 32, 7, 2);
                g.FillRectangle(accent, face.Left + 28, face.Top + 34, 3, 2);
            }
        }

        private void DrawScanning(Graphics g, Rectangle face)
        {
            using (SolidBrush metal = new SolidBrush(ChatPalette.Metal))
            using (SolidBrush accent = new SolidBrush(AccentColor))
            {
                for (int i = 0; i < 4; i++)
                {
                    int x = face.Left + 10 + i * 12;
                    g.FillRectangle(metal, x, face.Top + 19, 8, 8);
                    if (i == (animTick / 3) % 4) g.FillRectangle(accent, x, face.Top + 19, 8, 8);
                }
            }
        }

        private void DrawSleeping(Graphics g, Rectangle face)
        {
            using (SolidBrush accent = new SolidBrush(AccentColor))
            {
                g.FillRectangle(accent, face.Left + 8, face.Top + 18, 12, 2);
                g.FillRectangle(accent, face.Right - 20, face.Top + 18, 12, 2);
                int y = face.Top - 8 - (animTick % 12);
                g.FillRectangle(accent, face.Right - 14, y, 5, 2);
                g.FillRectangle(accent, face.Right - 11, y + 2, 2, 2);
                g.FillRectangle(accent, face.Right - 14, y + 4, 5, 2);
            }
        }

        // ---- bubble (shown above body) ----
        private void DrawBubble(Graphics g)
        {
            Rectangle bubble = new Rectangle(0, 0, BubbleWidth, BubbleHeight - 6);
            using (SolidBrush fill = new SolidBrush(BodyColor))
            using (Pen border = new Pen(AccentColor, 1F))
            using (Font font  = new Font("Segoe UI", 7.5F))
            using (SolidBrush ink = new SolidBrush(ChatPalette.Text))
            {
                g.FillRectangle(fill, bubble);
                g.DrawRectangle(border, bubble.Left, bubble.Top, bubble.Width - 1, bubble.Height - 1);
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
            using (SolidBrush fill = new SolidBrush(ChatPalette.Bubble))
            using (Pen border = new Pen(AccentColor, 1F))
            using (SolidBrush ink  = new SolidBrush(ChatPalette.Text))
            using (Font font       = new Font("Segoe UI", 6.5F))
            {
                g.FillRectangle(fill, btn);
                g.DrawRectangle(border, btn.Left, btn.Top, btn.Width - 1, btn.Height - 1);
                g.DrawString(label, font, ink, btn);
            }
        }

        // ---- drop result ----
        private void DrawDropResult(Graphics g)
        {
            Rectangle area = new Rectangle(0, 0, Width, BubbleHeight - 6);
            using (SolidBrush fill = new SolidBrush(BodyColor))
            using (Pen border = new Pen(AccentColor, 1F))
            using (SolidBrush ink  = new SolidBrush(ChatPalette.Text))
            using (Font font = new Font("Segoe UI", 7F))
            {
            g.FillRectangle(fill, area);
            g.DrawRectangle(border, area.Left, area.Top, area.Width - 1, area.Height - 1);
            g.DrawString(dropResult, font, ink, new RectangleF(6, 6, Width - 12, area.Height - 12));
            }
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
                    SetState(NikoState.Calm);
                    ResizeForBubble(false);
                    Invalidate();
                    EventHandler<NikoNavigateEventArgs> nav = NavigateRequested;
                    if (nav != null) nav(this, new NikoNavigateEventArgs(bubbleKind));
                    break;

                case NikoBubbleAction.Later:
                    showBubble = false;
                    SetState(NikoState.Calm);
                    // snooze 30 minutes
                    if (bubbleKind == NikoAlertKind.Disk)
                        bubbleSnoozedUntil_Disk   = DateTime.UtcNow.AddMinutes(30);
                    else
                        bubbleSnoozedUntil_Memory = DateTime.UtcNow.AddMinutes(30);
                    ResizeForBubble(false);
                    Invalidate();
                    break;

                case NikoBubbleAction.Stop:
                    showBubble = false;
                    SetState(NikoState.Calm);
                    if (bubbleKind == NikoAlertKind.Disk)
                        bubbleMuted_Disk   = true;
                    else
                        bubbleMuted_Memory = true;
                    ResizeForBubble(false);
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
            if (showBubble || !String.IsNullOrEmpty(dropResult)) return;
            compact = !compact;
            Screen screen = Screen.FromControl(this);
            int newH = compact ? CompactHeight : FullHeight;
            Width = BodyWidth;
            // pin to nearest screen edge
            if (Left + Width / 2 < screen.WorkingArea.Left + screen.WorkingArea.Width / 2)
                Location = new Point(screen.WorkingArea.Left, Top);
            else
                Location = new Point(screen.WorkingArea.Right - Width, Top);
            Height = newH;
            Invalidate();
        }

        private void ResizeForBubble(bool expanded)
        {
            int oldRight = Right;
            int oldBottom = Bottom;
            int newWidth = expanded ? BubbleWidth : BodyWidth;
            int newHeight = expanded ? FullHeight + BubbleHeight : (compact ? CompactHeight : FullHeight);
            Screen screen = Screen.FromControl(this);
            Rectangle area = screen.WorkingArea;
            Width = newWidth;
            Height = newHeight;
            int left = oldRight - newWidth;
            int top = oldBottom - newHeight;
            left = Math.Max(area.Left, Math.Min(area.Right - Width, left));
            top = Math.Max(area.Top, Math.Min(area.Bottom - Height, top));
            Location = new Point(left, top);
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

            SetState(NikoState.Scanning);
            Invalidate();

            // compute sizes on a background thread to keep UI alive
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    long total = 0;
                    int skipped = 0;
                    string breakdown = "";
                    foreach (string path in paths)
                    {
                        if (System.IO.Directory.Exists(path))
                        {
                            long dirSize = DirectorySize(path, ref skipped);
                            total += dirSize;
                            // top-5 immediate sub-dirs
                            string[] subs = System.IO.Directory.GetDirectories(path);
                            System.Array.Sort(subs, delegate(string a, string b)
                            {
                                int ignored = 0;
                                return DirectorySize(b, ref ignored).CompareTo(DirectorySize(a, ref ignored));
                            });
                            int show = Math.Min(5, subs.Length);
                            for (int i = 0; i < show; i++)
                                breakdown += System.IO.Path.GetFileName(subs[i]) + ": " + FormatBytes(DirectorySize(subs[i], ref skipped)) + "  ";
                        }
                        else if (System.IO.File.Exists(path))
                            total += new System.IO.FileInfo(path).Length;
                    }
                    string result = "Total: " + FormatBytes(total);
                    if (!String.IsNullOrEmpty(breakdown))
                        result += "\n" + breakdown.TrimEnd();
                    if (skipped > 0) result += "\n" + skipped + " item(s) could not be read.";
                    ShowDropResult(result, NikoState.Calm);
                }
                catch (Exception ex)
                {
                    ShowDropResult("Could not read size: " + ex.Message, NikoState.Calm);
                }
            });
        }

        // ---- helpers ----

        private void ShowDropResult(string text, NikoState nextState)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    if (IsDisposed) return;
                    showBubble = false;
                    dropResult = text;
                    SetState(nextState);
                    ResizeForBubble(true);
                    resultTimer.Stop();
                    resultTimer.Start();
                    Invalidate();
                }));
            }
            catch (InvalidOperationException) { }
        }

        private static long DirectorySize(string path, ref int skipped)
        {
            long total = 0;
            Stack<string> pending = new Stack<string>();
            pending.Push(path);
            while (pending.Count > 0)
            {
                string folder = pending.Pop();
                string[] files;
                try { files = System.IO.Directory.GetFiles(folder); }
                catch { skipped++; files = new string[0]; }
                foreach (string file in files)
                {
                    try { total += new System.IO.FileInfo(file).Length; }
                    catch { skipped++; }
                }
                string[] directories;
                try { directories = System.IO.Directory.GetDirectories(folder); }
                catch { skipped++; directories = new string[0]; }
                foreach (string directory in directories)
                {
                    try
                    {
                        if ((System.IO.File.GetAttributes(directory) & System.IO.FileAttributes.ReparsePoint) == 0)
                            pending.Push(directory);
                    }
                    catch { skipped++; }
                }
            }
            return total;
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("F1") + " GB";
            if (bytes >= 1048576L)   return (bytes / 1048576.0).ToString("F1") + " MB";
            return (bytes / 1024.0).ToString("F1") + " KB";
        }

    }
}
