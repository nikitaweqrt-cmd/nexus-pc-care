using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed partial class AssistantForm
    {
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
                dialog.Description = "Choose a drive or folder for a read-only scan. Selecting a drive root gives a broader review and may take longer. Clean reads file names, sizes and dates only, plus your temporary files; nothing is deleted during a scan.";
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
            int generation = chatGeneration;
            bool wholeDrive = !String.IsNullOrEmpty(root) && String.Equals(Path.GetPathRoot(root), root, StringComparison.OrdinalIgnoreCase);
            string scanDescription = root == null
                ? "Looking for temporary files older than seven days and checking the Recycle Bin."
                : wholeDrive
                    ? "Scanning " + root + " for large files. A whole-drive scan can take longer; cancel any time. File contents are never opened."
                    : "Looking for large files in " + root + ". File contents are never opened."
                        + " Old temporary files and the Recycle Bin are checked separately.";
            ProgressBar activity = null;
            RoundedPanel progressCard = AddAssistantCard("Checking your disk", scanDescription, Scale(112), delegate(RoundedPanel card)
            {
                progressMessage = new Label();
                progressMessage.Text = "Scan started…";
                progressMessage.ForeColor = ChatPalette.Muted;
                progressMessage.Location = new Point(Scale(18), Scale(78));
                progressMessage.Size = new Size(Scale(520), Scale(20));
                progressMessage.BackColor = Color.Transparent;
                card.Controls.Add(progressMessage);
                cancelScanButton = new RoundedButton();
                cancelScanButton.Text = "Cancel";
                cancelScanButton.Size = new Size(Scale(100), Scale(34));
                cancelScanButton.Location = new Point(card.Width - Scale(122), Scale(67));
                cancelScanButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                cancelScanButton.Click += delegate { if (diskWorker != null && diskWorker.IsBusy) diskWorker.CancelAsync(); };
                card.Controls.Add(cancelScanButton);
                if (UiAnimation.IsEnabled())
                {
                    activity = new ProgressBar();
                    activity.AccessibleName = "Disk scan in progress";
                    activity.Style = ProgressBarStyle.Marquee;
                    activity.MarqueeAnimationSpeed = 40;
                    activity.SetBounds(Scale(18), Scale(102), card.Width - Scale(36), Scale(4));
                    activity.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                    card.Controls.Add(activity);
                }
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
                if (generation != chatGeneration || IsDisposed) return;
                if (progressMessage != null && !progressMessage.IsDisposed) progressMessage.Text = "Scanned " + e.ProgressPercentage.ToString("N0") + " files…";
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (activity != null && !activity.IsDisposed) activity.Dispose();
                if (diskWorker == worker) diskWorker = null;
                if (generation != chatGeneration || IsDisposed) return;
                if (cancelScanButton != null && !cancelScanButton.IsDisposed)
                {
                    cancelScanButton.Enabled = false;
                    cancelScanButton.Visible = false;
                }
                if (progressMessage != null && !progressMessage.IsDisposed) progressMessage.Text = "Scan finished.";
                if (e.Cancelled) { AddAssistantText("Scan cancelled. No files were changed."); return; }
                if (e.Error != null) { AddAssistantText("The scan could not finish: " + e.Error.Message + ". No files were changed."); return; }
                ShowDiskRecommendations((ScanOutcome)e.Result);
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
                "Recycle Bin: " + (result.Recycle == null ? "unavailable" : result.Recycle.Items.ToString("N0") + " items · " + FormatBytes(result.Recycle.Bytes)) + "\n" +
                "Unreadable locations: " + ((result.Temp == null ? 0 : result.Temp.SkippedCount) + (result.Large == null ? 0 : result.Large.SkippedCount)).ToString("N0");
            string guidance = result.Temp.FileCount == 0 && largeCount == 0 && (result.Recycle == null || result.Recycle.Items == 0)
                ? "I found no cleanup candidates in these checks."
                : "Suggestions are based on age and size only. Large files may be important, so inspect them before removing anything.";

            AddAssistantCard("Disk review · " + DisplayScanLocation(result.Root), guidance, Scale(264), delegate(RoundedPanel card)
            {
                Label summaryLabel = new Label();
                summaryLabel.Text = summary;
                summaryLabel.Font = UiTypography.SecondaryFont;
                summaryLabel.ForeColor = ChatPalette.Text;
                summaryLabel.Location = new Point(Scale(18), Scale(84));
                summaryLabel.Size = new Size(card.ClientSize.Width - Scale(36), Scale(62));
                summaryLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                summaryLabel.BackColor = Color.Transparent;
                card.Controls.Add(summaryLabel);

                RoundedButton[] actions = new RoundedButton[]
                {
                    AddCardButton(card, "Review old temp files", 0, 0, 0, delegate { ReviewTempFiles(result.Temp, result.Cutoff); }, result.Temp.FileCount > 0),
                    AddCardButton(card, "Show largest files", 0, 0, 0, delegate { ShowLargeFiles(result); }, largeCount > 0),
                    AddCardButton(card, "Empty Recycle Bin…", 0, 0, 0, delegate { EmptyRecycleBin(result.Recycle); }, result.Recycle != null && result.Recycle.Items > 0),
                    AddCardButton(card, "Scan another folder", 0, 0, 0, delegate { BeginFolderAnalysis(); }, true)
                };
                Action layoutActions = delegate
                {
                    int margin = Scale(18);
                    int gap = Scale(10);
                    int buttonWidth = (card.ClientSize.Width - margin * 2 - gap) / 2;
                    int buttonHeight = Scale(29);
                    int rowGap = Scale(8);
                    for (int i = 0; i < actions.Length; i++)
                    {
                        int x = margin + (i % 2) * (buttonWidth + gap);
                        int y = Scale(174) + (i / 2) * (buttonHeight + rowGap);
                        actions[i].SetBounds(x, y, buttonWidth, buttonHeight);
                    }
                };
                card.SizeChanged += delegate { layoutActions(); };
                layoutActions();
            });

            if (result.Temp.FileCount > 0) AddAssistantText("You can review temporary files older than seven days. Changed or newer files will be skipped if you later choose to remove them.");
            if (largeCount > 0) AddAssistantText("I found large files in the folder you selected. Size does not tell me whether a file is safe to delete; open the location and decide yourself.");
        }

        private void ReviewTempFiles(FileScanResult result, DateTime cutoff)
        {
            if (result == null || result.Files.Count == 0) { AddAssistantText("There are no listed temporary files to review. Scan again to refresh this result."); return; }
            int rows = Math.Min(12, result.Files.Count);
            int height = Scale(210) + rows * Scale(24);
            AddAssistantCard("Review old temporary files", "Select only files you recognize as disposable. Clean rechecks each file before removal.", height, delegate(RoundedPanel card)
            {
                CheckedListBox list = MakeChecklist(Scale(18), Scale(83), card.Width - Scale(36), rows * Scale(24) + 2);
                list.IntegralHeight = false;
                for (int i = 0; i < Math.Min(200, result.Files.Count); i++) list.Items.Add(new TempChoice(result.Files[i]));
                card.Controls.Add(list);
                int buttonY = Scale(92) + rows * Scale(24);
                AddCardButton(card, "Select all", Scale(18), buttonY, Scale(110), delegate { for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, true); }, true);
                AddCardButton(card, "Remove selected", Scale(138), buttonY, Scale(150), delegate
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
                AddCardButton(card, "Scan again", Scale(300), buttonY, Scale(115), delegate { BeginTempAnalysis(); }, true);
            });
        }

        private void ShowLargeFiles(ScanOutcome result)
        {
            if (result == null || result.Large == null || result.Large.Files.Count == 0) { AddAssistantText("No large files were found in the selected folder."); return; }
            int count = Math.Min(7, result.Large.Files.Count);
            AddAssistantCard("Largest files · " + DisplayScanLocation(result.Root), "These files are only candidates for review. Clean does not delete large files.", Scale(115) + count * Scale(36), delegate(RoundedPanel card)
            {
                for (int i = 0; i < count; i++)
                {
                    FileRecord file = result.Large.Files[i];
                    Label name = new Label();
                    name.Text = Path.GetFileName(file.Path) + "  ·  " + FormatBytes(file.SizeBytes);
                    name.Location = new Point(Scale(18), Scale(82) + i * Scale(36));
                    name.Size = new Size(card.Width - Scale(182), Scale(26));
                    name.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                    name.ForeColor = ChatPalette.Text;
                    name.Font = UiTypography.SmallFont;
                    name.BackColor = Color.Transparent;
                    name.AutoEllipsis = true;
                    name.Tag = file.Path;
                    card.Controls.Add(name);
                    RoundedButton show = new RoundedButton();
                    show.Text = "Show in Explorer";
                    show.Size = new Size(Scale(128), Scale(28));
                    show.Location = new Point(card.Width - Scale(148), Scale(80) + i * Scale(36));
                    show.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                    show.Font = UiTypography.CaptionFont;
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
    }
}
