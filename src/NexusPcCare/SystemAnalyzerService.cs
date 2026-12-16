using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace NexusPcCare
{
    internal sealed class ProcessUsage
    {
        public int Id;
        public string Name;
        public double CpuPercent;
        public long WorkingSetBytes;
    }

    internal sealed class ProcessAnalysisResult
    {
        public readonly List<ProcessUsage> TopCpu = new List<ProcessUsage>();
        public readonly List<ProcessUsage> TopMemory = new List<ProcessUsage>();
        public int UnreadableProcesses;
    }

    internal sealed class StartupAnalysisResult
    {
        public List<StartupItem> Items = new List<StartupItem>();
        public int EnabledCount;
        public int DisabledCount;
        public int MissingTargets;
        public int UncheckedTargets;
        public readonly List<string> MissingNames = new List<string>();
    }

    internal static class SystemAnalyzerService
    {
        private sealed class ProcessSample
        {
            public int Id;
            public string Name;
            public double CpuMilliseconds;
            public long WorkingSetBytes;
        }

        public static ProcessAnalysisResult AnalyzeProcesses(Func<bool> cancelled, Action<int> progress)
        {
            DateTime started = DateTime.UtcNow;
            int unreadable = 0;
            Dictionary<int, ProcessSample> before = CaptureProcesses(ref unreadable, cancelled);
            for (int elapsed = 0; elapsed < 750; elapsed += 75)
            {
                if (cancelled != null && cancelled()) throw new OperationCanceledException();
                Thread.Sleep(75);
                if (progress != null) progress(Math.Min(40, elapsed * 40 / 750));
            }
            Dictionary<int, ProcessSample> after = CaptureProcesses(ref unreadable, cancelled);
            double elapsedMs = Math.Max(1, (DateTime.UtcNow - started).TotalMilliseconds);
            int processorCount = Math.Max(1, Environment.ProcessorCount);
            ProcessAnalysisResult result = new ProcessAnalysisResult();
            result.UnreadableProcesses = unreadable;

            foreach (ProcessSample current in after.Values)
            {
                ProcessSample previous;
                if (!before.TryGetValue(current.Id, out previous)) continue;
                double cpu = Math.Max(0, current.CpuMilliseconds - previous.CpuMilliseconds)
                    / elapsedMs / processorCount * 100.0;
                ProcessUsage usage = new ProcessUsage();
                usage.Id = current.Id;
                usage.Name = current.Name;
                usage.CpuPercent = Math.Max(0, Math.Min(100, cpu));
                usage.WorkingSetBytes = current.WorkingSetBytes;
                result.TopCpu.Add(usage);
                result.TopMemory.Add(usage);
            }

            result.TopCpu.Sort(delegate(ProcessUsage a, ProcessUsage b) { return b.CpuPercent.CompareTo(a.CpuPercent); });
            result.TopMemory.Sort(delegate(ProcessUsage a, ProcessUsage b) { return b.WorkingSetBytes.CompareTo(a.WorkingSetBytes); });
            if (result.TopCpu.Count > 6) result.TopCpu.RemoveRange(6, result.TopCpu.Count - 6);
            if (result.TopMemory.Count > 6) result.TopMemory.RemoveRange(6, result.TopMemory.Count - 6);
            if (progress != null) progress(100);
            return result;
        }

        public static StartupAnalysisResult AnalyzeStartup()
        {
            StartupAnalysisResult result = new StartupAnalysisResult();
            result.Items = WindowsActions.GetStartupItems();
            Regex executable = new Regex("^\\s*(?:\"([^\"]+)\"|([^\\s]+))", RegexOptions.Compiled);
            for (int i = 0; i < result.Items.Count; i++)
            {
                StartupItem item = result.Items[i];
                if (!item.Enabled)
                {
                    result.DisabledCount++;
                    continue;
                }
                result.EnabledCount++;
                try
                {
                    string path = item.Source == "Startup folder" ? item.OriginalPath : ExtractExecutable(item.Command, executable);
                    if (String.IsNullOrEmpty(path) || !Path.IsPathRooted(path))
                    {
                        result.UncheckedTargets++;
                        continue;
                    }
                    path = Environment.ExpandEnvironmentVariables(path);
                    if (!File.Exists(path) && !Directory.Exists(path))
                    {
                        result.MissingTargets++;
                        result.MissingNames.Add(item.Name);
                    }
                }
                catch (ArgumentException) { result.UncheckedTargets++; }
                catch (NotSupportedException) { result.UncheckedTargets++; }
                catch (PathTooLongException) { result.UncheckedTargets++; }
            }
            return result;
        }

        private static string ExtractExecutable(string command, Regex pattern)
        {
            if (String.IsNullOrWhiteSpace(command)) return null;
            string expanded = Environment.ExpandEnvironmentVariables(command.Trim());
            Match match = pattern.Match(expanded);
            if (!match.Success) return null;
            return match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
        }

        private static Dictionary<int, ProcessSample> CaptureProcesses(ref int unreadable, Func<bool> cancelled)
        {
            Dictionary<int, ProcessSample> result = new Dictionary<int, ProcessSample>();
            Process[] processes = Process.GetProcesses();
            try
            {
                for (int i = 0; i < processes.Length; i++)
                {
                    if (cancelled != null && cancelled()) throw new OperationCanceledException();
                    Process process = processes[i];
                    try
                    {
                        ProcessSample sample = new ProcessSample();
                        sample.Id = process.Id;
                        sample.Name = process.ProcessName;
                        sample.CpuMilliseconds = process.TotalProcessorTime.TotalMilliseconds;
                        sample.WorkingSetBytes = process.WorkingSet64;
                        result[sample.Id] = sample;
                    }
                    catch (InvalidOperationException) { unreadable++; }
                    catch (System.ComponentModel.Win32Exception) { unreadable++; }
                    catch (NotSupportedException) { unreadable++; }
                    catch (UnauthorizedAccessException) { unreadable++; }
                }
            }
            finally
            {
                for (int i = 0; i < processes.Length; i++)
                    if (processes[i] != null) processes[i].Dispose();
            }
            return result;
        }
    }

    internal static class ActivityHistory
    {
        private const int MaximumEntries = 250;
        private const long MaximumFileBytes = 256 * 1024;
        private static readonly object Sync = new object();
        private static readonly string HistoryPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NexusPcCare", "activity.log");

        public static void Record(string action, string outcome)
        {
            lock (Sync)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(HistoryPath));
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    + "\t" + CleanField(action) + "\t" + CleanField(outcome) + Environment.NewLine;
                using (FileStream stream = new FileStream(HistoryPath, FileMode.Append, FileAccess.Write, FileShare.Read))
                using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
                    writer.Write(line);
                FileInfo file = new FileInfo(HistoryPath);
                if (file.Length > MaximumFileBytes) Trim();
            }
        }

        public static string[] ReadRecent(int count)
        {
            if (count < 1) return new string[0];
            lock (Sync)
            {
                if (!File.Exists(HistoryPath)) return new string[0];
                string[] lines = File.ReadAllLines(HistoryPath, Encoding.UTF8);
                int start = Math.Max(0, lines.Length - count);
                string[] recent = new string[lines.Length - start];
                Array.Copy(lines, start, recent, 0, recent.Length);
                Array.Reverse(recent);
                return recent;
            }
        }

        private static void Trim()
        {
            string[] lines = File.ReadAllLines(HistoryPath, Encoding.UTF8);
            int start = Math.Max(0, lines.Length - MaximumEntries);
            string temporary = HistoryPath + ".new";
            using (StreamWriter writer = new StreamWriter(temporary, false, new UTF8Encoding(false)))
                for (int i = start; i < lines.Length; i++) writer.WriteLine(lines[i]);
            if (File.Exists(HistoryPath)) File.Replace(temporary, HistoryPath, null);
            else File.Move(temporary, HistoryPath);
        }

        private static string CleanField(string value)
        {
            return (value ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Trim();
        }
    }
}
