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
        private readonly Label scanStatus = new Label();
        private Panel landingPanel;
        private Panel landingContent;
        private Panel sidebarPanel;
        private TableLayoutPanel bodyLayout;
        private Label dashboardCpuValue;
        private Label dashboardMemoryValue;
        private Label dashboardDriveValue;
        private Label dashboardHealthTitle;
        private Label dashboardHealthDescription;
        private Label dashboardStatusLabel;
        private Label dashboardStatusDetail;
        private MiniTrendLine cpuTrend;
        private MiniTrendLine memoryTrend;
        private MiniTrendLine driveTrend;
        private readonly TextBox composerText = new TextBox();
        private readonly Label composerHint = new Label();
        private readonly RoundedButton sendButton = new RoundedButton();
        private BackgroundWorker diskWorker;
        private int chatGeneration;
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
            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(1584, workArea.Width - 40), Math.Min(992, workArea.Height - 40));
            MinimumSize = new Size(960, 680);
            BackColor = ChatPalette.Window;
            ForeColor = ChatPalette.Text;
            Font = new Font("Segoe UI", 9F);
            DoubleBuffered = true;

            BuildWindow();
            Padding = new Padding(6);
            ApplyWindowRegion();
            Shown += delegate { AddWelcome(); };
            FormClosed += delegate
            {
                chatGeneration++;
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
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(72)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Panel titlebar = BuildTitlebar();
            TableLayoutPanel body = new TableLayoutPanel();
            body.Dock = DockStyle.Fill;
            body.Margin = Padding.Empty;
            body.Padding = Padding.Empty;
            body.ColumnCount = 2;
            body.RowCount = 1;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Scale(244)));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bodyLayout = body;
            sidebarPanel = BuildSidebar();
            TableLayoutPanel main = BuildMainPanel();
            body.Controls.Add(sidebarPanel, 0, 0);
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
            Panel brandArea = new Panel();
            brandArea.BackColor = ChatPalette.Sidebar;
            brandArea.Location = Point.Empty;
            brandArea.Size = new Size(Scale(244), Scale(72));
            brandArea.MouseDown += DragWindow;
            BrandMark brand = new BrandMark();
            brand.Location = new Point(Scale(14), Scale(18));
            brand.Size = new Size(Scale(36), Scale(36));
            brandArea.Controls.Add(brand);
            Label appName = new Label();
            appName.Text = "Nexus PC";
            appName.ForeColor = ChatPalette.Text;
            appName.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
            appName.Location = new Point(Scale(68), Scale(16));
            appName.Size = new Size(Scale(150), Scale(40));
            appName.TextAlign = ContentAlignment.MiddleLeft;
            appName.BackColor = Color.Transparent;
            appName.MouseDown += DragWindow;
            brandArea.Controls.Add(appName);
            Panel divider = new Panel();
            divider.BackColor = ChatPalette.Border;
            divider.Dock = DockStyle.Right;
            divider.Width = Scale(1);
            brandArea.Controls.Add(divider);
            bar.Controls.Add(brandArea);

            RoundedButton toggle = WindowButton("◫");
            toggle.Location = new Point(Scale(272), Scale(18));
            toggle.Size = new Size(Scale(38), Scale(36));
            toggle.Click += delegate
            {
                if (sidebarPanel == null || bodyLayout == null) return;
                bool show = !sidebarPanel.Visible;
                sidebarPanel.Visible = show;
                bodyLayout.ColumnStyles[0].Width = show ? Scale(244) : 0F;
            };
            bar.Controls.Add(toggle);
            Label title = new Label();
            title.Text = "Nexus Assistant";
            title.ForeColor = ChatPalette.Text;
            title.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
            title.Location = new Point(Scale(324), Scale(16));
            title.Size = new Size(Scale(260), Scale(40));
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.BackColor = Color.Transparent;
            title.MouseDown += DragWindow;
            bar.Controls.Add(title);

            RoundedButton runScan = new RoundedButton();
            runScan.Text = "Run scan";
            runScan.IconGlyph = "⛶";
            runScan.Primary = true;
            runScan.BorderColor = Color.FromArgb(95, 73, 132);
            runScan.Size = new Size(Scale(134), Scale(42));
            runScan.Location = new Point(0, Scale(15));
            runScan.CornerRadius = 9;
            runScan.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            runScan.Click += delegate { BeginSystemDriveAnalysis(); };
            bar.Controls.Add(runScan);

            RoundedButton minimize = WindowButton("–");
            minimize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            minimize.Location = new Point(Width - Scale(132), Scale(21));
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            bar.Controls.Add(minimize);
            RoundedButton maximize = WindowButton("□");
            maximize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            maximize.Location = new Point(Width - Scale(88), Scale(21));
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
            close.Location = new Point(Width - Scale(44), Scale(21));
            close.Click += delegate { Close(); };
            close.MouseEnter += delegate { close.FillColor = Color.FromArgb(128, 40, 40); };
            close.MouseLeave += delegate { close.FillColor = ChatPalette.Sidebar; };
            bar.Controls.Add(close);
            bar.Resize += delegate
            {
                close.Left = bar.ClientSize.Width - Scale(44);
                maximize.Left = close.Left - Scale(44);
                minimize.Left = maximize.Left - Scale(44);
                runScan.Left = Math.Max(Scale(600), minimize.Left - runScan.Width - Scale(24));
            };
            bar.MouseDown += DragWindow;
            return bar;
        }

        private RoundedButton WindowButton(string text)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.FillColor = ChatPalette.Sidebar;
            button.Size = new Size(Scale(38), Scale(36));
            button.Location = new Point(0, Scale(18));
            button.CornerRadius = 7;
            button.Font = new Font("Segoe UI", 12F);
            return button;
        }

        private Panel BuildSidebar()
        {
            Panel sidebar = new Panel();
            sidebar.Dock = DockStyle.Fill;
            sidebar.BackColor = ChatPalette.Sidebar;
            Panel edge = new Panel();
            edge.BackColor = ChatPalette.Border;
            edge.Dock = DockStyle.Right;
            edge.Width = Scale(1);
            sidebar.Controls.Add(edge);

            ToolTip tips = new ToolTip();
            RoundedButton newChat = new RoundedButton();
            newChat.Text = "New chat";
            newChat.IconGlyph = "+";
            newChat.TextAlign = ContentAlignment.MiddleLeft;
            newChat.Padding = new Padding(Scale(14), 0, 0, 0);
            newChat.FillColor = Color.FromArgb(31, 26, 43);
            newChat.BorderColor = Color.FromArgb(77, 60, 105);
            newChat.CornerRadius = 11;
            newChat.Size = new Size(Scale(220), Scale(44));
            newChat.Location = new Point(Scale(10), Scale(14));
            newChat.Click += delegate { ResetChat(); };
            sidebar.Controls.Add(newChat);
            tips.SetToolTip(newChat, "Start a new chat");

            AddSidebarHeading(sidebar, "WORKSPACE", Scale(82));
            AddNavButton(sidebar, tips, "◌", "Nexus Assistant", Scale(108), true, delegate { ResetChat(); });
            AddNavButton(sidebar, tips, "▱", "System overview", Scale(158), false, delegate { ShowMonitor(); });
            AddSidebarHeading(sidebar, "RECENT CHATS", Scale(226));
            AddRecentChat(sidebar, tips, "What’s using my storage?", Scale(260), delegate { BeginSystemDriveAnalysis(); });
            AddRecentChat(sidebar, tips, "Improve gaming performance", Scale(304), delegate { ShowPerformanceTips(); });

            RoundedPanel device = new RoundedPanel();
            device.FillColor = ChatPalette.Surface;
            device.BorderColor = ChatPalette.Border;
            device.CornerRadius = 11;
            device.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            device.Location = new Point(Scale(10), -Scale(72));
            device.Size = new Size(Scale(220), Scale(62));
            device.Click += delegate { ShowSystemInfo(); };
            Label deviceIcon = new Label();
            deviceIcon.Text = "▣";
            deviceIcon.ForeColor = ChatPalette.Muted;
            deviceIcon.Font = new Font("Segoe UI Symbol", 16F);
            deviceIcon.TextAlign = ContentAlignment.MiddleCenter;
            deviceIcon.Location = new Point(Scale(10), Scale(12));
            deviceIcon.Size = new Size(Scale(34), Scale(38));
            deviceIcon.BackColor = Color.Transparent;
            device.Controls.Add(deviceIcon);
            Label deviceName = new Label();
            deviceName.Text = "My PC";
            deviceName.ForeColor = ChatPalette.Text;
            deviceName.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            deviceName.Location = new Point(Scale(54), Scale(10));
            deviceName.Size = new Size(Scale(125), Scale(22));
            deviceName.BackColor = Color.Transparent;
            device.Controls.Add(deviceName);
            Label deviceStatus = new Label();
            deviceStatus.Text = "● Local device";
            deviceStatus.ForeColor = ChatPalette.Muted;
            deviceStatus.Font = new Font("Segoe UI", 8.5F);
            deviceStatus.Location = new Point(Scale(54), Scale(32));
            deviceStatus.Size = new Size(Scale(130), Scale(20));
            deviceStatus.BackColor = Color.Transparent;
            device.Controls.Add(deviceStatus);
            Label deviceArrow = new Label();
            deviceArrow.Text = "›";
            deviceArrow.ForeColor = ChatPalette.Muted;
            deviceArrow.Font = new Font("Segoe UI", 16F);
            deviceArrow.TextAlign = ContentAlignment.MiddleCenter;
            deviceArrow.Location = new Point(Scale(188), Scale(15));
            deviceArrow.Size = new Size(Scale(22), Scale(32));
            deviceArrow.BackColor = Color.Transparent;
            device.Controls.Add(deviceArrow);
            sidebar.Controls.Add(device);
            sidebar.Resize += delegate
            {
                device.Top = sidebar.ClientSize.Height - Scale(72);
                device.Width = Math.Max(Scale(180), sidebar.ClientSize.Width - Scale(20));
            };
            return sidebar;
        }

        private void AddSidebarHeading(Panel parent, string text, int y)
        {
            Label heading = new Label();
            heading.Text = text;
            heading.ForeColor = ChatPalette.Muted;
            heading.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
            heading.Location = new Point(Scale(16), y);
            heading.Size = new Size(Scale(205), Scale(18));
            heading.BackColor = Color.Transparent;
            parent.Controls.Add(heading);
        }

        private void AddNavButton(Panel parent, ToolTip tips, string glyph, string label, int y, bool selected, EventHandler click)
        {
            RoundedButton button = new RoundedButton();
            button.Text = label;
            button.IconGlyph = glyph;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(Scale(14), 0, Scale(6), 0);
            button.Font = new Font("Segoe UI", 9.3F, FontStyle.Regular);
            button.Size = new Size(Scale(220), Scale(44));
            button.Location = new Point(Scale(10), y);
            button.FillColor = selected ? Color.FromArgb(37, 34, 43) : ChatPalette.Sidebar;
            button.BorderColor = Color.Transparent;
            button.CornerRadius = 9;
            button.ForeColor = selected ? ChatPalette.Text : ChatPalette.Muted;
            button.AccentColor = selected ? ChatPalette.Accent : ChatPalette.Muted;
            button.Click += click;
            tips.SetToolTip(button, label);
            parent.Controls.Add(button);
        }

        private void AddRecentChat(Panel parent, ToolTip tips, string text, int y, EventHandler click)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.IconGlyph = "◌";
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(Scale(14), 0, Scale(4), 0);
            button.Font = new Font("Segoe UI", 8.7F);
            button.FillColor = ChatPalette.Sidebar;
            button.Size = new Size(Scale(220), Scale(40));
            button.Location = new Point(Scale(10), y);
            button.Click += click;
            tips.SetToolTip(button, text);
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
            main.RowCount = 3;
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(78)));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(42)));

            viewport.Dock = DockStyle.Fill;
            viewport.BackColor = ChatPalette.Window;
            viewport.AutoScroll = true;
            viewport.BorderStyle = BorderStyle.None;
            viewport.Controls.Add(messageCanvas);
            messageCanvas.BackColor = ChatPalette.Window;
            messageCanvas.Location = Point.Empty;
            viewport.Resize += delegate { ReflowMessages(); };

            Panel composer = BuildComposer();
            Panel foot = new Panel();
            foot.Dock = DockStyle.Fill;
            foot.BackColor = ChatPalette.Window;
            Label caption = new Label();
            caption.Text = "Local PC data stays on this device  ·  scans run only when you start them";
            caption.ForeColor = ChatPalette.Muted;
            caption.Font = new Font("Segoe UI", 8.5F);
            caption.Dock = DockStyle.Fill;
            caption.TextAlign = ContentAlignment.MiddleCenter;
            foot.Controls.Add(caption);

            main.Controls.Add(viewport, 0, 0);
            main.Controls.Add(composer, 0, 1);
            main.Controls.Add(foot, 0, 2);
            return main;
        }

        private Panel BuildComposer()
        {
            Panel composer = new Panel();
            composer.Dock = DockStyle.Fill;
            composer.BackColor = ChatPalette.Window;
            RoundedPanel shell = new RoundedPanel();
            shell.FillColor = ChatPalette.Bubble;
            shell.BorderColor = ChatPalette.Border;
            shell.CornerRadius = 15;
            shell.Location = new Point(0, Scale(7));
            shell.Size = new Size(Scale(748), Scale(58));
            composer.Controls.Add(shell);
            composerText.BorderStyle = BorderStyle.None;
            composerText.Multiline = true;
            composerText.AcceptsReturn = false;
            composerText.WordWrap = true;
            composerText.ScrollBars = ScrollBars.None;
            composerText.BackColor = ChatPalette.Bubble;
            composerText.ForeColor = ChatPalette.Text;
            composerText.Font = new Font("Segoe UI", 10F);
            composerText.Location = new Point(Scale(18), Scale(13));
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
            composerHint.Text = "Ask anything about your PC...";
            composerHint.ForeColor = ChatPalette.Muted;
            composerHint.Font = new Font("Segoe UI", 10F);
            composerHint.Location = composerText.Location;
            composerHint.Size = new Size(composerText.Width, Scale(30));
            composerHint.BackColor = ChatPalette.Bubble;
            composerHint.Cursor = Cursors.IBeam;
            composerHint.Click += delegate { composerText.Focus(); };
            shell.Controls.Add(composerHint);
            composerHint.BringToFront();
            sendButton.Text = "↑";
            sendButton.Primary = true;
            sendButton.Size = new Size(Scale(42), Scale(42));
            sendButton.CornerRadius = 10;
            sendButton.Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold);
            sendButton.Location = new Point(shell.Width - Scale(50), Scale(8));
            sendButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            sendButton.Click += delegate { SendPrompt(); };
            shell.Controls.Add(sendButton);
            shell.Resize += delegate
            {
                composerText.Width = Math.Max(Scale(100), shell.ClientSize.Width - Scale(82));
                composerHint.Width = composerText.Width;
                sendButton.Left = shell.ClientSize.Width - sendButton.Width - Scale(8);
            };
            composer.Resize += delegate
            {
                shell.Width = Math.Min(Scale(748), Math.Max(Scale(360), composer.ClientSize.Width - Scale(48)));
                shell.Left = (composer.ClientSize.Width - shell.Width) / 2;
            };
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
            chatGeneration++;
            if (diskWorker != null && diskWorker.IsBusy) diskWorker.CancelAsync();
            progressMessage = null;
            cancelScanButton = null;
            messages.Clear();
            landingPanel = null;
            landingContent = null;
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
            else if (request.Contains("performance") || request.Contains("gaming")) ShowPerformanceTips();
            else if (request.Contains("theme") || request.Contains("appearance") || request.Contains("windows setting")) ShowWindowsTools();
            else if (request.Contains("work setup") || request.Contains("work mode") || request.Contains("focus mode")) ShowWorkSetup();
            else if (request.Contains("pet") || request.Contains("niko") || request.Contains("companion")) ShowCompanionCard();
            else if (request.Contains("what can i clean") || request.Contains("suggest")) BeginFolderAnalysis(false);
            else AddAssistantText("I can analyze a folder you choose, review temporary files, show CPU/memory use, manage startup items and Windows appearance, check graphics drivers, or put Niko on your desktop, find duplicates, show system info, save a report, or turn on Work setup. Try a tool on the left or ask for one here.");
            suppressEcho = false;
        }

        private bool suppressEcho;

        private void ReflowMessages()
        {
            if (viewport.IsDisposed || messageCanvas.IsDisposed || !viewport.IsHandleCreated) return;
            int width = Math.Max(300, viewport.ClientSize.Width - (viewport.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0));
            if (messages.Count == 0 && landingPanel != null && !landingPanel.IsDisposed)
            {
                viewport.AutoScroll = false;
                messageCanvas.Location = Point.Empty;
                messageCanvas.Width = Math.Max(1, viewport.ClientSize.Width);
                messageCanvas.Height = Math.Max(1, viewport.ClientSize.Height);
                landingPanel.Size = messageCanvas.Size;
                viewport.AutoScrollMinSize = Size.Empty;
                viewport.AutoScrollPosition = Point.Empty;
                LayoutLandingPanel();
                return;
            }

            viewport.AutoScroll = true;
            int y = Scale(18);
            for (int i = 0; i < messages.Count; i++)
            {
                MessageEntry entry = messages[i];
                int available = Math.Max(Scale(300), width - Scale(80));
                int cardWidth = entry.FillColumn
                    ? Math.Min(entry.MaximumWidth, available)
                    : Math.Min(entry.Control.Width, Math.Min(entry.IsUser ? Scale(610) : Scale(860), available));
                entry.Control.Width = cardWidth;
                entry.Control.Left = entry.IsUser ? Math.Max(Scale(32), width - cardWidth - Scale(35)) : (entry.Centered ? Math.Max(Scale(24), (width - cardWidth) / 2) : entry.LeftInset);
                entry.BaseTop = y;
                entry.Control.Top = y + entry.Offset;
                y += entry.Control.Height + entry.SpacingAfter;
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

        private static bool MotionEnabled()
        {
            bool enabled;
            return !SystemInformation.HighContrast && SystemParametersInfo(0x1042, 0, out enabled, 0) && enabled;
        }

        private static void PlayMotion(Control owner, int duration, Action<double> frame)
        {
            if (owner == null || owner.IsDisposed || !MotionEnabled()) return;
            Timer timer = new Timer();
            timer.Interval = 16;
            System.Diagnostics.Stopwatch elapsed = System.Diagnostics.Stopwatch.StartNew();
            EventHandler dispose = null;
            dispose = delegate
            {
                owner.Disposed -= dispose;
                timer.Stop();
                timer.Dispose();
            };
            owner.Disposed += dispose;
            timer.Tick += delegate
            {
                double fraction = Math.Min(1.0, elapsed.Elapsed.TotalMilliseconds / duration);
                frame(1.0 - Math.Pow(1.0 - fraction, 3));
                if (fraction >= 1.0) dispose(owner, EventArgs.Empty);
            };
            frame(0);
            timer.Start();
        }

        [DllImport("user32.dll")] private static extern bool SystemParametersInfo(uint action, uint param, [MarshalAs(UnmanagedType.Bool)] out bool value, uint flags);
        [StructLayout(LayoutKind.Sequential)] private struct WindowRect { public int Left; public int Top; public int Right; public int Bottom; }
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);

        private sealed class MessageEntry { public Control Control; public bool IsUser; public bool Centered; public bool FillColumn; public int LeftInset; public int SpacingAfter; public int MaximumWidth; public int BaseTop; public int Offset; }
        private sealed class ScanOutcome { public string Root; public FileScanResult Large; public FileScanResult Temp; public RecycleBinInfo Recycle; public DateTime Cutoff; }
    }
}
