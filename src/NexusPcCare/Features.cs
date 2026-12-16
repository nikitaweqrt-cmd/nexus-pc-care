using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed partial class AssistantForm
    {
        private void BeginDuplicateScan()
        {
            if (diskWorker != null && diskWorker.IsBusy) { AddAssistantText("A scan is already running. Cancel it or wait for it to finish."); return; }
            string root;
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Choose a folder to check for duplicate files of 1 MB or more. Files are read to compare them; nothing is changed.";
                dialog.ShowNewFolderButton = false;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                root = dialog.SelectedPath;
            }
            AddUserText("Find duplicates in " + root);
            int generation = chatGeneration;
            BackgroundWorker worker = new BackgroundWorker();
            worker.WorkerSupportsCancellation = true;
            AddAssistantCard("Looking for duplicates", "Comparing file contents on this PC. Large folders take a while.", Scale(126), delegate(RoundedPanel card)
            {
                AddCardButton(card, "Cancel", Scale(18), Scale(80), Scale(100), delegate { if (worker.IsBusy) worker.CancelAsync(); }, false);
            });
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                // passes cancellation token so inner hashing loop can be cancelled
                int skipped;
                List<List<FileRecord>> groups = DuplicateFinder.Find(root, delegate { return worker.CancellationPending; }, out skipped);
                if (worker.CancellationPending) e.Cancel = true;
                else e.Result = new DuplicateScanOutcome(groups, skipped);
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (diskWorker == worker) diskWorker = null;
                if (!IsCurrentChat(generation)) return;
                if (e.Cancelled) { AddAssistantText("Duplicate check cancelled."); return; }
                if (e.Error != null) { AddAssistantText("The duplicate check could not finish: " + e.Error.Message); return; }
                DuplicateScanOutcome result = (DuplicateScanOutcome)e.Result;
                ShowDuplicates(result.Groups, result.SkippedCount);
            };
            diskWorker = worker;
            worker.RunWorkerAsync();
        }

        private void ShowDuplicates(List<List<FileRecord>> groups, int skippedCount)
        {
            if (groups.Count == 0)
            {
                AddAssistantText("No duplicate files of 1 MB or more were found in the files I could read."
                    + (skippedCount > 0 ? " " + skippedCount + " file(s) or folder(s) could not be checked." : ""));
                return;
            }
            long extra = groups.Sum(delegate(List<FileRecord> g) { return g[0].SizeBytes * (g.Count - 1); });
            int count = Math.Min(8, groups.Count);
            string description = "Showing the biggest. Check each copy yourself; some apps need their own."
                + (skippedCount > 0 ? " " + skippedCount + " file(s) or folder(s) could not be checked." : "");
            AddAssistantCard(groups.Count + " sets of duplicates · " + FormatBytes(extra) + " in extra copies", description, Scale(96) + count * Scale(36), delegate(RoundedPanel card)
            {
                for (int i = 0; i < count; i++)
                {
                    List<FileRecord> group = groups[i];
                    Label name = new Label();
                    name.Text = group.Count + " × " + Path.GetFileName(group[0].Path) + "  ·  " + FormatBytes(group[0].SizeBytes);
                    name.SetBounds(Scale(18), Scale(86) + i * Scale(36), card.Width - Scale(250), Scale(24));
                    name.AutoEllipsis = true;
                    name.BackColor = Color.Transparent;
                    card.Controls.Add(name);
                    AddCardButton(card, "Copy 1", card.Width - Scale(218), Scale(80) + i * Scale(36), Scale(95), delegate { ShowInExplorer(group[0].Path); }, false);
                    AddCardButton(card, "Copy 2", card.Width - Scale(115), Scale(80) + i * Scale(36), Scale(95), delegate { ShowInExplorer(group[1].Path); }, false);
                }
            });
        }

        private void ShowSystemInfo()
        {
            AddUserText("Show my system info");
            int generation = chatGeneration;
            // SystemReport.Build() calls WMI; run on a background thread to avoid blocking the UI
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                e.Result = SystemReport.Build();
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (!IsCurrentChat(generation)) return;
                if (e.Error != null) { AddAssistantText("System info could not be read: " + e.Error.Message); return; }
                string info = (string)e.Result;
                int lines = info.Split('\n').Length;
                AddAssistantCard("System info", "What Windows reports about this PC.", Scale(130) + lines * Scale(20), delegate(RoundedPanel card)
                {
                    Label text = new Label();
                    text.Text = info;
                    text.SetBounds(Scale(18), Scale(76), card.Width - Scale(36), lines * Scale(20));
                    text.BackColor = Color.Transparent;
                    card.Controls.Add(text);
                    AddCardButton(card, "Copy", Scale(18), Scale(84) + lines * Scale(20), Scale(100), delegate { try { Clipboard.SetText(info); AddAssistantText("Copied."); } catch (Exception ex) { AddAssistantText("Could not copy: " + ex.Message); } }, true);
                });
            };
            worker.RunWorkerAsync();
        }

        private void SaveHealthReport()
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.FileName = "Clean report " + DateTime.Now.ToString("yyyy-MM-dd") + ".txt";
                dialog.Filter = "Text file|*.txt";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string path = dialog.FileName;
                int generation = chatGeneration;
                // SystemReport.Build() uses WMI; run on background thread
                BackgroundWorker worker = new BackgroundWorker();
                worker.DoWork += delegate(object sender, DoWorkEventArgs e)
                {
                    MonitorSnapshot snapshot;
                    using (MonitorService reportMonitor = new MonitorService())
                        snapshot = reportMonitor.ReadSnapshot();
                    StringBuilder report = new StringBuilder("Clean PC report, " + DateTime.Now + "\r\n\r\n");
                    report.AppendLine(SystemReport.Build().Replace("\n", "\r\n"));
                    report.AppendLine("Memory in use: " + (snapshot.MemoryTotalGb > 0 ? snapshot.MemoryPercent.ToString("F0") + "%" : "not reported"));
                    report.AppendLine("System drive full: " + (snapshot.DriveTotalGb > 0 ? snapshot.DrivePercent.ToString("F0") + "%" : "not reported"));
                    File.WriteAllText(path, report.ToString(), Encoding.UTF8);
                };
                worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
                {
                    if (!IsCurrentChat(generation)) return;
                    if (e.Error != null) { AddAssistantText("The report could not be saved: " + e.Error.Message); return; }
                    AddAssistantText("Report saved to " + path);
                };
                worker.RunWorkerAsync();
            }
        }
    }

    internal static class DuplicateFinder
    {
        public static List<List<FileRecord>> Find(string root, Func<bool> cancelled, out int skippedCount)
        {
            skippedCount = 0;
            Dictionary<long, List<FileRecord>> bySize = new Dictionary<long, List<FileRecord>>();
            Stack<string> pending = new Stack<string>();
            pending.Push(root);
            while (pending.Count > 0 && !cancelled())
            {
                string folder = pending.Pop();
                try
                {
                    foreach (string dir in Directory.GetDirectories(folder))
                    {
                        try
                        {
                            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0) pending.Push(dir);
                        }
                        catch { skippedCount++; }
                    }
                    foreach (string file in Directory.GetFiles(folder))
                    {
                        try
                        {
                            FileInfo f = new FileInfo(file);
                            if (f.Length < 1024 * 1024) continue;
                            if (!bySize.ContainsKey(f.Length)) bySize[f.Length] = new List<FileRecord>();
                            FileRecord r = new FileRecord();
                            r.Path = f.FullName; r.SizeBytes = f.Length; r.Modified = f.LastWriteTime;
                            bySize[f.Length].Add(r);
                        }
                        catch { skippedCount++; }
                    }
                }
                catch { skippedCount++; }
            }
            List<List<FileRecord>> result = new List<List<FileRecord>>();
            foreach (List<FileRecord> same in bySize.Values.Where(delegate(List<FileRecord> l) { return l.Count > 1; }))
            {
                Dictionary<string, List<FileRecord>> byHash = new Dictionary<string, List<FileRecord>>();
                foreach (FileRecord r in same)
                {
                    if (cancelled()) return result;
                    try
                    {
                        using (SHA256 sha = SHA256.Create())
                        using (FileStream stream = File.OpenRead(r.Path))
                        {
                            string key = Convert.ToBase64String(sha.ComputeHash(stream));
                            if (!byHash.ContainsKey(key)) byHash[key] = new List<FileRecord>();
                            byHash[key].Add(r);
                        }
                    }
                    catch { skippedCount++; }
                }
                result.AddRange(byHash.Values.Where(delegate(List<FileRecord> l) { return l.Count > 1; }));
            }
            return result.OrderByDescending(delegate(List<FileRecord> g) { return g[0].SizeBytes * (g.Count - 1); }).ToList();
        }
    }

    internal sealed class DuplicateScanOutcome
    {
        public List<List<FileRecord>> Groups;
        public int SkippedCount;

        public DuplicateScanOutcome(List<List<FileRecord>> groups, int skippedCount)
        {
            Groups = groups;
            SkippedCount = skippedCount;
        }
    }

    internal static class SystemReport
    {
        public static string Build()
        {
            List<string> lines = new List<string>();
            lines.Add("Windows: " + Query("Win32_OperatingSystem", "Caption"));
            lines.Add("Processor: " + Query("Win32_Processor", "Name"));
            lines.Add("Graphics: " + Query("Win32_VideoController", "Name"));
            double bytes;
            if (Double.TryParse(Query("Win32_ComputerSystem", "TotalPhysicalMemory"), out bytes))
                lines.Add("Memory: " + (bytes / 1073741824.0).ToString("F1") + " GB");
            try
            {
                TimeSpan up = DateTime.Now - ManagementDateTimeConverter.ToDateTime(Query("Win32_OperatingSystem", "LastBootUpTime"));
                lines.Add("Running for: " + (int)up.TotalDays + " days " + up.Hours + " hours");
            }
            catch { lines.Add("Running for: not reported"); }
            float battery = SystemInformation.PowerStatus.BatteryLifePercent;
            if (battery >= 0 && battery <= 1) lines.Add("Battery: " + (battery * 100).ToString("F0") + "%");
            return String.Join("\n", lines.ToArray());
        }

        public static string BuildHardware()
        {
            List<string> lines = new List<string>();
            string manufacturer = Query("Win32_ComputerSystem", "Manufacturer");
            string model = Query("Win32_ComputerSystem", "Model");
            lines.Add("PC model: " + manufacturer + " " + model);
            lines.Add("Processor: " + Query("Win32_Processor", "Name"));
            lines.Add("Processor cores: " + Query("Win32_Processor", "NumberOfCores"));
            lines.Add("Graphics: " + Query("Win32_VideoController", "Name"));
            double bytes;
            if (Double.TryParse(Query("Win32_ComputerSystem", "TotalPhysicalMemory"), out bytes))
                lines.Add("Installed memory: " + (bytes / 1073741824.0).ToString("F1") + " GB");
            else
                lines.Add("Installed memory: not reported");
            lines.Add("Motherboard: " + Query("Win32_BaseBoard", "Manufacturer") + " " + Query("Win32_BaseBoard", "Product"));
            lines.Add("BIOS version: " + Query("Win32_BIOS", "SMBIOSBIOSVersion"));
            lines.Add("Windows: " + Query("Win32_OperatingSystem", "Caption"));
            return String.Join("\n", lines.ToArray());
        }

        private static string Query(string table, string field)
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT " + field + " FROM " + table))
                using (ManagementObjectCollection rows = searcher.Get())
                    return String.Join(", ", rows.Cast<ManagementObject>().Select(delegate(ManagementObject o) { return Convert.ToString(o[field]).Trim(); }).ToArray());
            }
            catch { return "not reported"; }
        }
    }
}
