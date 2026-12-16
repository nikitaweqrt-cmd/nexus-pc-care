using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal sealed partial class AssistantForm
    {
        private BackgroundWorker featureWorker;
        private int featureOperationId;
        private BackgroundWorker virusTotalWorker;
        private VirusTotalCancellation virusTotalCancellation;

        private sealed class OperationProgress
        {
            public Label Status;
            public ProgressBar Bar;
            public RoundedButton Cancel;
        }

        private sealed class VirusLookupOutcome
        {
            public string Hash;
            public VirusTotalScanResult Report;
        }

        private sealed class DriveUsage
        {
            public string Root;
            public string Name;
            public string Type;
            public string Format;
            public string Error;
            public long Total;
            public long Free;
        }

        private sealed class HealthSnapshot
        {
            public MonitorSnapshot Monitor;
            public string SystemInfo;
        }

        private sealed class IntegrityOutcome
        {
            public string Path;
            public string Hash;
        }

        private void ShowVirusTotalScanner()
        {
            SetNavigation("chat");
            AddUserText("Open VirusTotal file scanner");
            bool configured = VirusTotalService.HasSavedApiKey;
            AddAssistantCard("VirusTotal file check",
                "Checking a SHA-256 hash sends that fingerprint to VirusTotal. Uploading is always a separate, explicit action; submitted files may be shared through VirusTotal's dataset.",
                Scale(178), delegate(RoundedPanel card)
            {
                Label state = new Label();
                state.Text = configured
                    ? "An API key is stored encrypted for this Windows account."
                    : "Configure an API key to use VirusTotal API v3.";
                state.Font = UiTypography.SmallFont;
                state.ForeColor = configured ? ChatPalette.Success : ChatPalette.Muted;
                state.SetBounds(Scale(18), Scale(82), card.ClientSize.Width - Scale(36), Scale(22));
                state.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                state.BackColor = Color.Transparent;
                card.Controls.Add(state);
                AddCardButton(card, "Configure API key", Scale(18), Scale(118), Scale(150), delegate { ConfigureVirusTotalKey(); }, false);
                AddCardButton(card, "Choose file and check", Scale(180), Scale(118), Scale(170), delegate { BeginVirusTotalLookup(); }, true);
            });
        }

        private void ConfigureVirusTotalKey()
        {
            Form dialog = new Form();
            dialog.Text = "VirusTotal API key";
            dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.ClientSize = new Size(Scale(390), Scale(190));
            dialog.MinimizeBox = false;
            dialog.MaximizeBox = false;
            dialog.ShowInTaskbar = false;
            dialog.BackColor = ChatPalette.Window;
            dialog.ForeColor = ChatPalette.Text;
            dialog.Font = UiTypography.BodyFont;

            Label explanation = new Label();
            explanation.Text = "The key is protected with Windows DPAPI for this user and is never written as plaintext.";
            explanation.ForeColor = ChatPalette.Muted;
            explanation.Font = UiTypography.SmallFont;
            explanation.SetBounds(Scale(18), Scale(16), Scale(352), Scale(38));
            dialog.Controls.Add(explanation);

            TextBox keyInput = new TextBox();
            keyInput.UseSystemPasswordChar = true;
            keyInput.BackColor = ChatPalette.Bubble;
            keyInput.ForeColor = ChatPalette.Text;
            keyInput.BorderStyle = BorderStyle.FixedSingle;
            keyInput.Font = UiTypography.BodyFont;
            keyInput.SetBounds(Scale(18), Scale(62), Scale(352), Scale(27));
            dialog.Controls.Add(keyInput);

            RoundedButton save = new RoundedButton();
            save.Text = "Save key";
            save.Primary = true;
            save.Font = UiTypography.ButtonFont;
            save.SetBounds(Scale(18), Scale(112), Scale(104), Scale(32));
            save.Click += delegate
            {
                try
                {
                    VirusTotalService.SaveApiKey(keyInput.Text);
                    keyInput.Clear();
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                    AddAssistantText("VirusTotal API key saved with Windows DPAPI for this user.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(dialog, "The API key could not be saved: " + ex.Message, "VirusTotal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            dialog.Controls.Add(save);

            RoundedButton remove = new RoundedButton();
            remove.Text = "Remove saved key";
            remove.Font = UiTypography.ButtonFont;
            remove.SetBounds(Scale(132), Scale(112), Scale(132), Scale(32));
            remove.Click += delegate
            {
                if (!VirusTotalService.HasSavedApiKey) return;
                if (MessageBox.Show(dialog, "Remove the locally protected VirusTotal API key?", "Remove API key", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try
                {
                    VirusTotalService.DeleteApiKey();
                    keyInput.Clear();
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                    AddAssistantText("Saved VirusTotal API key removed.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(dialog, "The saved API key could not be removed: " + ex.Message, "VirusTotal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            dialog.Controls.Add(remove);
            RoundedButton cancel = new RoundedButton();
            cancel.Text = "Cancel";
            cancel.Font = UiTypography.ButtonFont;
            cancel.SetBounds(Scale(264), Scale(112), Scale(106), Scale(32));
            cancel.Click += delegate { dialog.Close(); };
            dialog.Controls.Add(cancel);
            dialog.AcceptButton = save;
            dialog.CancelButton = cancel;
            dialog.ShowDialog(this);
            dialog.Dispose();
        }

        private void BeginVirusTotalLookup()
        {
            if (virusTotalWorker != null && virusTotalWorker.IsBusy)
            {
                AddAssistantText("A VirusTotal request is already running. Cancel it or wait for it to finish.");
                return;
            }
            string key;
            try { key = VirusTotalService.LoadApiKey(); }
            catch (Exception ex)
            {
                AddAssistantText("The saved VirusTotal API key could not be decrypted. Replace it in Configure API key. Details: " + ex.Message);
                return;
            }
            if (String.IsNullOrEmpty(key))
            {
                AddAssistantText("Configure a VirusTotal API key first.");
                return;
            }

            string path;
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Choose a file for a VirusTotal hash lookup";
                dialog.Filter = "All files (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                path = dialog.FileName;
            }
            string name = Path.GetFileName(path);
            string confirmation = "Clean will send only the SHA-256 hash of \"" + name + "\" to VirusTotal to look up an existing report. VirusTotal documents that queried indicators may be added to its dataset. The file itself will not be uploaded. Continue?";
            if (MessageBox.Show(this, confirmation, "Confirm VirusTotal hash lookup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            AddUserText("Check the VirusTotal report for " + name);
            int generation = chatGeneration;
            VirusTotalCancellation cancellation = new VirusTotalCancellation();
            BackgroundWorker worker = new BackgroundWorker();
            worker.WorkerSupportsCancellation = true;
            worker.WorkerReportsProgress = true;
            OperationProgress progress = AddOperationProgressCard("Checking VirusTotal report", "Computing SHA-256 and requesting an existing report. No file upload will occur.", delegate
            {
                cancellation.Cancel();
                worker.CancelAsync();
            });
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                try
                {
                    string hash = VirusTotalService.ComputeSha256(path, cancellation, delegate(long read, long total)
                    {
                        int value = total <= 0 ? 20 : (int)(20L * read / total);
                        if (!worker.CancellationPending) worker.ReportProgress(value, "Computing SHA-256");
                    });
                    cancellation.ThrowIfCancellationRequested();
                    worker.ReportProgress(24, "Waiting for the VirusTotal request interval");
                    VirusTotalScanResult report = VirusTotalService.LookupFileReport(hash, key, cancellation);
                    e.Result = new VirusLookupOutcome { Hash = hash, Report = report };
                }
                catch (OperationCanceledException) { e.Cancel = true; }
            };
            worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e)
            {
                if (IsCurrentChat(generation)) UpdateOperationProgress(progress, e.ProgressPercentage, e.UserState as string);
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (Object.ReferenceEquals(virusTotalWorker, worker))
                {
                    virusTotalWorker = null;
                    virusTotalCancellation = null;
                }
                try
                {
                    if (!IsCurrentChat(generation)) return;
                    if (e.Cancelled)
                    {
                        FinishOperationProgress(progress, "VirusTotal lookup cancelled.", false);
                        return;
                    }
                    if (e.Error != null)
                    {
                        FinishOperationProgress(progress, "VirusTotal lookup failed.", false);
                        RecordActivity("VirusTotal lookup", "Request failed");
                        AddAssistantText("VirusTotal lookup failed: " + e.Error.Message);
                        return;
                    }
                    VirusLookupOutcome outcome = (VirusLookupOutcome)e.Result;
                    FinishOperationProgress(progress, outcome.Report == null ? "No existing report was found." : "Report received.", true);
                    RecordActivity("VirusTotal hash lookup", outcome.Report == null ? "No existing report" : "Report found");
                    if (outcome.Report == null) ShowVirusTotalNotFound(path, outcome.Hash);
                    else ShowVirusTotalResult(outcome.Report, false);
                }
                finally { worker.Dispose(); }
            };
            virusTotalWorker = worker;
            virusTotalCancellation = cancellation;
            worker.RunWorkerAsync();
        }

        private void ShowVirusTotalNotFound(string path, string hash)
        {
            AddAssistantCard("No existing VirusTotal report",
                "The hash was not found. Clean has not uploaded the file. Upload only if you have permission to share it.",
                Scale(150), delegate(RoundedPanel card)
            {
                AddCardButton(card, "Upload this file", Scale(18), Scale(92), Scale(132), delegate { BeginVirusTotalUpload(path, hash); }, true);
                AddCardButton(card, "Open VirusTotal", Scale(162), Scale(92), Scale(132), delegate { OpenVirusTotalUrl("https://www.virustotal.com/gui/file/" + Uri.EscapeDataString(hash)); }, false);
            });
        }

        private void BeginVirusTotalUpload(string path, string expectedHash)
        {
            FileInfo file;
            try { file = new FileInfo(path); }
            catch (Exception ex) { AddAssistantText("The selected file could not be checked: " + ex.Message); return; }
            if (!file.Exists) { AddAssistantText("The selected file is no longer available."); return; }
            if (file.Length > 650L * 1024L * 1024L)
            {
                AddAssistantText("VirusTotal's documented upload size limit is 650 MB. This file is larger and was not uploaded.");
                return;
            }
            string sizeText = FormatBytes(file.Length);
            string confirmation = "This will upload the full file (" + sizeText + ") to VirusTotal. Submissions may be shared through VirusTotal's dataset with its community and security partners. Do not upload confidential, personal, or otherwise sensitive files unless you have permission. This upload is explicit and cannot be undone. Continue?";
            if (MessageBox.Show(this, confirmation, "Confirm file upload", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            string key;
            try { key = VirusTotalService.LoadApiKey(); }
            catch (Exception ex) { AddAssistantText("The saved VirusTotal API key could not be decrypted: " + ex.Message); return; }
            if (String.IsNullOrEmpty(key)) { AddAssistantText("Configure a VirusTotal API key first."); return; }
            AddUserText("Upload " + Path.GetFileName(path) + " to VirusTotal");
            int generation = chatGeneration;
            VirusTotalCancellation cancellation = new VirusTotalCancellation();
            BackgroundWorker worker = new BackgroundWorker();
            worker.WorkerSupportsCancellation = true;
            worker.WorkerReportsProgress = true;
            OperationProgress progress = AddOperationProgressCard("Uploading to VirusTotal", "Submitting the selected file and waiting for analysis. You can cancel the request.", delegate
            {
                cancellation.Cancel();
                worker.CancelAsync();
            });
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                try
                {
                    e.Result = VirusTotalService.UploadAndAnalyze(path, expectedHash, key, cancellation,
                        delegate(string text, int value)
                        {
                            if (!worker.CancellationPending) worker.ReportProgress(value, text);
                        });
                }
                catch (OperationCanceledException) { e.Cancel = true; }
            };
            worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e)
            {
                if (IsCurrentChat(generation)) UpdateOperationProgress(progress, e.ProgressPercentage, e.UserState as string);
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (Object.ReferenceEquals(virusTotalWorker, worker))
                {
                    virusTotalWorker = null;
                    virusTotalCancellation = null;
                }
                try
                {
                    if (!IsCurrentChat(generation)) return;
                    if (e.Cancelled)
                    {
                        FinishOperationProgress(progress, "VirusTotal upload or polling cancelled.", false);
                        RecordActivity("VirusTotal upload", "Cancelled by user");
                        return;
                    }
                    if (e.Error != null)
                    {
                        FinishOperationProgress(progress, "VirusTotal operation failed.", false);
                        RecordActivity("VirusTotal upload", "Request failed");
                        AddAssistantText("VirusTotal upload failed: " + e.Error.Message);
                        return;
                    }
                    VirusTotalScanResult result = (VirusTotalScanResult)e.Result;
                    FinishOperationProgress(progress, "Analysis completed.", true);
                    RecordActivity("VirusTotal upload", "Analysis completed");
                    ShowVirusTotalResult(result, true);
                }
                finally { worker.Dispose(); }
            };
            virusTotalWorker = worker;
            virusTotalCancellation = cancellation;
            worker.RunWorkerAsync();
        }

        private void ShowVirusTotalResult(VirusTotalScanResult result, bool uploaded)
        {
            string date = result.ScanDate.HasValue ? result.ScanDate.Value.ToString("yyyy-MM-dd HH:mm") : "date not reported";
            string verdict = result.Malicious + result.Suspicious > 0
                ? "Detections were reported. Review individual engine results and the linked report."
                : "No engines reported a detection in this report. This does not prove that the file is safe.";
            string title = uploaded ? "VirusTotal analysis results" : "VirusTotal report";
            string description = verdict + " Scan time: " + date + ".";
            RoundedPanel card = AddAssistantCard(title, description, Scale(394), delegate(RoundedPanel panel)
            {
                Label totals = new Label();
                totals.Text = "Malicious " + result.Malicious + "  ·  Suspicious " + result.Suspicious
                    + "  ·  Undetected " + result.Undetected + "  ·  Harmless " + result.Harmless
                    + (result.Other > 0 ? "  ·  Other " + result.Other : "");
                totals.Font = UiTypography.SmallFont;
                totals.ForeColor = result.Malicious + result.Suspicious > 0 ? ChatPalette.Warning : ChatPalette.Text;
                totals.SetBounds(Scale(18), Scale(82), panel.ClientSize.Width - Scale(36), Scale(22));
                totals.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                totals.BackColor = Color.Transparent;
                panel.Controls.Add(totals);

                ListView engines = new ListView();
                engines.View = View.Details;
                engines.FullRowSelect = true;
                engines.GridLines = false;
                engines.HideSelection = false;
                engines.MultiSelect = false;
                engines.BackColor = ChatPalette.Bubble;
                engines.ForeColor = ChatPalette.Text;
                engines.Font = UiTypography.SmallFont;
                engines.BorderStyle = BorderStyle.FixedSingle;
                engines.SetBounds(Scale(18), Scale(108), panel.ClientSize.Width - Scale(36), Scale(220));
                engines.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                engines.Columns.Add("Engine", Scale(150));
                engines.Columns.Add("Category", Scale(105));
                engines.Columns.Add("Result", Math.Max(Scale(100), engines.Width - Scale(255)));
                for (int i = 0; i < result.Engines.Count; i++)
                {
                    VirusTotalEngineResult engine = result.Engines[i];
                    ListViewItem row = new ListViewItem(engine.Engine ?? "Unknown engine");
                    row.SubItems.Add(String.IsNullOrEmpty(engine.Category) ? "not reported" : engine.Category);
                    row.SubItems.Add(String.IsNullOrEmpty(engine.Result) ? "No detection reported" : engine.Result);
                    if (String.Equals(engine.Category, "malicious", StringComparison.OrdinalIgnoreCase))
                        row.ForeColor = ChatPalette.Error;
                    else if (String.Equals(engine.Category, "suspicious", StringComparison.OrdinalIgnoreCase))
                        row.ForeColor = ChatPalette.Warning;
                    engines.Items.Add(row);
                }
                panel.Controls.Add(engines);
                AddCardButton(panel, "Open full report", Scale(18), Scale(340), Scale(144), delegate { OpenVirusTotalUrl(result.ReportUrl); }, true);
            });
            if (result.Malicious + result.Suspicious > 0)
                UiAnimation.PulseBorder(card, ChatPalette.Warning, 700);
            else
                UiAnimation.PulseBorder(card, ChatPalette.Success, 700);
        }

        private void OpenVirusTotalUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) { AddAssistantText("The VirusTotal report could not be opened: " + ex.Message); }
        }

        private void CancelVirusTotalOperation()
        {
            if (virusTotalCancellation != null) virusTotalCancellation.Cancel();
            if (virusTotalWorker != null && virusTotalWorker.IsBusy) virusTotalWorker.CancelAsync();
        }

        private OperationProgress AddOperationProgressCard(string title, string description, Action cancel)
        {
            OperationProgress state = new OperationProgress();
            RoundedPanel card = AddAssistantCard(title, description, Scale(158), delegate(RoundedPanel panel)
            {
                state.Status = new Label();
                state.Status.Text = "Starting…";
                state.Status.Font = UiTypography.SmallFont;
                state.Status.ForeColor = ChatPalette.Muted;
                state.Status.SetBounds(Scale(18), Scale(82), panel.ClientSize.Width - Scale(36), Scale(20));
                state.Status.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                state.Status.BackColor = Color.Transparent;
                panel.Controls.Add(state.Status);
                state.Bar = new ProgressBar();
                state.Bar.Minimum = 0;
                state.Bar.Maximum = 100;
                state.Bar.Value = 0;
                state.Bar.Style = ProgressBarStyle.Continuous;
                state.Bar.SetBounds(Scale(18), Scale(108), panel.ClientSize.Width - Scale(150), Scale(18));
                state.Bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                panel.Controls.Add(state.Bar);
                state.Cancel = AddCardButton(panel, "Cancel", panel.ClientSize.Width - Scale(112), Scale(101), Scale(94), delegate
                {
                    if (cancel != null) cancel();
                }, false);
                state.Cancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            });
            return state;
        }

        private static void UpdateOperationProgress(OperationProgress state, int percent, string message)
        {
            if (state == null || state.Status == null || state.Status.IsDisposed) return;
            if (!String.IsNullOrEmpty(message)) state.Status.Text = message;
            if (state.Bar != null && !state.Bar.IsDisposed)
                state.Bar.Value = Math.Max(state.Bar.Minimum, Math.Min(state.Bar.Maximum, percent));
        }

        private static void FinishOperationProgress(OperationProgress state, string message, bool success)
        {
            if (state == null) return;
            if (state.Status != null && !state.Status.IsDisposed)
            {
                state.Status.Text = message;
                state.Status.ForeColor = success ? ChatPalette.Success : ChatPalette.Warning;
            }
            if (state.Bar != null && !state.Bar.IsDisposed && success) state.Bar.Value = 100;
            if (state.Cancel != null && !state.Cancel.IsDisposed) state.Cancel.Visible = false;
        }

        private void ShowStorageAnalyzer()
        {
            SetNavigation("monitor");
            AddUserText("Show storage analyzer");
            AddAssistantText("Reading ready local volumes…");
            RunFeatureWorker("Storage analysis", delegate(object sender, DoWorkEventArgs e)
            {
                List<DriveUsage> drives = new List<DriveUsage>();
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    DriveUsage item = new DriveUsage();
                    item.Root = drive.Name;
                    item.Name = drive.Name;
                    item.Type = drive.DriveType.ToString();
                    try
                    {
                        if (drive.DriveType == DriveType.Network)
                        {
                            item.Error = "Network volume not queried";
                        }
                        else if (!drive.IsReady)
                        {
                            item.Error = "Volume is not ready";
                        }
                        else
                        {
                            item.Name = String.IsNullOrEmpty(drive.VolumeLabel) ? drive.Name : drive.VolumeLabel + " (" + drive.Name + ")";
                            item.Format = drive.DriveFormat;
                            item.Total = drive.TotalSize;
                            item.Free = drive.AvailableFreeSpace;
                        }
                    }
                    catch (IOException ex) { item.Error = ex.Message; }
                    catch (UnauthorizedAccessException ex) { item.Error = ex.Message; }
                    drives.Add(item);
                }
                e.Result = drives;
            }, null, delegate(object value)
            {
                List<DriveUsage> drives = (List<DriveUsage>)value;
                int rows = Math.Max(1, drives.Count);
                RoundedPanel card = AddAssistantCard("Storage analyzer", "Volume capacity and free-space values reported by Windows. Network volumes are not queried.", Scale(112) + rows * Scale(48), delegate(RoundedPanel panel)
                {
                    if (drives.Count == 0)
                    {
                        AddAssistantText("Windows did not report any volumes.");
                        return;
                    }
                    for (int i = 0; i < drives.Count; i++)
                    {
                        DriveUsage drive = drives[i];
                        int y = Scale(82) + i * Scale(48);
                        Label line = new Label();
                        line.Font = UiTypography.SmallFont;
                        line.ForeColor = ChatPalette.Text;
                        line.AutoEllipsis = true;
                        line.SetBounds(Scale(18), y, panel.ClientSize.Width - Scale(155), Scale(22));
                        line.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                        line.BackColor = Color.Transparent;
                        if (!String.IsNullOrEmpty(drive.Error))
                            line.Text = drive.Name + " · " + drive.Type + " · " + drive.Error;
                        else
                        {
                            double usedPercent = drive.Total <= 0 ? 0 : 100.0 * (drive.Total - drive.Free) / drive.Total;
                            line.Text = drive.Name + " · " + drive.Format + " · " + FormatBytes(drive.Free) + " free of " + FormatBytes(drive.Total) + " (" + usedPercent.ToString("F0") + "% used)";
                        }
                        panel.Controls.Add(line);
                        if (String.IsNullOrEmpty(drive.Error))
                        {
                            string root = drive.Root;
                            AddCardButton(panel, "Review", panel.ClientSize.Width - Scale(124), y - Scale(3), Scale(106), delegate { StartDiskScan(root); }, false);
                        }
                    }
                });
                if (card != null) card.Tag = drives.Count;
                RecordActivity("Storage analyzer", drives.Count + " volumes read");
            });
        }

        private void ShowStartupAnalyzer()
        {
            SetNavigation("settings");
            AddUserText("Analyze startup applications");
            AddAssistantText("Checking current-account startup entries and parseable executable paths…");
            RunFeatureWorker("Startup analysis", delegate(object sender, DoWorkEventArgs e)
            {
                e.Result = SystemAnalyzerService.AnalyzeStartup();
            }, null, delegate(object value)
            {
                StartupAnalysisResult result = (StartupAnalysisResult)value;
                int shown = Math.Min(8, result.Items.Count);
                AddAssistantCard("Smart startup analysis",
                    "These are current-user entries. Target checks are path-existence heuristics, not measured boot-time impact.",
                    Scale(164) + shown * Scale(24), delegate(RoundedPanel panel)
                {
                    Label summary = new Label();
                    summary.Text = "Enabled: " + result.EnabledCount + "  ·  Disabled and saved: " + result.DisabledCount
                        + "  ·  Missing parseable targets: " + result.MissingTargets + "  ·  Not checked: " + result.UncheckedTargets;
                    summary.Font = UiTypography.SmallFont;
                    summary.ForeColor = result.MissingTargets > 0 ? ChatPalette.Warning : ChatPalette.Text;
                    summary.SetBounds(Scale(18), Scale(82), panel.ClientSize.Width - Scale(36), Scale(38));
                    summary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                    summary.BackColor = Color.Transparent;
                    panel.Controls.Add(summary);
                    for (int i = 0; i < shown; i++)
                    {
                        StartupItem item = result.Items[i];
                        Label row = new Label();
                        row.Text = item.Name + " · " + (item.Enabled ? "enabled" : "disabled and saved");
                        if (result.MissingNames.Contains(item.Name)) row.Text += " · target not found";
                        row.Font = UiTypography.SmallFont;
                        row.ForeColor = result.MissingNames.Contains(item.Name) ? ChatPalette.Warning : ChatPalette.Muted;
                        row.AutoEllipsis = true;
                        row.SetBounds(Scale(18), Scale(123) + i * Scale(24), panel.ClientSize.Width - Scale(36), Scale(21));
                        row.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                        row.BackColor = Color.Transparent;
                        panel.Controls.Add(row);
                    }
                    AddCardButton(panel, "Manage startup apps", Scale(18), Scale(124) + shown * Scale(24), Scale(166), delegate { ShowStartup(); }, true);
                });
                RecordActivity("Startup analyzer", result.Items.Count + " entries checked");
            });
        }

        private void ShowProcessAnalyzer()
        {
            SetNavigation("monitor");
            AddUserText("Analyze background processes");
            int generation = chatGeneration;
            int expectedOperation = featureOperationId + 1;
            OperationProgress progress = null;
            progress = AddOperationProgressCard("Background process analysis", "Sampling process CPU time and working-set memory. Names and readings stay on this PC.", delegate
            {
                if (featureOperationId == expectedOperation && featureWorker != null && featureWorker.IsBusy)
                {
                    featureWorker.CancelAsync();
                    FinishOperationProgress(progress, "Cancelling process sample…", false);
                }
            });
            RunFeatureWorker("Background process analysis", delegate(object sender, DoWorkEventArgs e)
            {
                BackgroundWorker worker = (BackgroundWorker)sender;
                try
                {
                    e.Result = SystemAnalyzerService.AnalyzeProcesses(
                        delegate { return worker.CancellationPending; },
                        delegate(int percent) { if (!worker.CancellationPending) worker.ReportProgress(percent, "Sampling actual process usage"); });
                }
                catch (OperationCanceledException) { e.Cancel = true; }
            }, delegate(object sender, ProgressChangedEventArgs e)
            {
                if (IsCurrentChat(generation)) UpdateOperationProgress(progress, e.ProgressPercentage, e.UserState as string);
            }, delegate(object value)
            {
                ProcessAnalysisResult result = (ProcessAnalysisResult)value;
                FinishOperationProgress(progress, "Process sample complete.", true);
                int rows = Math.Max(result.TopCpu.Count, result.TopMemory.Count);
                AddAssistantCard("Background process analyzer",
                    "CPU is sampled over approximately 750 ms; memory is the working set from the second sample. Protected or exited processes may be unavailable.",
                    Scale(150) + Math.Max(1, rows) * Scale(28), delegate(RoundedPanel panel)
                {
                    Label cpuHeader = new Label();
                    cpuHeader.Text = "TOP CPU";
                    cpuHeader.Font = UiTypography.CaptionFont;
                    cpuHeader.ForeColor = ChatPalette.Muted;
                    cpuHeader.SetBounds(Scale(18), Scale(82), Scale(260), Scale(18));
                    cpuHeader.BackColor = Color.Transparent;
                    panel.Controls.Add(cpuHeader);
                    Label memoryHeader = new Label();
                    memoryHeader.Text = "TOP MEMORY";
                    memoryHeader.Font = UiTypography.CaptionFont;
                    memoryHeader.ForeColor = ChatPalette.Muted;
                    memoryHeader.SetBounds(Scale(340), Scale(82), Scale(260), Scale(18));
                    memoryHeader.BackColor = Color.Transparent;
                    panel.Controls.Add(memoryHeader);
                    for (int i = 0; i < rows; i++)
                    {
                        if (i < result.TopCpu.Count)
                        {
                            ProcessUsage process = result.TopCpu[i];
                            AddProcessLine(panel, process, Scale(18), Scale(105) + i * Scale(28), true);
                        }
                        if (i < result.TopMemory.Count)
                        {
                            ProcessUsage process = result.TopMemory[i];
                            AddProcessLine(panel, process, Scale(340), Scale(105) + i * Scale(28), false);
                        }
                    }
                    if (result.TopCpu.Count == 0 && result.TopMemory.Count == 0)
                    {
                        Label empty = new Label();
                        empty.Text = "No process readings were available in both samples.";
                        empty.ForeColor = ChatPalette.Muted;
                        empty.Font = UiTypography.SmallFont;
                        empty.SetBounds(Scale(18), Scale(108), panel.ClientSize.Width - Scale(36), Scale(24));
                        panel.Controls.Add(empty);
                    }
                    Label note = new Label();
                    note.Text = "Processes unavailable to Windows: " + result.UnreadableProcesses;
                    note.ForeColor = ChatPalette.Muted;
                    note.Font = UiTypography.CaptionFont;
                    note.SetBounds(Scale(18), panel.Height - Scale(28), panel.ClientSize.Width - Scale(36), Scale(18));
                    note.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
                    note.BackColor = Color.Transparent;
                    panel.Controls.Add(note);
                });
                RecordActivity("Background process analyzer", result.TopCpu.Count + " CPU and memory readings");
            });
        }

        private void AddProcessLine(RoundedPanel panel, ProcessUsage process, int x, int y, bool showCpu)
        {
            Label row = new Label();
            row.Text = showCpu
                ? process.Name + " (" + process.Id + ") · " + process.CpuPercent.ToString("F1") + "%"
                : process.Name + " (" + process.Id + ") · " + FormatBytes(process.WorkingSetBytes);
            row.Font = UiTypography.SmallFont;
            row.ForeColor = ChatPalette.Text;
            row.AutoEllipsis = true;
            row.SetBounds(x, y, Scale(285), Scale(23));
            row.BackColor = Color.Transparent;
            panel.Controls.Add(row);
        }

        private void ShowHealthSummary()
        {
            SetNavigation("monitor");
            AddUserText("Show PC health summary");
            AddAssistantText("Collecting a local CPU, memory, storage, and Windows snapshot…");
            RunFeatureWorker("PC health summary", delegate(object sender, DoWorkEventArgs e)
            {
                HealthSnapshot data = new HealthSnapshot();
                using (MonitorService monitor = new MonitorService())
                {
                    monitor.ReadSnapshot();
                    System.Threading.Thread.Sleep(500);
                    data.Monitor = monitor.ReadSnapshot();
                }
                data.SystemInfo = SystemReport.Build();
                e.Result = data;
            }, null, delegate(object value)
            {
                HealthSnapshot data = (HealthSnapshot)value;
                MonitorSnapshot m = data.Monitor;
                List<string> observations = new List<string>();
                if (m.CpuAvailable && m.CpuPercent >= 90) observations.Add("CPU usage was at least 90% in this snapshot.");
                if (m.MemoryTotalGb > 0 && m.MemoryPercent >= 90) observations.Add("Memory use was at least 90% in this snapshot.");
                if (m.DriveTotalGb > 0 && m.DrivePercent >= 90) observations.Add("The system drive was at least 90% full.");
                string summary = observations.Count == 0
                    ? "No high-use thresholds were reached in this snapshot; this is not a diagnosis of overall PC health."
                    : String.Join(" ", observations.ToArray()) + " This snapshot is not a diagnosis.";
                AddAssistantCard("PC health summary", summary, Scale(230), delegate(RoundedPanel panel)
                {
                    AddHealthMetric(panel, "CPU", m.CpuAvailable ? m.CpuPercent.ToString("F0") + "%" : "Unavailable", Scale(18), Scale(84));
                    AddHealthMetric(panel, "MEMORY", m.MemoryTotalGb > 0 ? m.MemoryPercent.ToString("F0") + "% · " + m.MemoryUsedGb.ToString("F1") + " / " + m.MemoryTotalGb.ToString("F1") + " GB" : "Unavailable", Scale(300), Scale(84));
                    AddHealthMetric(panel, "SYSTEM DRIVE", m.DriveTotalGb > 0 ? m.DrivePercent.ToString("F0") + "% full · " + m.DriveUsedGb.ToString("F0") + " / " + m.DriveTotalGb.ToString("F0") + " GB" : "Unavailable", Scale(18), Scale(137));
                    AddHealthMetric(panel, "DISK ACTIVITY", m.DiskCounterAvailable ? FormatBytes((long)m.DiskBytesPerSecond) + "/s" : "Unavailable", Scale(300), Scale(137));
                    Label windows = new Label();
                    windows.Text = data.SystemInfo.Split('\n')[0];
                    windows.Font = UiTypography.CaptionFont;
                    windows.ForeColor = ChatPalette.Muted;
                    windows.AutoEllipsis = true;
                    windows.SetBounds(Scale(18), Scale(192), panel.ClientSize.Width - Scale(36), Scale(20));
                    windows.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                    windows.BackColor = Color.Transparent;
                    panel.Controls.Add(windows);
                });
                RecordActivity("PC health summary", "Local metrics collected");
            });
        }

        private void AddHealthMetric(RoundedPanel panel, string title, string value, int x, int y)
        {
            Label heading = new Label();
            heading.Text = title;
            heading.Font = UiTypography.CaptionFont;
            heading.ForeColor = ChatPalette.Muted;
            heading.SetBounds(x, y, Scale(260), Scale(18));
            heading.BackColor = Color.Transparent;
            panel.Controls.Add(heading);
            Label reading = new Label();
            reading.Text = value;
            reading.Font = UiTypography.SmallFont;
            reading.ForeColor = ChatPalette.Text;
            reading.AutoEllipsis = true;
            reading.SetBounds(x, y + Scale(20), Scale(270), Scale(22));
            reading.BackColor = Color.Transparent;
            panel.Controls.Add(reading);
        }

        private void ShowHardwareDashboard()
        {
            SetNavigation("monitor");
            AddUserText("Show hardware dashboard");
            AddAssistantText("Reading hardware and Windows properties reported by WMI…");
            RunFeatureWorker("Hardware dashboard", delegate(object sender, DoWorkEventArgs e)
            {
                e.Result = SystemReport.BuildHardware();
            }, null, delegate(object value)
            {
                string report = (string)value;
                string[] lines = report.Split('\n');
                AddAssistantCard("Hardware dashboard", "Hardware and Windows properties reported by this device. Unavailable fields are shown as such.", Scale(94) + lines.Length * Scale(25), delegate(RoundedPanel panel)
                {
                    for (int i = 0; i < lines.Length; i++)
                    {
                        Label line = new Label();
                        line.Text = lines[i];
                        line.Font = UiTypography.SmallFont;
                        line.ForeColor = ChatPalette.Text;
                        line.AutoEllipsis = true;
                        line.SetBounds(Scale(18), Scale(82) + i * Scale(25), panel.ClientSize.Width - Scale(36), Scale(22));
                        line.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                        line.BackColor = Color.Transparent;
                        panel.Controls.Add(line);
                    }
                });
                RecordActivity("Hardware dashboard", "Windows hardware fields read");
            });
        }

        private void ShowFileIntegrityChecker()
        {
            string path;
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Choose a file for a local SHA-256 integrity check";
                dialog.Filter = "All files (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                path = dialog.FileName;
            }
            AddUserText("Check file integrity: " + Path.GetFileName(path));
            int generation = chatGeneration;
            int expectedOperation = featureOperationId + 1;
            VirusTotalCancellation cancellation = new VirusTotalCancellation();
            OperationProgress progress = null;
            progress = AddOperationProgressCard("File integrity check", "Reading the selected file locally to compute SHA-256. No network request or upload is made.", delegate
            {
                cancellation.Cancel();
                if (featureOperationId == expectedOperation && featureWorker != null && featureWorker.IsBusy)
                {
                    featureWorker.CancelAsync();
                    FinishOperationProgress(progress, "Cancelling local hash calculation…", false);
                }
            });
            RunFeatureWorker("File integrity check", delegate(object sender, DoWorkEventArgs e)
            {
                BackgroundWorker worker = (BackgroundWorker)sender;
                try
                {
                    IntegrityOutcome outcome = new IntegrityOutcome();
                    outcome.Path = path;
                    outcome.Hash = VirusTotalService.ComputeSha256(path, cancellation, delegate(long read, long total)
                    {
                        int percent = total <= 0 ? 100 : (int)(100L * read / total);
                        if (!worker.CancellationPending) worker.ReportProgress(percent, "Computing SHA-256");
                    });
                    e.Result = outcome;
                }
                catch (OperationCanceledException) { e.Cancel = true; }
            }, delegate(object sender, ProgressChangedEventArgs e)
            {
                if (IsCurrentChat(generation)) UpdateOperationProgress(progress, e.ProgressPercentage, e.UserState as string);
            }, delegate(object value)
            {
                IntegrityOutcome outcome = (IntegrityOutcome)value;
                FinishOperationProgress(progress, "SHA-256 computed locally.", true);
                ShowIntegrityResult(outcome);
                RecordActivity("File integrity checker", "SHA-256 computed");
            });
        }

        private void ShowIntegrityResult(IntegrityOutcome outcome)
        {
            AddAssistantCard("File integrity check", "SHA-256 is a fingerprint; verification requires a trusted expected hash from the publisher or source.",
                Scale(194), delegate(RoundedPanel panel)
            {
                Label file = new Label();
                file.Text = Path.GetFileName(outcome.Path);
                file.Font = UiTypography.SmallFont;
                file.ForeColor = ChatPalette.Muted;
                file.AutoEllipsis = true;
                file.SetBounds(Scale(18), Scale(82), panel.ClientSize.Width - Scale(36), Scale(20));
                file.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                file.BackColor = Color.Transparent;
                panel.Controls.Add(file);

                TextBox actual = new TextBox();
                actual.ReadOnly = true;
                actual.Text = outcome.Hash;
                actual.Font = UiTypography.CaptionFont;
                actual.BackColor = ChatPalette.Bubble;
                actual.ForeColor = ChatPalette.Text;
                actual.BorderStyle = BorderStyle.FixedSingle;
                actual.SetBounds(Scale(18), Scale(106), panel.ClientSize.Width - Scale(36), Scale(25));
                actual.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                panel.Controls.Add(actual);

                TextBox expected = new TextBox();
                expected.Text = "";
                expected.Font = UiTypography.CaptionFont;
                expected.BackColor = ChatPalette.Bubble;
                expected.ForeColor = ChatPalette.Text;
                expected.BorderStyle = BorderStyle.FixedSingle;
                expected.SetBounds(Scale(18), Scale(139), panel.ClientSize.Width - Scale(168), Scale(25));
                expected.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                expected.AccessibleName = "Expected SHA-256";
                panel.Controls.Add(expected);
                Label status = new Label();
                status.Text = "Enter a trusted expected SHA-256, then compare.";
                status.Font = UiTypography.CaptionFont;
                status.ForeColor = ChatPalette.Muted;
                status.SetBounds(Scale(18), Scale(169), panel.ClientSize.Width - Scale(36), Scale(18));
                status.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                status.BackColor = Color.Transparent;
                panel.Controls.Add(status);
                AddCardButton(panel, "Compare", panel.ClientSize.Width - Scale(138), Scale(137), Scale(120), delegate
                {
                    string comparison = (expected.Text ?? "").Trim();
                    if (!Regex.IsMatch(comparison, "^[0-9a-fA-F]{64}$"))
                    {
                        status.ForeColor = ChatPalette.Warning;
                        status.Text = "Enter exactly 64 hexadecimal characters.";
                        return;
                    }
                    bool match = String.Equals(comparison, outcome.Hash, StringComparison.OrdinalIgnoreCase);
                    status.ForeColor = match ? ChatPalette.Success : ChatPalette.Error;
                    status.Text = match ? "Hashes match." : "Hashes do not match.";
                    UiAnimation.PulseBorder((RoundedPanel)panel, match ? ChatPalette.Success : ChatPalette.Error, 600);
                }, true);
            });
        }

        private void ShowActivityHistory()
        {
            SetNavigation("chat");
            AddUserText("Show local activity history");
            try
            {
                string[] entries = ActivityHistory.ReadRecent(100);
                if (entries.Length == 0)
                {
                    AddAssistantText("No local activity has been recorded yet.");
                    return;
                }
                AddAssistantCard("Local activity history",
                    "Recent tool actions only. File contents, file paths, API keys, and chat messages are not saved here.",
                    Scale(370), delegate(RoundedPanel panel)
                {
                    TextBox history = new TextBox();
                    history.Multiline = true;
                    history.ReadOnly = true;
                    history.WordWrap = false;
                    history.ScrollBars = ScrollBars.Vertical;
                    history.BorderStyle = BorderStyle.FixedSingle;
                    history.BackColor = ChatPalette.Bubble;
                    history.ForeColor = ChatPalette.Text;
                    history.Font = UiTypography.SmallFont;
                    StringBuilder text = new StringBuilder();
                    for (int i = 0; i < entries.Length; i++)
                        text.AppendLine(entries[i].Replace("\t", "  ·  "));
                    history.Text = text.ToString();
                    history.SetBounds(Scale(18), Scale(82), panel.ClientSize.Width - Scale(36), Scale(266));
                    history.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                    panel.Controls.Add(history);
                });
            }
            catch (Exception ex) { AddAssistantText("Local activity history could not be read: " + ex.Message); }
        }

        private void RunFeatureWorker(string operation, DoWorkEventHandler work, ProgressChangedEventHandler progress, Action<object> completed)
        {
            if (featureWorker != null && featureWorker.IsBusy) featureWorker.CancelAsync();
            int generation = chatGeneration;
            int operationId = ++featureOperationId;
            BackgroundWorker worker = new BackgroundWorker();
            worker.WorkerSupportsCancellation = true;
            worker.WorkerReportsProgress = progress != null;
            worker.DoWork += work;
            if (progress != null) worker.ProgressChanged += progress;
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                if (Object.ReferenceEquals(featureWorker, worker)) featureWorker = null;
                try
                {
                    if (operationId != featureOperationId || !IsCurrentChat(generation)) return;
                    if (e.Cancelled)
                    {
                        AddAssistantText(operation + " was cancelled.");
                        return;
                    }
                    if (e.Error != null)
                    {
                        RecordActivity(operation, "Failed");
                        AddAssistantText(operation + " could not finish: " + e.Error.Message);
                        return;
                    }
                    completed(e.Result);
                }
                finally { worker.Dispose(); }
            };
            featureWorker = worker;
            worker.RunWorkerAsync();
        }

        private void CancelAdvancedWork()
        {
            featureOperationId++;
            if (featureWorker != null && featureWorker.IsBusy) featureWorker.CancelAsync();
            CancelVirusTotalOperation();
        }

        private void RecordActivity(string action, string outcome)
        {
            try { ActivityHistory.Record(action, outcome); }
            catch (Exception ex) { AddAssistantText("Local activity history could not be saved: " + ex.Message); }
        }
    }
}
