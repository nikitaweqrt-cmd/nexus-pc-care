using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace NexusPcCare
{
    internal sealed class FileRecord
    {
        public string Path;
        public long SizeBytes;
        public DateTime Modified;
    }

    internal sealed class FileScanResult
    {
        public List<FileRecord> Files = new List<FileRecord>();
        public long TotalBytes;
        public int FileCount;
        public int MatchCount;
        public int SkippedCount;
    }

    internal sealed class RecycleBinInfo
    {
        public long Bytes;
        public long Items;
    }

    internal static class CleanupService
    {
        private const int MaxLargeFiles = 100;
        private const int MaxTempRows = 2500;

        public static FileScanResult ScanLargeFiles(string root, long minimumBytes, Func<bool> cancelled, Action<int> progress)
        {
            FileScanResult result = new FileScanResult();
            WalkFiles(root, cancelled, progress, delegate(FileInfo info)
            {
                result.FileCount++;
                if (info.Length < minimumBytes) return;
                result.MatchCount++;
                result.Files.Add(ToRecord(info));
                result.Files = result.Files.OrderByDescending(delegate(FileRecord f) { return f.SizeBytes; }).Take(MaxLargeFiles).ToList();
            }, result);
            result.Files = result.Files.OrderByDescending(delegate(FileRecord f) { return f.SizeBytes; }).ToList();
            return result;
        }

        public static FileScanResult ScanTempFiles(DateTime cutoff, Func<bool> cancelled, Action<int> progress)
        {
            FileScanResult result = new FileScanResult();
            string tempRoot = Path.GetFullPath(Path.GetTempPath());
            WalkFiles(tempRoot, cancelled, progress, delegate(FileInfo info)
            {
                if (info.LastWriteTime > cutoff) return;
                result.FileCount++;
                result.TotalBytes += info.Length;
                if (result.Files.Count < MaxTempRows)
                    result.Files.Add(ToRecord(info));
                else
                {
                    int smallest = 0;
                    for (int i = 1; i < result.Files.Count; i++)
                        if (result.Files[i].SizeBytes < result.Files[smallest].SizeBytes) smallest = i;
                    if (info.Length > result.Files[smallest].SizeBytes) result.Files[smallest] = ToRecord(info);
                }
            }, result);
            result.Files = result.Files.OrderByDescending(delegate(FileRecord f) { return f.SizeBytes; }).ToList();
            return result;
        }

        private static void WalkFiles(string root, Func<bool> cancelled, Action<int> progress, Action<FileInfo> onFile, FileScanResult result)
        {
            Stack<string> pending = new Stack<string>();
            pending.Push(Path.GetFullPath(root));
            int visited = 0;
            while (pending.Count > 0)
            {
                if (cancelled != null && cancelled()) break;
                string folder = pending.Pop();
                try
                {
                    foreach (string directory in Directory.EnumerateDirectories(folder))
                    {
                        if (cancelled != null && cancelled()) return;
                        try
                        {
                            FileAttributes attrs = File.GetAttributes(directory);
                            if ((attrs & FileAttributes.ReparsePoint) == 0) pending.Push(directory);
                        }
                        catch { result.SkippedCount++; }
                    }
                }
                catch { result.SkippedCount++; }

                try
                {
                    foreach (string file in Directory.EnumerateFiles(folder))
                    {
                        if (cancelled != null && cancelled()) return;
                        try { onFile(new FileInfo(file)); }
                        catch { result.SkippedCount++; }
                        visited++;
                        if (progress != null && visited % 100 == 0) progress(visited);
                    }
                }
                catch { result.SkippedCount++; }
            }
            if (progress != null) progress(visited);
        }

        private static FileRecord ToRecord(FileInfo info)
        {
            FileRecord record = new FileRecord();
            record.Path = info.FullName;
            record.SizeBytes = info.Length;
            record.Modified = info.LastWriteTime;
            return record;
        }

        public static int DeleteSelectedTempFiles(IEnumerable<FileRecord> files, DateTime cutoff, out long freedBytes, out int failures)
        {
            freedBytes = 0;
            failures = 0;
            string root = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            int deleted = 0;
            foreach (FileRecord candidate in files)
            {
                try
                {
                    if (candidate == null || String.IsNullOrEmpty(candidate.Path)) { failures++; continue; }
                    string fullPath = Path.GetFullPath(candidate.Path);
                    if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase)) { failures++; continue; }
                    FileInfo info = new FileInfo(fullPath);
                    if (!info.Exists) continue;
                    long size = info.Length;
                    DateTime modified = info.LastWriteTime;
                    if (size != candidate.SizeBytes || modified != candidate.Modified || modified >= cutoff)
                    {
                        failures++;
                        continue;
                    }
                    File.Delete(fullPath);
                    freedBytes += size;
                    deleted++;
                }
                catch { failures++; }
            }
            return deleted;
        }

        public static RecycleBinInfo GetRecycleBinInfo()
        {
            RecycleQuery query = new RecycleQuery();
            query.Size = Marshal.SizeOf(typeof(RecycleQuery));
            if (SHQueryRecycleBin(null, ref query) != 0) return null;
            RecycleBinInfo info = new RecycleBinInfo();
            info.Bytes = query.Bytes;
            info.Items = query.Items;
            return info;
        }

        public static bool EmptyRecycleBin(out string error)
        {
            int result = SHEmptyRecycleBin(IntPtr.Zero, null, 0x00000001 | 0x00000002 | 0x00000004);
            error = result == 0 ? null : "Windows could not empty the Recycle Bin (code " + result + ").";
            return result == 0;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RecycleQuery
        {
            public int Size;
            public long Bytes;
            public long Items;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string rootPath, ref RecycleQuery info);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBin(IntPtr owner, string rootPath, int flags);
    }
}
