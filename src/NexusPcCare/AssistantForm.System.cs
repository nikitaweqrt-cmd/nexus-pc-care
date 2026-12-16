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
        private void ShowMonitor()
        {
            AddUserText("Show my PC usage");
            MonitorSnapshot snapshot;
            try { snapshot = monitor.ReadSnapshot(); }
            catch (Exception ex) { AddAssistantText("Windows could not read the current system usage: " + ex.Message); return; }
            AddAssistantCard("Current PC usage", "A live snapshot from Windows on this device.", Scale(264), delegate(RoundedPanel card)
            {
                AddStat(card, "CPU", snapshot.CpuAvailable ? snapshot.CpuPercent.ToString("F0") + "%" : "Unavailable", Scale(18), Scale(88));
                AddStat(card, "MEMORY", snapshot.MemoryTotalGb > 0 ? snapshot.MemoryPercent.ToString("F0") + "%  ·  " + snapshot.MemoryUsedGb.ToString("F1") + " / " + snapshot.MemoryTotalGb.ToString("F1") + " GB" : "Unavailable", Scale(360), Scale(88));
                AddStat(card, "SYSTEM DRIVE", snapshot.DriveTotalGb > 0 ? snapshot.DrivePercent.ToString("F0") + "% full  ·  " + snapshot.DriveUsedGb.ToString("F0") + " / " + snapshot.DriveTotalGb.ToString("F0") + " GB" : "Unavailable", Scale(18), Scale(139));
                AddStat(card, "DISK ACTIVITY", snapshot.DiskCounterAvailable ? FormatBytes((long)snapshot.DiskBytesPerSecond) + "/s" : "Unavailable", Scale(360), Scale(139));
                string busy = String.Join("  ·  ", snapshot.TopProcesses.Take(3).Select(delegate(ProcessMetric p) { return p.Name + " " + p.CpuPercent.ToString("F1") + "%"; }).ToArray());
                Label processes = new Label();
                processes.Text = "Busy now: " + (String.IsNullOrEmpty(busy) ? "No process data" : busy);
                processes.ForeColor = ChatPalette.Muted;
                processes.Font = new Font("Segoe UI", 8.4F);
                processes.Location = new Point(Scale(18), Scale(194));
                processes.Size = new Size(card.Width - Scale(36), Scale(22));
                processes.BackColor = Color.Transparent;
                card.Controls.Add(processes);
                AddCardButton(card, "Refresh", Scale(18), Scale(216), Scale(100), delegate { ShowMonitor(); }, false);
                AddCardButton(card, "Open Task Manager", Scale(130), Scale(216), Scale(155), delegate { StartExternal("taskmgr.exe", ""); }, false);
            });
        }

        private void ShowWindowsTools()
        {
            AddUserText("Show Windows appearance and power settings");
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                try { e.Result = WindowsActions.GetPowerPlans(); }
                catch { e.Result = new List<PowerPlan>(); }
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (IsDisposed) return;
                List<PowerPlan> plans = (List<PowerPlan>)(e.Error == null ? e.Result : new List<PowerPlan>());
                AddAssistantCard("Windows appearance and power", "These controls affect your Windows account or selected existing power plan. You can restore the previous appearance and power plan.", Scale(276), delegate(RoundedPanel card)
                {
                    AddCardButton(card, "Nexus Dark", Scale(18), Scale(91), Scale(122), delegate { ApplyAppearance(true, false); }, true);
                    AddCardButton(card, "Clean Light", Scale(150), Scale(91), Scale(122), delegate { ApplyAppearance(false, true); }, false);
                    AddCardButton(card, "Restore appearance", Scale(282), Scale(91), Scale(160), delegate { RestoreAppearance(); }, false);
                    AddCardButton(card, "Personalization", Scale(452), Scale(91), Scale(138), delegate { OpenSettings("ms-settings:personalization"); }, false);
                    AddCardButton(card, "Storage settings", Scale(18), Scale(137), Scale(138), delegate { OpenSettings("ms-settings:storage"); }, false);
                    AddCardButton(card, "Installed apps", Scale(166), Scale(137), Scale(128), delegate { OpenSettings("ms-settings:appsfeatures"); }, false);
                    Label planLabel = new Label();
                    planLabel.Text = "POWER PLAN";
                    planLabel.ForeColor = ChatPalette.Muted;
                    planLabel.Font = new Font("Segoe UI Semibold", 7.8F, FontStyle.Bold);
                    planLabel.Location = new Point(Scale(18), Scale(192));
                    planLabel.Size = new Size(Scale(130), Scale(18));
                    planLabel.BackColor = Color.Transparent;
                    card.Controls.Add(planLabel);
                    ComboBox combo = MakeDarkCombo();
                    combo.Location = new Point(Scale(18), Scale(213));
                    combo.Size = new Size(Scale(270), Scale(32));
                    foreach (PowerPlan plan in plans) combo.Items.Add(plan);
                    string active = WindowsActions.GetActivePowerPlanGuid();
                    for (int i = 0; i < combo.Items.Count; i++) if (String.Equals(((PowerPlan)combo.Items[i]).Guid, active, StringComparison.OrdinalIgnoreCase)) combo.SelectedIndex = i;
                    card.Controls.Add(combo);
                    AddCardButton(card, "Apply plan", Scale(302), Scale(211), Scale(115), delegate { ApplyPowerPlan(combo); }, true);
                    AddCardButton(card, "Restore plan", Scale(426), Scale(211), Scale(130), delegate { RestorePowerPlan(); }, false);
                });
            };
            worker.RunWorkerAsync();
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
            if (MessageBox.Show(this, "Switch to \u201c" + plan.Name + "\u201d? High performance can use more battery and create more heat. Your current plan will be saved.", "Change power plan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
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

        private void ShowDrivers()
        {
            AddUserText("Check my graphics drivers");
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                e.Result = DriverService.ScanGraphicsDevices();
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (IsDisposed) return;
                if (e.Error != null) { AddAssistantText("Windows could not read graphics driver details: " + e.Error.Message); return; }
                GraphicsScanResult scan = (GraphicsScanResult)e.Result;
                bool nvidia = scan.Devices.Any(delegate(GraphicsDriver d) { return d.DeviceName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 || d.Manufacturer.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0; });
                int height = Scale(178) + Math.Min(3, scan.Devices.Count) * Scale(35);
                AddAssistantCard("Graphics driver check", "Current details from Windows. Nexus does not call a driver outdated based only on its date.", height, delegate(RoundedPanel card)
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
                        row.ForeColor = driver.ProblemCode == 0 ? ChatPalette.Text : Color.FromArgb(236, 177, 99);
                        row.Font = new Font("Segoe UI", 8.2F);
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
                AddAssistantText("For an NVIDIA GPU, open NVIDIA App \u2192 Drivers to check the compatible Game Ready or Studio offer and review its notes before installing. Nexus does not download or install driver packages itself.");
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
            AddAssistantCard("Meet Niko", "Niko is a small animated robot. Drag him around, click for a local PC tip, or right-click to hide him or reopen Nexus.", Scale(150), delegate(RoundedPanel card)
            {
                PictureBox picture = new PictureBox();
                picture.Image = PetArtwork.LoadOpenFrame();
                picture.SizeMode = PictureBoxSizeMode.Zoom;
                picture.Location = new Point(Scale(18), Scale(76));
                picture.Size = new Size(Scale(68), Scale(68));
                picture.BackColor = Color.Transparent;
                card.Controls.Add(picture);
                AddCardButton(card, "Show Niko", Scale(105), Scale(91), Scale(110), delegate { ShowPet(); }, true);
                AddCardButton(card, "Ask for a tip", Scale(225), Scale(91), Scale(125), delegate { ShowPet(); companion.ShowTip(); }, false);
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
