using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed partial class AssistantForm
    {
        private sealed class WindowsSettingsReadResult
        {
            public List<PowerPlan> Plans;
            public string ActivePlan;
        }

        private void ShowWorkSetup()
        {
            SetNavigation("settings");
            AddUserText("Work setup");
            AddAssistantCard("Work setup", "One click puts your PC in focus mode. Turn it off when you're done and everything goes back to how it was.", Scale(400), delegate(RoundedPanel card)
            {
                workDotLabel = new Label();
                workDotLabel.Text = "●";
                workDotLabel.Font = UiTypography.EmphasisFont;
                workDotLabel.ForeColor = ChatPalette.Muted;
                workDotLabel.BackColor = Color.Transparent;
                workDotLabel.Location = new Point(card.Width - Scale(132), Scale(16));
                workDotLabel.Size = new Size(Scale(16), Scale(22));
                workDotLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                card.Controls.Add(workDotLabel);

                workStatusLabel = new Label();
                workStatusLabel.Text = "Status: OFF";
                workStatusLabel.ForeColor = ChatPalette.Text;
                workStatusLabel.Font = UiTypography.EmphasisFont;
                workStatusLabel.BackColor = Color.Transparent;
                workStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
                workStatusLabel.Location = new Point(card.Width - Scale(116), Scale(16));
                workStatusLabel.Size = new Size(Scale(96), Scale(22));
                workStatusLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                card.Controls.Add(workStatusLabel);

                workToggleButton = new RoundedButton();
                workToggleButton.Text = "Turn on work mode";
                workToggleButton.Size = new Size(Scale(210), Scale(36));
                workToggleButton.Location = new Point(Scale(18), Scale(96));
                workToggleButton.Primary = true;
                workToggleButton.UseCyan = true;
                workToggleButton.CornerRadius = 1;
                workToggleButton.Click += delegate { ToggleWorkSetup(); };
                card.Controls.Add(workToggleButton);

                Label changes = new Label();
                changes.Text = "What it changes:";
                changes.ForeColor = ChatPalette.Text;
                changes.Font = UiTypography.EmphasisFont;
                changes.BackColor = Color.Transparent;
                changes.Location = new Point(Scale(18), Scale(148));
                changes.Size = new Size(Scale(280), Scale(20));
                card.Controls.Add(changes);

                AddWorkLine(card, "Power: High performance", Scale(174));
                AddWorkLine(card, "Display: Screen won't sleep", Scale(198));
                AddWorkLine(card, "Background apps: lower priority", Scale(222));
                AddWorkLine(card, "Notification sounds: off", Scale(246));

                workHintLabel = new Label();
                workHintLabel.Text = "Nothing is changed until you press the button.";
                workHintLabel.ForeColor = ChatPalette.Muted;
                workHintLabel.Font = UiTypography.SmallFont;
                workHintLabel.BackColor = Color.Transparent;
                workHintLabel.Location = new Point(Scale(18), Scale(278));
                workHintLabel.Size = new Size(card.Width - Scale(36), Scale(20));
                card.Controls.Add(workHintLabel);

                workTimeLabel = new Label();
                workTimeLabel.Text = "";
                workTimeLabel.ForeColor = ChatPalette.Text;
                workTimeLabel.Font = UiTypography.SmallFont;
                workTimeLabel.BackColor = Color.Transparent;
                workTimeLabel.Location = new Point(Scale(18), Scale(278));
                workTimeLabel.Size = new Size(card.Width - Scale(36), Scale(20));
                workTimeLabel.Visible = false;
                card.Controls.Add(workTimeLabel);

                Label focusNote = new Label();
                focusNote.Text = "Focus Assist stays in your hands. Turn it on from Windows notifications if you also want banners hidden.";
                focusNote.ForeColor = ChatPalette.Muted;
                focusNote.Font = UiTypography.SmallFont;
                focusNote.BackColor = Color.Transparent;
                focusNote.Location = new Point(Scale(18), Scale(310));
                focusNote.Size = new Size(card.Width - Scale(36), Scale(36));
                card.Controls.Add(focusNote);
                UpdateWorkCard();
            });
        }

        private void AddWorkLine(RoundedPanel card, string text, int y)
        {
            Label line = new Label();
            line.Text = "✓  " + text;
            line.ForeColor = Theme.Good;
            line.Font = UiTypography.SecondaryFont;
            line.BackColor = Color.Transparent;
            line.Location = new Point(Scale(18), y);
            line.Size = new Size(card.Width - Scale(36), Scale(22));
            card.Controls.Add(line);
        }

        private void ToggleWorkSetup()
        {
            if (workBusy) return;
            workBusy = true;
            if (workToggleButton != null && !workToggleButton.IsDisposed) workToggleButton.Enabled = false;
            bool turnOn = !workSetup.IsOn;
            int generation = chatGeneration;
            if (!turnOn) workSetup.EndKeepAwake();
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                e.Result = turnOn ? workSetup.ApplyOn() : workSetup.ApplyOff();
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                workBusy = false;
                if (IsDisposed) return;
                if (!IsCurrentChat(generation)) { UpdateWorkCard(); return; }
                if (e.Error != null)
                {
                    if (turnOn) workSetup.EndKeepAwake();
                    AddAssistantText("Work mode could not be changed: " + e.Error.Message);
                }
                else
                {
                    if (turnOn && workSetup.IsOn) workSetup.BeginKeepAwake();
                    string message = e.Result as string;
                    if (!String.IsNullOrEmpty(message)) AddAssistantText(message);
                    else if (workSetup.IsOn) AddAssistantText("Work mode is on. Your PC stays awake and background apps run at a lower priority.");
                    else AddAssistantText("Work mode is off. Previous power, display, sound, and app priorities are restored.");
                }
                UpdateWorkCard();
            };
            worker.RunWorkerAsync();
        }

        private void UpdateWorkCard()
        {
            if (workToggleButton == null || workToggleButton.IsDisposed) return;
            bool on = workSetup.IsOn;
            workToggleButton.Enabled = !workBusy;
            workToggleButton.Text = on ? "Turn off work mode" : "Turn on work mode";
            if (workStatusLabel != null && !workStatusLabel.IsDisposed)
                workStatusLabel.Text = on ? "Status: ON" : "Status: OFF";
            if (workDotLabel != null && !workDotLabel.IsDisposed)
                workDotLabel.ForeColor = on ? Theme.Good : ChatPalette.Muted;
            if (workTimeLabel != null && !workTimeLabel.IsDisposed)
            {
                workTimeLabel.Visible = on;
                workTimeLabel.Text = on ? "Turned on at: " + workSetup.TurnedOnAt.ToString("HH:mm") : "";
            }
            if (workHintLabel != null && !workHintLabel.IsDisposed)
                workHintLabel.Visible = !on;
        }

        private void ShowMonitor()
        {
            SetNavigation("monitor");
            AddUserText("Show my PC usage");
            int generation = chatGeneration;
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                using (MonitorService reader = new MonitorService())
                {
                    reader.ReadSnapshot();
                    System.Threading.Thread.Sleep(500);
                    e.Result = reader.ReadSnapshot();
                }
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (!IsCurrentChat(generation)) return;
                if (e.Error != null) { AddAssistantText("Windows could not read the current system usage: " + e.Error.Message); return; }
                ShowMonitorSnapshot((MonitorSnapshot)e.Result);
            };
            worker.RunWorkerAsync();
        }

        private void ShowMonitorSnapshot(MonitorSnapshot snapshot)
        {
            AddAssistantCard("Current PC usage", "A live snapshot from Windows on this device.", Scale(264), delegate(RoundedPanel card)
            {
                Label[][] stats = new Label[][]
                {
                    AddStat(card, "CPU", snapshot.CpuAvailable ? snapshot.CpuPercent.ToString("F0") + "%" : "Unavailable", "cpu", 0, Scale(88), 0),
                    AddStat(card, "MEMORY", snapshot.MemoryTotalGb > 0 ? snapshot.MemoryPercent.ToString("F0") + "%  ·  " + snapshot.MemoryUsedGb.ToString("F1") + " / " + snapshot.MemoryTotalGb.ToString("F1") + " GB" : "Unavailable", "ram", 0, Scale(88), 0),
                    AddStat(card, "SYSTEM DRIVE", snapshot.DriveTotalGb > 0 ? snapshot.DrivePercent.ToString("F0") + "% full  ·  " + snapshot.DriveUsedGb.ToString("F0") + " / " + snapshot.DriveTotalGb.ToString("F0") + " GB" : "Unavailable", "storage", 0, Scale(139), 0),
                    AddStat(card, "DISK ACTIVITY", snapshot.DiskCounterAvailable ? FormatBytes((long)snapshot.DiskBytesPerSecond) + "/s" : "Unavailable", "performance", 0, Scale(139), 0)
                };
                Action layoutStats = delegate
                {
                    int margin = Scale(18);
                    int gap = Scale(24);
                    int columnWidth = Math.Max(Scale(100), (card.ClientSize.Width - margin * 2 - gap) / 2);
                    for (int i = 0; i < stats.Length; i++)
                    {
                        int x = margin + (i % 2) * (columnWidth + gap);
                        stats[i][0].Location = new Point(x + Scale(20), stats[i][0].Top);
                        stats[i][0].Width = Math.Max(Scale(70), columnWidth - Scale(20));
                        stats[i][1].Location = new Point(x, stats[i][1].Top);
                        stats[i][1].Width = columnWidth;
                    }
                };
                card.SizeChanged += delegate { layoutStats(); };
                layoutStats();
                string busy = String.Join("  ·  ", snapshot.TopProcesses.Take(3).Select(delegate(ProcessMetric p) { return p.Name + " " + p.CpuPercent.ToString("F1") + "%"; }).ToArray());
                Label processes = new Label();
                processes.Text = "Busy now: " + (String.IsNullOrEmpty(busy) ? "No process data" : busy);
                processes.ForeColor = ChatPalette.Muted;
                processes.Font = UiTypography.SmallFont;
                processes.Location = new Point(Scale(40), Scale(194));
                processes.Size = new Size(card.Width - Scale(58), Scale(22));
                processes.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                processes.BackColor = Color.Transparent;
                card.Controls.Add(processes);
                PixelIconView processIcon = new PixelIconView();
                processIcon.IconName = "stats";
                processIcon.Location = new Point(Scale(18), Scale(196));
                processIcon.Size = new Size(Scale(16), Scale(16));
                processIcon.ForeColor = ChatPalette.Accent;
                card.Controls.Add(processIcon);
                AddCardButton(card, "Refresh", Scale(18), Scale(216), Scale(100), delegate { ShowMonitor(); }, false);
                AddCardButton(card, "Task Manager", Scale(130), Scale(216), Scale(155), delegate { StartExternal("taskmgr.exe", ""); }, false);
            });
        }

        private void ShowPerformanceTips()
        {
            AddUserText("Performance tips");
            AddAssistantCard("Improve PC performance", "Check current resource use, review apps that start with Windows, or use Work setup for a temporary focus profile. Nothing is changed until you choose an action.", Scale(154), delegate(RoundedPanel card)
            {
                AddCardButton(card, "Check PC usage", Scale(18), Scale(96), Scale(145), delegate { ShowMonitor(); }, true);
                AddCardButton(card, "Review startup apps", Scale(174), Scale(96), Scale(165), delegate { ShowStartup(); }, false);
                AddCardButton(card, "Work setup", Scale(350), Scale(96), Scale(130), delegate { ShowWorkSetup(); }, false);
            });
        }

        private void ShowWindowsTools()
        {
            SetNavigation("settings");
            AddUserText("Show Windows appearance and power settings");
            int generation = chatGeneration;
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                WindowsSettingsReadResult result = new WindowsSettingsReadResult();
                result.Plans = WindowsActions.GetPowerPlans();
                result.ActivePlan = WindowsActions.GetActivePowerPlanGuid();
                e.Result = result;
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (!IsCurrentChat(generation)) return;
                if (e.Error != null) { AddAssistantText("Windows power settings could not be read: " + e.Error.Message); return; }
                WindowsSettingsReadResult result = (WindowsSettingsReadResult)e.Result;
                List<PowerPlan> plans = result.Plans;
                AddAssistantCard("Windows appearance and power", "These controls affect your Windows account or selected existing power plan. You can restore the previous appearance and power plan.", Scale(276), delegate(RoundedPanel card)
                {
                    RoundedButton[] appearanceButtons = new RoundedButton[]
                    {
                        AddCardButton(card, "Clean Dark", 0, 0, 0, delegate { ApplyAppearance(true, false); }, true),
                        AddCardButton(card, "Clean Light", 0, 0, 0, delegate { ApplyAppearance(false, true); }, false),
                        AddCardButton(card, "Restore appearance", 0, 0, 0, delegate { RestoreAppearance(); }, false),
                        AddCardButton(card, "Personalization", 0, 0, 0, delegate { OpenSettings("ms-settings:personalization"); }, false),
                        AddCardButton(card, "Storage settings", 0, 0, 0, delegate { OpenSettings("ms-settings:storage"); }, false),
                        AddCardButton(card, "Installed apps", 0, 0, 0, delegate { OpenSettings("ms-settings:appsfeatures"); }, false)
                    };
                    Label planLabel = new Label();
                    planLabel.Text = "POWER PLAN";
                    planLabel.ForeColor = ChatPalette.Muted;
                    planLabel.Font = UiTypography.CaptionFont;
                    planLabel.Location = new Point(Scale(18), Scale(192));
                    planLabel.Size = new Size(Scale(130), Scale(18));
                    planLabel.BackColor = Color.Transparent;
                    card.Controls.Add(planLabel);
                    ComboBox combo = MakeDarkCombo();
                    combo.Location = new Point(Scale(18), Scale(213));
                    combo.Size = new Size(Scale(270), Scale(32));
                    foreach (PowerPlan plan in plans) combo.Items.Add(plan);
                    string active = result.ActivePlan;
                    for (int i = 0; i < combo.Items.Count; i++) if (String.Equals(((PowerPlan)combo.Items[i]).Guid, active, StringComparison.OrdinalIgnoreCase)) combo.SelectedIndex = i;
                    card.Controls.Add(combo);
                    RoundedButton applyPlan = AddCardButton(card, "Apply plan", Scale(302), Scale(211), Scale(115), delegate { ApplyPowerPlan(combo); }, true);
                    RoundedButton restorePlan = AddCardButton(card, "Restore plan", Scale(426), Scale(211), Scale(130), delegate { RestorePowerPlan(); }, false);
                    Action layoutAppearance = delegate
                    {
                        int margin = Scale(18);
                        int gap = Scale(10);
                        int columns = card.ClientSize.Width >= Scale(560) ? 3 : 2;
                        int rows = (appearanceButtons.Length + columns - 1) / columns;
                        int buttonWidth = (card.ClientSize.Width - margin * 2 - gap * (columns - 1)) / columns;
                        int buttonHeight = Scale(29);
                        int rowGap = Scale(8);
                        for (int i = 0; i < appearanceButtons.Length; i++)
                        {
                            int x = margin + (i % columns) * (buttonWidth + gap);
                            int y = Scale(91) + (i / columns) * (buttonHeight + rowGap);
                            appearanceButtons[i].SetBounds(x, y, buttonWidth, buttonHeight);
                        }

                        int planY = Scale(91) + rows * (buttonHeight + rowGap) + Scale(7);
                        planLabel.Location = new Point(margin, planY);
                        int controlY = planY + Scale(21);
                        int comboWidth = Math.Min(Scale(270), card.ClientSize.Width - margin * 2 - Scale(265));
                        combo.SetBounds(margin, controlY, Math.Max(Scale(120), comboWidth), Scale(32));
                        int applyX = combo.Right + Scale(10);
                        applyPlan.SetBounds(applyX, controlY, Scale(115), Scale(29));
                        restorePlan.SetBounds(applyPlan.Right + Scale(10), controlY, Scale(130), Scale(29));
                    };
                    card.SizeChanged += delegate { layoutAppearance(); };
                    layoutAppearance();
                });
            };
            worker.RunWorkerAsync();
        }

        private void ApplyAppearance(bool dark, bool transparency)
        {
            string preset = dark ? "Clean Dark" : "Clean Light";
            if (MessageBox.Show(this, "Apply " + preset + " to your Windows account? Your current appearance will be saved for Restore.", "Apply Windows appearance", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.ApplyAppearance(dark, transparency, out error)) AddAssistantText(preset + " applied. Windows may take a moment to update every area.");
            else AddAssistantText("The appearance could not be changed: " + error);
        }

        private void RestoreAppearance()
        {
            if (MessageBox.Show(this, "Restore the appearance saved before the first Clean preset?", "Restore appearance", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.RestoreAppearance(out error)) AddAssistantText("Previous Windows appearance restored.");
            else AddAssistantText(error);
        }

        private void ApplyPowerPlan(ComboBox combo)
        {
            PowerPlan plan = combo.SelectedItem as PowerPlan;
            if (plan == null) { AddAssistantText("Choose an existing Windows power plan first."); return; }
            if (MessageBox.Show(this, "Switch to \u201c" + plan.Name + "\u201d? High performance can use more battery and create more heat. Your current plan will be saved.", "Change power plan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.SetPowerPlan(plan.Guid, out error)) AddAssistantText("Power plan changed to " + plan.Name + ". Use Restore plan to undo.");
            else AddAssistantText("The power plan was not changed: " + error);
        }

        private void RestorePowerPlan()
        {
            if (MessageBox.Show(this, "Restore the power plan saved before the last Clean change?", "Restore power plan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string error;
            if (WindowsActions.RestorePowerPlan(out error)) AddAssistantText("Previous power plan restored.");
            else AddAssistantText(error);
        }

        private void ShowDrivers()
        {
            AddUserText("Check my graphics drivers");
            int generation = chatGeneration;
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                e.Result = DriverService.ScanGraphicsDevices();
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (!IsCurrentChat(generation)) return;
                if (e.Error != null) { AddAssistantText("Windows could not read graphics driver details: " + e.Error.Message); return; }
                GraphicsScanResult scan = (GraphicsScanResult)e.Result;
                bool nvidia = scan.Devices.Any(delegate(GraphicsDriver d) { return d.DeviceName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 || d.Manufacturer.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0; });
                int height = Scale(178) + Math.Min(3, scan.Devices.Count) * Scale(35);
                AddAssistantCard("Graphics driver check", "Current details from Windows. Clean does not call a driver outdated based only on its date.", height, delegate(RoundedPanel card)
                {
                    if (scan.Devices.Count == 0)
                    {
                        Label empty = new Label();
                        empty.Text = String.IsNullOrEmpty(scan.Warning) ? "Windows did not report a graphics device." : scan.Warning;
                        empty.ForeColor = ChatPalette.Muted;
                        empty.Location = new Point(Scale(18), Scale(85));
                        empty.Size = new Size(card.Width - Scale(36), Scale(30));
                        empty.BackColor = Color.Transparent;
                        card.Controls.Add(empty);
                    }
                    for (int i = 0; i < Math.Min(3, scan.Devices.Count); i++)
                    {
                        GraphicsDriver driver = scan.Devices[i];
                        Label row = new Label();
                        string date = driver.DriverDate.HasValue ? driver.DriverDate.Value.ToString("yyyy-MM-dd") : "date not reported";
                        row.Text = driver.DeviceName + " · v" + (String.IsNullOrEmpty(driver.Version) ? "version unavailable" : driver.Version) + " · " + date + (driver.ProblemCode == 0 ? " · no Windows device warning" : " · Windows warning " + driver.ProblemCode);
                        row.ForeColor = driver.ProblemCode == 0 ? ChatPalette.Text : ChatPalette.Warning;
                        row.Font = UiTypography.SmallFont;
                        row.Location = new Point(Scale(18), Scale(83) + i * Scale(34));
                        row.Size = new Size(card.Width - Scale(36), Scale(29));
                        row.AutoEllipsis = true;
                        row.BackColor = Color.Transparent;
                        card.Controls.Add(row);
                    }
                    int y = Scale(83) + Math.Min(3, scan.Devices.Count) * Scale(34);
                    AddCardButton(card, nvidia ? (DriverService.FindNvidiaApp() == null ? "Get NVIDIA App" : "Open NVIDIA App") : "NVIDIA GPU not found", Scale(18), y, Scale(175), delegate { OpenNvidiaApp(nvidia); }, nvidia, nvidia);
                    AddCardButton(card, "Windows driver updates", Scale(205), y, Scale(185), delegate { OpenSettings("ms-settings:windowsupdate-optionalupdates"); }, true);
                });
                AddAssistantText("For an NVIDIA GPU, open NVIDIA App \u2192 Drivers to check the compatible Game Ready or Studio offer and review its notes before installing. Clean does not download or install driver packages itself.");
            };
            worker.RunWorkerAsync();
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
            AddAssistantCard("Meet Niko", "Niko watches disk and memory, pops a warning when things get tight, and accepts file/folder drag-and-drop to show sizes.", Scale(130), delegate(RoundedPanel card)
            {
                AddCardButton(card, "Show Niko", Scale(18), Scale(76), Scale(110), delegate { ShowPet(); }, true);
                AddCardButton(card, "Ask for a tip", Scale(138), Scale(76), Scale(125), delegate { ShowPet(); if (companion != null) companion.ShowTip(); }, false);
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
    }
}
