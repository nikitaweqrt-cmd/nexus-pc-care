using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed partial class AssistantForm
    {
        private void AddWelcome()
        {
            landingPanel = new Panel();
            landingPanel.Dock = DockStyle.Fill;
            landingPanel.BackColor = ChatPalette.Window;
            landingContent = BuildLandingContent();
            landingPanel.Controls.Add(landingContent);
            landingPanel.Resize += delegate { LayoutLandingPanel(); };
            messageCanvas.Controls.Add(landingPanel);
            ReflowMessages();
            OrbitGraphic orbit = null;
            foreach (Control child in landingContent.Controls)
            {
                orbit = child as OrbitGraphic;
                if (orbit != null) break;
            }
            if (orbit != null) PlayMotion(landingPanel, 680, delegate(double progress) { orbit.Progress = progress; });
        }

        private Panel BuildLandingContent()
        {
            Panel content = new Panel();
            content.BackColor = ChatPalette.Window;
            content.Size = new Size(Scale(748), Scale(500));

            OrbitGraphic orbit = new OrbitGraphic();
            orbit.Size = new Size(Scale(230), Scale(118));
            orbit.Location = new Point((content.Width - orbit.Width) / 2, 0);
            content.Controls.Add(orbit);

            Label companionLabel = new Label();
            companionLabel.Text = "YOUR PC COMPANION";
            companionLabel.ForeColor = ChatPalette.Accent;
            companionLabel.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            companionLabel.TextAlign = ContentAlignment.MiddleCenter;
            companionLabel.Location = new Point(0, Scale(122));
            companionLabel.Size = new Size(content.Width, Scale(22));
            companionLabel.BackColor = Color.Transparent;
            content.Controls.Add(companionLabel);

            Label title = new Label();
            title.Text = "How’s your PC doing?";
            title.ForeColor = ChatPalette.Text;
            title.Font = new Font("Segoe UI Semibold", 34F, FontStyle.Bold);
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Location = new Point(0, Scale(148));
            title.Size = new Size(content.Width, Scale(58));
            title.BackColor = Color.Transparent;
            content.Controls.Add(title);

            Label description = new Label();
            description.Text = "Ask about your hardware, check your system health, or find\nways to make your PC run better.";
            description.ForeColor = ChatPalette.Muted;
            description.Font = new Font("Segoe UI", 11F);
            description.TextAlign = ContentAlignment.MiddleCenter;
            description.Location = new Point(Scale(75), Scale(208));
            description.Size = new Size(content.Width - Scale(150), Scale(54));
            description.BackColor = Color.Transparent;
            content.Controls.Add(description);

            Label quickHeading = new Label();
            quickHeading.Text = "QUICK CHECKS";
            quickHeading.ForeColor = ChatPalette.Muted;
            quickHeading.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            quickHeading.Location = new Point(0, Scale(286));
            quickHeading.Size = new Size(content.Width, Scale(20));
            quickHeading.BackColor = Color.Transparent;
            content.Controls.Add(quickHeading);

            int cardWidth = Scale(368);
            int cardHeight = Scale(74);
            int cardGap = Scale(12);
            int rowGap = Scale(10);
            AddQuickCheck(content, "System health", "Get a quick PC health overview", "⌁",
                Color.FromArgb(74, 54, 112), Color.FromArgb(190, 155, 255), 0, Scale(310), cardWidth, cardHeight,
                delegate { ShowMonitor(); });
            AddQuickCheck(content, "Hardware specs", "See what’s inside your machine", "⌗",
                Color.FromArgb(43, 53, 91), Color.FromArgb(151, 174, 255), cardWidth + cardGap, Scale(310), cardWidth, cardHeight,
                delegate { ShowSystemInfo(); });
            AddQuickCheck(content, "Storage check", "See what’s using your space", "▱",
                Color.FromArgb(39, 67, 65), Color.FromArgb(125, 217, 204), 0, Scale(310) + cardHeight + rowGap, cardWidth, cardHeight,
                delegate { BeginSystemDriveAnalysis(); });
            AddQuickCheck(content, "Performance tips", "Find ways to speed up your PC", "ϟ",
                Color.FromArgb(75, 62, 42), Color.FromArgb(248, 200, 105), cardWidth + cardGap, Scale(310) + cardHeight + rowGap, cardWidth, cardHeight,
                delegate { ShowPerformanceTips(); });
            return content;
        }

        private void AddQuickCheck(Panel parent, string title, string description, string icon, Color iconBack, Color iconFore,
            int x, int y, int width, int height, EventHandler click)
        {
            QuickCheckCard card = new QuickCheckCard();
            card.Title = title;
            card.Description = description;
            card.Icon = icon;
            card.IconBackground = iconBack;
            card.IconForeground = iconFore;
            card.Location = new Point(x, y);
            card.Size = new Size(width, height);
            card.Click += click;
            parent.Controls.Add(card);
        }

        private void LayoutLandingPanel()
        {
            if (landingPanel == null || landingPanel.IsDisposed || landingContent == null || landingContent.IsDisposed) return;
            landingContent.Width = Math.Min(Scale(748), Math.Max(Scale(600), landingPanel.ClientSize.Width - Scale(32)));
            int cardGap = Scale(12);
            int cardWidth = (landingContent.Width - cardGap) / 2;
            int cardHeight = Scale(74);
            int rowGap = Scale(10);
            int cardIndex = 0;
            foreach (Control child in landingContent.Controls)
            {
                Label label = child as Label;
                if (label != null)
                {
                    if (label.Text.StartsWith("Ask about", StringComparison.Ordinal))
                    {
                        label.Left = Scale(25);
                        label.Width = landingContent.Width - Scale(50);
                    }
                    else label.Width = landingContent.Width;
                }
                QuickCheckCard card = child as QuickCheckCard;
                if (card != null)
                {
                    int column = cardIndex % 2;
                    int row = cardIndex / 2;
                    card.Width = cardWidth;
                    card.Left = column == 0 ? 0 : cardWidth + cardGap;
                    card.Top = Scale(310) + row * (cardHeight + rowGap);
                    cardIndex++;
                }
            }
            landingContent.Left = Math.Max(0, (landingPanel.ClientSize.Width - landingContent.Width) / 2);
            int centeredTop = (landingPanel.ClientSize.Height - landingContent.Height) / 2;
            int minimumTop = landingPanel.ClientSize.Height >= landingContent.Height + Scale(48) ? Scale(24) : 0;
            landingContent.Top = Math.Max(minimumTop, Math.Min(Scale(78), centeredTop));
        }

        private void AddHealthBanner()
        {
            RoundedPanel banner = new RoundedPanel();
            banner.FillColor = Color.FromArgb(27, 29, 30);
            banner.BorderColor = Color.FromArgb(55, 58, 59);
            banner.CornerRadius = 20;
            banner.Size = new Size(Scale(1380), Scale(116));
            PixelNikoIcon mascot = new PixelNikoIcon();
            mascot.Location = new Point(Scale(33), Scale(12));
            mascot.Size = new Size(Scale(88), Scale(92));
            banner.Controls.Add(mascot);

            Panel separator = new Panel();
            separator.BackColor = Color.FromArgb(108, 111, 111);
            separator.Location = new Point(Scale(160), Scale(27));
            separator.Size = new Size(Scale(1), Scale(62));
            banner.Controls.Add(separator);

            CheckmarkIcon check = new CheckmarkIcon();
            check.Location = new Point(Scale(193), Scale(36));
            check.Size = new Size(Scale(40), Scale(40));
            banner.Controls.Add(check);

            Label title = new Label();
            title.Text = "Your PC is in good condition";
            title.ForeColor = ChatPalette.Text;
            title.Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold);
            title.Location = new Point(Scale(258), Scale(27));
            title.Size = new Size(Scale(650), Scale(32));
            title.BackColor = Color.Transparent;
            banner.Controls.Add(title);
            dashboardHealthTitle = title;

            Label description = new Label();
            description.Text = "No unusual CPU, memory, or disk readings detected.";
            description.ForeColor = Color.FromArgb(210, 212, 212);
            description.Font = new Font("Segoe UI", 11F);
            description.Location = new Point(Scale(258), Scale(63));
            description.Size = new Size(Scale(800), Scale(28));
            description.BackColor = Color.Transparent;
            banner.Controls.Add(description);
            dashboardHealthDescription = description;

            banner.Resize += delegate
            {
                title.Width = Math.Max(Scale(200), banner.ClientSize.Width - title.Left - Scale(24));
                description.Width = Math.Max(Scale(200), banner.ClientSize.Width - description.Left - Scale(24));
            };
            AddMessageControl(banner, false, false, true, Scale(35), Scale(27), Scale(1400));
        }

        private void AddDashboardUserMessage()
        {
            RoundedPanel bubble = new RoundedPanel();
            bubble.FillColor = Color.FromArgb(42, 44, 47);
            bubble.BorderColor = Color.Transparent;
            bubble.CornerRadius = 18;
            bubble.Size = new Size(Scale(354), Scale(58));
            Label text = new Label();
            text.Text = "Can you check my PC?";
            text.ForeColor = ChatPalette.Text;
            text.Font = new Font("Segoe UI", 12F);
            text.Location = new Point(Scale(20), Scale(10));
            text.Size = new Size(Scale(222), Scale(38));
            text.BackColor = Color.Transparent;
            bubble.Controls.Add(text);
            Label time = new Label();
            time.Text = DateTime.Now.ToString("h:mm tt");
            time.ForeColor = Color.FromArgb(220, 222, 222);
            time.Font = new Font("Segoe UI", 9F);
            time.TextAlign = ContentAlignment.MiddleRight;
            time.Location = new Point(Scale(250), Scale(10));
            time.Size = new Size(Scale(88), Scale(38));
            time.BackColor = Color.Transparent;
            bubble.Controls.Add(time);
            AddMessageControl(bubble, true, false, false, 0, Scale(27));
        }

        private void AddDashboardUsageCard()
        {
            Panel row = new Panel();
            row.BackColor = ChatPalette.Window;
            row.Size = new Size(Scale(1070), Scale(192));

            RoundedPanel avatar = new RoundedPanel();
            avatar.FillColor = ChatPalette.Surface;
            avatar.BorderColor = ChatPalette.Border;
            avatar.CornerRadius = Scale(26);
            avatar.Location = new Point(0, Scale(18));
            avatar.Size = new Size(Scale(52), Scale(52));
            Label brand = new Label();
            brand.Text = "N";
            brand.ForeColor = ChatPalette.Accent;
            brand.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
            brand.TextAlign = ContentAlignment.MiddleCenter;
            brand.Dock = DockStyle.Fill;
            brand.BackColor = Color.Transparent;
            avatar.Controls.Add(brand);
            row.Controls.Add(avatar);

            RoundedPanel card = new RoundedPanel();
            card.FillColor = Color.FromArgb(27, 29, 30);
            card.BorderColor = Color.FromArgb(55, 58, 59);
            card.CornerRadius = 20;
            card.Location = new Point(Scale(74), 0);
            card.Size = new Size(Scale(996), Scale(192));
            row.Controls.Add(card);
            dashboardCpuValue = new Label();
            dashboardMemoryValue = new Label();
            dashboardDriveValue = new Label();
            cpuTrend = new MiniTrendLine();
            memoryTrend = new MiniTrendLine();
            driveTrend = new MiniTrendLine();

            Label intro = new Label();
            intro.Text = "Sure! Here's your current PC status:";
            intro.ForeColor = ChatPalette.Text;
            intro.Font = new Font("Segoe UI", 12F);
            intro.Location = new Point(Scale(18), Scale(13));
            intro.Size = new Size(Scale(600), Scale(32));
            intro.BackColor = Color.Transparent;
            card.Controls.Add(intro);

            List<RoundedPanel> tiles = new List<RoundedPanel>();
            tiles.Add(AddDashboardMetric(card, "CPU", "▦", Scale(18), dashboardCpuValue, cpuTrend));
            tiles.Add(AddDashboardMetric(card, "RAM", "▤", Scale(260), dashboardMemoryValue, memoryTrend));
            string driveName = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.System));
            if (!String.IsNullOrEmpty(driveName)) driveName = driveName.TrimEnd('\\');
            if (String.IsNullOrEmpty(driveName)) driveName = "C:";
            tiles.Add(AddDashboardMetric(card, "Disk (" + driveName + ")", "▱", Scale(502), dashboardDriveValue, driveTrend));

            Panel divider = new Panel();
            divider.BackColor = Color.FromArgb(91, 94, 94);
            divider.Location = new Point(Scale(742), Scale(78));
            divider.Size = new Size(Scale(1), Scale(74));
            card.Controls.Add(divider);

            CheckmarkIcon statusIcon = new CheckmarkIcon();
            statusIcon.Location = new Point(Scale(766), Scale(88));
            statusIcon.Size = new Size(Scale(38), Scale(38));
            card.Controls.Add(statusIcon);
            Label status = new Label();
            status.Text = "All systems";
            status.ForeColor = ChatPalette.Accent;
            status.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            status.Location = new Point(Scale(815), Scale(84));
            status.Size = new Size(Scale(160), Scale(25));
            status.BackColor = Color.Transparent;
            card.Controls.Add(status);
            dashboardStatusLabel = status;
            Label statusDetail = new Label();
            statusDetail.Text = "are running normally.";
            statusDetail.ForeColor = ChatPalette.Text;
            statusDetail.Font = new Font("Segoe UI", 9F);
            statusDetail.Location = new Point(Scale(815), Scale(109));
            statusDetail.Size = new Size(Scale(170), Scale(30));
            statusDetail.BackColor = Color.Transparent;
            card.Controls.Add(statusDetail);
            dashboardStatusDetail = statusDetail;

            row.Resize += delegate
            {
                int cardWidth = Math.Max(Scale(500), row.ClientSize.Width - Scale(74));
                card.Width = cardWidth;
                intro.Width = Math.Max(Scale(300), cardWidth - Scale(36));
                bool compact = cardWidth < Scale(950);
                divider.Visible = statusIcon.Visible = status.Visible = statusDetail.Visible = !compact;
                if (compact)
                {
                    int gap = Scale(8);
                    int tileWidth = Math.Max(Scale(140), (cardWidth - Scale(36) - gap * 2) / 3);
                    for (int i = 0; i < tiles.Count; i++)
                    {
                        RoundedPanel tile = tiles[i];
                        tile.Left = Scale(12) + i * (tileWidth + gap);
                        tile.Width = tileWidth;
                        MiniTrendLine trend = tile.Controls.OfType<MiniTrendLine>().FirstOrDefault();
                        if (trend != null) trend.Width = Math.Max(Scale(60), tileWidth - Scale(36));
                        Label value = tile.Controls.OfType<Label>().Skip(2).FirstOrDefault();
                        if (value != null) value.Width = Math.Max(Scale(60), tileWidth - Scale(62));
                    }
                }
                else
                {
                    int[] positions = new int[] { Scale(18), Scale(260), Scale(502) };
                    int[] widths = new int[] { Scale(226), Scale(226), Scale(226) };
                    for (int i = 0; i < tiles.Count; i++)
                    {
                        tiles[i].Left = positions[i];
                        tiles[i].Width = widths[i];
                    }
                    status.Width = Math.Max(Scale(100), cardWidth - status.Left - Scale(16));
                    statusDetail.Width = status.Width;
                }
            };
            AddMessageControl(row, false, false, false, Scale(35), Scale(20));
        }

        private RoundedPanel AddDashboardMetric(RoundedPanel card, string title, string glyph, int x, Label value, MiniTrendLine trend)
        {
            RoundedPanel tile = new RoundedPanel();
            tile.FillColor = Color.FromArgb(27, 29, 30);
            tile.BorderColor = Color.FromArgb(55, 58, 59);
            tile.CornerRadius = 18;
            tile.Location = new Point(x, Scale(65));
            tile.Size = new Size(Scale(226), Scale(112));
            card.Controls.Add(tile);

            Label icon = new Label();
            icon.Text = glyph;
            icon.ForeColor = ChatPalette.Accent;
            icon.Font = new Font("Segoe UI Symbol", 13F);
            icon.TextAlign = ContentAlignment.MiddleCenter;
            icon.Location = new Point(Scale(14), Scale(10));
            icon.Size = new Size(Scale(28), Scale(25));
            icon.BackColor = Color.Transparent;
            tile.Controls.Add(icon);

            Label heading = new Label();
            heading.Text = title;
            heading.ForeColor = ChatPalette.Text;
            heading.Font = new Font("Segoe UI", 9F);
            heading.Location = new Point(Scale(50), Scale(10));
            heading.Size = new Size(Scale(155), Scale(25));
            heading.BackColor = Color.Transparent;
            tile.Controls.Add(heading);

            value.ForeColor = ChatPalette.Text;
            value.Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold);
            value.Location = new Point(Scale(50), Scale(37));
            value.Size = new Size(Scale(150), Scale(32));
            value.BackColor = Color.Transparent;
            value.Text = "—";
            tile.Controls.Add(value);

            trend.Location = new Point(Scale(18), Scale(85));
            trend.Size = new Size(Scale(190), Scale(16));
            tile.Controls.Add(trend);
            return tile;
        }

        private void AddDashboardQuickActions()
        {
            Panel actions = new Panel();
            actions.BackColor = ChatPalette.Window;
            actions.Size = new Size(Scale(872), Scale(48));
            AddDashboardAction(actions, "Clean up files", "✦", 0, Scale(192), delegate { BeginSystemDriveAnalysis(); });
            AddDashboardAction(actions, "Optimize PC", "✧", Scale(212), Scale(187), delegate { ShowWorkSetup(); });
            AddDashboardAction(actions, "Check temperature", "♨", Scale(419), Scale(234), delegate { ExplainTemperatureAvailability(); });
            AddDashboardAction(actions, "View details", "▥", Scale(673), Scale(184), delegate { ShowSystemInfo(); });
            actions.Resize += delegate
            {
                int gap = Scale(20);
                int[] weights = new int[] { 192, 187, 234, 184 };
                int available = Math.Max(Scale(460), actions.ClientSize.Width - gap * 3);
                int weightTotal = weights.Sum();
                int x = 0;
                for (int i = 0; i < actions.Controls.Count; i++)
                {
                    Control button = actions.Controls[i];
                    int width = Math.Max(Scale(110), available * weights[i] / weightTotal);
                    button.Left = x;
                    button.Width = width;
                    x += width + gap;
                }
            };
            AddMessageControl(actions, false, false, false, Scale(109), Scale(0));
        }

        private void AddDashboardAction(Panel parent, string text, string glyph, int x, int width, EventHandler click)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.IconGlyph = glyph;
            button.Font = new Font("Segoe UI", 9.5F);
            button.FillColor = Color.FromArgb(27, 29, 30);
            button.BorderColor = Color.FromArgb(55, 58, 59);
            button.Location = new Point(x, Scale(1));
            button.Size = new Size(width, Scale(47));
            button.CornerRadius = 24;
            button.Click += click;
            parent.Controls.Add(button);
        }

        private void ExplainTemperatureAvailability()
        {
            AddUserText("Check temperature");
            AddAssistantText("Hardware temperature sensors are not available in this version. Monitor can show live CPU, memory, and disk usage.");
        }

        private void UpdateDashboardReadings(MonitorSnapshot snapshot)
        {
            string cpu = snapshot.CpuAvailable ? snapshot.CpuPercent.ToString("F0") + "%" : "Unavailable";
            string memory = snapshot.MemoryTotalGb > 0 ? snapshot.MemoryPercent.ToString("F0") + "%" : "Unavailable";
            string drive = snapshot.DriveTotalGb > 0 ? snapshot.DrivePercent.ToString("F0") + "%" : "Unavailable";
            if (dashboardCpuValue != null && !dashboardCpuValue.IsDisposed) dashboardCpuValue.Text = cpu;
            if (dashboardMemoryValue != null && !dashboardMemoryValue.IsDisposed) dashboardMemoryValue.Text = memory;
            if (dashboardDriveValue != null && !dashboardDriveValue.IsDisposed) dashboardDriveValue.Text = drive;
            bool needsAttention = (snapshot.CpuAvailable && snapshot.CpuPercent >= 90)
                || (snapshot.MemoryTotalGb > 0 && snapshot.MemoryPercent >= 90)
                || (snapshot.DriveTotalGb > 0 && snapshot.DrivePercent >= 95);
            if (dashboardHealthTitle != null && !dashboardHealthTitle.IsDisposed)
                dashboardHealthTitle.Text = needsAttention ? "Your PC may need attention" : "Your PC is in good condition";
            if (dashboardHealthDescription != null && !dashboardHealthDescription.IsDisposed)
                dashboardHealthDescription.Text = needsAttention
                    ? "High CPU, memory, or disk readings detected. Review the details below."
                    : "No unusual CPU, memory, or disk readings detected.";
            if (dashboardStatusLabel != null && !dashboardStatusLabel.IsDisposed)
                dashboardStatusLabel.Text = needsAttention ? "Review recommended" : "All systems";
            if (dashboardStatusDetail != null && !dashboardStatusDetail.IsDisposed)
                dashboardStatusDetail.Text = needsAttention ? "Some readings are high." : "are running normally.";
            if (snapshot.CpuAvailable) cpuTrend.AddSample((float)snapshot.CpuPercent);
            if (snapshot.MemoryTotalGb > 0) memoryTrend.AddSample((float)snapshot.MemoryPercent);
            if (snapshot.DriveTotalGb > 0) driveTrend.AddSample((float)snapshot.DrivePercent);
        }

        private void AddUserText(string text)
        {
            if (suppressEcho) return;
            DismissLandingPanel();
            AddTextBubble(text, true);
        }

        private void AddAssistantText(string text)
        {
            DismissLandingPanel();
            AddTextBubble(text, false);
        }

        private void DismissLandingPanel()
        {
            if (landingPanel == null) return;
            Panel oldLanding = landingPanel;
            landingPanel = null;
            landingContent = null;
            messageCanvas.Controls.Remove(oldLanding);
            oldLanding.Dispose();
            ReflowMessages();
        }

        private void AddTextBubble(string text, bool user)
        {
            int maxWidth = Math.Min(user ? Scale(610) : Scale(730), Math.Max(Scale(360), viewport.ClientSize.Width - Scale(90)));
            Font font = new Font("Segoe UI", 9F);
            Size measured = TextRenderer.MeasureText(text, font, new Size(maxWidth - Scale(38), 1000), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            RoundedPanel bubble = new RoundedPanel();
            bubble.FillColor = user ? Color.FromArgb(48, 48, 48) : ChatPalette.Window;
            bubble.BorderColor = Color.Transparent;
            bubble.CornerRadius = 18;
            bubble.Padding = new Padding(Scale(16), Scale(13), Scale(16), Scale(13));
            bubble.Size = new Size(maxWidth, Math.Max(Scale(48), measured.Height + Scale(28)));
            Label label = new Label();
            label.Text = text;
            label.ForeColor = user ? ChatPalette.Text : Color.FromArgb(228, 228, 228);
            label.Font = font;
            label.Location = new Point(Scale(16), Scale(13));
            label.Size = new Size(maxWidth - Scale(32), measured.Height + 3);
            label.BackColor = Color.Transparent;
            bubble.Controls.Add(label);
            AddMessageControl(bubble, user);
        }

        private RoundedPanel AddAssistantCard(string title, string description, int height, Action<RoundedPanel> configure)
        {
            int width = Math.Min(Scale(860), Math.Max(Scale(440), viewport.ClientSize.Width - Scale(90)));
            RoundedPanel card = new RoundedPanel();
            card.FillColor = ChatPalette.Surface;
            card.BorderColor = Color.FromArgb(56, 56, 56);
            card.CornerRadius = 18;
            card.Size = new Size(width, height);
            Label head = new Label();
            head.Text = title;
            head.Font = new Font("Segoe UI Semibold", 9.2F, FontStyle.Bold);
            head.ForeColor = ChatPalette.Text;
            head.Location = new Point(Scale(18), Scale(14));
            head.Size = new Size(width - Scale(36), Scale(22));
            head.BackColor = Color.Transparent;
            card.Controls.Add(head);
            if (!String.IsNullOrWhiteSpace(description))
            {
                Label body = new Label();
                body.Text = description;
                body.Font = new Font("Segoe UI", 8.2F);
                body.ForeColor = ChatPalette.Muted;
                body.Location = new Point(Scale(18), Scale(40));
                body.Size = new Size(width - Scale(36), Scale(38));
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
            AddMessageControl(control, user, centered, fillColumn, user ? Scale(35) : Scale(35), Scale(13));
        }

        private void AddMessageControl(Control control, bool user, bool centered, bool fillColumn, int leftInset, int spacingAfter)
        {
            AddMessageControl(control, user, centered, fillColumn, leftInset, spacingAfter, Scale(860));
        }

        private void AddMessageControl(Control control, bool user, bool centered, bool fillColumn, int leftInset, int spacingAfter, int maximumWidth)
        {
            MessageEntry entry = new MessageEntry();
            entry.Control = control;
            entry.IsUser = user;
            entry.Centered = centered;
            entry.FillColumn = fillColumn;
            entry.LeftInset = leftInset;
            entry.SpacingAfter = spacingAfter;
            entry.MaximumWidth = maximumWidth;
            messages.Add(entry);
            messageCanvas.Controls.Add(control);
            ReflowMessages();
            PlayMotion(control, 220, delegate(double progress)
            {
                entry.Offset = (int)Math.Round(Scale(7) * (1.0 - progress));
                control.Top = entry.BaseTop + entry.Offset;
            });
        }

        private void AddCardButton(RoundedPanel parent, string text, int x, int y, int width, EventHandler click, bool primary, bool enabled = true)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.Size = new Size(width, Scale(29));
            button.Location = new Point(x, y);
            button.Primary = primary;
            button.CornerRadius = 14;
            button.Enabled = enabled;
            button.Click += click;
            parent.Controls.Add(button);
        }

        private void AddStat(RoundedPanel parent, string title, string value, int x, int y)
        {
            Label heading = new Label();
            heading.Text = title;
            heading.ForeColor = ChatPalette.Muted;
            heading.Font = new Font("Segoe UI Semibold", 7.8F, FontStyle.Bold);
            heading.Location = new Point(x, y);
            heading.Size = new Size(Scale(310), Scale(18));
            heading.BackColor = Color.Transparent;
            parent.Controls.Add(heading);
            Label reading = new Label();
            reading.Text = value;
            reading.ForeColor = ChatPalette.Text;
            reading.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            reading.Location = new Point(x, y + Scale(20));
            reading.Size = new Size(Scale(320), Scale(24));
            reading.BackColor = Color.Transparent;
            reading.AutoEllipsis = true;
            parent.Controls.Add(reading);
        }

        private CheckedListBox MakeChecklist(int x, int y, int width, int height)
        {
            CheckedListBox list = new CheckedListBox();
            list.CheckOnClick = true;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = Scale(23);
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
                ControlPaint.DrawCheckBox(e.Graphics, new Rectangle(e.Bounds.Left + Scale(5), e.Bounds.Top + Scale(3), Scale(16), Scale(16)), list.GetItemChecked(e.Index) ? ButtonState.Checked : ButtonState.Normal);
                TextRenderer.DrawText(e.Graphics, list.Items[e.Index].ToString(), list.Font, new Rectangle(e.Bounds.Left + Scale(28), e.Bounds.Top, e.Bounds.Width - Scale(32), e.Bounds.Height), ChatPalette.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            return list;
        }

        private ComboBox MakeDarkCombo()
        {
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = Scale(23);
            combo.DropDownHeight = Scale(200);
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

        private static string DisplayScanLocation(string root)
        {
            if (String.IsNullOrEmpty(root)) return "temporary files";
            string driveRoot = Path.GetPathRoot(root);
            if (String.Equals(root, driveRoot, StringComparison.OrdinalIgnoreCase)) return root;
            string name = Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            return String.IsNullOrEmpty(name) ? root : name;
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
