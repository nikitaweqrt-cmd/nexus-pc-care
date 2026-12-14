using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace NexusPcCare
{
    internal sealed class ProcessMetric
    {
        public int Id;
        public string Name;
        public double CpuPercent;
        public double MemoryMb;
    }

    internal sealed class MonitorSnapshot
    {
        public double CpuPercent;
        public bool CpuAvailable;
        public double MemoryPercent;
        public double MemoryUsedGb;
        public double MemoryTotalGb;
        public double DrivePercent;
        public double DriveUsedGb;
        public double DriveTotalGb;
        public double DiskBytesPerSecond;
        public bool DiskCounterAvailable;
        public List<ProcessMetric> TopProcesses = new List<ProcessMetric>();
    }

    internal sealed class MonitorService : IDisposable
    {
        private Dictionary<int, ProcessStamp> previous = new Dictionary<int, ProcessStamp>();
        private DateTime previousAt = DateTime.UtcNow;
        private ulong previousIdle;
        private ulong previousKernel;
        private ulong previousUser;
        private bool haveSystemTimes;
        private PerformanceCounter diskCounter;
        private int currentProcessId;

        private sealed class ProcessStamp
        {
            public double CpuMs;
            public double CpuPercent;
        }

        public MonitorService()
        {
            using (Process self = Process.GetCurrentProcess()) currentProcessId = self.Id;
            try
            {
                diskCounter = new PerformanceCounter("PhysicalDisk", "Disk Bytes/sec", "_Total");
                diskCounter.NextValue();
            }
            catch
            {
                if (diskCounter != null) diskCounter.Dispose();
                diskCounter = null;
            }
        }

        public MonitorSnapshot ReadSnapshot()
        {
            MonitorSnapshot snapshot = new MonitorSnapshot();
            ReadCpu(snapshot);
            ReadMemory(snapshot);
            ReadDrive(snapshot);
            ReadDiskActivity(snapshot);
            ReadProcesses(snapshot);
            return snapshot;
        }

        private void ReadCpu(MonitorSnapshot snapshot)
        {
            NativeFileTime idle = new NativeFileTime();
            NativeFileTime kernel = new NativeFileTime();
            NativeFileTime user = new NativeFileTime();
            if (!GetSystemTimes(ref idle, ref kernel, ref user)) return;

            ulong idleNow = idle.ToUInt64();
            ulong kernelNow = kernel.ToUInt64();
            ulong userNow = user.ToUInt64();
            if (haveSystemTimes)
            {
                ulong idleDelta = idleNow - previousIdle;
                ulong totalDelta = (kernelNow - previousKernel) + (userNow - previousUser);
                if (totalDelta > 0)
                {
                    double used = 100.0 * (1.0 - ((double)idleDelta / totalDelta));
                    snapshot.CpuPercent = Math.Max(0, Math.Min(100, used));
                    snapshot.CpuAvailable = true;
                }
            }
            previousIdle = idleNow;
            previousKernel = kernelNow;
            previousUser = userNow;
            haveSystemTimes = true;
        }

        private static void ReadMemory(MonitorSnapshot snapshot)
        {
            MemoryStatus status = new MemoryStatus();
            status.Length = (uint)Marshal.SizeOf(typeof(MemoryStatus));
            if (!GlobalMemoryStatusEx(ref status) || status.TotalPhysical == 0) return;
            double total = status.TotalPhysical / (1024.0 * 1024.0 * 1024.0);
            double free = status.AvailablePhysical / (1024.0 * 1024.0 * 1024.0);
            snapshot.MemoryTotalGb = total;
            snapshot.MemoryUsedGb = Math.Max(0, total - free);
            snapshot.MemoryPercent = Math.Max(0, Math.Min(100, 100.0 * (total - free) / total));
        }

        private static void ReadDrive(MonitorSnapshot snapshot)
        {
            try
            {
                DriveInfo drive = new DriveInfo(Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.System)));
                if (!drive.IsReady || drive.TotalSize <= 0) return;
                snapshot.DriveTotalGb = drive.TotalSize / (1024.0 * 1024.0 * 1024.0);
                snapshot.DriveUsedGb = (drive.TotalSize - drive.AvailableFreeSpace) / (1024.0 * 1024.0 * 1024.0);
                snapshot.DrivePercent = Math.Max(0, Math.Min(100, 100.0 * snapshot.DriveUsedGb / snapshot.DriveTotalGb));
            }
            catch { }
        }

        private void ReadDiskActivity(MonitorSnapshot snapshot)
        {
            if (diskCounter == null) return;
            try
            {
                snapshot.DiskBytesPerSecond = Math.Max(0, diskCounter.NextValue());
                snapshot.DiskCounterAvailable = true;
            }
            catch
            {
                snapshot.DiskCounterAvailable = false;
            }
        }

        private void ReadProcesses(MonitorSnapshot snapshot)
        {
            DateTime now = DateTime.UtcNow;
            double elapsedMs = Math.Max(1, (now - previousAt).TotalMilliseconds);
            int cores = Math.Max(1, Environment.ProcessorCount);
            Dictionary<int, ProcessStamp> current = new Dictionary<int, ProcessStamp>();
            List<ProcessMetric> metrics = new List<ProcessMetric>();
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (process.Id == 0 || process.Id == currentProcessId) continue;
                    double cpuMs = process.TotalProcessorTime.TotalMilliseconds;
                    double memoryMb = process.WorkingSet64 / (1024.0 * 1024.0);
                    double cpuPercent = 0;
                    ProcessStamp old;
                    if (previous.TryGetValue(process.Id, out old))
                        cpuPercent = Math.Max(0, Math.Min(100, (cpuMs - old.CpuMs) / elapsedMs / cores * 100.0));
                    ProcessStamp stamp = new ProcessStamp();
                    stamp.CpuMs = cpuMs;
                    stamp.CpuPercent = cpuPercent;
                    current[process.Id] = stamp;
                    ProcessMetric metric = new ProcessMetric();
                    metric.Id = process.Id;
                    metric.Name = process.ProcessName;
                    metric.CpuPercent = cpuPercent;
                    metric.MemoryMb = memoryMb;
                    metrics.Add(metric);
                }
                catch { }
                finally { process.Dispose(); }
            }
            previous = current;
            previousAt = now;
            snapshot.TopProcesses = metrics.OrderByDescending(delegate(ProcessMetric p) { return p.CpuPercent; })
                .ThenByDescending(delegate(ProcessMetric p) { return p.MemoryMb; }).Take(8).ToList();
        }

        public void Dispose()
        {
            if (diskCounter != null) diskCounter.Dispose();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeFileTime
        {
            public uint Low;
            public uint High;
            public ulong ToUInt64() { return ((ulong)High << 32) | Low; }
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

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(ref NativeFileTime idle, ref NativeFileTime kernel, ref NativeFileTime user);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus buffer);
    }
}

