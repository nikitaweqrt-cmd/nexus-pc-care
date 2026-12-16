using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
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
            Size = new Size(1240, 820);
            MinimumSize = new Size(1080, 700);
            BackColor = ChatPalette.Window;
            ForeColor = ChatPalette.Text;
            Font = new Font("Segoe UI", 9.5F);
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
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250F));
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
            icon.Location = new Point(16, 5);
            icon.Size = new Size(20, 24);
            icon.TextAlign = ContentAlignment.MiddleCenter;
            icon.BackColor = Color.Transparent;
            icon.MouseDown += DragWindow;
            bar.Controls.Add(icon);
            Label appName = new Label();
            appName.Text = "Nexus PC Care";
            appName.ForeColor = ChatPalette.Text;
            appName.Font = new Font("Segoe UI", 8.5F);
            appName.Location = new Point(40, 5);
            appName.Size = new Size(140, 24);
            appName.TextAlign = ContentAlignment.MiddleLeft;
            appName.BackColor = Color.Transparent;
            appName.MouseDown += DragWindow;
            bar.Controls.Add(appName);

            RoundedButton minimize = WindowButton("–");
            minimize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            minimize.Location = new Point(Width - 132, 3);
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            bar.Controls.Add(minimize);
            RoundedButton maximize = WindowButton("□");
            maximize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            maximize.Location = new Point(Width - 88, 3);
            maximize.Click += delegate { Screen screen = Screen.FromHandle(Handle); Rectangle area = screen.WorkingArea; MaximizedBounds = new Rectangle(area.X - screen.Bounds.X, area.Y - screen.Bounds.Y, area.Width, area.Height); WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; ApplyWindowRegion(); };
            bar.Controls.Add(maximize);
            RoundedButton close = WindowButton("×");
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Location = new Point(Width - 44, 3);
            close.Click += delegate { Close(); };
            close.MouseEnter += delegate { close.FillColor = Color.FromArgb(128, 40, 40); };
            close.MouseLeave += delegate { close.FillColor = ChatPalette.Sidebar; };
            bar.Controls.Add(close);
            bar.Resize += delegate
            {
                close.Left = bar.ClientSize.Width - 44;
                maximize.Left = close.Left - 44;
                minimize.Left = maximize.Left - 44;
            };
            return bar;
        }

        private RoundedButton WindowButton(string text)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.FillColor = ChatPalette.Sidebar;
            button.Size = new Size(38, 28);
            button.Location = new Point(0, 3);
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
            logo.Text = "NEXUS";
            logo.Font = new Font("Segoe UI Semibold", 16F, FontStyle.Bold);
            logo.ForeColor = ChatPalette.Text;
            logo.Location = new Point(20, 18);
            logo.Size = new Size(205, 30);
            sidebar.Controls.Add(logo);
            Label subtitle = new Label();
            subtitle.Text = "Your local PC assistant";
            subtitle.Font = new Font("Segoe UI", 7.8F, FontStyle.Bold);
            subtitle.ForeColor = ChatPalette.Muted;
            subtitle.Location = new Point(22, 49);
            subtitle.Size = new Size(210, 20);
            sidebar.Controls.Add(subtitle);

            RoundedButton newChat = SideButton("＋   New chat", 83, true);
            newChat.Click += delegate { ResetChat(); };
            sidebar.Controls.Add(newChat);

            Label toolsLabel = new Label();
            toolsLabel.Text = "Tools";
            toolsLabel.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
            toolsLabel.ForeColor = ChatPalette.Muted;
            toolsLabel.Location = new Point(22, 145);
            toolsLabel.Size = new Size(204, 20);
            sidebar.Controls.Add(toolsLabel);

            AddSideTool(sidebar, "◫   Analyze disk", 170, delegate { BeginSystemDriveAnalysis(); });
            AddSideTool(sidebar, "◷   Review temporary files", 214, delegate { BeginTempAnalysis(); });
            AddSideTool(sidebar, "◉   PC monitor", 258, delegate { ShowMonitor(); });
            AddSideTool(sidebar, "▤   Startup apps", 302, delegate { ShowStartup(); });
            AddSideTool(sidebar, "◈   Windows settings", 346, delegate { ShowWindowsTools(); });
            AddSideTool(sidebar, "▦   Drivers", 390, delegate { ShowDrivers(); });
            AddSideTool(sidebar, "✦   Desktop companion", 434, delegate { ShowCompanionCard(); });

            AddSideTool(sidebar, "⧉   Find duplicates", 478, delegate { BeginDuplicateScan(); });
            AddSideTool(sidebar, "ⓘ   System info", 522, delegate { ShowSystemInfo(); });
            AddSideTool(sidebar, "▣   Save report", 566, delegate { SaveHealthReport(); });
            return sidebar;
        }

        private RoundedButton SideButton(string text, int y, bool primary)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(12, 0, 4, 0);
            button.Location = new Point(12, y);
            button.Size = new Size(226, 40);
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
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));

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
            title.Location = new Point(30, 16);
            title.Size = new Size(200, 24);
            header.Controls.Add(title);
            RoundedPanel cpuPill = AddStatusPill(header, cpuStatus, "CPU  —", 278, 12);
            RoundedPanel memoryPill = AddStatusPill(header, memoryStatus, "Memory  —", 382, 12);
            RoundedPanel drivePill = AddStatusPill(header, driveStatus, "Disk  —", 486, 12);
            header.Resize += delegate
            {
                int right = header.ClientSize.Width - 18;
                drivePill.Location = new Point(right - drivePill.Width, 12);
                memoryPill.Location = new Point(drivePill.Left - memoryPill.Width - 8, 12);
                cpuPill.Location = new Point(memoryPill.Left - cpuPill.Width - 8, 12);
                title.Width = Math.Max(170, cpuPill.Left - title.Left - 16);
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
            int totalWidth = labels.Sum(delegate(string label) { return label == "Duplicates" || label == "Windows look" ? 118 : (label == "Analyze disk" ? 100 : 92); }) + (labels.Length - 1) * 8;
            int left = Math.Max(20, (quick.Width - totalWidth) / 2);
            for (int i = 0; i < labels.Length; i++)
            {
                RoundedButton chip = new RoundedButton();
                chip.Text = labels[i];
                chip.Font = new Font("Segoe UI", 8F);
                chip.FillColor = ChatPalette.Window;
                chip.BorderColor = ChatPalette.Border;
                chip.Size = new Size(labels[i] == "Duplicates" || labels[i] == "Windows look" ? 118 : (labels[i] == "Analyze disk" ? 100 : 92), 32);
                chip.Location = new Point(left, 8);
                chip.CornerRadius = 14;
                chip.Click += actions[i];
                quick.Controls.Add(chip);
                left += chip.Width + 8;
            }
            quick.Resize += delegate
            {
                int x = Math.Max(20, (quick.ClientSize.Width - totalWidth) / 2);
                foreach (Control control in quick.Controls)
                {
                    control.Left = x;
                    x += control.Width + 8;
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
            shell.Location = new Point(24, 7);
            shell.Size = new Size(Width - 320, 70);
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
            composerText.Location = new Point(18, 16);
            composerText.Size = new Size(shell.Width - 94, 40);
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
            composerHint.Size = new Size(composerText.Width, 26);
            composerHint.BackColor = ChatPalette.Bubble;
            composerHint.Cursor = Cursors.IBeam;
            composerHint.Click += delegate { composerText.Focus(); };
            shell.Controls.Add(composerHint);
            composerHint.BringToFront();
            sendButton.Text = "↑";
            sendButton.Primary = true;
            sendButton.Size = new Size(42, 42);
            sendButton.CornerRadius = 21;
            sendButton.Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold);
            sendButton.Location = new Point(shell.Width - 57, 14);
            sendButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            sendButton.Click += delegate { SendPrompt(); };
            shell.Controls.Add(sendButton);
            shell.Resize += delegate
            {
                composerText.Width = Math.Max(100, shell.ClientSize.Width - 94);
                composerHint.Width = composerText.Width;
                sendButton.Left = shell.ClientSize.Width - sendButton.Width - 14;
            };
            composer.Resize += delegate { shell.Width = Math.Max(550, composer.ClientSize.Width - 48); };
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

        private void AddWelcome()
        {
            int width = Math.Min(820, Math.Max(360, viewport.ClientSize.Width - 90));
            RoundedPanel intro = new RoundedPanel();
            intro.FillColor = ChatPalette.Window;
            intro.BorderColor = Color.Transparent;
            intro.CornerRadius = 12;
            intro.Padding = Padding.Empty;
            intro.Size = new Size(width, 108);
            Label title = new Label();
            title.Text = "Hi, I’m Nexus";
            title.ForeColor = ChatPalette.Text;
            title.Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold);
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Location = new Point(8, 8);
            title.Size = new Size(width - 16, 42);
            title.BackColor = Color.Transparent;
            intro.Controls.Add(title);
            Label body = new Label();
            body.Text = "Your local PC care assistant. I can help you see what is using space and review safe cleanup options.";
            body.ForeColor = ChatPalette.Muted;
            body.Font = new Font("Segoe UI", 9.5F);
            body.TextAlign = ContentAlignment.MiddleCenter;
            body.Location = new Point(24, 55);
            body.Size = new Size(width - 48, 42);
            body.BackColor = Color.Transparent;
            intro.Controls.Add(body);
            AddMessageControl(intro, false, true, false);

            RoundedPanel card = AddAssistantCard("Start with a disk review", "Choose a drive or folder to find large files, review old temporary files, and check the Recycle Bin.", 172, delegate(RoundedPanel panel)
            {
                Label heading = panel.Controls.OfType<Label>().FirstOrDefault();
                Label description = panel.Controls.OfType<Label>().Skip(1).FirstOrDefault();
                if (heading != null) { heading.Location = new Point(160, 17); heading.Size = new Size(panel.Width - 182, 25); }
                if (description != null) { description.Location = new Point(160, 47); description.Size = new Size(panel.Width - 182, 38); }
                RoundedPanel iconPlate = new RoundedPanel();
                iconPlate.FillColor = ChatPalette.Bubble;
                iconPlate.BorderColor = ChatPalette.Border;
                iconPlate.CornerRadius = 22;
                iconPlate.Location = new Point(22, 26);
                iconPlate.Size = new Size(112, 112);
                Label icon = new Label();
                icon.Text = "▤";
                icon.ForeColor = ChatPalette.Accent;
                icon.Font = new Font("Segoe UI Symbol", 34F, FontStyle.Regular);
                icon.TextAlign = ContentAlignment.MiddleCenter;
                icon.Dock = DockStyle.Fill;
                icon.BackColor = Color.Transparent;
                iconPlate.Controls.Add(icon);
                panel.Controls.Add(iconPlate);
                AddCardButton(panel, "Analyze this PC", 160, 105, 135, delegate { BeginSystemDriveAnalysis(); }, true);
                AddCardButton(panel, "Choose a folder", 301, 105, 130, delegate { BeginFolderAnalysis(); }, false);
                AddCardButton(panel, "Review temp files", 437, 105, 145, delegate { BeginTempAnalysis(); }, false);
                AddCardButton(panel, "Show PC usage", 588, 105, 125, delegate { ShowMonitor(); }, false);
            });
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
            else if (request.Contains("pet") || request.Contains("niko") || request.Contains("companion")) ShowCompanionCard();
            else if (request.Contains("what can i clean") || request.Contains("suggest")) BeginFolderAnalysis(false);
            else AddAssistantText("I can analyze a folder you choose, review temporary files, show CPU/memory use, manage startup items and Windows appearance, check graphics drivers, or put Niko on your desktop, find duplicates, show system info, or save a report. Try a tool on the left or ask for one here.");
            suppressEcho = false;
        }

        private bool suppressEcho;

        private void AddUserText(string text)
        {
            if (suppressEcho) return;
            AddTextBubble(text, true);
        }

        private void AddAssistantText(string text)
        {
            AddTextBubble(text, false);
        }

        private void AddTextBubble(string text, bool user)
        {
            int maxWidth = Math.Min(user ? 610 : 730, Math.Max(360, viewport.ClientSize.Width - 90));
            Font font = new Font("Segoe UI", 9.7F);
            Size measured = TextRenderer.MeasureText(text, font, new Size(maxWidth - 38, 1000), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            RoundedPanel bubble = new RoundedPanel();
            bubble.FillColor = user ? Color.FromArgb(48, 48, 48) : ChatPalette.Window;
            bubble.BorderColor = Color.Transparent;
            bubble.CornerRadius = 18;
            bubble.Padding = new Padding(16, 13, 16, 13);
            bubble.Size = new Size(maxWidth, Math.Max(48, measured.Height + 28));
            Label label = new Label();
            label.Text = text;
            label.ForeColor = user ? ChatPalette.Text : Color.FromArgb(228, 228, 228);
            label.Font = font;
            label.Location = new Point(16, 13);
            label.Size = new Size(maxWidth - 32, measured.Height + 3);
            label.BackColor = Color.Transparent;
            bubble.Controls.Add(label);
            AddMessageControl(bubble, user);
        }

        private RoundedPanel AddAssistantCard(string title, string description, int height, Action<RoundedPanel> configure)
        {
            int width = Math.Min(860, Math.Max(440, viewport.ClientSize.Width - 90));
            RoundedPanel card = new RoundedPanel();
            card.FillColor = ChatPalette.Surface;
            card.BorderColor = Color.FromArgb(56, 56, 56);
            card.CornerRadius = 18;
            card.Size = new Size(width, height);
            Label head = new Label();
            head.Text = title;
            head.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            head.ForeColor = ChatPalette.Text;
            head.Location = new Point(18, 14);
            head.Size = new Size(width - 36, 22);
            head.BackColor = Color.Transparent;
            card.Controls.Add(head);
            if (!String.IsNullOrWhiteSpace(description))
            {
                Label body = new Label();
                body.Text = description;
                body.Font = new Font("Segoe UI", 8.8F);
                body.ForeColor = ChatPalette.Muted;
                body.Location = new Point(18, 40);
                body.Size = new Size(width - 36, 38);
                body.BackColor = Color.Transparent;
                card.Controls.Add(body);
            }
            if (configure != null) configure(card);
            AddMessageControl(card, false, true, true);
            return card;
        }

        private void AddMessageControl(Control control, bool user)
        {
            AddMessageControl(control, user, !user, false);
        }

        private void AddMessageControl(Control control, bool user, bool centered, bool fillColumn)
        {
            MessageEntry entry = new MessageEntry();
            entry.Control = control;
            entry.IsUser = user;
            entry.Centered = centered;
            entry.FillColumn = fillColumn;
            messages.Add(entry);
            messageCanvas.Controls.Add(control);
            ReflowMessages();
        }

        private void ReflowMessages()
        {
            if (viewport.IsDisposed || messageCanvas.IsDisposed || !viewport.IsHandleCreated) return;
            int width = Math.Max(300, viewport.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
            int y = 18;
            for (int i = 0; i < messages.Count; i++)
            {
                MessageEntry entry = messages[i];
                int maximum = entry.IsUser ? 610 : 860;
                int cardWidth = entry.FillColumn
                    ? Math.Min(maximum, Math.Max(340, width - 82))
                    : Math.Min(entry.Control.Width, Math.Max(300, width - 82));
                entry.Control.Width = cardWidth;
                entry.Control.Left = entry.IsUser ? Math.Max(32, width - cardWidth - 35) : (entry.Centered ? Math.Max(24, (width - cardWidth) / 2) : 35);
                entry.Control.Top = y;
                y += entry.Control.Height + 13;
            }
            messageCanvas.Width = width;
            messageCanvas.Height = Math.Max(viewport.ClientSize.Height, y + 10);
            viewport.AutoScrollMinSize = new Size(width, y + 10);
            viewport.AutoScrollPosition = new Point(0, Math.Max(0, y - viewport.ClientSize.Height));
        }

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

        private void BeginFolderAnalysis() { BeginFolderAnalysis(true); }

        private void BeginSystemDriveAnalysis() { BeginSystemDriveAnalysis(true); }

        private void BeginSystemDriveAnalysis(bool addUserMessage)
        {
            if (diskWorker != null && diskWorker.IsBusy) { AddAssistantText("A disk scan is already running. Cancel it or wait for the current review to finish."); return; }
            string systemPath = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string root = String.IsNullOrEmpty(systemPath) ? null : Path.GetPathRoot(systemPath);
            if (String.IsNullOrEmpty(root)) { AddAssistantText("Windows could not identify the system drive. Choose a drive or folder to scan instead."); BeginFolderAnalysis(); return; }
            if (addUserMessage) AddUserText("Analyze my system drive " + root);
            StartDiskScan(root);
        }

        private void BeginFolderAnalysis(bool addUserMessage)
        {
            if (diskWorker != null && diskWorker.IsBusy) { AddAssistantText("A disk scan is already running. Cancel it or wait for the current review to finish."); return; }
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Choose a drive or folder for a read-only scan. Selecting a drive root gives a broader review and may take longer. Nexus reads file names, sizes and dates only, plus your temporary files; nothing is deleted during a scan.";
                dialog.ShowNewFolderButton = false;
                dialog.SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (addUserMessage) AddUserText("Analyze this folder: " + dialog.SelectedPath);
                StartDiskScan(dialog.SelectedPath);
            }
        }

        private void BeginTempAnalysis() { BeginTempAnalysis(true); }

        private void BeginTempAnalysis(bool addUserMessage)
        {
            if (diskWorker != null && diskWorker.IsBusy) { AddAssistantText("A disk scan is already running. Cancel it or wait for the current review to finish."); return; }
            if (addUserMessage) AddUserText("Review my temporary files");
            StartDiskScan(null);
        }

        private void StartDiskScan(string root)
        {
            bool wholeDrive = !String.IsNullOrEmpty(root) && String.Equals(Path.GetPathRoot(root), root, StringComparison.OrdinalIgnoreCase);
            string scanDescription = root == null
                ? "Looking for temporary files older than seven days and checking the Recycle Bin."
                : wholeDrive
                    ? "Scanning " + root + " for large files. A whole-drive scan can take longer; cancel any time. File contents are never opened."
                    : "Looking for large files in " + root + ". File contents are never opened."
                        + " Old temporary files and the Recycle Bin are checked separately.";
            RoundedPanel progressCard = AddAssistantCard("Checking your disk", scanDescription, 112, delegate(RoundedPanel card)
            {
                progressMessage = new Label();
                progressMessage.Text = "Scan started…";
                progressMessage.ForeColor = ChatPalette.Muted;
                progressMessage.Location = new Point(18, 78);
                progressMessage.Size = new Size(520, 20);
                progressMessage.BackColor = Color.Transparent;
                card.Controls.Add(progressMessage);
                cancelScanButton = new RoundedButton();
                cancelScanButton.Text = "Cancel";
                cancelScanButton.Size = new Size(100, 34);
                cancelScanButton.Location = new Point(card.Width - 122, 67);
                cancelScanButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                cancelScanButton.Click += delegate { if (diskWorker != null && diskWorker.IsBusy) diskWorker.CancelAsync(); };
                card.Controls.Add(cancelScanButton);
            });

            DateTime cutoff = DateTime.Now.AddDays(-7);
            BackgroundWorker worker = new BackgroundWorker();
            worker.WorkerReportsProgress = true;
            worker.WorkerSupportsCancellation = true;
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                BackgroundWorker background = (BackgroundWorker)sender;
                string selectedRoot = (string)e.Argument;
                ScanOutcome outcome = new ScanOutcome();
                outcome.Root = selectedRoot;
                Func<bool> cancelled = delegate { return background.CancellationPending; };
                Action<int> progress = delegate(int count) { if (!background.CancellationPending) background.ReportProgress(count); };
                if (!String.IsNullOrEmpty(selectedRoot)) outcome.Large = CleanupService.ScanLargeFiles(selectedRoot, 100L * 1024 * 1024, cancelled, progress);
                if (background.CancellationPending) { e.Cancel = true; return; }
                outcome.Temp = CleanupService.ScanTempFiles(cutoff, cancelled, progress);
                if (background.CancellationPending) { e.Cancel = true; return; }
                outcome.Recycle = CleanupService.GetRecycleBinInfo();
                outcome.Cutoff = cutoff;
                e.Result = outcome;
            };
            worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e)
            {
                if (progressMessage != null && !progressMessage.IsDisposed) progressMessage.Text = "Scanned " + e.ProgressPercentage.ToString("N0") + " files…";
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (cancelScanButton != null && !cancelScanButton.IsDisposed) cancelScanButton.Enabled = false;
                if (progressMessage != null && !progressMessage.IsDisposed) progressMessage.Text = "Scan finished.";
                if (e.Cancelled) { AddAssistantText("Scan cancelled. No files were changed."); return; }
                if (e.Error != null) { AddAssistantText("The scan could not finish: " + e.Error.Message + ". No files were changed."); return; }
                lastScan = (ScanOutcome)e.Result;
                latestTemp = lastScan.Temp;
                latestLarge = lastScan.Large == null ? new List<FileRecord>() : lastScan.Large.Files;
                latestRecycle = lastScan.Recycle;
                ShowDiskRecommendations(lastScan);
            };
            diskWorker = worker;
            worker.RunWorkerAsync(root);
        }

        private void ShowDiskRecommendations(ScanOutcome result)
        {
            int largeCount = result.Large == null ? 0 : result.Large.Files.Count;
            int totalLarge = result.Large == null ? 0 : result.Large.MatchCount;
            string summary = "Old temporary files: " + result.Temp.FileCount.ToString("N0") + " · " + FormatBytes(result.Temp.TotalBytes) + "\n" +
                "Large files in scanned location: " + totalLarge.ToString("N0") + " · " + largeCount + " shown\n" +
                "Recycle Bin: " + (result.Recycle == null ? "unavailable" : result.Recycle.Items.ToString("N0") + " items · " + FormatBytes(result.Recycle.Bytes));
            string guidance = result.Temp.FileCount == 0 && largeCount == 0 && (result.Recycle == null || result.Recycle.Items == 0)
                ? "I found no cleanup candidates in these checks."
                : "Suggestions are based on age and size only. Large files may be important, so inspect them before removing anything.";

            AddAssistantCard("Disk review · " + DisplayScanLocation(result.Root), guidance, 264, delegate(RoundedPanel card)
            {
                Label summaryLabel = new Label();
                summaryLabel.Text = summary;
                summaryLabel.Font = new Font("Segoe UI", 8.8F);
                summaryLabel.ForeColor = ChatPalette.Text;
                summaryLabel.Location = new Point(18, 84);
                summaryLabel.Size = new Size(650, 62);
                summaryLabel.BackColor = Color.Transparent;
                card.Controls.Add(summaryLabel);

                AddCardButton(card, "Review old temp files", 18, 174, 165, delegate { ReviewTempFiles(result.Temp, result.Cutoff); }, result.Temp.FileCount > 0);
                AddCardButton(card, "Show largest files", 192, 174, 150, delegate { ShowLargeFiles(result); }, largeCount > 0);
                AddCardButton(card, "Empty Recycle Bin…", 352, 174, 150, delegate { EmptyRecycleBin(result.Recycle); }, result.Recycle != null && result.Recycle.Items > 0);
                AddCardButton(card, "Scan another folder", 512, 174, 170, delegate { BeginFolderAnalysis(); }, true);
            });

            if (result.Temp.FileCount > 0) AddAssistantText("You can review temporary files older than seven days. Changed or newer files will be skipped if you later choose to remove them.");
            if (largeCount > 0) AddAssistantText("I found large files in the folder you selected. Size does not tell me whether a file is safe to delete; open the location and decide yourself.");
        }

        private void ReviewTempFiles(FileScanResult result, DateTime cutoff)
        {
            if (result == null || result.Files.Count == 0) { AddAssistantText("There are no listed temporary files to review. Scan again to refresh this result."); return; }
            int rows = Math.Min(12, result.Files.Count);
            int height = 210 + rows * 24;
            AddAssistantCard("Review old temporary files", "Select only files you recognize as disposable. Nexus rechecks each file before removal.", height, delegate(RoundedPanel card)
            {
                CheckedListBox list = MakeChecklist(18, 83, card.Width - 36, rows * 24 + 2);
                list.IntegralHeight = false;
                for (int i = 0; i < Math.Min(200, result.Files.Count); i++) list.Items.Add(new TempChoice(result.Files[i]));
                card.Controls.Add(list);
                int buttonY = 92 + rows * 24;
                AddCardButton(card, "Select all", 18, buttonY, 110, delegate { for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, true); }, true);
                AddCardButton(card, "Remove selected", 138, buttonY, 150, delegate
                {
                    List<FileRecord> selected = list.CheckedItems.Cast<TempChoice>().Select(delegate(TempChoice x) { return x.Record; }).ToList();
                    if (selected.Count == 0) { AddAssistantText("Select one or more files first."); return; }
                    long estimate = selected.Sum(delegate(FileRecord x) { return x.SizeBytes; });
                    string prompt = "Permanently delete " + selected.Count + " selected temporary files (about " + FormatBytes(estimate) + ")? This cannot be undone.";
                    if (MessageBox.Show(this, prompt, "Confirm cleanup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                    long freed;
                    int skipped;
                    int deleted = CleanupService.DeleteSelectedTempFiles(selected, DateTime.Now.AddDays(-7), out freed, out skipped);
                    AddAssistantText("Removed " + deleted + " files and freed about " + FormatBytes(freed) + "." + (skipped > 0 ? " " + skipped + " were skipped because they changed, became recent, or could not be removed." : ""));
                }, true);
                AddCardButton(card, "Scan again", 300, buttonY, 115, delegate { BeginTempAnalysis(); }, true);
            });
        }

        private void ShowLargeFiles(ScanOutcome result)
        {
            if (result == null || result.Large == null || result.Large.Files.Count == 0) { AddAssistantText("No large files were found in the selected folder."); return; }
            int count = Math.Min(7, result.Large.Files.Count);
            AddAssistantCard("Largest files · " + DisplayScanLocation(result.Root), "These files are only candidates for review. Nexus does not delete large files.", 115 + count * 36, delegate(RoundedPanel card)
            {
                for (int i = 0; i < count; i++)
                {
                    FileRecord file = result.Large.Files[i];
                    Label name = new Label();
                    name.Text = Path.GetFileName(file.Path) + "  ·  " + FormatBytes(file.SizeBytes);
                    name.Location = new Point(18, 82 + i * 36);
                    name.Size = new Size(card.Width - 145, 26);
                    name.ForeColor = ChatPalette.Text;
                    name.Font = new Font("Segoe UI", 8.5F);
                    name.BackColor = Color.Transparent;
                    name.AutoEllipsis = true;
                    name.Tag = file.Path;
                    card.Controls.Add(name);
                    RoundedButton show = new RoundedButton();
                    show.Text = "Show in Explorer";
                    show.Size = new Size(128, 28);
                    show.Location = new Point(card.Width - 148, 80 + i * 36);
                    show.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                    show.Font = new Font("Segoe UI", 7.8F);
                    show.Click += delegate { ShowInExplorer(file.Path); };
                    card.Controls.Add(show);
                }
            });
        }

        private void EmptyRecycleBin(RecycleBinInfo info)
        {
            if (info == null || info.Items == 0) { AddAssistantText("The Recycle Bin is empty or unavailable."); return; }
            string prompt = "Permanently remove " + info.Items.ToString("N0") + " Recycle Bin items (about " + FormatBytes(info.Bytes) + ") from all drives? This cannot be undone.";
            if (MessageBox.Show(this, prompt, "Empty Recycle Bin", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            string error;
            if (CleanupService.EmptyRecycleBin(out error)) AddAssistantText("The Recycle Bin was emptied.");
            else AddAssistantText(error);
        }

        private void ShowMonitor()
        {
            AddUserText("Show my PC usage");
            MonitorSnapshot snapshot;
            try { snapshot = monitor.ReadSnapshot(); }
            catch (Exception ex) { AddAssistantText("Windows could not read the current system usage: " + ex.Message); return; }
            AddAssistantCard("Current PC usage", "A live snapshot from Windows on this device.", 264, delegate(RoundedPanel card)
            {
                AddStat(card, "CPU", snapshot.CpuAvailable ? snapshot.CpuPercent.ToString("F0") + "%" : "Unavailable", 18, 88);
                AddStat(card, "MEMORY", snapshot.MemoryTotalGb > 0 ? snapshot.MemoryPercent.ToString("F0") + "%  ·  " + snapshot.MemoryUsedGb.ToString("F1") + " / " + snapshot.MemoryTotalGb.ToString("F1") + " GB" : "Unavailable", 360, 88);
                AddStat(card, "SYSTEM DRIVE", snapshot.DriveTotalGb > 0 ? snapshot.DrivePercent.ToString("F0") + "% full  ·  " + snapshot.DriveUsedGb.ToString("F0") + " / " + snapshot.DriveTotalGb.ToString("F0") + " GB" : "Unavailable", 18, 139);
                AddStat(card, "DISK ACTIVITY", snapshot.DiskCounterAvailable ? FormatBytes((long)snapshot.DiskBytesPerSecond) + "/s" : "Unavailable", 360, 139);
                string busy = String.Join("  ·  ", snapshot.TopProcesses.Take(3).Select(delegate(ProcessMetric p) { return p.Name + " " + p.CpuPercent.ToString("F1") + "%"; }).ToArray());
                Label processes = new Label();
                processes.Text = "Busy now: " + (String.IsNullOrEmpty(busy) ? "No process data" : busy);
                processes.ForeColor = ChatPalette.Muted;
                processes.Font = new Font("Segoe UI", 8.4F);
                processes.Location = new Point(18, 194);
                processes.Size = new Size(card.Width - 36, 22);
                processes.BackColor = Color.Transparent;
                card.Controls.Add(processes);
                AddCardButton(card, "Refresh", 18, 216, 100, delegate { ShowMonitor(); }, false);
                AddCardButton(card, "Open Task Manager", 130, 216, 155, delegate { StartExternal("taskmgr.exe", ""); }, false);
            });
        }

        private void AddStat(RoundedPanel parent, string title, string value, int x, int y)
        {
            Label heading = new Label();
            heading.Text = title;
            heading.ForeColor = ChatPalette.Muted;
            heading.Font = new Font("Segoe UI Semibold", 7.8F, FontStyle.Bold);
            heading.Location = new Point(x, y);
            heading.Size = new Size(310, 18);
            heading.BackColor = Color.Transparent;
            parent.Controls.Add(heading);
            Label reading = new Label();
            reading.Text = value;
            reading.ForeColor = ChatPalette.Text;
            reading.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            reading.Location = new Point(x, y + 20);
            reading.Size = new Size(320, 24);
            reading.BackColor = Color.Transparent;
            reading.AutoEllipsis = true;
            parent.Controls.Add(reading);
        }

        private void ShowStartup()
        {
            AddUserText("Review startup apps");
            List<StartupItem> items;
            try { items = WindowsActions.GetStartupItems(); }
            catch (Exception ex) { AddAssistantText("Startup items could not be read: " + ex.Message); return; }
            if (items.Count == 0) { AddAssistantText("No current-user startup entries were found. Nexus only manages entries for this Windows account."); return; }
            int rows = Math.Min(10, items.Count);
            AddAssistantCard("Startup apps · this Windows account", "Turn off only entries you recognize. Nexus saves a restore copy.", 160 + rows * 24, delegate(RoundedPanel card)
            {
                CheckedListBox list = MakeChecklist(18, 83, card.Width - 36, rows * 24 + 2);
                for (int i = 0; i < rows; i++) list.Items.Add(new StartupChoice(items[i]));
                card.Controls.Add(list);
                int y = 92 + rows * 24;
                AddCardButton(card, "Turn off selected", 18, y, 145, delegate { ChangeStartup(list, false); }, true);
                AddCardButton(card, "Restore selected", 174, y, 145, delegate { ChangeStartup(list, true); }, false);
                AddCardButton(card, "Refresh", 330, y, 96, delegate { ShowStartup(); }, false);
            });
        }

        private void ChangeStartup(CheckedListBox list, bool enable)
        {
            List<StartupItem> selected = list.CheckedItems.Cast<StartupChoice>().Select(delegate(StartupChoice x) { return x.Item; }).Where(delegate(StartupItem x) { return x.Enabled != enable; }).ToList();
            if (selected.Count == 0) { AddAssistantText("Select startup entries that are currently " + (enable ? "off" : "on") + " first."); return; }
            string action = enable ? "restore" : "turn off";
            if (MessageBox.Show(this, "" + action.Substring(0, 1).ToUpperInvariant() + action.Substring(1) + " " + selected.Count + " selected startup item(s)?", "Confirm startup change", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int changed = 0;
            foreach (StartupItem item in selected)
            {
                string error;
                if (WindowsActions.SetStartupEnabled(item, enable, out error)) changed++;
                else AddAssistantText(item.Name + " was left unchanged: " + error);
            }
            AddAssistantText(changed + " startup item(s) changed. You can restore saved entries from Startup apps.");
        }

        private void ShowWindowsTools()
        {
            AddUserText("Show Windows appearance and power settings");
            List<PowerPlan> plans = new List<PowerPlan>();
            try { plans = WindowsActions.GetPowerPlans(); } catch { }
            AddAssistantCard("Windows appearance and power", "These controls affect your Windows account or selected existing power plan. You can restore the previous appearance and power plan.", 276, delegate(RoundedPanel card)
            {
                AddCardButton(card, "Nexus Dark", 18, 91, 122, delegate { ApplyAppearance(true, false); }, true);
                AddCardButton(card, "Clean Light", 150, 91, 122, delegate { ApplyAppearance(false, true); }, false);
                AddCardButton(card, "Restore appearance", 282, 91, 160, delegate { RestoreAppearance(); }, false);
                AddCardButton(card, "Personalization", 452, 91, 138, delegate { OpenSettings("ms-settings:personalization"); }, false);
                AddCardButton(card, "Storage settings", 18, 137, 138, delegate { OpenSettings("ms-settings:storage"); }, false);
                AddCardButton(card, "Installed apps", 166, 137, 128, delegate { OpenSettings("ms-settings:appsfeatures"); }, false);
                Label planLabel = new Label();
                planLabel.Text = "POWER PLAN";
                planLabel.ForeColor = ChatPalette.Muted;
                planLabel.Font = new Font("Segoe UI Semibold", 7.8F, FontStyle.Bold);
                planLabel.Location = new Point(18, 192);
                planLabel.Size = new Size(130, 18);
                planLabel.BackColor = Color.Transparent;
                card.Controls.Add(planLabel);
                ComboBox combo = MakeDarkCombo();
                combo.Location = new Point(18, 213);
                combo.Size = new Size(270, 32);
                foreach (PowerPlan plan in plans) combo.Items.Add(plan);
                string active = WindowsActions.GetActivePowerPlanGuid();
                for (int i = 0; i < combo.Items.Count; i++) if (String.Equals(((PowerPlan)combo.Items[i]).Guid, active, StringComparison.OrdinalIgnoreCase)) combo.SelectedIndex = i;
                card.Controls.Add(combo);
                AddCardButton(card, "Apply plan", 302, 211, 115, delegate { ApplyPowerPlan(combo); }, true);
                AddCardButton(card, "Restore plan", 426, 211, 130, delegate { RestorePowerPlan(); }, false);
            });
        }

        private void ApplyAppearance(bool dark, bool transparency)
        {
            string preset = dark ? "Nexus Dark" : "Clean Light";
            if (MessageBox.Show(this, "Apply " + preset + " to your Windows account? Your current appearance will be saved for Restore.", "Apply Windows appearance", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.ApplyAppearance(dark, transparency, out error)) AddAssistantText(preset + " applied. Windows may take a moment to update every area.");
            else AddAssistantText("The appearance could not be changed: " + error);
        }

        private void RestoreAppearance()
        {
            if (MessageBox.Show(this, "Restore the appearance saved before the first Nexus preset?", "Restore appearance", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.RestoreAppearance(out error)) AddAssistantText("Previous Windows appearance restored.");
            else AddAssistantText(error);
        }

        private void ApplyPowerPlan(ComboBox combo)
        {
            PowerPlan plan = combo.SelectedItem as PowerPlan;
            if (plan == null) { AddAssistantText("Choose an existing Windows power plan first."); return; }
            if (MessageBox.Show(this, "Switch to “" + plan.Name + "”? High performance can use more battery and create more heat. Your current plan will be saved.", "Change power plan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.SetPowerPlan(plan.Guid, out error)) AddAssistantText("Power plan changed to " + plan.Name + ". Use Restore plan to undo.");
            else AddAssistantText("The power plan was not changed: " + error);
        }

        private void RestorePowerPlan()
        {
            if (MessageBox.Show(this, "Restore the power plan saved before the last Nexus change?", "Restore power plan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.RestorePowerPlan(out error)) AddAssistantText("Previous power plan restored.");
            else AddAssistantText(error);
        }

        private ComboBox MakeDarkCombo()
        {
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = 23;
            combo.DropDownHeight = 200;
            combo.IntegralHeight = false;
            combo.BackColor = ChatPalette.Bubble;
            combo.ForeColor = ChatPalette.Text;
            combo.Font = new Font("Segoe UI", 8.7F);
            combo.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                using (SolidBrush fill = new SolidBrush(ChatPalette.Bubble)) e.Graphics.FillRectangle(fill, e.Bounds);
                TextRenderer.DrawText(e.Graphics, combo.Items[e.Index].ToString(), combo.Font, Rectangle.Inflate(e.Bounds, -7, 0), ChatPalette.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            return combo;
        }

        private void ShowDrivers()
        {
            AddUserText("Check my graphics drivers");
            GraphicsScanResult scan;
            try { scan = DriverService.ScanGraphicsDevices(); }
            catch (Exception ex) { AddAssistantText("Windows could not read graphics driver details: " + ex.Message); return; }
            bool nvidia = scan.Devices.Any(delegate(GraphicsDriver d) { return d.DeviceName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 || d.Manufacturer.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0; });
            int height = 178 + Math.Min(3, scan.Devices.Count) * 35;
            AddAssistantCard("Graphics driver check", "Current details from Windows. Nexus does not call a driver outdated based only on its date.", height, delegate(RoundedPanel card)
            {
                if (scan.Devices.Count == 0)
                {
                    Label empty = new Label();
                    empty.Text = String.IsNullOrEmpty(scan.Warning) ? "Windows did not report a graphics device." : scan.Warning;
                    empty.ForeColor = ChatPalette.Muted;
                    empty.Location = new Point(18, 85);
                    empty.Size = new Size(card.Width - 36, 30);
                    empty.BackColor = Color.Transparent;
                    card.Controls.Add(empty);
                }
                for (int i = 0; i < Math.Min(3, scan.Devices.Count); i++)
                {
                    GraphicsDriver driver = scan.Devices[i];
                    Label row = new Label();
                    string date = driver.DriverDate.HasValue ? driver.DriverDate.Value.ToString("yyyy-MM-dd") : "date not reported";
                    row.Text = driver.DeviceName + " · v" + (String.IsNullOrEmpty(driver.Version) ? "version unavailable" : driver.Version) + " · " + date + (driver.ProblemCode == 0 ? " · no Windows device warning" : " · Windows warning " + driver.ProblemCode);
                    row.ForeColor = driver.ProblemCode == 0 ? ChatPalette.Text : Color.FromArgb(236, 177, 99);
                    row.Font = new Font("Segoe UI", 8.2F);
                    row.Location = new Point(18, 83 + i * 34);
                    row.Size = new Size(card.Width - 36, 29);
                    row.AutoEllipsis = true;
                    row.BackColor = Color.Transparent;
                    card.Controls.Add(row);
                }
                int y = 83 + Math.Min(3, scan.Devices.Count) * 34;
                AddCardButton(card, nvidia ? (DriverService.FindNvidiaApp() == null ? "Get NVIDIA App" : "Open NVIDIA App") : "NVIDIA GPU not found", 18, y, 175, delegate { OpenNvidiaApp(nvidia); }, nvidia, nvidia);
                AddCardButton(card, "Windows driver updates", 205, y, 185, delegate { OpenSettings("ms-settings:windowsupdate-optionalupdates"); }, true);
            });
            AddAssistantText("For an NVIDIA GPU, open NVIDIA App → Drivers to check the compatible Game Ready or Studio offer and review its notes before installing. Nexus does not download or install driver packages itself.");
        }

        private void OpenNvidiaApp(bool hasNvidia)
        {
            if (!hasNvidia) return;
            try
            {
                string path = DriverService.FindNvidiaApp();
                if (path == null) Process.Start(new ProcessStartInfo("https://www.nvidia.com/en-us/software/nvidia-app/") { UseShellExecute = true });
                else Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex) { AddAssistantText("NVIDIA App could not be opened: " + ex.Message); }
        }

        private void ShowCompanionCard()
        {
            AddUserText("Put Niko on my desktop");
            AddAssistantCard("Meet Niko", "Niko is a small animated robot. Drag him around, click for a local PC tip, or right-click to hide him or reopen Nexus.", 150, delegate(RoundedPanel card)
            {
                PictureBox picture = new PictureBox();
                picture.Image = PetArtwork.LoadOpenFrame();
                picture.SizeMode = PictureBoxSizeMode.Zoom;
                picture.Location = new Point(18, 76);
                picture.Size = new Size(68, 68);
                picture.BackColor = Color.Transparent;
                card.Controls.Add(picture);
                AddCardButton(card, "Show Niko", 105, 91, 110, delegate { ShowPet(); }, true);
                AddCardButton(card, "Ask for a tip", 225, 91, 125, delegate { ShowPet(); companion.ShowTip(); }, false);
            });
        }

        private void ShowPet()
        {
            if (companion == null || companion.IsDisposed)
            {
                companion = new DesktopPetForm(delegate { Show(); Activate(); });
                companion.FormClosed += delegate { companion = null; };
            }
            companion.Show();
            companion.Activate();
        }

        private CheckedListBox MakeChecklist(int x, int y, int width, int height)
        {
            CheckedListBox list = new CheckedListBox();
            list.CheckOnClick = true;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = 23;
            list.BackColor = ChatPalette.Bubble;
            list.ForeColor = ChatPalette.Text;
            list.BorderStyle = BorderStyle.None;
            list.Location = new Point(x, y);
            list.Size = new Size(width, height);
            list.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            list.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                using (SolidBrush fill = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? ChatPalette.Hover : ChatPalette.Bubble)) e.Graphics.FillRectangle(fill, e.Bounds);
                ControlPaint.DrawCheckBox(e.Graphics, new Rectangle(e.Bounds.Left + 5, e.Bounds.Top + 3, 16, 16), list.GetItemChecked(e.Index) ? ButtonState.Checked : ButtonState.Normal);
                TextRenderer.DrawText(e.Graphics, list.Items[e.Index].ToString(), list.Font, new Rectangle(e.Bounds.Left + 28, e.Bounds.Top, e.Bounds.Width - 32, e.Bounds.Height), ChatPalette.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            return list;
        }

        private void AddCardButton(RoundedPanel parent, string text, int x, int y, int width, EventHandler click, bool primary, bool enabled = true)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.Size = new Size(width, 34);
            button.Location = new Point(x, y);
            button.Primary = primary;
            button.CornerRadius = 14;
            button.Enabled = enabled;
            button.Click += click;
            parent.Controls.Add(button);
        }

        private static string DisplayScanLocation(string root)
        {
            if (String.IsNullOrEmpty(root)) return "temporary files";
            string driveRoot = Path.GetPathRoot(root);
            if (String.Equals(root, driveRoot, StringComparison.OrdinalIgnoreCase)) return root;
            string name = Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            return String.IsNullOrEmpty(name) ? root : name;
        }

        private void ShowInExplorer(string path)
        {
            try { Process.Start("explorer.exe", "/select,\"" + path + "\""); }
            catch (Exception ex) { AddAssistantText("Explorer could not open that location: " + ex.Message); }
        }

        private void OpenSettings(string uri)
        {
            try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
            catch (Exception ex) { AddAssistantText("Windows Settings could not be opened: " + ex.Message); }
        }

        private void StartExternal(string file, string arguments)
        {
            try { Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = true }); }
            catch (Exception ex) { AddAssistantText("Could not open " + file + ": " + ex.Message); }
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;
            string[] units = new string[] { "B", "KB", "MB", "GB", "TB" };
            double value = bytes;
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
            return value.ToString(value >= 10 || unit == 0 ? "F0" : "F1") + " " + units[unit];
        }

        [StructLayout(LayoutKind.Sequential)] private struct WindowRect { public int Left; public int Top; public int Right; public int Bottom; }
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);

        private sealed class MessageEntry { public Control Control; public bool IsUser; public bool Centered; public bool FillColumn; }
        private sealed class ScanOutcome { public string Root; public FileScanResult Large; public FileScanResult Temp; public RecycleBinInfo Recycle; public DateTime Cutoff; }
        private sealed class TempChoice
        {
            public FileRecord Record;
            public TempChoice(FileRecord record) { Record = record; }
            public override string ToString() { return Path.GetFileName(Record.Path) + "  ·  " + FormatBytes(Record.SizeBytes); }
        }
        private sealed class StartupChoice
        {
            public StartupItem Item;
            public StartupChoice(StartupItem item) { Item = item; }
            public override string ToString() { return (Item.Enabled ? "ON" : "OFF · saved") + "  ·  " + Item.Name + "  ·  " + Item.Source; }
        }
    }
}
