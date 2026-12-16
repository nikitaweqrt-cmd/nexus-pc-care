using System;
using System.Collections.Generic;
using System.ComponentModel;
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
        private const int SbVert = 1;
        private const int HtLeft = 10, HtRight = 11, HtTop = 12, HtTopLeft = 13, HtTopRight = 14;
        private const int HtBottom = 15, HtBottomLeft = 16, HtBottomRight = 17;
        private const int ExpandedSidebarWidth = 240;
        private const int CollapsedSidebarWidth = 64;
        private List<MessageEntry> messages = new List<MessageEntry>();
        private readonly Panel viewport = new Panel();
        private Panel messageCanvas = new Panel();
        private Panel landingPanel;
        private Panel landingContent;
        private TableLayoutPanel bodyLayout;
        private Panel sidebarPanel;
        private Panel headerBrandArea;
        private Label headerBrandName;
        private Label headerTitle;
        private RoundedButton sidebarToggleButton;
        private RoundedButton newChatButton;
        private Label recentHeading;
        private Panel recentItemsPanel;
        private Label localStatus;
        private readonly List<ConversationSession> conversations = new List<ConversationSession>();
        private ConversationSession currentConversation;
        private bool sidebarCollapsed;
        private bool sidebarAnimating;
        private int sidebarAnimationVersion;
        private RoundedButton chatNavigation;
        private RoundedButton monitorNavigation;
        private RoundedButton settingsNavigation;
        private RoundedButton nikoNavigation;
        private ToolTip sidebarToolTip;
        private RoundedButton attachmentButton;
        private readonly List<string> composerAttachments = new List<string>();
        private TableLayoutPanel mainLayout;
        private RoundedPanel composerShell;
        private ToolTip composerToolTip;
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
        private Label progressMessage;
        private RoundedButton cancelScanButton;
        private int borderRadius = 4;
        private bool allowFinalClose;

        public AssistantForm()
        {
            Text = "Clean";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Size = new Size(1200, 780);
            MinimumSize = new Size(900, 600);
            BackColor = ChatPalette.Window;
            ForeColor = ChatPalette.Text;
            Font = UiTypography.BodyFont;
            DoubleBuffered = true;

            BuildWindow();
            currentConversation = new ConversationSession(messageCanvas, messages);
            conversations.Add(currentConversation);
            Padding = new Padding(6);
            ApplyWindowRegion();
            Shown += delegate
            {
                AddWelcome();
                SaveCurrentConversation();
                RefreshRecentConversations();
            };
            FormClosing += HandleFormClosing;
            FormClosed += delegate
            {
                chatGeneration++;
                CancelAdvancedWork();
                if (diskWorker != null && diskWorker.IsBusy) diskWorker.CancelAsync();
                if (companion != null && !companion.IsDisposed) companion.Close();
                for (int i = 0; i < conversations.Count; i++)
                {
                    if (conversations[i].Canvas != null && !conversations[i].Canvas.IsDisposed
                        && conversations[i].Canvas != messageCanvas)
                        conversations[i].Canvas.Dispose();
                }
                if (sidebarToolTip != null) sidebarToolTip.Dispose();
                if (composerToolTip != null) composerToolTip.Dispose();
            };
        }

        protected override void OnShown(EventArgs e)
        {
            Rectangle workArea = Screen.FromHandle(Handle).WorkingArea;
            int margin = Scale(32);
            int availableWidth = Math.Max(Scale(280), workArea.Width - margin);
            int availableHeight = Math.Max(Scale(400), workArea.Height - margin);
            MinimumSize = new Size(Math.Min(Scale(900), availableWidth), Math.Min(Scale(600), availableHeight));
            Size = new Size(
                Math.Max(MinimumSize.Width, Math.Min(Scale(1200), availableWidth)),
                Math.Max(MinimumSize.Height, Math.Min(Scale(780), availableHeight)));
            CenterToScreen();
            base.OnShown(e);
        }

        private void HandleFormClosing(object sender, FormClosingEventArgs e)
        {
            if (allowFinalClose) return;
            if (workBusy)
            {
                e.Cancel = true;
                MessageBox.Show(this, "Work Setup is still changing system settings. Wait for it to finish, then close Clean so it can restore your previous settings.", "Work Setup in progress", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!workSetup.IsOn)
            {
                string message = workSetup.Shutdown();
                if (!String.IsNullOrEmpty(message))
                    MessageBox.Show(this, message, "Work Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            e.Cancel = true;
            workBusy = true;
            workSetup.EndKeepAwake();
            UpdateWorkCard();
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object state, DoWorkEventArgs args)
            {
                args.Result = workSetup.Shutdown();
            };
            worker.RunWorkerCompleted += delegate(object state, RunWorkerCompletedEventArgs args)
            {
                workBusy = false;
                if (IsDisposed) return;
                if (args.Error != null)
                {
                    MessageBox.Show(this, "Work Setup restoration failed: " + args.Error.Message, "Work Setup needs attention", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    UpdateWorkCard();
                    return;
                }
                string message = args.Result as string;
                if (workSetup.IsOn)
                {
                    MessageBox.Show(this, String.IsNullOrEmpty(message)
                        ? "Work Setup could not restore every saved setting. Keep Clean open and try turning Work Setup off again."
                        : message, "Work Setup needs attention", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    UpdateWorkCard();
                    return;
                }
                if (!String.IsNullOrEmpty(message))
                    MessageBox.Show(this, message, "Work Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                allowFinalClose = true;
                Close();
            };
            worker.RunWorkerAsync();
        }

        private void BuildWindow()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Margin = Padding.Empty;
            root.Padding = Padding.Empty;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(48)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Panel titlebar = BuildTitlebar();
            bodyLayout = new TableLayoutPanel();
            bodyLayout.Dock = DockStyle.Fill;
            bodyLayout.Margin = Padding.Empty;
            bodyLayout.Padding = Padding.Empty;
            bodyLayout.ColumnCount = 2;
            bodyLayout.RowCount = 1;
            bodyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Scale(ExpandedSidebarWidth)));
            bodyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            sidebarPanel = BuildSidebar();
            TableLayoutPanel main = BuildMainPanel();
            bodyLayout.Controls.Add(sidebarPanel, 0, 0);
            bodyLayout.Controls.Add(main, 1, 0);
            root.Controls.Add(titlebar, 0, 0);
            root.Controls.Add(bodyLayout, 0, 1);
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
            brandArea.Size = new Size(Scale(ExpandedSidebarWidth), Scale(48));
            headerBrandArea = brandArea;
            brandArea.MouseDown += DragWindow;
            BrandMark brand = new BrandMark();
            brand.Location = new Point(Scale(12), Scale(11));
            brand.Size = new Size(Scale(26), Scale(26));
            brandArea.Controls.Add(brand);
            Label appName = new Label();
            appName.Text = "CLEAN";
            appName.ForeColor = ChatPalette.Text;
            appName.Font = UiTypography.HeadingFont;
            appName.Location = new Point(Scale(48), Scale(8));
            appName.Size = new Size(Scale(120), Scale(32));
            appName.TextAlign = ContentAlignment.MiddleLeft;
            appName.BackColor = Color.Transparent;
            appName.MouseDown += DragWindow;
            brandArea.Controls.Add(appName);
            headerBrandName = appName;
            Panel divider = new Panel();
            divider.BackColor = ChatPalette.Border;
            divider.Dock = DockStyle.Right;
            divider.Width = Scale(1);
            brandArea.Controls.Add(divider);
            bar.Controls.Add(brandArea);

            sidebarToggleButton = new RoundedButton();
            sidebarToggleButton.IconGlyph = "menu";
            sidebarToggleButton.FillColor = ChatPalette.Sidebar;
            sidebarToggleButton.BorderColor = Color.Transparent;
            sidebarToggleButton.Size = new Size(Scale(34), Scale(32));
            sidebarToggleButton.Location = new Point(Scale(ExpandedSidebarWidth + 8), Scale(8));
            sidebarToggleButton.Click += delegate { ToggleSidebar(); };
            bar.Controls.Add(sidebarToggleButton);

            Label title = new Label();
            title.Text = "Chat";
            title.ForeColor = ChatPalette.Muted;
            title.Font = UiTypography.SecondaryFont;
            title.Location = new Point(Scale(ExpandedSidebarWidth + 50), Scale(8));
            title.Size = new Size(Scale(220), Scale(32));
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.BackColor = Color.Transparent;
            title.MouseDown += DragWindow;
            bar.Controls.Add(title);
            headerTitle = title;

            RoundedButton runScan = new RoundedButton();
            runScan.Text = "Scan drive";
            runScan.IconGlyph = "scan";
            runScan.Primary = true;
            runScan.Size = new Size(Scale(116), Scale(32));
            runScan.Location = new Point(0, Scale(15));
            runScan.CornerRadius = 1;
            runScan.Font = UiTypography.ButtonFont;
            runScan.Click += delegate { BeginSystemDriveAnalysis(); };
            bar.Controls.Add(runScan);

            RoundedButton minimize = WindowButton("windowminimize", "Minimize");
            minimize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            minimize.Location = new Point(Width - Scale(126), Scale(8));
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            bar.Controls.Add(minimize);
            RoundedButton maximize = WindowButton("windowmaximize", "Maximize");
            maximize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            maximize.Location = new Point(Width - Scale(84), Scale(8));
            maximize.Click += delegate
            {
                Screen screen = Screen.FromHandle(Handle);
                Rectangle area = screen.WorkingArea;
                MaximizedBounds = new Rectangle(area.X - screen.Bounds.X, area.Y - screen.Bounds.Y, area.Width, area.Height);
                WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                ApplyWindowRegion();
            };
            bar.Controls.Add(maximize);
            RoundedButton close = WindowButton("windowclose", "Close");
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Location = new Point(Width - Scale(42), Scale(8));
            close.Click += delegate { Close(); };
            close.MouseEnter += delegate { close.FillColor = ChatPalette.Hover; };
            close.MouseLeave += delegate { close.FillColor = ChatPalette.Sidebar; };
            bar.Controls.Add(close);
            bar.Resize += delegate
            {
                close.Left = bar.ClientSize.Width - Scale(42);
                maximize.Left = close.Left - Scale(42);
                minimize.Left = maximize.Left - Scale(42);
                runScan.Left = Math.Max(Scale(454), minimize.Left - runScan.Width - Scale(12));
                UpdateSidebarChrome();
            };
            bar.MouseDown += DragWindow;
            return bar;
        }

        private RoundedButton WindowButton(string icon, string accessibleName)
        {
            RoundedButton button = new RoundedButton();
            button.IconGlyph = icon;
            button.AccessibleName = accessibleName;
            button.FillColor = ChatPalette.Sidebar;
            button.Size = new Size(Scale(34), Scale(32));
            button.Location = new Point(0, Scale(8));
            button.CornerRadius = 1;
            button.Font = UiTypography.ButtonFont;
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
            sidebarToolTip = tips;
            newChatButton = new RoundedButton();
            newChatButton.Text = "New conversation";
            newChatButton.IconGlyph = "chat";
            newChatButton.TextAlign = ContentAlignment.MiddleLeft;
            newChatButton.Padding = new Padding(Scale(10), 0, 0, 0);
            newChatButton.FillColor = ChatPalette.Sidebar;
            newChatButton.BorderColor = Color.Transparent;
            newChatButton.CornerRadius = 2;
            newChatButton.Size = new Size(Scale(220), Scale(36));
            newChatButton.Location = new Point(Scale(10), Scale(12));
            newChatButton.Click += delegate { SetNavigation("chat"); ResetChat(); };
            sidebar.Controls.Add(newChatButton);
            tips.SetToolTip(newChatButton, "Start a new conversation");

            chatNavigation = AddNavButton(sidebar, tips, "chat", "Chat", Scale(62), delegate
            {
                SetNavigation("chat");
                composerText.Focus();
            });
            monitorNavigation = AddNavButton(sidebar, tips, "monitor", "Monitor", Scale(106), delegate
            {
                SetNavigation("monitor");
                ShowMonitor();
            });
            recentHeading = new Label();
            recentHeading.Text = "RECENT";
            recentHeading.ForeColor = ChatPalette.Quiet;
            recentHeading.Font = UiTypography.CaptionFont;
            recentHeading.Location = new Point(Scale(18), Scale(158));
            recentHeading.Size = new Size(Scale(190), Scale(18));
            recentHeading.BackColor = Color.Transparent;
            sidebar.Controls.Add(recentHeading);

            recentItemsPanel = new Panel();
            recentItemsPanel.BackColor = ChatPalette.Sidebar;
            recentItemsPanel.AutoScroll = true;
            recentItemsPanel.Location = new Point(Scale(8), Scale(180));
            recentItemsPanel.Size = new Size(Scale(224), Scale(120));
            sidebar.Controls.Add(recentItemsPanel);

            settingsNavigation = AddNavButton(sidebar, tips, "settings", "Settings", 0, delegate
            {
                SetNavigation("settings");
                ShowWindowsTools();
            });
            nikoNavigation = AddNavButton(sidebar, tips, "niko", "Niko", 0, delegate { ShowCompanionCard(); });
            localStatus = new Label();
            localStatus.Text = "LOCAL ONLY · V1.6.1";
            localStatus.ForeColor = ChatPalette.Quiet;
            localStatus.Font = UiTypography.CaptionFont;
            localStatus.Location = new Point(Scale(14), 0);
            localStatus.Size = new Size(Scale(212), Scale(22));
            localStatus.Anchor = AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right;
            sidebar.Controls.Add(localStatus);
            sidebar.Resize += delegate { if (!sidebarAnimating) LayoutSidebar(); };
            SetNavigation("chat");
            LayoutSidebar();
            return sidebar;
        }

        private void ToggleSidebar()
        {
            int startWidth = bodyLayout == null ? 0 : (int)bodyLayout.ColumnStyles[0].Width;
            sidebarCollapsed = !sidebarCollapsed;
            int targetWidth = Scale(sidebarCollapsed ? CollapsedSidebarWidth : ExpandedSidebarWidth);
            int version = ++sidebarAnimationVersion;
            sidebarAnimating = true;
            UiAnimation.Run(this, UiAnimation.SidebarDuration, delegate(double progress)
            {
                if (version != sidebarAnimationVersion || bodyLayout == null || IsDisposed) return;
                int width = (int)Math.Round(startWidth + (targetWidth - startWidth) * progress);
                bodyLayout.ColumnStyles[0].Width = width;
                if (headerBrandArea != null) headerBrandArea.Width = width;
                if (sidebarToggleButton != null) sidebarToggleButton.Left = width + Scale(8);
                if (headerTitle != null) headerTitle.Left = width + Scale(50);
            }, delegate
            {
                if (version != sidebarAnimationVersion || IsDisposed) return;
                sidebarAnimating = false;
                UpdateSidebarChrome();
            });
        }

        private void UpdateSidebarChrome()
        {
            if (bodyLayout == null || sidebarPanel == null) return;
            sidebarAnimationVersion++;
            sidebarAnimating = false;
            int width = Scale(sidebarCollapsed ? CollapsedSidebarWidth : ExpandedSidebarWidth);
            bodyLayout.ColumnStyles[0].Width = width;
            if (headerBrandArea != null) headerBrandArea.Width = width;
            if (headerBrandName != null) headerBrandName.Visible = !sidebarCollapsed;
            if (sidebarToggleButton != null) sidebarToggleButton.Left = width + Scale(8);
            if (headerTitle != null) headerTitle.Left = width + Scale(50);
            LayoutSidebar();
        }

        private void LayoutSidebar()
        {
            if (sidebarPanel == null || newChatButton == null) return;
            int width = Math.Max(Scale(44), sidebarPanel.ClientSize.Width - Scale(20));
            int height = sidebarPanel.ClientSize.Height;
            newChatButton.SetBounds(Scale(10), Scale(12), width, Scale(36));
            newChatButton.Text = sidebarCollapsed ? "" : "New conversation";
            newChatButton.TextAlign = sidebarCollapsed ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
            newChatButton.Padding = sidebarCollapsed ? Padding.Empty : new Padding(Scale(10), 0, 0, 0);
            chatNavigation.SetBounds(Scale(10), Scale(62), width, Scale(38));
            monitorNavigation.SetBounds(Scale(10), Scale(106), width, Scale(38));
            nikoNavigation.SetBounds(Scale(10), Math.Max(Scale(150), height - Scale(118)), width, Scale(38));
            settingsNavigation.SetBounds(Scale(10), Math.Max(Scale(150), height - Scale(74)), width, Scale(38));
            foreach (RoundedButton button in new RoundedButton[] { chatNavigation, monitorNavigation, nikoNavigation, settingsNavigation })
            {
                if (button == null) continue;
                string text = button == chatNavigation ? "Chat" : button == monitorNavigation ? "Monitor"
                    : button == nikoNavigation ? "Niko" : "Settings";
                button.Text = sidebarCollapsed ? "" : text;
                button.TextAlign = sidebarCollapsed ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
                button.Padding = sidebarCollapsed ? Padding.Empty : new Padding(Scale(10), 0, Scale(6), 0);
            }
            if (recentHeading != null)
            {
                recentHeading.Visible = !sidebarCollapsed;
                recentHeading.Location = new Point(Scale(18), Scale(158));
                recentHeading.Width = Math.Max(Scale(30), width - Scale(12));
            }
            if (recentItemsPanel != null)
            {
                recentItemsPanel.Visible = !sidebarCollapsed;
                recentItemsPanel.SetBounds(Scale(8), Scale(180), Math.Max(Scale(40), width + Scale(4)),
                    Math.Max(Scale(40), height - Scale(316)));
            }
            if (localStatus != null)
            {
                localStatus.Text = sidebarCollapsed ? "1.6.1" : "LOCAL ONLY · V1.6.1";
                localStatus.TextAlign = sidebarCollapsed ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
                localStatus.Left = Scale(12);
                localStatus.Top = height - Scale(30);
                localStatus.Width = Math.Max(Scale(32), width - Scale(4));
            }
        }

        private void RefreshRecentConversations()
        {
            if (recentItemsPanel == null || recentItemsPanel.IsDisposed) return;
            while (recentItemsPanel.Controls.Count > 0)
            {
                Control old = recentItemsPanel.Controls[0];
                recentItemsPanel.Controls.RemoveAt(0);
                old.Dispose();
            }
            int itemHeight = Scale(34);
            int shown = 0;
            for (int i = 0; i < conversations.Count; i++)
            {
                ConversationSession session = conversations[i];
                if (session.Title == "New conversation") continue;
                RoundedButton item = new RoundedButton();
                item.Text = session.Title;
                item.IconGlyph = "chat";
                item.TextAlign = ContentAlignment.MiddleLeft;
                item.Padding = new Padding(Scale(8), 0, Scale(4), 0);
                item.Font = UiTypography.SmallFont;
                item.FillColor = session == currentConversation ? ChatPalette.Surface : ChatPalette.Sidebar;
                item.BorderColor = session == currentConversation ? ChatPalette.Border : Color.Transparent;
                item.SetBounds(0, shown * itemHeight, recentItemsPanel.ClientSize.Width, Scale(31));
                item.Click += delegate { ActivateConversation(session); };
                if (sidebarToolTip != null) sidebarToolTip.SetToolTip(item, session.Title);
                ContextMenuStrip menu = new ContextMenuStrip();
                ToolStripMenuItem remove = new ToolStripMenuItem("Delete conversation");
                remove.Click += delegate { DeleteConversation(session); };
                menu.Items.Add(remove);
                item.ContextMenuStrip = menu;
                recentItemsPanel.Controls.Add(item);
                shown++;
            }
            if (shown == 0 && !sidebarCollapsed)
            {
                Label empty = new Label();
                empty.Text = "No conversations yet";
                empty.ForeColor = ChatPalette.Quiet;
                empty.Font = UiTypography.SmallFont;
                empty.Location = new Point(Scale(8), Scale(5));
                empty.Size = new Size(recentItemsPanel.ClientSize.Width - Scale(12), Scale(24));
                empty.BackColor = Color.Transparent;
                recentItemsPanel.Controls.Add(empty);
            }
            recentItemsPanel.AutoScrollMinSize = new Size(0, Math.Max(0, shown * itemHeight));
        }

        private void SaveCurrentConversation()
        {
            if (currentConversation == null) return;
            currentConversation.Canvas = messageCanvas;
            currentConversation.Messages = messages;
            currentConversation.LandingPanel = landingPanel;
            currentConversation.LandingContent = landingContent;
            currentConversation.LastUsed = DateTime.Now;
        }

        private void SetCurrentConversationTitle(string prompt)
        {
            if (currentConversation == null) return;
            currentConversation.LastUsed = DateTime.Now;
            if (currentConversation.Title != "New conversation")
            {
                conversations.Remove(currentConversation);
                conversations.Insert(0, currentConversation);
                RefreshRecentConversations();
                return;
            }
            string title = (prompt ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (title.Length > 34) title = title.Substring(0, 31).TrimEnd() + "...";
            if (String.IsNullOrEmpty(title)) return;
            currentConversation.Title = title;
            currentConversation.LastUsed = DateTime.Now;
            conversations.Remove(currentConversation);
            conversations.Insert(0, currentConversation);
            RefreshRecentConversations();
        }

        private void ActivateConversation(ConversationSession session)
        {
            if (session == null || session == currentConversation || session.Canvas == null || session.Canvas.IsDisposed) return;
            if (diskWorker != null && diskWorker.IsBusy)
            {
                diskWorker.CancelAsync();
                if (progressMessage != null && !progressMessage.IsDisposed)
                    progressMessage.Text = "Scan cancelled because you switched conversations.";
                if (cancelScanButton != null && !cancelScanButton.IsDisposed) cancelScanButton.Visible = false;
            }
            SaveCurrentConversation();
            CancelAdvancedWork();
            chatGeneration++;
            viewport.Controls.Remove(messageCanvas);
            currentConversation = session;
            currentConversation.LastUsed = DateTime.Now;
            conversations.Remove(currentConversation);
            conversations.Insert(0, currentConversation);
            messageCanvas = session.Canvas;
            messages = session.Messages;
            landingPanel = session.LandingPanel;
            landingContent = session.LandingContent;
            viewport.Controls.Add(messageCanvas);
            composerText.Clear();
            SetNavigation("chat");
            ReflowMessages(true);
            RefreshRecentConversations();
        }

        private void DeleteConversation(ConversationSession session)
        {
            if (session == null || !conversations.Contains(session)) return;
            if (MessageBox.Show(this, "Delete this conversation from the current session?", "Delete conversation",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (session == currentConversation)
            {
                ConversationSession next = conversations.FirstOrDefault(delegate(ConversationSession item) { return item != session; });
                if (next != null) ActivateConversation(next);
                else
                {
                    if (messageCanvas.Parent == viewport) viewport.Controls.Remove(messageCanvas);
                    conversations.Remove(session);
                    if (session.Canvas != null && !session.Canvas.IsDisposed) session.Canvas.Dispose();
                    currentConversation = null;
                    ResetChat();
                    return;
                }
            }
            conversations.Remove(session);
            if (session.Canvas != null && !session.Canvas.IsDisposed) session.Canvas.Dispose();
            RefreshRecentConversations();
        }

        private RoundedButton AddNavButton(Panel parent, ToolTip tips, string icon, string label, int y, EventHandler click)
        {
            RoundedButton button = new RoundedButton();
            button.Text = label;
            button.IconGlyph = icon;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(Scale(10), 0, Scale(6), 0);
            button.Font = UiTypography.SidebarFont;
            button.Size = new Size(Scale(156), Scale(38));
            button.Location = new Point(Scale(10), y);
            button.CornerRadius = 1;
            button.Click += click;
            tips.SetToolTip(button, label);
            parent.Controls.Add(button);
            return button;
        }

        private void SetNavigation(string destination)
        {
            bool chat = destination == "chat";
            bool monitor = destination == "monitor";
            SetNavigationStyle(chatNavigation, chat);
            SetNavigationStyle(monitorNavigation, monitor);
            SetNavigationStyle(nikoNavigation, false);
            SetNavigationStyle(settingsNavigation, destination == "settings");
            if (headerTitle != null)
                headerTitle.Text = chat ? "Chat" : monitor ? "Monitor" : destination == "settings" ? "Settings" : "Clean";
        }

        private static void SetNavigationStyle(RoundedButton button, bool selected)
        {
            if (button == null || button.IsDisposed) return;
            button.FillColor = selected ? ChatPalette.Hover : ChatPalette.Sidebar;
            button.BorderColor = selected ? ChatPalette.Border : Color.Transparent;
            button.ForeColor = selected ? ChatPalette.Text : ChatPalette.Muted;
            button.AccentColor = selected ? ChatPalette.Text : ChatPalette.Muted;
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
            button.CornerRadius = 1;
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
            mainLayout = main;
            main.ColumnCount = 1;
            main.RowCount = 3;
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(74)));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(28)));

            viewport.Dock = DockStyle.Fill;
            viewport.BackColor = ChatPalette.Window;
            viewport.AutoScroll = true;
            viewport.BorderStyle = BorderStyle.None;
            viewport.Controls.Add(messageCanvas);
            messageCanvas.BackColor = ChatPalette.Window;
            messageCanvas.Location = Point.Empty;
            viewport.Resize += delegate
            {
                ReflowMessages(true);
                HideViewportScrollBar();
                viewport.Invalidate(true);
            };
            viewport.Layout += delegate { HideViewportScrollBar(); };
            viewport.Scroll += delegate { HideViewportScrollBar(); };

            composerToolTip = new ToolTip();
            Panel composer = BuildComposer();
            Panel foot = new Panel();
            foot.Dock = DockStyle.Fill;
            foot.BackColor = ChatPalette.Window;
            Label caption = new Label();
            caption.Text = "LOCAL ONLY · PC DATA STAYS ON THIS DEVICE";
            caption.ForeColor = ChatPalette.Muted;
            caption.Font = UiTypography.CaptionFont;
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
            composerShell = new RoundedPanel();
            composerShell.FillColor = ChatPalette.Bubble;
            composerShell.BorderColor = ChatPalette.Border;
            composerShell.CornerRadius = 2;
            composerShell.Location = new Point(0, Scale(6));
            composerShell.Size = new Size(Scale(720), Scale(58));
            composer.Controls.Add(composerShell);
            composerText.BorderStyle = BorderStyle.None;
            composerText.Multiline = true;
            composerText.AcceptsReturn = true;
            composerText.WordWrap = true;
            composerText.ScrollBars = ScrollBars.None;
            composerText.BackColor = ChatPalette.Bubble;
            composerText.ForeColor = ChatPalette.Text;
            composerText.Font = UiTypography.BodyFont;
            composerText.Location = new Point(Scale(48), Scale(10));
            composerText.Size = new Size(composerShell.Width - Scale(104), Scale(38));
            composerText.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            composerText.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && !e.Shift && !e.Control)
                {
                    e.SuppressKeyPress = true;
                    SendPrompt();
                }
            };
            composerText.TextChanged += delegate { UpdateComposerLayout(); };
            composerShell.Controls.Add(composerText);
            composerHint.Text = "Ask anything about your PC...";
            composerHint.ForeColor = ChatPalette.Muted;
            composerHint.Font = UiTypography.BodyFont;
            composerHint.Location = composerText.Location;
            composerHint.Size = new Size(composerText.Width, Scale(38));
            composerHint.BackColor = Color.Transparent;
            composerHint.Cursor = Cursors.IBeam;
            composerHint.Click += delegate { composerText.Focus(); };
            composerShell.Controls.Add(composerHint);
            composerHint.BringToFront();

            attachmentButton = new RoundedButton();
            attachmentButton.IconGlyph = "attachment";
            attachmentButton.AccessibleName = "Attach files";
            attachmentButton.Size = new Size(Scale(34), Scale(34));
            attachmentButton.Location = new Point(Scale(8), Scale(12));
            attachmentButton.CornerRadius = 1;
            attachmentButton.FillColor = ChatPalette.Bubble;
            attachmentButton.Click += delegate { AttachFiles(); };
            composerShell.Controls.Add(attachmentButton);
            if (composerToolTip != null) composerToolTip.SetToolTip(attachmentButton, "Attach files (stored locally)");

            sendButton.Text = "";
            sendButton.IconGlyph = "send";
            sendButton.Primary = true;
            sendButton.Size = new Size(Scale(34), Scale(34));
            sendButton.CornerRadius = 1;
            sendButton.Location = new Point(composerShell.Width - Scale(42), Scale(12));
            sendButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            sendButton.Click += delegate { SendPrompt(); };
            composerShell.Controls.Add(sendButton);
            composerShell.Resize += delegate
            {
                composerText.Width = Math.Max(Scale(100), composerShell.ClientSize.Width - Scale(104));
                composerHint.Width = composerText.Width;
                sendButton.Left = composerShell.ClientSize.Width - sendButton.Width - Scale(8);
                UpdateComposerLayout();
            };
            composer.Resize += delegate
            {
                composerShell.Width = Math.Min(Scale(720), Math.Max(Scale(260), composer.ClientSize.Width - Scale(28)));
                composerShell.Left = (composer.ClientSize.Width - composerShell.Width) / 2;
            };
            return composer;
        }

        private void UpdateComposerLayout()
        {
            if (composerShell == null || composerText.IsDisposed) return;
            composerHint.Visible = String.IsNullOrEmpty(composerText.Text);
            int lineHeight = TextRenderer.MeasureText("Ag", composerText.Font).Height;
            string value = String.IsNullOrEmpty(composerText.Text) ? "Ag" : composerText.Text;
            int availableWidth = Math.Max(Scale(120), composerText.Width);
            Size measured = TextRenderer.MeasureText(value, composerText.Font,
                new Size(availableWidth, Scale(500)),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
            int maxHeight = Scale(118);
            int contentHeight = Math.Max(lineHeight + Scale(4), measured.Height);
            int desiredShellHeight = Math.Min(maxHeight, Math.Max(Scale(58), contentHeight + Scale(24)));
            if (composerShell.Height != desiredShellHeight)
            {
                composerShell.Height = desiredShellHeight;
                composerShell.Top = Scale(6);
                if (mainLayout != null && mainLayout.RowStyles.Count > 1)
                    mainLayout.RowStyles[1].Height = desiredShellHeight + Scale(16);
            }
            int textHeight = Math.Max(lineHeight + Scale(4), composerShell.ClientSize.Height - Scale(20));
            composerText.Height = textHeight;
            composerHint.Height = textHeight;
            composerText.ScrollBars = contentHeight > textHeight ? ScrollBars.Vertical : ScrollBars.None;
            attachmentButton.Top = composerShell.ClientSize.Height - attachmentButton.Height - Scale(10);
            sendButton.Top = composerShell.ClientSize.Height - sendButton.Height - Scale(10);
        }

        private void AttachFiles()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Attach local files";
                dialog.Filter = "All files (*.*)|*.*";
                dialog.Multiselect = true;
                dialog.CheckFileExists = true;
                dialog.RestoreDirectory = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                for (int i = 0; i < dialog.FileNames.Length; i++)
                {
                    string path = dialog.FileNames[i];
                    if (!composerAttachments.Contains(path, StringComparer.OrdinalIgnoreCase))
                        composerAttachments.Add(path);
                }
            }
            UpdateAttachmentButton();
        }

        private void UpdateAttachmentButton()
        {
            if (attachmentButton == null || attachmentButton.IsDisposed) return;
            string count = composerAttachments.Count == 0 ? "" : " (" + composerAttachments.Count + ")";
            attachmentButton.AccessibleName = "Attach files" + count;
            if (composerToolTip != null)
                composerToolTip.SetToolTip(attachmentButton, composerAttachments.Count == 0
                    ? "Attach files (stored locally)"
                    : composerAttachments.Count + " file(s) attached locally");
            attachmentButton.ForeColor = composerAttachments.Count == 0 ? ChatPalette.Muted : ChatPalette.Text;
            attachmentButton.Invalidate();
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
            ReflowMessages(true);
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
            SetNavigation("chat");
            if (currentConversation != null && currentConversation.Messages.Count == 0
                && currentConversation.Title == "New conversation")
            {
                composerText.Clear();
                composerText.Focus();
                return;
            }
            if (diskWorker != null && diskWorker.IsBusy)
            {
                diskWorker.CancelAsync();
                if (progressMessage != null && !progressMessage.IsDisposed)
                    progressMessage.Text = "Scan cancelled because you started a new conversation.";
                if (cancelScanButton != null && !cancelScanButton.IsDisposed) cancelScanButton.Visible = false;
            }
            SaveCurrentConversation();
            CancelAdvancedWork();
            chatGeneration++;
            progressMessage = null;
            cancelScanButton = null;
            if (messageCanvas.Parent == viewport) viewport.Controls.Remove(messageCanvas);
            messages = new List<MessageEntry>();
            messageCanvas = new Panel();
            messageCanvas.BackColor = ChatPalette.Window;
            messageCanvas.Location = Point.Empty;
            viewport.Controls.Add(messageCanvas);
            landingPanel = null;
            landingContent = null;
            currentConversation = new ConversationSession(messageCanvas, messages);
            conversations.Insert(0, currentConversation);
            AddWelcome();
            SaveCurrentConversation();
            composerText.Clear();
            RefreshRecentConversations();
            ReflowMessages();
        }

        private bool IsCurrentChat(int generation)
        {
            return !IsDisposed && generation == chatGeneration;
        }

        private void SendPrompt()
        {
            string text = composerText.Text.Trim();
            bool hasText = !String.IsNullOrWhiteSpace(text);
            if (!hasText && composerAttachments.Count == 0) return;
            List<string> attachedFiles = new List<string>(composerAttachments);
            composerAttachments.Clear();
            UpdateAttachmentButton();
            SetNavigation("chat");
            composerText.Clear();
            if (hasText) AddUserText(text);
            else AddUserText("Files attached");
            AddUserAttachments(attachedFiles);
            if (!hasText)
            {
                AddAssistantText("Files stay on this device. Clean's PC-maintenance commands do not read file contents.");
                return;
            }
            suppressEcho = true;
            string request = text.ToLowerInvariant();
            if (request.Contains("virustotal") || request.Contains("virus total")) ShowVirusTotalScanner();
            else if (request.Contains("file integrity") || request.Contains("sha-256") || request.Contains("sha256")) ShowFileIntegrityChecker();
            else if (request.Contains("activity history") || request.Contains("recent activity")) ShowActivityHistory();
            else if (request.Contains("smart startup") || request.Contains("startup analysis") || request.Contains("startup analyzer")) ShowStartupAnalyzer();
            else if (request.Contains("background process") || request.Contains("process analyzer") || request.Contains("top processes")) ShowProcessAnalyzer();
            else if (request.Contains("health summary") || request.Contains("pc health")) ShowHealthSummary();
            else if (request.Contains("hardware dashboard") || request.Contains("hardware overview")) ShowHardwareDashboard();
            else if (request.Contains("storage analyzer") || request.Contains("storage analysis")) ShowStorageAnalyzer();
            else if (request.Contains("duplicate")) BeginDuplicateScan();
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
            else AddAssistantText("Try VirusTotal file check, file integrity, storage analyzer, smart startup analysis, background process analyzer, PC health summary, hardware dashboard, activity history, disk review, duplicate finder, system info, driver check, Windows settings, Work Setup, or Niko. These tools use local Windows data; VirusTotal requests are explicit and shown before they leave this PC.");
            suppressEcho = false;
        }

        private bool suppressEcho;

        private void ReflowMessages(bool preserveScroll = false)
        {
            if (viewport.IsDisposed || messageCanvas.IsDisposed || !viewport.IsHandleCreated) return;
            int previousScroll = Math.Abs(viewport.AutoScrollPosition.Y);
            int previousMaximum = Math.Max(0, messageCanvas.Height - viewport.ClientSize.Height);
            bool wasAtBottom = previousMaximum - previousScroll <= Scale(32);
            int width = Math.Max(300, viewport.ClientSize.Width - (viewport.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0));
            if (messages.Count == 0 && landingPanel != null && !landingPanel.IsDisposed)
            {
                messageCanvas.Location = Point.Empty;
                messageCanvas.Width = Math.Max(1, viewport.ClientSize.Width);
                landingPanel.Size = new Size(messageCanvas.Width, Math.Max(1, viewport.ClientSize.Height));
                LayoutLandingPanel();
                messageCanvas.Height = Math.Max(viewport.ClientSize.Height, landingContent.Height + Scale(48));
                landingPanel.Height = messageCanvas.Height;
                bool needsScroll = messageCanvas.Height > viewport.ClientSize.Height;
                viewport.AutoScroll = needsScroll;
                viewport.AutoScrollMinSize = needsScroll ? new Size(messageCanvas.Width, messageCanvas.Height) : Size.Empty;
                viewport.AutoScrollPosition = Point.Empty;
                LayoutLandingPanel();
                HideViewportScrollBar();
                return;
            }

            viewport.AutoScroll = true;
            int columnWidth = Math.Min(width, Scale(1200));
            int columnLeft = (width - columnWidth) / 2;
            int y = Scale(18);
            for (int i = 0; i < messages.Count; i++)
            {
                MessageEntry entry = messages[i];
                int available = Math.Max(Scale(280), columnWidth - Scale(80));
                int cardWidth = entry.FillColumn
                    ? Math.Min(entry.MaximumWidth, available)
                    : Math.Min(entry.Control.Width, Math.Min(entry.IsUser ? Scale(610) : Scale(860), available));
                entry.Control.Width = cardWidth;
                entry.Control.Left = entry.IsUser
                    ? columnLeft + Math.Max(Scale(32), columnWidth - cardWidth - Scale(35))
                    : columnLeft + (entry.Centered ? Math.Max(Scale(24), (columnWidth - cardWidth) / 2) : entry.LeftInset);
                entry.BaseTop = y;
                entry.Control.Top = y + entry.Offset;
                if (entry.Fade != null && !entry.Fade.IsDisposed) entry.Fade.Bounds = entry.Control.Bounds;
                y += entry.Control.Height + entry.SpacingAfter;
            }
            messageCanvas.Width = width;
            messageCanvas.Height = Math.Max(viewport.ClientSize.Height, y + Scale(10));
            viewport.AutoScrollMinSize = new Size(width, y + Scale(10));
            int maximumScroll = Math.Max(0, y + Scale(10) - viewport.ClientSize.Height);
            int nextScroll = preserveScroll && !wasAtBottom ? Math.Min(previousScroll, maximumScroll) : maximumScroll;
            viewport.AutoScrollPosition = new Point(0, nextScroll);
            HideViewportScrollBar();
        }

        private void HideViewportScrollBar()
        {
            if (viewport.IsHandleCreated)
                ShowScrollBar(viewport.Handle, SbVert, false);
        }

        // DPI helper -- scales a 96-dpi pixel value to the form's current DPI
        private int Scale(int px)
        {
            return (int)(px * this.DeviceDpi / 96.0);
        }

        private static void PlayMotion(Control owner, int duration, Action<double> frame)
        {
            UiAnimation.Run(owner, duration, frame, null);
        }

        [StructLayout(LayoutKind.Sequential)] private struct WindowRect { public int Left; public int Top; public int Right; public int Bottom; }
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);
        [DllImport("user32.dll")] private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

        private sealed class ConversationSession
        {
            public string Title;
            public Panel Canvas;
            public List<MessageEntry> Messages;
            public Panel LandingPanel;
            public Panel LandingContent;
            public DateTime LastUsed;

            public ConversationSession(Panel canvas, List<MessageEntry> entries)
            {
                Title = "New conversation";
                Canvas = canvas;
                Messages = entries;
                LastUsed = DateTime.Now;
            }
        }

        private sealed class MessageEntry { public Control Control; public FadeSnapshot Fade; public bool IsUser; public bool Centered; public bool FillColumn; public int LeftInset; public int SpacingAfter; public int MaximumWidth; public int BaseTop; public int Offset; }
        private sealed class ScanOutcome { public string Root; public FileScanResult Large; public FileScanResult Temp; public RecycleBinInfo Recycle; public DateTime Cutoff; }
    }
}
