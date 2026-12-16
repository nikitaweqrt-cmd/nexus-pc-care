using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed class ScanRequest
    {
        public string Mode;
        public string Root;
        public long MinimumBytes;
        public DateTime Cutoff;
    }

    internal sealed class MainForm : Form
    {
        private readonly MonitorService monitor = new MonitorService();
        private readonly Panel content = new Panel();
        private readonly Label footer = new Label();
        private readonly Dictionary<string, Button> navButtons = new Dictionary<string, Button>();
        private readonly Timer monitorTimer = new Timer();
        private readonly Button cancelScanButton = new Button();
        private BackgroundWorker scanWorker;
        private BackgroundWorker graphicsWorker;
        private string currentPage = "Overview";
        private MonitorSnapshot latest;
        private FileScanResult latestTempScan;
        private ListView processList;
        private ListView largeList;
        private ListView tempList;
        private ListView startupList;
        private ComboBox powerPlans;
        private Label cpuValue;
        private Label memoryValue;
        private Label driveValue;
        private Label diskValue;
        private Label quickResult;
        private Label largeStatus;
        private Label tempStatus;
        private Label startupStatus;
        private Label lookStatus;
        private Label powerStatus;
        private Label companionStatus;
        private DesktopPetForm companion;
        private Label cpuDetail;
        private Label memoryDetail;
        private Label driveDetail;
        private Label diskDetail;
        private ProgressRing cpuRing;
        private ProgressRing memoryRing;
        private ProgressRing driveRing;
        private ProgressRing diskRing;
        private ListView graphicsList;
        private Label graphicsStatus;
        private Button nvidiaButton;
        private bool hasNvidiaGpu;

        public MainForm()
        {
            Text = "Nexus PC Care";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1220, 800);
            MinimumSize = new Size(1160, 680);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 10F);
            DoubleBuffered = true;

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.Margin = Padding.Empty;
            shell.Padding = Padding.Empty;
            shell.ColumnCount = 2;
            shell.RowCount = 2;
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 218F));
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));

            Panel sidebar = BuildSidebar();
            sidebar.Dock = DockStyle.Fill;
            content.Dock = DockStyle.Fill;
            content.AutoScroll = true;
            content.BackColor = Theme.Background;

            footer.Dock = DockStyle.Fill;
            footer.TextAlign = ContentAlignment.MiddleLeft;
            footer.Padding = new Padding(16, 0, 0, 0);
            footer.BackColor = Color.FromArgb(12, 23, 39);
            footer.ForeColor = Theme.Muted;
            footer.Text = "Ready · no changes are made until you choose an action";
            shell.Controls.Add(sidebar, 0, 0);
            shell.Controls.Add(content, 1, 0);
            shell.Controls.Add(footer, 0, 1);
            shell.SetColumnSpan(footer, 2);
            Controls.Add(shell);

            monitorTimer.Interval = 2000;
            monitorTimer.Tick += delegate { UpdateLiveMetrics(); };
            Shown += delegate { monitorTimer.Start(); Navigate("Overview"); };
            FormClosed += delegate
            {
                monitorTimer.Stop();
                if (scanWorker != null && scanWorker.IsBusy) scanWorker.CancelAsync();
                monitor.Dispose();
                if (companion != null) companion.Close();
            };
        }

        private Panel BuildSidebar()
        {
            Panel sidebar = new Panel();
            sidebar.BackColor = Theme.Sidebar;
            Controls.Add(sidebar);

            Label logo = Theme.MakeLabel("NEXUS", 23F, Theme.Cyan, true);
            logo.Location = new Point(23, 22);
            sidebar.Controls.Add(logo);
            Label subtitle = Theme.MakeLabel("PC CARE  /  SYSTEMS", 8.5F, Theme.Muted, true);
            subtitle.Location = new Point(26, 57);
            sidebar.Controls.Add(subtitle);
            Panel separator = new Panel();
            separator.BackColor = Color.FromArgb(43, 67, 95);
            separator.Location = new Point(22, 88);
            separator.Size = new Size(172, 1);
            sidebar.Controls.Add(separator);

            AddNav(sidebar, "Overview", 118);
            AddNav(sidebar, "Monitor", 166);
            AddNav(sidebar, "Clean up", 214);
            AddNav(sidebar, "Startup apps", 262);
            AddNav(sidebar, "Windows look", 310);
            AddNav(sidebar, "Desktop companion", 358);
            AddNav(sidebar, "Drivers", 406);
            AddNav(sidebar, "File scanner", 454);

            Label hint = Theme.MakeLabel("CHECK  ·  UNDERSTAND\nTHEN  ·  CLEAN", 8.5F, Theme.Muted, true);
            hint.Location = new Point(25, 538);
            hint.Size = new Size(165, 42);
            sidebar.Controls.Add(hint);
            return sidebar;
        }

        private void AddNav(Control parent, string title, int y)
        {
            Button button = new Button();
            button.Text = title;
            button.Location = new Point(16, y);
            button.Size = new Size(186, 40);
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(12, 0, 0, 0);
            button.Tag = title;
            Theme.StyleButton(button, false);
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Theme.Sidebar;
            button.Click += delegate { Navigate(title); };
            parent.Controls.Add(button);
            navButtons[title] = button;
        }

        private void Navigate(string page)
        {
            currentPage = page;
            foreach (KeyValuePair<string, Button> item in navButtons)
            {
                bool active = String.Equals(item.Key, page, StringComparison.OrdinalIgnoreCase);
                Theme.StyleButton(item.Value, active);
                item.Value.FlatAppearance.BorderSize = active ? 1 : 0;
                item.Value.BackColor = active ? Theme.CardAlt : Theme.Sidebar;
            }
            content.SuspendLayout();
            content.Controls.Clear();
            cpuValue = null;
            memoryValue = null;
            driveValue = null;
            diskValue = null;
            processList = null;
            largeList = null;
            tempList = null;
            startupList = null;
            powerPlans = null;
            quickResult = null;
            largeStatus = null;
            tempStatus = null;
            startupStatus = null;
            lookStatus = null;
            powerStatus = null;
            companionStatus = null;
            cpuDetail = null;
            memoryDetail = null;
            driveDetail = null;
            diskDetail = null;
            cpuRing = null;
            memoryRing = null;
            driveRing = null;
            diskRing = null;
            graphicsList = null;
            graphicsStatus = null;
            nvidiaButton = null;

            if (page == "Overview") BuildOverview();
            else if (page == "Monitor") BuildMonitor();
            else if (page == "Clean up") BuildClean();
            else if (page == "Startup apps") BuildStartup();
            else if (page == "Windows look") BuildWindowsLook();
            else if (page == "Desktop companion") BuildCompanion();
            else if (page == "Drivers") BuildDrivers();
            else BuildFileScanner();
            content.ResumeLayout(true);
            UpdateLiveMetrics();
        }

        private void BuildOverview()
        {
            AddHeader("A clearer view of your PC", "Run a quick check, see what needs attention, and choose what to clean.");
            GlowPanel check = CreateCard(30, 100, 862, 178);
            PictureBox mascot = new PictureBox();
            mascot.Image = PetArtwork.LoadOpenFrame();
            mascot.SizeMode = PictureBoxSizeMode.Zoom;
            mascot.Location = new Point(8, 10);
            mascot.Size = new Size(136, 158);
            mascot.BackColor = Color.Transparent;
            check.Controls.Add(mascot);
            Label title = Theme.MakeLabel("PC HEALTH", 10F, Theme.Cyan, true);
            title.Location = new Point(160, 21);
            check.Controls.Add(title);
            Label health = Theme.MakeLabel("Live check-in", 19F, Theme.Text, true);
            health.Location = new Point(160, 47);
            check.Controls.Add(health);
            Label copy = Theme.MakeLabel("Your PC snapshot and older temporary files, ready for review.", 9F, Theme.Muted, false);
            copy.Location = new Point(160, 83);
            check.Controls.Add(copy);
            Button run = MakeButton("Scan my PC", true);
            run.Location = new Point(160, 113);
            run.Width = 150;
            run.Click += delegate { StartQuickCheck(); };
            check.Controls.Add(run);
            quickResult = Theme.MakeLabel("Ready when you are. No changes happen until you choose them.", 9F, Theme.Text, false);
            quickResult.Location = new Point(328, 118);
            quickResult.MaximumSize = new Size(500, 44);
            check.Controls.Add(quickResult);

            CreateCompactOverviewMetric("CPU", ref cpuValue, ref cpuDetail, ref cpuRing, "Processor load", 30, 302);
            CreateCompactOverviewMetric("MEMORY", ref memoryValue, ref memoryDetail, ref memoryRing, "Physical RAM", 248, 302);
            CreateCompactOverviewMetric("STORAGE", ref driveValue, ref driveDetail, ref driveRing, "System drive", 466, 302);
            CreateCompactOverviewMetric("DISK ACTIVITY", ref diskValue, ref diskDetail, ref diskRing, "Read / write", 684, 302);

            GlowPanel actions = CreateCard(30, 440, 862, 106);
            Label actionTitle = Theme.MakeLabel("QUICK ACTIONS", 11F, Theme.Cyan, true);
            actionTitle.Location = new Point(20, 16);
            actions.Controls.Add(actionTitle);
            Button clean = MakeButton("Review cleanup", false);
            clean.Location = new Point(20, 50);
            clean.Width = 170;
            clean.Click += delegate { Navigate("Clean up"); };
            actions.Controls.Add(clean);
            Button startup = MakeButton("Check startup apps", false);
            startup.Location = new Point(205, 50);
            startup.Width = 185;
            startup.Click += delegate { Navigate("Startup apps"); };
            actions.Controls.Add(startup);
            Button look = MakeButton("Personalize Windows", false);
            look.Location = new Point(405, 50);
            look.Width = 190;
            look.Click += delegate { Navigate("Windows look"); };
            actions.Controls.Add(look);
            Button pet = MakeButton("Meet your companion", false);
            pet.Location = new Point(610, 50);
            pet.Width = 210;
            pet.Click += delegate { Navigate("Desktop companion"); };
            actions.Controls.Add(pet);

            GlowPanel processes = CreateCard(30, 564, 862, 134);
            Label processTitle = Theme.MakeLabel("TOP PROCESSES", 10F, Theme.Cyan, true);
            processTitle.Location = new Point(18, 12);
            processes.Controls.Add(processTitle);
            processList = MakeList(820, 88, "App", "CPU", "Memory");
            processList.Location = new Point(18, 35);
            processes.Controls.Add(processList);
        }

        private void CreateOverviewMetric(string title, ref Label valueLabel, string detail, int x, int y)
        {
            GlowPanel card = CreateCard(x, y, 420, 98);
            Label head = Theme.MakeLabel(title, 9F, Theme.Cyan, true);
            head.Location = new Point(16, 13);
            card.Controls.Add(head);
            valueLabel = Theme.MakeLabel("—", 20F, Theme.Text, true);
            valueLabel.Location = new Point(16, 35);
            card.Controls.Add(valueLabel);
            Label note = Theme.MakeLabel(detail, 8.5F, Theme.Muted, false);
            note.Location = new Point(160, 48);
            card.Controls.Add(note);
        }

        private void CreateCompactOverviewMetric(string title, ref Label valueLabel, ref Label detailLabel, ref ProgressRing ring, string note, int x, int y)
        {
            GlowPanel card = CreateCard(x, y, 204, 118);
            Label head = Theme.MakeLabel(title, 8.5F, Theme.Cyan, true);
            head.Location = new Point(14, 12);
            card.Controls.Add(head);
            valueLabel = Theme.MakeLabel("—", 16F, Theme.Text, true);
            valueLabel.Location = new Point(14, 38);
            valueLabel.MaximumSize = new Size(106, 30);
            card.Controls.Add(valueLabel);
            detailLabel = Theme.MakeLabel(note, 8F, Theme.Muted, false);
            detailLabel.Location = new Point(14, 77);
            detailLabel.MaximumSize = new Size(106, 26);
            card.Controls.Add(detailLabel);
            ring = new ProgressRing();
            ring.Location = new Point(124, 34);
            card.Controls.Add(ring);
        }

        private void BuildMonitor()
        {
            AddHeader("Live monitor", "See resource use and which open apps are busiest. Updates every two seconds.");
            CreateOverviewMetric("CPU", ref cpuValue, "Processor load", 30, 100);
            CreateOverviewMetric("MEMORY", ref memoryValue, "Physical RAM", 472, 100);
            CreateOverviewMetric("SYSTEM DRIVE", ref driveValue, "Used space", 30, 218);
            CreateOverviewMetric("DRIVE ACTIVITY", ref diskValue, "Read/write speed", 472, 218);

            GlowPanel processes = CreateCard(30, 346, 862, 265);
            Label title = Theme.MakeLabel("BUSIEST APPS RIGHT NOW", 10F, Theme.Cyan, true);
            title.Location = new Point(18, 14);
            processes.Controls.Add(title);
            processList = MakeList(820, 190, "App", "CPU", "Memory");
            processList.Location = new Point(18, 42);
            processes.Controls.Add(processList);
            Button taskManager = MakeButton("Open Task Manager", false);
            taskManager.Location = new Point(18, 236);
            taskManager.Width = 190;
            taskManager.Height = 30;
            taskManager.Click += delegate { StartExternal("taskmgr.exe", ""); };
            processes.Controls.Add(taskManager);
        }

        private void BuildClean()
        {
            AddHeader("Find space and clean safely", "Scan first. Review the files and amounts. Nothing is removed until you choose it.");
            GlowPanel large = CreateCard(30, 100, 420, 525);
            GlowPanel temp = CreateCard(472, 100, 420, 525);

            Label largeTitle = Theme.MakeLabel("LARGEST FILES", 11F, Theme.Cyan, true);
            largeTitle.Location = new Point(18, 15);
            large.Controls.Add(largeTitle);
            Label largeCopy = Theme.MakeLabel("Look inside a folder you choose. This scan never deletes files.", 8.5F, Theme.Muted, false);
            largeCopy.Location = new Point(18, 42);
            largeCopy.MaximumSize = new Size(380, 32);
            large.Controls.Add(largeCopy);
            Button choose = MakeButton("Choose folder & scan", true);
            choose.Location = new Point(18, 78);
            choose.Width = 190;
            choose.Click += delegate { ChooseAndScanLargeFiles(); };
            large.Controls.Add(choose);
            largeStatus = Theme.MakeLabel("Find files 100 MB or larger.", 8.5F, Theme.Muted, false);
            largeStatus.Location = new Point(18, 121);
            largeStatus.MaximumSize = new Size(385, 32);
            large.Controls.Add(largeStatus);
            largeList = MakeList(382, 338, "File", "Size", "Modified");
            largeList.Location = new Point(18, 157);
            large.Controls.Add(largeList);
            Button openFile = MakeButton("Show selected in Explorer", false);
            openFile.Location = new Point(18, 502);
            openFile.Width = 215;
            openFile.Height = 29;
            openFile.Click += delegate { OpenSelectedLargeFile(); };
            large.Controls.Add(openFile);

            Label tempTitle = Theme.MakeLabel("TEMPORARY FILES", 11F, Theme.Cyan, true);
            tempTitle.Location = new Point(18, 15);
            temp.Controls.Add(tempTitle);
            Label tempCopy = Theme.MakeLabel("Lists your temp files older than 7 days. Locked files are skipped.", 8.5F, Theme.Muted, false);
            tempCopy.Location = new Point(18, 42);
            tempCopy.MaximumSize = new Size(380, 32);
            temp.Controls.Add(tempCopy);
            Button scanTemp = MakeButton("Scan temporary files", true);
            scanTemp.Location = new Point(18, 78);
            scanTemp.Width = 190;
            scanTemp.Click += delegate { StartTempScan("temp"); };
            temp.Controls.Add(scanTemp);
            cancelScanButton.Text = "Cancel scan";
            cancelScanButton.Location = new Point(218, 78);
            cancelScanButton.Width = 112;
            cancelScanButton.Height = 38;
            Theme.StyleButton(cancelScanButton, false);
            cancelScanButton.Click += delegate { if (scanWorker != null && scanWorker.IsBusy) scanWorker.CancelAsync(); };
            temp.Controls.Add(cancelScanButton);
            cancelScanButton.Enabled = scanWorker != null && scanWorker.IsBusy;
            tempStatus = Theme.MakeLabel("No cleanup scan yet.", 8.5F, Theme.Muted, false);
            tempStatus.Location = new Point(18, 121);
            tempStatus.MaximumSize = new Size(385, 32);
            temp.Controls.Add(tempStatus);
            tempList = MakeList(382, 338, "Select", "File", "Size");
            tempList.CheckBoxes = true;
            tempList.Location = new Point(18, 157);
            temp.Controls.Add(tempList);
            Button selectAll = MakeButton("Select all", false);
            selectAll.Location = new Point(18, 502);
            selectAll.Width = 105;
            selectAll.Height = 29;
            selectAll.Click += delegate { foreach (ListViewItem item in tempList.Items) item.Checked = true; };
            temp.Controls.Add(selectAll);
            Button deleteTemp = MakeButton("Clean selected", false);
            deleteTemp.Location = new Point(134, 502);
            deleteTemp.Width = 130;
            deleteTemp.Height = 29;
            deleteTemp.Click += delegate { DeleteSelectedTempFiles(); };
            temp.Controls.Add(deleteTemp);
            Button recycle = MakeButton("Empty Recycle Bin…", false);
            recycle.Location = new Point(275, 502);
            recycle.Width = 127;
            recycle.Height = 29;
            recycle.Click += delegate { EmptyRecycleBin(); };
            temp.Controls.Add(recycle);
            PopulateTempList();
        }

        private void BuildStartup()
        {
            AddHeader("Choose what starts with Windows", "Turn off items you recognize and do not need right away. You can restore them here.");
            GlowPanel card = CreateCard(30, 100, 862, 520);
            Label intro = Theme.MakeLabel("Only startup items for your Windows account are listed here. System-wide items are left alone.", 9F, Theme.Muted, false);
            intro.Location = new Point(18, 16);
            card.Controls.Add(intro);
            startupList = MakeList(820, 380, "Status", "Name", "Location");
            startupList.Location = new Point(18, 48);
            card.Controls.Add(startupList);
            Button disable = MakeButton("Turn off selected", false);
            disable.Location = new Point(18, 444);
            disable.Width = 160;
            disable.Click += delegate { ToggleStartupItems(false); };
            card.Controls.Add(disable);
            Button restore = MakeButton("Restore selected", false);
            restore.Location = new Point(190, 444);
            restore.Width = 150;
            restore.Click += delegate { ToggleStartupItems(true); };
            card.Controls.Add(restore);
            Button refresh = MakeButton("Refresh list", false);
            refresh.Location = new Point(352, 444);
            refresh.Width = 125;
            refresh.Click += delegate { PopulateStartupList(); };
            card.Controls.Add(refresh);
            startupStatus = Theme.MakeLabel("Changes are saved so you can undo them later.", 8.5F, Theme.Muted, false);
            startupStatus.Location = new Point(18, 489);
            startupStatus.MaximumSize = new Size(800, 24);
            card.Controls.Add(startupStatus);
            PopulateStartupList();
        }

        private void BuildWindowsLook()
        {
            AddHeader("Give Windows a fresh look", "Preview a cleaner theme. Nexus PC Care saves your current appearance so you can restore it.");
            GlowPanel appearance = CreateCard(30, 100, 862, 224);
            Label title = Theme.MakeLabel("APPEARANCE PRESETS", 11F, Theme.Cyan, true);
            title.Location = new Point(18, 15);
            appearance.Controls.Add(title);
            Label explain = Theme.MakeLabel("Presets change Windows app/system light mode and transparency for your account only.", 9F, Theme.Muted, false);
            explain.Location = new Point(18, 44);
            appearance.Controls.Add(explain);
            Button dark = MakeButton("Nexus Dark", true);
            dark.Location = new Point(18, 82);
            dark.Width = 165;
            dark.Click += delegate { ApplyLook(true, false); };
            appearance.Controls.Add(dark);
            Button light = MakeButton("Clean Light", false);
            light.Location = new Point(195, 82);
            light.Width = 165;
            light.Click += delegate { ApplyLook(false, true); };
            appearance.Controls.Add(light);
            Button restore = MakeButton("Restore previous look", false);
            restore.Location = new Point(372, 82);
            restore.Width = 210;
            restore.Click += delegate { RestoreLook(); };
            appearance.Controls.Add(restore);
            Button personalization = MakeButton("More Windows appearance settings", false);
            personalization.Location = new Point(18, 137);
            personalization.Width = 260;
            personalization.Click += delegate { OpenSettings("ms-settings:personalization"); };
            appearance.Controls.Add(personalization);
            Button storageSettings = MakeButton("Storage settings", false);
            storageSettings.Location = new Point(290, 137);
            storageSettings.Width = 140;
            storageSettings.Click += delegate { OpenSettings("ms-settings:storage"); };
            appearance.Controls.Add(storageSettings);
            Button appsSettings = MakeButton("Installed apps", false);
            appsSettings.Location = new Point(442, 137);
            appsSettings.Width = 145;
            appsSettings.Click += delegate { OpenSettings("ms-settings:appsfeatures"); };
            appearance.Controls.Add(appsSettings);
            lookStatus = Theme.MakeLabel("Your saved appearance is stored in your user profile.", 8.5F, Theme.Muted, false);
            lookStatus.Location = new Point(18, 189);
            appearance.Controls.Add(lookStatus);

            GlowPanel power = CreateCard(30, 346, 862, 235);
            Label powerTitle = Theme.MakeLabel("POWER PLAN", 11F, Theme.Cyan, true);
            powerTitle.Location = new Point(18, 15);
            power.Controls.Add(powerTitle);
            Label powerExplain = Theme.MakeLabel("Choose an existing Windows plan. Best performance can use more battery and create more heat.", 9F, Theme.Muted, false);
            powerExplain.Location = new Point(18, 44);
            powerExplain.MaximumSize = new Size(780, 30);
            power.Controls.Add(powerExplain);
            powerPlans = new ComboBox();
            powerPlans.DropDownStyle = ComboBoxStyle.DropDownList;
            powerPlans.DrawMode = DrawMode.OwnerDrawFixed;
            powerPlans.ItemHeight = 25;
            powerPlans.DropDownHeight = 210;
            powerPlans.IntegralHeight = false;
            powerPlans.DrawItem += DrawPowerPlanItem;
            powerPlans.Location = new Point(18, 87);
            powerPlans.Width = 400;
            powerPlans.BackColor = Theme.CardAlt;
            powerPlans.ForeColor = Theme.Text;
            power.Controls.Add(powerPlans);
            Button applyPower = MakeButton("Apply selected plan", true);
            applyPower.Location = new Point(432, 82);
            applyPower.Width = 180;
            applyPower.Click += delegate { ApplyPowerPlan(); };
            power.Controls.Add(applyPower);
            Button restorePower = MakeButton("Restore previous plan", false);
            restorePower.Location = new Point(18, 140);
            restorePower.Width = 190;
            restorePower.Click += delegate { RestorePowerPlan(); };
            power.Controls.Add(restorePower);
            Button morePower = MakeButton("Open Windows power settings", false);
            morePower.Location = new Point(222, 140);
            morePower.Width = 220;
            morePower.Click += delegate { OpenSettings("ms-settings:powersleep"); };
            power.Controls.Add(morePower);
            powerStatus = Theme.MakeLabel("Loading available plans…", 8.5F, Theme.Muted, false);
            powerStatus.Location = new Point(18, 190);
            power.Controls.Add(powerStatus);
            PopulatePowerPlans();
        }

        private void BuildCompanion()
        {
            AddHeader("Your desktop companion", "A small animated helper that keeps you company while you use Windows.");
            GlowPanel card = CreateCard(30, 100, 862, 365);
            PictureBox mascot = new PictureBox();
            mascot.Image = PetArtwork.LoadOpenFrame();
            mascot.SizeMode = PictureBoxSizeMode.Zoom;
            mascot.Location = new Point(25, 30);
            mascot.Size = new Size(250, 300);
            mascot.BackColor = Color.Transparent;
            card.Controls.Add(mascot);

            Label title = Theme.MakeLabel("Meet Niko", 22F, Theme.Text, true);
            title.Location = new Point(310, 42);
            card.Controls.Add(title);
            Label detail = Theme.MakeLabel("Niko hangs out above your other windows. Drag him anywhere on your screen, click for a tip, or right-click for controls.", 10F, Theme.Muted, false);
            detail.Location = new Point(312, 88);
            detail.MaximumSize = new Size(505, 64);
            card.Controls.Add(detail);

            Button show = MakeButton("Put Niko on my screen", true);
            show.Location = new Point(312, 175);
            show.Width = 215;
            show.Click += delegate { ShowCompanion(); };
            card.Controls.Add(show);
            Button hide = MakeButton("Hide Niko", false);
            hide.Location = new Point(540, 175);
            hide.Width = 145;
            hide.Click += delegate
            {
                if (companion != null && !companion.IsDisposed) companion.Hide();
                if (companionStatus != null) companionStatus.Text = "Niko is hidden. You can bring him back any time.";
            };
            card.Controls.Add(hide);

            Button tip = MakeButton("Ask for a PC tip", false);
            tip.Location = new Point(312, 226);
            tip.Width = 180;
            tip.Click += delegate { ShowCompanion(); companion.ShowTip(); };
            card.Controls.Add(tip);
            companionStatus = Theme.MakeLabel("Niko is resting until you show him.", 9F, Theme.Cyan, false);
            companionStatus.Location = new Point(312, 290);
            companionStatus.MaximumSize = new Size(500, 34);
            card.Controls.Add(companionStatus);

            Label note = Theme.MakeLabel("Niko stays on this PC only. He does not collect activity or start automatically.", 8.5F, Theme.Muted, false);
            note.Location = new Point(30, 489);
            content.Controls.Add(note);
        }

        private void ShowCompanion()
        {
            if (companion == null || companion.IsDisposed)
            {
                companion = new DesktopPetForm(delegate
                {
                    if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                    Show();
                    Activate();
                    Navigate("Desktop companion");
                });
                companion.FormClosed += delegate { companion = null; };
            }
            companion.Show();
            companion.Activate();
            if (companionStatus != null) companionStatus.Text = "Niko is on your desktop. Drag him to move him; right-click for controls.";
        }

        private void DrawPowerPlanItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            using (SolidBrush brush = new SolidBrush(Theme.CardAlt))
                e.Graphics.FillRectangle(brush, e.Bounds);
            string text = "Choose a power plan";
            if (e.Index >= 0 && e.Index < powerPlans.Items.Count) text = powerPlans.Items[e.Index].ToString();
            else if (powerPlans.SelectedItem != null) text = powerPlans.SelectedItem.ToString();
            Rectangle bounds = Rectangle.Inflate(e.Bounds, -8, 0);
            TextRenderer.DrawText(e.Graphics, text, powerPlans.Font, bounds, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus) e.DrawFocusRectangle();
        }

        private void BuildDrivers()
        {
            AddHeader("Driver health", "See your installed graphics drivers and use trusted update tools to check for compatible releases.");
            GlowPanel actions = CreateCard(30, 100, 862, 185);
            Label title = Theme.MakeLabel("GRAPHICS DRIVER CHECK", 10F, Theme.Cyan, true);
            title.Location = new Point(18, 15);
            actions.Controls.Add(title);
            Label explain = Theme.MakeLabel("Nexus reads your current GPU name, driver version, date, signature, and Windows device warnings.", 9F, Theme.Muted, false);
            explain.Location = new Point(18, 43);
            explain.MaximumSize = new Size(810, 30);
            actions.Controls.Add(explain);
            Button scan = MakeButton("Scan graphics devices", false);
            scan.Location = new Point(18, 80);
            scan.Width = 185;
            scan.Click += delegate { StartGraphicsScan(); };
            actions.Controls.Add(scan);
            nvidiaButton = MakeButton("Open NVIDIA App", true);
            nvidiaButton.Location = new Point(218, 80);
            nvidiaButton.Width = 190;
            nvidiaButton.Enabled = false;
            nvidiaButton.Click += delegate { OpenNvidiaDriverTool(); };
            actions.Controls.Add(nvidiaButton);
            Button windowsUpdate = MakeButton("Other driver updates", false);
            windowsUpdate.Location = new Point(422, 80);
            windowsUpdate.Width = 185;
            windowsUpdate.Click += delegate { OpenSettings("ms-settings:windowsupdate-optionalupdates"); };
            actions.Controls.Add(windowsUpdate);
            Button deviceManager = MakeButton("Device Manager", false);
            deviceManager.Location = new Point(621, 80);
            deviceManager.Width = 150;
            deviceManager.Click += delegate { StartExternal("devmgmt.msc", ""); };
            actions.Controls.Add(deviceManager);
            graphicsStatus = Theme.MakeLabel("Checking installed graphics devices…", 8.5F, Theme.Cyan, false);
            graphicsStatus.Location = new Point(18, 138);
            graphicsStatus.MaximumSize = new Size(810, 32);
            actions.Controls.Add(graphicsStatus);

            GlowPanel inventory = CreateCard(30, 304, 862, 330);
            Label listTitle = Theme.MakeLabel("INSTALLED GRAPHICS DEVICES", 10F, Theme.Cyan, true);
            listTitle.Location = new Point(18, 13);
            inventory.Controls.Add(listTitle);
            graphicsList = MakeList(820, 260, "Status", "Device", "Driver version");
            graphicsList.Location = new Point(18, 39);
            inventory.Controls.Add(graphicsList);

            Label guidance = Theme.MakeLabel("NVIDIA App checks your hardware and offers its current Game Ready or Studio drivers. Driver dates alone do not show that an update is needed. Review the release notes before installing; Windows Update may offer other certified drivers.", 8.5F, Theme.Muted, false);
            guidance.Location = new Point(30, 658);
            guidance.MaximumSize = new Size(850, 45);
            content.Controls.Add(guidance);
            StartGraphicsScan();
        }

        private void StartGraphicsScan()
        {
            if (graphicsWorker != null && graphicsWorker.IsBusy)
            {
                if (graphicsStatus != null) graphicsStatus.Text = "Graphics scan is already running.";
                return;
            }
            if (graphicsStatus != null) graphicsStatus.Text = "Checking installed graphics devices…";
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e) { e.Result = DriverService.ScanGraphicsDevices(); };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (graphicsList == null || graphicsList.IsDisposed) return;
                if (e.Error != null)
                {
                    graphicsStatus.Text = "Could not scan graphics devices: " + e.Error.Message;
                    return;
                }
                FillGraphicsList((GraphicsScanResult)e.Result);
            };
            graphicsWorker = worker;
            worker.RunWorkerAsync();
        }

        private void FillGraphicsList(GraphicsScanResult result)
        {
            graphicsList.BeginUpdate();
            graphicsList.Items.Clear();
            hasNvidiaGpu = result.Devices.Any(delegate(GraphicsDriver item)
            {
                return item.DeviceName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 || item.Manufacturer.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0;
            });
            foreach (GraphicsDriver driver in result.Devices)
            {
                string status = driver.ProblemCode == 0 ? "OK" : "Needs review · " + driver.ProblemCode;
                ListViewItem row = new ListViewItem(status);
                row.SubItems.Add(driver.DeviceName);
                row.SubItems.Add(String.IsNullOrWhiteSpace(driver.Version) ? "Unavailable" : driver.Version);
                string date = driver.DriverDate.HasValue ? driver.DriverDate.Value.ToString("yyyy-MM-dd") : "not reported";
                string signer = driver.IsSigned ? (String.IsNullOrWhiteSpace(driver.Signer) ? "Signed" : "Signed by " + driver.Signer) : "Signature not reported by Windows";
                row.ToolTipText = driver.Manufacturer + " · " + signer + " · Driver date: " + date + (String.IsNullOrEmpty(driver.DeviceId) ? "" : " · " + driver.DeviceId);
                row.Tag = driver;
                graphicsList.Items.Add(row);
            }
            graphicsList.EndUpdate();
            if (nvidiaButton != null)
            {
                nvidiaButton.Enabled = hasNvidiaGpu;
                nvidiaButton.Text = hasNvidiaGpu ? (DriverService.FindNvidiaApp() == null ? "Get NVIDIA App" : "Open NVIDIA App") : "NVIDIA GPU not found";
            }
            if (graphicsStatus != null)
            {
                if (!String.IsNullOrEmpty(result.Warning)) graphicsStatus.Text = result.Warning;
                else if (result.Devices.Count == 0) graphicsStatus.Text = "Windows did not report a graphics driver. Try Device Manager.";
                else graphicsStatus.Text = result.Devices.Count + " graphics device(s) · " + result.DevicesWithWarnings + " Windows device warning(s) · " + (hasNvidiaGpu ? "NVIDIA GPU detected" : "No NVIDIA GPU detected");
            }
        }

        private void OpenNvidiaDriverTool()
        {
            if (!hasNvidiaGpu) return;
            try
            {
                string path = DriverService.FindNvidiaApp();
                if (path == null)
                {
                    Process.Start(new ProcessStartInfo("https://www.nvidia.com/en-us/software/nvidia-app/") { UseShellExecute = true });
                    if (graphicsStatus != null) graphicsStatus.Text = "Opened NVIDIA's official NVIDIA App page. Install the app there, then return to check drivers.";
                    return;
                }
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                if (graphicsStatus != null) graphicsStatus.Text = "Opened NVIDIA App. Choose Drivers to check compatible updates, then review and install the version you want.";
            }
            catch (Exception ex)
            {
                if (graphicsStatus != null) graphicsStatus.Text = "NVIDIA App could not be opened: " + ex.Message;
            }
        }

        private void AddHeader(string title, string subtitle)
        {
            Label heading = Theme.MakeLabel(title, 21F, Theme.Text, true);
            heading.Location = new Point(30, 24);
            content.Controls.Add(heading);
            Label sub = Theme.MakeLabel(subtitle, 9F, Theme.Muted, false);
            sub.Location = new Point(32, 61);
            sub.MaximumSize = new Size(860, 34);
            content.Controls.Add(sub);
        }

        private GlowPanel CreateCard(int x, int y, int width, int height)
        {
            GlowPanel panel = new GlowPanel();
            panel.Location = new Point(x, y);
            panel.Size = new Size(width, height);
            content.Controls.Add(panel);
            return panel;
        }

        private static Button MakeButton(string text, bool primary)
        {
            Button button = new Button();
            button.Text = text;
            button.Size = new Size(150, 38);
            Theme.StyleButton(button, primary);
            return button;
        }

        private static ListView MakeList(int width, int height, string col1, string col2, string col3)
        {
            ListView list = new ListView();
            list.View = View.Details;
            list.FullRowSelect = true;
            list.GridLines = false;
            list.HideSelection = false;
            list.BackColor = Color.FromArgb(11, 21, 36);
            list.ForeColor = Theme.Text;
            list.Font = new Font("Segoe UI", 8.5F);
            list.OwnerDraw = true;
            list.DrawColumnHeader += delegate(object sender, DrawListViewColumnHeaderEventArgs e)
            {
                using (SolidBrush fill = new SolidBrush(Theme.CardAlt)) e.Graphics.FillRectangle(fill, e.Bounds);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, list.Font, Rectangle.Inflate(e.Bounds, -6, 0), Theme.Cyan, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                using (Pen line = new Pen(Color.FromArgb(44, Theme.Cyan))) e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            };
            list.DrawItem += delegate(object sender, DrawListViewItemEventArgs e) { e.DrawDefault = true; };
            list.DrawSubItem += delegate(object sender, DrawListViewSubItemEventArgs e)
            {
                Color fill = e.Item.Selected ? Color.FromArgb(31, 68, 91) : list.BackColor;
                using (SolidBrush background = new SolidBrush(fill)) e.Graphics.FillRectangle(background, e.Bounds);
                TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                Rectangle textBounds = Rectangle.Inflate(e.Bounds, -6, 0);
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, list.Font, textBounds, Theme.Text, flags);
                using (Pen line = new Pen(Color.FromArgb(24, 50, 73))) e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            };
            list.Size = new Size(width, height);
            list.Columns.Add(col1, width * 52 / 100);
            list.Columns.Add(col2, width * 22 / 100);
            list.Columns.Add(col3, width * 22 / 100);
            return list;
        }

        private void UpdateLiveMetrics()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                latest = monitor.ReadSnapshot();
                if (cpuValue != null) cpuValue.Text = currentPage == "Overview" ? (latest.CpuAvailable ? latest.CpuPercent.ToString("F0") + "%" : "Unavailable") : (latest.CpuAvailable ? latest.CpuPercent.ToString("F0") + "%" : "Unavailable");
                if (memoryValue != null) memoryValue.Text = currentPage == "Overview" ? (latest.MemoryTotalGb > 0 ? latest.MemoryPercent.ToString("F0") + "%" : "Unavailable") : (latest.MemoryTotalGb > 0 ? latest.MemoryPercent.ToString("F0") + "%  ·  " + latest.MemoryUsedGb.ToString("F1") + " / " + latest.MemoryTotalGb.ToString("F1") + " GB" : "Unavailable");
                if (driveValue != null) driveValue.Text = currentPage == "Overview" ? (latest.DriveTotalGb > 0 ? latest.DrivePercent.ToString("F0") + "%" : "Unavailable") : (latest.DriveTotalGb > 0 ? latest.DrivePercent.ToString("F0") + "%  ·  " + latest.DriveUsedGb.ToString("F0") + " / " + latest.DriveTotalGb.ToString("F0") + " GB" : "Unavailable");
                if (diskValue != null) diskValue.Text = latest.DiskCounterAvailable ? FormatBytes((long)latest.DiskBytesPerSecond) + (currentPage == "Overview" ? "/s" : "/s") : "Activity unavailable";
                if (cpuDetail != null) cpuDetail.Text = latest.CpuAvailable ? "Processor load" : "Not available";
                if (memoryDetail != null) memoryDetail.Text = latest.MemoryTotalGb > 0 ? latest.MemoryUsedGb.ToString("F1") + " / " + latest.MemoryTotalGb.ToString("F1") + " GB" : "Not available";
                if (driveDetail != null) driveDetail.Text = latest.DriveTotalGb > 0 ? latest.DriveUsedGb.ToString("F0") + " / " + latest.DriveTotalGb.ToString("F0") + " GB" : "Not available";
                if (diskDetail != null) diskDetail.Text = latest.DiskCounterAvailable ? "Drive throughput" : "Not available";
                if (cpuRing != null) cpuRing.Progress = latest.CpuAvailable ? latest.CpuPercent : 0;
                if (memoryRing != null) memoryRing.Progress = latest.MemoryTotalGb > 0 ? latest.MemoryPercent : 0;
                if (driveRing != null) driveRing.Progress = latest.DriveTotalGb > 0 ? latest.DrivePercent : 0;
                if (diskRing != null) diskRing.Progress = latest.DiskCounterAvailable ? Math.Min(100, latest.DiskBytesPerSecond / (50.0 * 1024 * 1024) * 100) : 0;
                if (processList != null) PopulateProcessList();
            }
            catch (Exception ex)
            {
                footer.Text = "Monitor update paused: " + ex.Message;
            }
        }

        private void PopulateProcessList()
        {
            if (processList == null || processList.IsDisposed || latest == null) return;
            processList.BeginUpdate();
            processList.Items.Clear();
            foreach (ProcessMetric process in latest.TopProcesses)
            {
                ListViewItem item = new ListViewItem(process.Name);
                item.SubItems.Add(process.CpuPercent.ToString("F1") + "%");
                item.SubItems.Add(process.MemoryMb.ToString("F0") + " MB");
                processList.Items.Add(item);
            }
            processList.EndUpdate();
        }

        private void StartQuickCheck()
        {
            latest = monitor.ReadSnapshot();
            if (quickResult != null) quickResult.Text = FormatQuickSnapshot(latest) + " Looking for older temporary files…";
            StartTempScan("quick");
        }

        private string FormatQuickSnapshot(MonitorSnapshot snapshot)
        {
            if (snapshot == null) return "System snapshot unavailable.";
            string cpu = snapshot.CpuAvailable ? "CPU " + snapshot.CpuPercent.ToString("F0") + "%" : "CPU unavailable";
            string memory = snapshot.MemoryTotalGb > 0 ? "memory " + snapshot.MemoryPercent.ToString("F0") + "%" : "memory unavailable";
            string drive = snapshot.DriveTotalGb > 0 ? "drive " + snapshot.DrivePercent.ToString("F0") + "% full" : "drive unavailable";
            return cpu + " · " + memory + " · " + drive + ".";
        }

        private void ChooseAndScanLargeFiles()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Choose a folder to check for large files. This scan does not remove anything.";
                dialog.ShowNewFolderButton = false;
                dialog.SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                long minimum = 100L * 1024 * 1024;
                StartScan("large", dialog.SelectedPath, minimum, DateTime.MinValue);
            }
        }

        private void StartTempScan(string mode)
        {
            StartScan(mode, Path.GetTempPath(), 0, DateTime.Now.AddDays(-7));
        }

        private void StartScan(string mode, string root, long minimumBytes, DateTime cutoff)
        {
            if (scanWorker != null && scanWorker.IsBusy)
            {
                SetScanStatus("A scan is already running. Wait for it or cancel it first.");
                return;
            }
            ScanRequest args = new ScanRequest();
            args.Mode = mode;
            args.Root = root;
            args.MinimumBytes = minimumBytes;
            args.Cutoff = cutoff;
            BackgroundWorker worker = new BackgroundWorker();
            worker.WorkerReportsProgress = true;
            worker.WorkerSupportsCancellation = true;
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                ScanRequest request = (ScanRequest)e.Argument;
                BackgroundWorker background = (BackgroundWorker)sender;
                Func<bool> cancelled = delegate { return background.CancellationPending; };
                Action<int> progress = delegate(int count) { if (!background.CancellationPending) background.ReportProgress(count); };
                FileScanResult result = request.Mode == "large"
                    ? CleanupService.ScanLargeFiles(request.Root, request.MinimumBytes, cancelled, progress)
                    : CleanupService.ScanTempFiles(request.Cutoff, cancelled, progress);
                if (background.CancellationPending) e.Cancel = true;
                else e.Result = result;
            };
            worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e)
            {
                SetScanStatus("Scanned " + e.ProgressPercentage.ToString("N0") + " files…");
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                cancelScanButton.Enabled = false;
                if (e.Error != null)
                {
                    SetScanStatus("Scan could not finish: " + e.Error.Message);
                    if (quickResult != null && args.Mode == "quick") quickResult.Text = FormatQuickSnapshot(latest) + " The temp scan stopped; no changes were made.";
                    return;
                }
                if (e.Cancelled)
                {
                    SetScanStatus("Scan cancelled.");
                    if (quickResult != null && args.Mode == "quick") quickResult.Text = FormatQuickSnapshot(latest) + " Scan cancelled; no changes were made.";
                    return;
                }
                FileScanResult result = (FileScanResult)e.Result;
                if (args.Mode == "large")
                {
                    FillLargeList(result);
                    if (largeStatus != null) largeStatus.Text = result.Files.Count + " largest files · " + result.SkippedCount + " folders/files skipped";
                }
                else
                {
                    latestTempScan = result;
                    PopulateTempList();
                    if (tempStatus != null) tempStatus.Text = result.FileCount.ToString("N0") + " older temp files · " + FormatBytes(result.TotalBytes) + " · " + result.SkippedCount + " skipped";
                    if (quickResult != null && args.Mode == "quick") quickResult.Text = FormatQuickSnapshot(latest) + " Found " + result.FileCount.ToString("N0") + " older temp files (" + FormatBytes(result.TotalBytes) + "). Review on Clean up.";
                }
                SetScanStatus("Scan complete. Review results before cleanup.");
            };
            scanWorker = worker;
            worker.RunWorkerAsync(args);
            cancelScanButton.Enabled = true;
            SetScanStatus("Scanning…");
        }

        private void SetScanStatus(string text)
        {
            footer.Text = text;
            if (largeStatus != null && (scanWorker != null && scanWorker.IsBusy)) largeStatus.Text = text;
            if (tempStatus != null && (scanWorker != null && scanWorker.IsBusy)) tempStatus.Text = text;
        }

        private void FillLargeList(FileScanResult result)
        {
            if (largeList == null || largeList.IsDisposed) return;
            largeList.BeginUpdate();
            largeList.Items.Clear();
            foreach (FileRecord file in result.Files)
            {
                ListViewItem item = new ListViewItem(Path.GetFileName(file.Path));
                item.SubItems.Add(FormatBytes(file.SizeBytes));
                item.SubItems.Add(file.Modified.ToString("yyyy-MM-dd"));
                item.Tag = file;
                item.ToolTipText = file.Path;
                largeList.Items.Add(item);
            }
            largeList.EndUpdate();
        }

        private void PopulateTempList()
        {
            if (tempList == null || tempList.IsDisposed) return;
            tempList.BeginUpdate();
            tempList.Items.Clear();
            if (latestTempScan != null)
            {
                foreach (FileRecord file in latestTempScan.Files)
                {
                    ListViewItem item = new ListViewItem("");
                    item.SubItems.Add(Path.GetFileName(file.Path));
                    item.SubItems.Add(FormatBytes(file.SizeBytes));
                    item.Checked = false;
                    item.Tag = file;
                    item.ToolTipText = file.Path;
                    tempList.Items.Add(item);
                }
            }
            tempList.EndUpdate();
        }

        private void DeleteSelectedTempFiles()
        {
            if (tempList == null) return;
            List<FileRecord> selected = tempList.CheckedItems.Cast<ListViewItem>().Select(delegate(ListViewItem i) { return (FileRecord)i.Tag; }).Where(delegate(FileRecord f) { return f != null; }).ToList();
            if (selected.Count == 0) { MessageBox.Show(this, "Select one or more temporary files first.", "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            long estimate = selected.Sum(delegate(FileRecord f) { return f.SizeBytes; });
            string text = "Delete " + selected.Count + " selected temporary files (about " + FormatBytes(estimate) + ")? This cannot be undone.";
            if (MessageBox.Show(this, text, "Confirm cleanup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            long freed;
            int failures;
            int deleted = CleanupService.DeleteSelectedTempFiles(selected, DateTime.Now.AddDays(-7), out freed, out failures);
            MessageBox.Show(this, "Removed " + deleted + " files and freed about " + FormatBytes(freed) + "." + (failures > 0 ? " " + failures + " files were skipped because they changed, became recent, or could not be removed." : ""), "Cleanup finished", MessageBoxButtons.OK, MessageBoxIcon.Information);
            latestTempScan = null;
            PopulateTempList();
            if (tempStatus != null) tempStatus.Text = "Cleanup finished. Scan again to refresh the list.";
        }

        private void EmptyRecycleBin()
        {
            RecycleBinInfo info = CleanupService.GetRecycleBinInfo();
            if (info == null) { MessageBox.Show(this, "Windows could not read the Recycle Bin size.", "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (info.Items == 0) { MessageBox.Show(this, "The Recycle Bin is already empty.", "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string text = "Permanently remove " + info.Items.ToString("N0") + " Recycle Bin items (about " + FormatBytes(info.Bytes) + ") from all drives? This cannot be undone.";
            if (MessageBox.Show(this, text, "Empty Recycle Bin", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            string error;
            if (!CleanupService.EmptyRecycleBin(out error)) MessageBox.Show(this, error, "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Error);
            else MessageBox.Show(this, "Recycle Bin emptied.", "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenSelectedLargeFile()
        {
            if (largeList == null || largeList.SelectedItems.Count == 0) { MessageBox.Show(this, "Select a file first.", "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            FileRecord file = largeList.SelectedItems[0].Tag as FileRecord;
            if (file == null) return;
            try { Process.Start("explorer.exe", "/select,\"" + file.Path + "\""); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not open Explorer", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void PopulateStartupList()
        {
            if (startupList == null || startupList.IsDisposed) return;
            startupList.BeginUpdate();
            startupList.Items.Clear();
            List<StartupItem> items = WindowsActions.GetStartupItems();
            foreach (StartupItem startup in items)
            {
                ListViewItem row = new ListViewItem(startup.Enabled ? "On" : "Off · saved");
                row.SubItems.Add(startup.Name ?? "Startup item");
                row.SubItems.Add(startup.Source);
                row.Tag = startup;
                row.ToolTipText = startup.Source == "User Run key" ? startup.Command : startup.OriginalPath;
                startupList.Items.Add(row);
            }
            startupList.EndUpdate();
            if (startupStatus != null) startupStatus.Text = items.Count(delegate(StartupItem i) { return i.Enabled; }) + " active items · your changes are saved for restore";
        }

        private void ToggleStartupItems(bool enable)
        {
            if (startupList == null) return;
            List<StartupItem> selected = startupList.SelectedItems.Cast<ListViewItem>().Select(delegate(ListViewItem i) { return i.Tag as StartupItem; }).Where(delegate(StartupItem i) { return i != null && i.Enabled != enable; }).ToList();
            if (selected.Count == 0) { MessageBox.Show(this, "Select an item that is currently " + (enable ? "off" : "on") + ".", "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string action = enable ? "restore" : "turn off";
            if (MessageBox.Show(this, "" + action.Substring(0, 1).ToUpperInvariant() + action.Substring(1) + " " + selected.Count + " selected startup item(s)? " + (enable ? "They will start with Windows again." : "You can restore them from this page."), "Confirm startup change", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int changed = 0;
            foreach (StartupItem item in selected)
            {
                string error;
                if (WindowsActions.SetStartupEnabled(item, enable, out error)) changed++;
                else MessageBox.Show(this, item.Name + ": " + error, "Startup item not changed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            PopulateStartupList();
            if (startupStatus != null) startupStatus.Text = changed + " item(s) changed. Use Restore selected to undo.";
        }

        private void ApplyLook(bool dark, bool transparency)
        {
            string preset = dark ? "Nexus Dark" : "Clean Light";
            string warning = "Apply the " + preset + " Windows appearance to your account? Your current light/dark and transparency settings will be saved for Restore.";
            if (MessageBox.Show(this, warning, "Apply Windows look", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.ApplyAppearance(dark, transparency, out error))
            {
                if (lookStatus != null) lookStatus.Text = preset + " applied. Some Windows areas may update gradually.";
            }
            else MessageBox.Show(this, "Windows appearance could not be changed: " + error, "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void RestoreLook()
        {
            if (MessageBox.Show(this, "Restore the Windows appearance saved before the first Nexus preset?", "Restore previous look", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.RestoreAppearance(out error))
            {
                if (lookStatus != null) lookStatus.Text = "Previous appearance restored.";
            }
            else MessageBox.Show(this, error, "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void PopulatePowerPlans()
        {
            if (powerPlans == null || powerPlans.IsDisposed) return;
            try
            {
                List<PowerPlan> plans = WindowsActions.GetPowerPlans();
                powerPlans.Items.Clear();
                foreach (PowerPlan plan in plans) powerPlans.Items.Add(plan);
                string active = WindowsActions.GetActivePowerPlanGuid();
                for (int i = 0; i < powerPlans.Items.Count; i++)
                    if (String.Equals(((PowerPlan)powerPlans.Items[i]).Guid, active, StringComparison.OrdinalIgnoreCase)) powerPlans.SelectedIndex = i;
                if (powerStatus != null) powerStatus.Text = "Current: " + (powerPlans.SelectedItem == null ? "unknown" : powerPlans.SelectedItem.ToString()) + (String.IsNullOrEmpty(WindowsActions.GetSavedPowerPlanGuid()) ? " · no previous plan saved" : " · previous plan can be restored");
            }
            catch (Exception ex) { if (powerStatus != null) powerStatus.Text = "Power plans are unavailable: " + ex.Message; }
        }

        private void ApplyPowerPlan()
        {
            PowerPlan selected = powerPlans == null ? null : powerPlans.SelectedItem as PowerPlan;
            if (selected == null) { MessageBox.Show(this, "Choose a power plan first.", "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (MessageBox.Show(this, "Switch Windows to “" + selected.Name + "”? High performance can use more battery and create more heat. Your current plan will be saved for Restore.", "Change power plan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.SetPowerPlan(selected.Guid, out error)) PopulatePowerPlans();
            else MessageBox.Show(this, "Power plan was not changed: " + error, "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void RestorePowerPlan()
        {
            if (MessageBox.Show(this, "Restore the power plan that was active before your last Nexus change?", "Restore previous plan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.RestorePowerPlan(out error)) PopulatePowerPlans();
            else MessageBox.Show(this, error, "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void OpenSettings(string uri)
        {
            try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show(this, "Windows Settings could not be opened: " + ex.Message, "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private void StartExternal(string file, string arguments)
        {
            try { Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show(this, "Could not open " + file + ": " + ex.Message, "Nexus PC Care", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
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

        private void BuildFileScanner()
        {
            AddHeader("File scanner", "Pick any file on this PC and check it on VirusTotal using its fingerprint. No file is uploaded unless you choose to.");
            GlowPanel card = CreateCard(30, 100, 862, 230);
            Label title = Theme.MakeLabel("VIRUSTOTAL CHECK", 11F, Theme.Cyan, true);
            title.Location = new Point(20, 16);
            card.Controls.Add(title);
            Label explain = Theme.MakeLabel("Nexus computes the file's SHA-256 fingerprint and opens VirusTotal in your browser. If the file is known, results appear instantly. If it is new, use the Upload button to submit it.", 9F, Theme.Muted, false);
            explain.Location = new Point(20, 44);
            explain.MaximumSize = new Size(820, 42);
            card.Controls.Add(explain);
            Button choose = MakeButton("Choose file & check", true);
            choose.Location = new Point(20, 100);
            choose.Width = 190;
            choose.Click += delegate { ScanFileOnVirusTotal(); };
            card.Controls.Add(choose);
            Button upload = MakeButton("Upload to VirusTotal", false);
            upload.Location = new Point(224, 100);
            upload.Width = 190;
            upload.Click += delegate { StartExternal("https://www.virustotal.com/gui/home/upload", ""); };
            card.Controls.Add(upload);
            Label hashLabel = Theme.MakeLabel("No file chosen yet.", 8.5F, Theme.Muted, false);
            hashLabel.Name = "vtHashLabel";
            hashLabel.Location = new Point(20, 155);
            hashLabel.MaximumSize = new Size(820, 56);
            card.Controls.Add(hashLabel);

            GlowPanel info = CreateCard(30, 348, 862, 118);
            Label infoTitle = Theme.MakeLabel("HOW IT WORKS", 10F, Theme.Cyan, true);
            infoTitle.Location = new Point(20, 14);
            info.Controls.Add(infoTitle);
            Label step1 = Theme.MakeLabel("1. You pick a file. Nexus reads it locally and computes its SHA-256 fingerprint.", 9F, Theme.Text, false);
            step1.Location = new Point(20, 40);
            step1.MaximumSize = new Size(820, 22);
            info.Controls.Add(step1);
            Label step2 = Theme.MakeLabel("2. Your browser opens VirusTotal and looks up that fingerprint. The file itself stays on your PC.", 9F, Theme.Text, false);
            step2.Location = new Point(20, 64);
            step2.MaximumSize = new Size(820, 22);
            info.Controls.Add(step2);
            Label step3 = Theme.MakeLabel("3. If VirusTotal does not know the file yet, use the Upload button to submit it directly.", 9F, Theme.Text, false);
            step3.Location = new Point(20, 88);
            step3.MaximumSize = new Size(820, 22);
            info.Controls.Add(step3);
        }

        private void ScanFileOnVirusTotal()
        {
            Label hashLabel = null;
            foreach (Control c in content.Controls)
            {
                GlowPanel gp = c as GlowPanel;
                if (gp == null) continue;
                foreach (Control gc in gp.Controls)
                    if (gc.Name == "vtHashLabel") { hashLabel = gc as Label; break; }
                if (hashLabel != null) break;
            }

            string path;
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Choose a file to check on VirusTotal";
                dialog.Filter = "All files (*.*)|*.*";
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                path = dialog.FileName;
            }

            if (hashLabel != null) hashLabel.Text = "Computing fingerprint for: " + Path.GetFileName(path) + "…";

            string hash;
            try
            {
                using (SHA256 sha = SHA256.Create())
                using (FileStream stream = File.OpenRead(path))
                {
                    byte[] bytes = sha.ComputeHash(stream);
                    StringBuilder sb = new StringBuilder(bytes.Length * 2);
                    foreach (byte b in bytes) sb.Append(b.ToString("x2"));
                    hash = sb.ToString();
                }
            }
            catch (Exception ex)
            {
                if (hashLabel != null) hashLabel.Text = "Could not read the file: " + ex.Message;
                return;
            }

            if (hashLabel != null) hashLabel.Text = "SHA-256: " + hash + "\r\nOpening VirusTotal in your browser…";
            string url = "https://www.virustotal.com/gui/file/" + hash;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex)
            {
                if (hashLabel != null) hashLabel.Text = "Could not open the browser: " + ex.Message;
            }
        }
    }
}
