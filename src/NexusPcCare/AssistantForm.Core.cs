using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed partial class AssistantForm : Form
    {
        private const int WmNcHitTest = 0x0084;
        private const int HtLeft = 10, HtRight = 11, HtTop = 12, HtTopLeft = 13, HtTopRight = 14;
        private const int HtBottom = 15, HtBottomLeft = 16, HtBottomRight = 17;
        private readonly MonitorService monitor = new MonitorService();
        private readonly List<MessageEntry> messages = new List<MessageEntry>();
        private readonly Panel viewport = new Panel();
        private readonly Panel messageCanvas = new Panel();
        private readonly StatusPill cpuStatus = new StatusPill();
        private readonly StatusPill memoryStatus = new StatusPill();
        private readonly StatusPill driveStatus = new StatusPill();
        private readonly Label scanStatus = new Label();
        private readonly TextBox composerText = new TextBox();
        private readonly Label composerHint = new Label();
        private readonly Timer monitorTimer = new Timer();
        private readonly RoundedButton sendButton = new RoundedButton();
        private BackgroundWorker diskWorker;
        private DesktopPetForm companion;
        private readonly WorkSetupService workSetup = new WorkSetupService();
        private Label workStatusLabel;
        private Label workDotLabel;
        private Label workTimeLabel;
        private Label workHintLabel;
        private RoundedButton workToggleButton;
        private bool workBusy;
        private FileScanResult latestTemp;
        private List<FileRecord> latestLarge = new List<FileRecord>();
        private RecycleBinInfo latestRecycle;
        private ScanOutcome lastScan;
        private Label progressMessage;
        private RoundedButton cancelScanButton;
        private int borderRadius = 14;

        public AssistantForm()
        {
            Text = "Nexus PC Care";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1120, 740);
            MinimumSize = new Size(900, 600);
            BackColor = ChatPalette.Window;
            ForeColor = ChatPalette.Text;
            Font = new Font("Segoe UI", 9F);
            DoubleBuffered = true;

            BuildWindow();
            Padding = new Padding(6);
            ApplyWindowRegion();
            monitorTimer.Interval = 3000;
            monitorTimer.Tick += delegate { UpdateLiveStatus(); };
            Shown += delegate
            {
                AddWelcome();
                monitorTimer.Start();
                UpdateLiveStatus();
            };
            FormClosed += delegate
            {
                monitorTimer.Stop();
                if (diskWorker != null && diskWorker.IsBusy) diskWorker.CancelAsync();
                if (companion != null && !companion.IsDisposed) companion.Close();
                workSetup.Shutdown();
                monitor.Dispose();
            };
        }

        private void BuildWindow()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Margin = Padding.Empty;
            root.Padding = Padding.Empty;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Panel titlebar = BuildTitlebar();
            TableLayoutPanel body = new TableLayoutPanel();
            body.Dock = DockStyle.Fill;
            body.Margin = Padding.Empty;
            body.Padding = Padding.Empty;
            body.ColumnCount = 2;
            body.RowCount = 1;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            Panel sidebar = BuildSidebar();
            TableLayoutPanel main = BuildMainPanel();
            body.Controls.Add(sidebar, 0, 0);
            body.Controls.Add(main, 1, 0);
            root.Controls.Add(titlebar, 0, 0);
            root.Controls.Add(body, 0, 1);
            Controls.Add(root);
        }

        private Panel BuildTitlebar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Fill;
            bar.BackColor = ChatPalette.Sidebar;
            bar.MouseDown += DragWindow;
            Label icon = new Label();
            icon.Text = "N";
            icon.ForeColor = ChatPalette.Accent;
            icon.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            icon.Location = new Point(Scale(16), Scale(5));
            icon.Size = new Size(Scale(20), Scale(24));
            icon.TextAlign = ContentAlignment.MiddleCenter;
            icon.BackColor = Color.Transparent;
            icon.MouseDown += DragWindow;
            bar.Controls.Add(icon);
            Label appName = new Label();
            appName.Text = "Nexus PC Care";
            appName.ForeColor = ChatPalette.Text;
            appName.Font = new Font("Segoe UI", 8.5F);
            appName.Location = new Point(Scale(40), Scale(5));
            appName.Size = new Size(Scale(140), Scale(24));
            appName.TextAlign = ContentAlignment.MiddleLeft;
            appName.BackColor = Color.Transparent;
            appName.MouseDown += DragWindow;
            bar.Controls.Add(appName);

            RoundedButton minimize = WindowButton("–");
            minimize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            minimize.Location = new Point(Width - Scale(132), Scale(3));
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            bar.Controls.Add(minimize);
            RoundedButton maximize = WindowButton("□");
            maximize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            maximize.Location = new Point(Width - Scale(88), Scale(3));
            maximize.Click += delegate
            {
                Screen screen = Screen.FromHandle(Handle);
                Rectangle area = screen.WorkingArea;
                MaximizedBounds = new Rectangle(area.X - screen.Bounds.X, area.Y - screen.Bounds.Y, area.Width, area.Height);
                WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                ApplyWindowRegion();
            };
            bar.Controls.Add(maximize);
            RoundedButton close = WindowButton("×");
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Location = new Point(Width - Scale(44), Scale(3));
            close.Click += delegate { Close(); };
            close.MouseEnter += delegate { close.FillColor = Color.FromArgb(128, 40, 40); };
            close.MouseLeave += delegate { close.FillColor = ChatPalette.Sidebar; };
            bar.Controls.Add(close);
            bar.Resize += delegate
            {
                close.Left = bar.ClientSize.Width - Scale(44);
                maximize.Left = close.Left - Scale(44);
                minimize.Left = maximize.Left - Scale(44);
            };
            return bar;
        }

        private RoundedButton WindowButton(string text)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.FillColor = ChatPalette.Sidebar;
            button.Size = new Size(Scale(38), Scale(28));
            button.Location = new Point(0, Scale(3));
            button.CornerRadius = 7;
            button.Font = new Font("Segoe UI", 10F);
            return button;
        }

        private Panel BuildSidebar()
        {
            Panel sidebar = new Panel();
            sidebar.Dock = DockStyle.Fill;
            sidebar.BackColor = ChatPalette.Sidebar;

            Label logo = new Label();
            logo.Text = "N";
            logo.Font = new Font("Segoe UI Semibold", 19F, FontStyle.Bold);
            logo.ForeColor = ChatPalette.Accent;
            logo.TextAlign = ContentAlignment.MiddleCenter;
            logo.Location = new Point(12, 12);
            logo.Size = new Size(60, 42);
            sidebar.Controls.Add(logo);

            Panel divider = new Panel();
            divider.BackColor = ChatPalette.Border;
            divider.Location = new Point(20, 66);
            divider.Size = new Size(44, 1);
            sidebar.Controls.Add(divider);

            ToolTip tips = new ToolTip();
            AddNavButton(sidebar, tips, "▣", "Chat", 88, true, delegate { ResetChat(); });
            AddNavButton(sidebar, tips, "▤", "Monitor", 150, false, delegate { ShowMonitor(); });
            AddNavButton(sidebar, tips, "⚙", "Settings", 212, false, delegate { ShowWindowsTools(); });

            Panel bottomDivider = new Panel();
            bottomDivider.BackColor = ChatPalette.Border;
            bottomDivider.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            bottomDivider.Location = new Point(20, sidebar.Height - 70);
            bottomDivider.Size = new Size(44, 1);
            sidebar.Controls.Add(bottomDivider);

            RoundedButton profile = new RoundedButton();
            profile.Text = "●";
            profile.Font = new Font("Segoe UI Symbol", 15F);
            profile.Size = new Size(52, 44);
            profile.Location = new Point(16, 0);
            profile.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            profile.Top = -58;
            profile.FillColor = ChatPalette.Sidebar;
            profile.BorderColor = Color.Transparent;
            profile.CornerRadius = 12;
            profile.Click += delegate { ShowSystemInfo(); };
            sidebar.Controls.Add(profile);
            sidebar.Resize += delegate
            {
                bottomDivider.Top = sidebar.ClientSize.Height - 70;
                profile.Top = sidebar.ClientSize.Height - 58;
            };
            return sidebar;
        }

        private void AddNavButton(Panel parent, ToolTip tips, string glyph, string label, int y, bool selected, EventHandler click)
        {
            RoundedButton button = new RoundedButton();
            button.Text = glyph + Environment.NewLine + label;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.Font = new Font("Segoe UI", 8F, FontStyle.Regular);
            button.Size = new Size(64, 54);
            button.Location = new Point(10, y);
            button.FillColor = selected ? Color.FromArgb(39, 51, 43) : ChatPalette.Sidebar;
            button.BorderColor = selected ? Color.FromArgb(74, 102, 75) : Color.Transparent;
            button.CornerRadius = 11;
            button.ForeColor = selected ? ChatPalette.Accent : ChatPalette.Muted;
            button.Click += click;
            tips.SetToolTip(button, label);
            parent.Controls.Add(button);
        }

        private RoundedButton SideButton(string text, int y, bool primary)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(Scale(12), 0, Scale(4), 0);
            button.Location = new Point(Scale(12), y);
            button.Size = new Size(Scale(226), Scale(40));
            button.FillColor = ChatPalette.Surface;
            button.Primary = primary;
            button.CornerRadius = 12;
            return button;
        }

        private void AddSideTool(Panel parent, string title, int y, EventHandler click)
        {
            RoundedButton button = SideButton(title, y, false);
            button.FillColor = ChatPalette.Sidebar;
            button.Click += click;
            parent.Controls.Add(button);
        }

        private TableLayoutPanel BuildMainPanel()
        {
            TableLayoutPanel main = new TableLayoutPanel();
            main.Dock = DockStyle.Fill;
            main.BackColor = ChatPalette.Window;
            main.Padding = Padding.Empty;
            main.Margin = Padding.Empty;
            main.ColumnCount = 1;
            main.RowCount = 5;
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(56)));
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(40)));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(78)));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(18)));

            Panel header = BuildHeader();
            viewport.Dock = DockStyle.Fill;
            viewport.BackColor = ChatPalette.Window;
            viewport.AutoScroll = true;
            viewport.BorderStyle = BorderStyle.None;
            viewport.Controls.Add(messageCanvas);
            messageCanvas.BackColor = ChatPalette.Window;
            messageCanvas.Location = Point.Empty;
            viewport.Resize += delegate { ReflowMessages(); };

            Panel quick = BuildQuickActions();
            Panel composer = BuildComposer();
            Panel foot = new Panel();
            foot.Dock = DockStyle.Fill;
            foot.BackColor = ChatPalette.Window;
            Label caption = new Label();
            caption.Text = "Local scan suggestions · files are only removed after you review and confirm";
            caption.ForeColor = ChatPalette.Muted;
            caption.Font = new Font("Segoe UI", 7.8F);
            caption.Dock = DockStyle.Fill;
            caption.TextAlign = ContentAlignment.MiddleCenter;
            foot.Controls.Add(caption);

            main.Controls.Add(header, 0, 0);
            main.Controls.Add(viewport, 0, 1);
            main.Controls.Add(quick, 0, 2);
            main.Controls.Add(composer, 0, 3);
            main.Controls.Add(foot, 0, 4);
            return main;
        }

        private Panel BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = ChatPalette.Window;
            Label title = new Label();
            title.Text = "Nexus PC Care";
            title.ForeColor = ChatPalette.Text;
            title.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            title.Location = new Point(Scale(30), Scale(16));
            title.Size = new Size(Scale(200), Scale(24));
            header.Controls.Add(title);
            RoundedPanel cpuPill = AddStatusPill(header, cpuStatus, "CPU  —", Scale(278), Scale(12));
            RoundedPanel memoryPill = AddStatusPill(header, memoryStatus, "Memory  —", Scale(382), Scale(12));
            RoundedPanel drivePill = AddStatusPill(header, driveStatus, "Disk  —", Scale(486), Scale(12));
            header.Resize += delegate
            {
                int right = header.ClientSize.Width - Scale(18);
                drivePill.Location = new Point(right - drivePill.Width, Scale(12));
                memoryPill.Location = new Point(drivePill.Left - memoryPill.Width - Scale(8), Scale(12));
                cpuPill.Location = new Point(memoryPill.Left - cpuPill.Width - Scale(8), Scale(12));
                title.Width = Math.Max(Scale(170), cpuPill.Left - title.Left - Scale(16));
            };
            return header;
        }

        private StatusPill AddStatusPill(Panel parent, StatusPill pill, string text, int x, int y)
        {
            pill.Text = text;
            pill.Location = new Point(x, y);
            parent.Controls.Add(pill);
            return pill;
        }

        private Panel BuildQuickActions()
        {
            Panel quick = new Panel();
            quick.Dock = DockStyle.Fill;
            quick.BackColor = ChatPalette.Window;
            string[] labels = new string[] { "Analyze disk", "Temp files", "PC usage", "Duplicates", "Drivers", "Windows look" };
            EventHandler[] actions = new EventHandler[]
            {
                delegate { BeginSystemDriveAnalysis(); }, delegate { BeginTempAnalysis(); }, delegate { ShowMonitor(); },
                delegate { BeginDuplicateScan(); }, delegate { ShowDrivers(); }, delegate { ShowWindowsTools(); }
            };
            int totalWidth = labels.Sum(delegate(string label) { return label == "Duplicates" || label == "Windows look" ? Scale(118) : (label == "Analyze disk" ? Scale(100) : Scale(92)); }) + (labels.Length - 1) * Scale(8);
            int left = Math.Max(Scale(20), (quick.Width - totalWidth) / 2);
            for (int i = 0; i < labels.Length; i++)
            {
                RoundedButton chip = new RoundedButton();
                chip.Text = labels[i];
                chip.Font = new Font("Segoe UI", 8F);
                chip.FillColor = ChatPalette.Window;
                chip.BorderColor = ChatPalette.Border;
                chip.Size = new Size(labels[i] == "Duplicates" || labels[i] == "Windows look" ? Scale(118) : (labels[i] == "Analyze disk" ? Scale(100) : Scale(92)), Scale(32));
                chip.Location = new Point(left, Scale(8));
                chip.CornerRadius = 14;
                chip.Click += actions[i];
                quick.Controls.Add(chip);
                left += chip.Width + Scale(8);
            }
            quick.Resize += delegate
            {
                int x = Math.Max(Scale(20), (quick.ClientSize.Width - totalWidth) / 2);
                foreach (Control control in quick.Controls)
                {
                    control.Left = x;
                    x += control.Width + Scale(8);
                }
            };
            return quick;
        }

        private Panel BuildComposer()
        {
            Panel composer = new Panel();
            composer.Dock = DockStyle.Fill;
            composer.BackColor = ChatPalette.Window;
            RoundedPanel shell = new RoundedPanel();
            shell.FillColor = ChatPalette.Bubble;
            shell.BorderColor = Color.FromArgb(60, 60, 60);
            shell.CornerRadius = 20;
            shell.Location = new Point(Scale(24), Scale(7));
            shell.Size = new Size(Width - Scale(150), Scale(56));
            shell.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            composer.Controls.Add(shell);
            composerText.BorderStyle = BorderStyle.None;
            composerText.Multiline = true;
            composerText.AcceptsReturn = false;
            composerText.WordWrap = true;
            composerText.ScrollBars = ScrollBars.None;
            composerText.BackColor = ChatPalette.Bubble;
            composerText.ForeColor = ChatPalette.Text;
            composerText.Font = new Font("Segoe UI", 9.5F);
            composerText.Location = new Point(Scale(16), Scale(12));
            composerText.Size = new Size(shell.Width - Scale(82), Scale(32));
            composerText.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            composerText.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && !e.Shift)
                {
                    e.SuppressKeyPress = true;
                    SendPrompt();
                }
            };
            composerText.TextChanged += delegate { composerHint.Visible = String.IsNullOrEmpty(composerText.Text); };
            shell.Controls.Add(composerText);
            composerHint.Text = "Ask Nexus what you can safely clean…";
            composerHint.ForeColor = ChatPalette.Muted;
            composerHint.Font = new Font("Segoe UI", 9.5F);
            composerHint.Location = composerText.Location;
            composerHint.Size = new Size(composerText.Width, Scale(26));
            composerHint.BackColor = ChatPalette.Bubble;
            composerHint.Cursor = Cursors.IBeam;
            composerHint.Click += delegate { composerText.Focus(); };
            shell.Controls.Add(composerHint);
            composerHint.BringToFront();
            sendButton.Text = "↑";
            sendButton.Primary = true;
            sendButton.Size = new Size(Scale(42), Scale(42));
            sendButton.CornerRadius = 21;
            sendButton.Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold);
            sendButton.Location = new Point(shell.Width - Scale(57), Scale(14));
            sendButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            sendButton.Click += delegate { SendPrompt(); };
            shell.Controls.Add(sendButton);
            shell.Resize += delegate
            {
                composerText.Width = Math.Max(Scale(100), shell.ClientSize.Width - Scale(94));
                composerHint.Width = composerText.Width;
                sendButton.Left = shell.ClientSize.Width - sendButton.Width - Scale(14);
            };
            composer.Resize += delegate { shell.Width = Math.Max(Scale(550), composer.ClientSize.Width - Scale(48)); };
            return composer;
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0x00A1, new IntPtr(2), IntPtr.Zero);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != WmNcHitTest || WindowState == FormWindowState.Maximized) return;
            long packed = m.LParam.ToInt64();
            int sx = unchecked((short)(packed & 0xffff));
            int sy = unchecked((short)((packed >> 16) & 0xffff));
            Point point = PointToClient(new Point(sx, sy));
            int edge = 7;
            if (!ClientRectangle.Contains(point)) return;
            bool left = point.X >= 0 && point.X < edge;
            bool right = point.X <= ClientSize.Width && point.X > ClientSize.Width - edge;
            bool top = point.Y >= 0 && point.Y < edge;
            bool bottom = point.Y <= ClientSize.Height && point.Y > ClientSize.Height - edge;
            if (top && left) m.Result = (IntPtr)HtTopLeft;
            else if (top && right) m.Result = (IntPtr)HtTopRight;
            else if (bottom && left) m.Result = (IntPtr)HtBottomLeft;
            else if (bottom && right) m.Result = (IntPtr)HtBottomRight;
            else if (left) m.Result = (IntPtr)HtLeft;
            else if (right) m.Result = (IntPtr)HtRight;
            else if (top) m.Result = (IntPtr)HtTop;
            else if (bottom) m.Result = (IntPtr)HtBottom;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Padding = new Padding(WindowState == FormWindowState.Maximized ? 0 : 6);
            ApplyWindowRegion();
            ReflowMessages();
        }

        private void ApplyWindowRegion()
        {
            if (!IsHandleCreated) return;
            if (WindowState == FormWindowState.Maximized) { SetWindowRgn(Handle, IntPtr.Zero, true); return; }
            IntPtr region = CreateRoundRectRgn(0, 0, Width + 1, Height + 1, borderRadius * 2, borderRadius * 2);
            if (SetWindowRgn(Handle, region, true) == 0) DeleteObject(region);
        }

        private void ResetChat()
        {
            if (diskWorker != null && diskWorker.IsBusy) diskWorker.CancelAsync();
            messages.Clear();
            while (messageCanvas.Controls.Count > 0) messageCanvas.Controls[0].Dispose();
            messageCanvas.Height = 1;
            latestTemp = null;
            latestLarge.Clear();
            lastScan = null;
            AddWelcome();
            composerText.Clear();
            scanStatus.Text = "";
        }

        private void SendPrompt()
        {
            string text = composerText.Text.Trim();
            if (String.IsNullOrWhiteSpace(text)) return;
            composerText.Clear();
            AddUserText(text);
            suppressEcho = true;
            string request = text.ToLowerInvariant();
            if (request.Contains("duplicate")) BeginDuplicateScan();
            else if (request.Contains("system info") || request.Contains("specs")) ShowSystemInfo();
            else if (request.Contains("report")) SaveHealthReport();
            else if ((request.Contains("temp") || request.Contains("temporary")) && !request.Contains("folder")) BeginTempAnalysis(false);
            else if (request.Contains("folder")) BeginFolderAnalysis(false);
            else if (request.Contains("scan") || request.Contains("disk") || request.Contains("clean") || request.Contains("space")) BeginSystemDriveAnalysis(false);
            else if (request.Contains("usage") || request.Contains("monitor") || request.Contains("cpu") || request.Contains("memory")) ShowMonitor();
            else if (request.Contains("nvidia") || request.Contains("driver") || request.Contains("gpu")) ShowDrivers();
            else if (request.Contains("startup")) ShowStartup();
            else if (request.Contains("theme") || request.Contains("appearance") || request.Contains("windows setting")) ShowWindowsTools();
            else if (request.Contains("work setup") || request.Contains("work mode") || request.Contains("focus mode")) ShowWorkSetup();
            else if (request.Contains("pet") || request.Contains("niko") || request.Contains("companion")) ShowCompanionCard();
            else if (request.Contains("what can i clean") || request.Contains("suggest")) BeginFolderAnalysis(false);
            else AddAssistantText("I can analyze a folder you choose, review temporary files, show CPU/memory use, manage startup items and Windows appearance, check graphics drivers, or put Niko on your desktop, find duplicates, show system info, save a report, or turn on Work setup. Try a tool on the left or ask for one here.");
            suppressEcho = false;
        }

        private bool suppressEcho;

        private void UpdateLiveStatus()
        {
            try
            {
                MonitorSnapshot snapshot = monitor.ReadSnapshot();
                string cpu = snapshot.CpuAvailable ? snapshot.CpuPercent.ToString("F0") + "%" : "—";
                string memory = snapshot.MemoryTotalGb > 0 ? snapshot.MemoryPercent.ToString("F0") + "%" : "—";
                string drive = snapshot.DriveTotalGb > 0 ? snapshot.DrivePercent.ToString("F0") + "% full" : "—";
                cpuStatus.Text = "CPU  " + cpu;
                memoryStatus.Text = "Memory  " + memory;
                driveStatus.Text = "Disk  " + drive;
                cpuStatus.Invalidate();
                memoryStatus.Invalidate();
                driveStatus.Invalidate();
            }
            catch
            {
                cpuStatus.Text = memoryStatus.Text = driveStatus.Text = "Unavailable";
                cpuStatus.Invalidate();
                memoryStatus.Invalidate();
                driveStatus.Invalidate();
            }
        }

        private void ReflowMessages()
        {
            if (viewport.IsDisposed || messageCanvas.IsDisposed || !viewport.IsHandleCreated) return;
            int width = Math.Max(300, viewport.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
            int y = Scale(18);
            for (int i = 0; i < messages.Count; i++)
            {
                MessageEntry entry = messages[i];
                int maximum = entry.IsUser ? Scale(610) : Scale(860);
                int cardWidth = entry.FillColumn
                    ? Math.Min(maximum, Math.Max(Scale(340), width - Scale(82)))
                    : Math.Min(entry.Control.Width, Math.Max(Scale(300), width - Scale(82)));
                entry.Control.Width = cardWidth;
                entry.Control.Left = entry.IsUser ? Math.Max(Scale(32), width - cardWidth - Scale(35)) : (entry.Centered ? Math.Max(Scale(24), (width - cardWidth) / 2) : Scale(35));
                entry.Control.Top = y;
                y += entry.Control.Height + Scale(13);
            }
            messageCanvas.Width = width;
            messageCanvas.Height = Math.Max(viewport.ClientSize.Height, y + Scale(10));
            viewport.AutoScrollMinSize = new Size(width, y + Scale(10));
            viewport.AutoScrollPosition = new Point(0, Math.Max(0, y - viewport.ClientSize.Height));
        }

        // DPI helper -- scales a 96-dpi pixel value to the form's current DPI
        private int Scale(int px)
        {
            return (int)(px * this.DeviceDpi / 96.0);
        }

        [StructLayout(LayoutKind.Sequential)] private struct WindowRect { public int Left; public int Top; public int Right; public int Bottom; }
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);

        private sealed class MessageEntry { public Control Control; public bool IsUser; public bool Centered; public bool FillColumn; }
        private sealed class ScanOutcome { public string Root; public FileScanResult Large; public FileScanResult Temp; public RecycleBinInfo Recycle; public DateTime Cutoff; }
    }
}
