using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NexusPcCare
{
    // Fires AlertRaised when disk > 85 % or memory stays > 90 % for 10+ seconds.
    // Poll interval: 5 seconds. Never modifies any file or process.
    internal sealed class NikoMonitor : IDisposable
    {
        // ---- public event ----
        public event EventHandler<NikoAlertEventArgs> AlertRaised;

        // ---- constants ----
        private const double DiskThreshold   = 85.0;
        private const double MemoryThreshold = 90.0;
        private const int    MemorySustainMs = 10000;   // 10 s
        private const int    PollIntervalMs  = 5000;

        // ---- state ----
        private readonly Timer pollTimer = new Timer();
        private DateTime memoryHighSince = DateTime.MinValue;
        private bool     memoryHigh;

        public NikoMonitor()
        {
            pollTimer.Interval = PollIntervalMs;
            pollTimer.Tick += delegate { Poll(); };
        }

        public void Start() { pollTimer.Start(); }
        public void Stop()  { pollTimer.Stop();  }

        public void Dispose()
        {
            pollTimer.Stop();
            pollTimer.Dispose();
        }

        private void Poll()
        {
            try
            {
                double diskPct    = ReadDiskPercent();
                double memoryPct  = ReadMemoryPercent();
                string topProcess = ReadTopMemoryProcess();
                string bigFolder  = ReadBiggestFolder();

                // ---- disk alert ----
                if (diskPct > DiskThreshold)
                {
                    string msg = "System drive is " + diskPct.ToString("F0") + "% full.\nLargest folder: " + bigFolder;
                    Fire(NikoAlertKind.Disk, msg);
                }

                // ---- memory alert (sustained) ----
                if (memoryPct > MemoryThreshold)
                {
                    if (!memoryHigh)
                    {
                        memoryHigh = true;
                        memoryHighSince = DateTime.UtcNow;
                    }
                    else if ((DateTime.UtcNow - memoryHighSince).TotalMilliseconds >= MemorySustainMs)
                    {
                        string msg = "Memory is " + memoryPct.ToString("F0") + "% used.\nTop process: " + topProcess;
                        Fire(NikoAlertKind.Memory, msg);
                        // reset so the next sustained burst fires again
                        memoryHigh = false;
                        memoryHighSince = DateTime.MinValue;
                    }
                }
                else
                {
                    memoryHigh = false;
                    memoryHighSince = DateTime.MinValue;
                }
            }
            catch { /* never crash the host */ }
        }

        private void Fire(NikoAlertKind kind, string message)
        {
            EventHandler<NikoAlertEventArgs> handler = AlertRaised;
            if (handler != null)
                handler(this, new NikoAlertEventArgs(kind, message));
        }

        // ---- metric helpers ----

        private static double ReadDiskPercent()
        {
            try
            {
                DriveInfo drive = new DriveInfo(
                    Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.System)));
                if (!drive.IsReady || drive.TotalSize <= 0) return 0;
                return 100.0 * (drive.TotalSize - drive.AvailableFreeSpace) / drive.TotalSize;
            }
            catch { return 0; }
        }

        private static double ReadMemoryPercent()
        {
            MemStatus status = new MemStatus();
            status.Length = (uint)Marshal.SizeOf(typeof(MemStatus));
            if (!GlobalMemoryStatusEx(ref status) || status.TotalPhysical == 0) return 0;
            return 100.0 * (status.TotalPhysical - status.AvailablePhysical) / status.TotalPhysical;
        }

        // Returns "ProcessName (NNN MB)" for the top RSS process
        private static string ReadTopMemoryProcess()
        {
            string best = "unknown";
            double bestMb = 0;
            foreach (Process proc in Process.GetProcesses())
            {
                try
                {
                    double mb = proc.WorkingSet64 / (1024.0 * 1024.0);
                    if (mb > bestMb)
                    {
                        bestMb = mb;
                        best = proc.ProcessName + " (" + bestMb.ToString("F0") + " MB)";
                    }
                }
                catch { }
                finally { proc.Dispose(); }
            }
            return best;
        }

        // Returns the name + size of the largest immediate subfolder of the system drive root
        private static string ReadBiggestFolder()
        {
            try
            {
                string root = Path.GetPathRoot(
                    Environment.GetFolderPath(Environment.SpecialFolder.System));
                string best = "unknown";
                long bestBytes = 0;
                foreach (string dir in Directory.GetDirectories(root))
                {
                    try
                    {
                        long size = QuickDirSize(dir, 2 /*depth*/);
                        if (size > bestBytes)
                        {
                            bestBytes = size;
                            best = Path.GetFileName(dir) + " (" + FormatBytes(size) + ")";
                        }
                    }
                    catch { }
                }
                return best;
            }
            catch { return "unknown"; }
        }

        // Shallow recursive size (capped by depth to stay fast)
        private static long QuickDirSize(string path, int depth)
        {
            if (depth < 0) return 0;
            long total = 0;
            try
            {
                foreach (string file in Directory.GetFiles(path))
                {
                    try { total += new FileInfo(file).Length; } catch { }
                }
                if (depth > 0)
                    foreach (string sub in Directory.GetDirectories(path))
                        try { total += QuickDirSize(sub, depth - 1); } catch { }
            }
            catch { }
            return total;
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("F1") + " GB";
            if (bytes >= 1048576L)   return (bytes / 1048576.0).ToString("F1") + " MB";
            return (bytes / 1024.0).ToString("F1") + " KB";
        }

        // ---- P/Invoke ----

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MemStatus
        {
            public uint  Length;
            public uint  MemoryLoad;
            public ulong TotalPhysical;
            public ulong AvailablePhysical;
            public ulong TotalPageFile;
            public ulong AvailablePageFile;
            public ulong TotalVirtual;
            public ulong AvailableVirtual;
            public ulong AvailableExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MemStatus buffer);
    }

    internal enum NikoAlertKind { Disk, Memory }

    internal sealed class NikoAlertEventArgs : EventArgs
    {
        public NikoAlertKind Kind    { get; private set; }
        public string        Message { get; private set; }

        public NikoAlertEventArgs(NikoAlertKind kind, string message)
        {
            Kind    = kind;
            Message = message;
        }
    }
}
