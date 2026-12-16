using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace NexusPcCare
{
    internal sealed class NikoMonitor : IDisposable
    {
        private const double DiskThreshold = 85.0;
        private const double MemoryThreshold = 90.0;
        private const int MemorySustainMs = 10000;
        private const int PollIntervalMs = 5000;

        private readonly Timer pollTimer;
        private DateTime memoryHighSince = DateTime.MinValue;
        private bool memoryHigh;
        private bool memoryAlertRaised;
        private bool diskHigh;
        private bool errorReported;
        private int polling;
        private bool disposed;

        public event EventHandler<NikoAlertEventArgs> AlertRaised;
        public event EventHandler<NikoMonitorErrorEventArgs> MonitoringError;

        public NikoMonitor()
        {
            pollTimer = new Timer(Poll, null, Timeout.Infinite, Timeout.Infinite);
        }

        public void Start()
        {
            if (disposed) throw new ObjectDisposedException("NikoMonitor");
            pollTimer.Change(0, PollIntervalMs);
        }

        public void Stop()
        {
            if (!disposed) pollTimer.Change(Timeout.Infinite, Timeout.Infinite);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            pollTimer.Dispose();
        }

        private void Poll(object state)
        {
            if (disposed || Interlocked.Exchange(ref polling, 1) != 0) return;
            try
            {
                double diskPercent;
                double memoryPercent;
                if (!TryReadDiskPercent(out diskPercent) || !TryReadMemoryPercent(out memoryPercent))
                {
                    ReportMonitoringError("Windows did not provide current disk or memory readings.");
                    return;
                }

                errorReported = false;
                if (diskPercent > DiskThreshold)
                {
                    if (!diskHigh)
                    {
                        diskHigh = true;
                        string largestFolder = ReadBiggestFolder();
                        Fire(NikoAlertKind.Disk, "System drive is " + diskPercent.ToString("F0")
                            + "% full.\nLargest folder: " + largestFolder);
                    }
                }
                else diskHigh = false;

                if (memoryPercent > MemoryThreshold)
                {
                    if (!memoryHigh)
                    {
                        memoryHigh = true;
                        memoryAlertRaised = false;
                        memoryHighSince = DateTime.UtcNow;
                    }
                    else if (!memoryAlertRaised && (DateTime.UtcNow - memoryHighSince).TotalMilliseconds >= MemorySustainMs)
                    {
                        memoryAlertRaised = true;
                        Fire(NikoAlertKind.Memory, "Memory is " + memoryPercent.ToString("F0")
                            + "% used.\nTop process: " + ReadTopMemoryProcess());
                    }
                }
                else
                {
                    memoryHigh = false;
                    memoryAlertRaised = false;
                    memoryHighSince = DateTime.MinValue;
                }
            }
            catch (Exception ex)
            {
                ReportMonitoringError(ex.Message);
            }
            finally { Interlocked.Exchange(ref polling, 0); }
        }

        private void ReportMonitoringError(string message)
        {
            if (disposed || errorReported) return;
            errorReported = true;
            EventHandler<NikoMonitorErrorEventArgs> handler = MonitoringError;
            if (handler != null) handler(this, new NikoMonitorErrorEventArgs(message));
        }

        private void Fire(NikoAlertKind kind, string message)
        {
            EventHandler<NikoAlertEventArgs> handler = AlertRaised;
            if (handler != null) handler(this, new NikoAlertEventArgs(kind, message));
        }

        private static bool TryReadDiskPercent(out double percent)
        {
            percent = 0;
            string systemPath = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string root = Path.GetPathRoot(systemPath);
            if (String.IsNullOrEmpty(root)) return false;
            DriveInfo drive = new DriveInfo(root);
            if (!drive.IsReady || drive.TotalSize <= 0) return false;
            percent = 100.0 * (drive.TotalSize - drive.AvailableFreeSpace) / drive.TotalSize;
            return true;
        }

        private static bool TryReadMemoryPercent(out double percent)
        {
            percent = 0;
            MemoryStatus status = new MemoryStatus();
            status.Length = (uint)Marshal.SizeOf(typeof(MemoryStatus));
            if (!GlobalMemoryStatusEx(ref status) || status.TotalPhysical == 0) return false;
            percent = 100.0 * (status.TotalPhysical - status.AvailablePhysical) / status.TotalPhysical;
            return true;
        }

        private static string ReadTopMemoryProcess()
        {
            string best = "unknown";
            double bestMb = 0;
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    double megabytes = process.WorkingSet64 / (1024.0 * 1024.0);
                    if (megabytes > bestMb)
                    {
                        bestMb = megabytes;
                        best = process.ProcessName + " (" + bestMb.ToString("F0") + " MB)";
                    }
                }
                catch { }
                finally { process.Dispose(); }
            }
            return best;
        }

        private static string ReadBiggestFolder()
        {
            string systemPath = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string root = Path.GetPathRoot(systemPath);
            if (String.IsNullOrEmpty(root)) return "unavailable";
            string best = "unknown";
            long bestBytes = 0;
            int skipped = 0;
            foreach (string directory in Directory.GetDirectories(root))
            {
                try
                {
                    long bytes = QuickDirectorySize(directory, 2, ref skipped);
                    if (bytes > bestBytes)
                    {
                        bestBytes = bytes;
                        best = Path.GetFileName(directory) + " (" + FormatBytes(bytes) + ")";
                    }
                }
                catch { skipped++; }
            }
            if (skipped > 0) best += " · some folders could not be read";
            return best;
        }

        private static long QuickDirectorySize(string path, int depth, ref int skipped)
        {
            if (depth < 0) return 0;
            long total = 0;
            string[] files;
            try { files = Directory.GetFiles(path); }
            catch { skipped++; files = new string[0]; }
            foreach (string file in files)
            {
                try { total += new FileInfo(file).Length; }
                catch { skipped++; }
            }
            if (depth > 0)
            {
                string[] directories;
                try { directories = Directory.GetDirectories(path); }
                catch { skipped++; directories = new string[0]; }
                foreach (string directory in directories)
                {
                    try
                    {
                        if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0)
                            total += QuickDirectorySize(directory, depth - 1, ref skipped);
                    }
                    catch { skipped++; }
                }
            }
            return total;
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("F1") + " GB";
            if (bytes >= 1048576L) return (bytes / 1048576.0).ToString("F1") + " MB";
            return (bytes / 1024.0).ToString("F1") + " KB";
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MemoryStatus
        {
            public uint Length;
            public uint MemoryLoad;
            public ulong TotalPhysical;
            public ulong AvailablePhysical;
            public ulong TotalPageFile;
            public ulong AvailablePageFile;
            public ulong TotalVirtual;
            public ulong AvailableVirtual;
            public ulong AvailableExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus buffer);
    }

    internal enum NikoAlertKind { Disk, Memory }

    internal sealed class NikoAlertEventArgs : EventArgs
    {
        public NikoAlertKind Kind { get; private set; }
        public string Message { get; private set; }

        public NikoAlertEventArgs(NikoAlertKind kind, string message)
        {
            Kind = kind;
            Message = message;
        }
    }

    internal sealed class NikoMonitorErrorEventArgs : EventArgs
    {
        public string Message { get; private set; }

        public NikoMonitorErrorEventArgs(string message)
        {
            Message = message;
        }
    }
}
