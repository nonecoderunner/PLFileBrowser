using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PLFileBrowser
{
    public sealed class TransferProgress
    {
        public string CurrentFile { get; init; } = "";
        public double SpeedBytesPerSec { get; init; }
        public long BytesCopied { get; init; }
        public long TotalBytes { get; init; }
        public int Percent => TotalBytes > 0 ? (int)Math.Min(100, (BytesCopied * 100L) / TotalBytes) : 0;
    }

    public sealed class EsSearchHit
    {
        public string FullPath { get; init; } = "";
        public bool IsDirectory { get; init; }
        public long Size { get; init; }
        public string Modified { get; init; } = "";
    }

    public static class FileService
    {
        public static string[] GetDirectories(string path) => Directory.GetDirectories(path);
        public static string[] GetFiles(string path) => Directory.GetFiles(path);

        public static long CalculateTotalBytes(IEnumerable<string> paths)
        {
            long total = 0;
            foreach (var path in paths)
            {
                if (File.Exists(path))
                {
                    try { total += new FileInfo(path).Length; } catch { }
                }
                else if (Directory.Exists(path))
                {
                    foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                    {
                        try { total += new FileInfo(file).Length; } catch { }
                    }
                }
            }
            return total;
        }

        public static void CopyMany(IReadOnlyList<string> sources, string destDir, bool overwrite = true, IProgress<TransferProgress>? progress = null, CancellationToken ct = default)
        {
            long totalBytes = CalculateTotalBytes(sources);
            long copiedBytes = 0;
            var sw = Stopwatch.StartNew();

            foreach (var source in sources)
            {
                ct.ThrowIfCancellationRequested();
                var dest = Path.Combine(destDir, Path.GetFileName(source));
                if (Directory.Exists(source))
                    DirectoryCopy(source, dest, overwrite, progress, sw, ref copiedBytes, totalBytes, ct);
                else if (File.Exists(source))
                    CopyFileWithProgress(source, dest, overwrite, progress, sw, ref copiedBytes, totalBytes, ct);
            }
        }

        public static void MoveMany(IReadOnlyList<string> sources, string destDir, bool overwrite = true, IProgress<TransferProgress>? progress = null, CancellationToken ct = default)
        {
            long totalBytes = CalculateTotalBytes(sources);
            long copiedBytes = 0;
            var sw = Stopwatch.StartNew();

            foreach (var source in sources)
            {
                ct.ThrowIfCancellationRequested();
                var dest = Path.Combine(destDir, Path.GetFileName(source));
                bool sameRoot = Path.GetPathRoot(source)?.Equals(Path.GetPathRoot(dest), StringComparison.OrdinalIgnoreCase) == true;

                if (Directory.Exists(source))
                {
                    if (sameRoot)
                    {
                        progress?.Report(new TransferProgress { CurrentFile = Path.GetFileName(source), TotalBytes = Math.Max(1, totalBytes), BytesCopied = Math.Max(1, totalBytes) });
                        if (Directory.Exists(dest) && overwrite)
                            Directory.Delete(dest, true);
                        Directory.Move(source, dest);
                    }
                    else
                    {
                        DirectoryCopy(source, dest, overwrite, progress, sw, ref copiedBytes, totalBytes, ct);
                        Directory.Delete(source, true);
                    }
                }
                else if (File.Exists(source))
                {
                    if (sameRoot)
                    {
                        progress?.Report(new TransferProgress { CurrentFile = Path.GetFileName(source), TotalBytes = Math.Max(1, totalBytes), BytesCopied = Math.Max(1, totalBytes) });
                        File.Move(source, dest, overwrite);
                    }
                    else
                    {
                        CopyFileWithProgress(source, dest, overwrite, progress, sw, ref copiedBytes, totalBytes, ct);
                        File.Delete(source);
                    }
                }
            }
        }

        public static void DeleteMany(IEnumerable<string> paths)
        {
            foreach (var path in paths)
            {
                if (File.Exists(path))
                    File.Delete(path);
                else if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }
        }

        public static void OpenWithDefaultApp(string path)
        {
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
        }

        public static void CreateFolder(string parent, string name)
        {
            Directory.CreateDirectory(Path.Combine(parent, name));
        }

        public static void Rename(string sourcePath, string newName)
        {
            if (string.IsNullOrWhiteSpace(newName))
                throw new ArgumentException("Nytt namn får inte vara tomt.");

            string? parentDir = Path.GetDirectoryName(sourcePath);
            if (string.IsNullOrEmpty(parentDir))
                throw new InvalidOperationException("Ogiltig sökväg.");

            string destPath = Path.Combine(parentDir, newName.Trim());
            if (sourcePath.Equals(destPath, StringComparison.OrdinalIgnoreCase))
                return;

            if (File.Exists(destPath) || Directory.Exists(destPath))
                throw new IOException("En fil eller mapp med det namnet finns redan.");

            if (File.Exists(sourcePath))
                File.Move(sourcePath, destPath);
            else if (Directory.Exists(sourcePath))
                Directory.Move(sourcePath, destPath);
        }
        public static async Task<List<EsSearchHit>> SearchWithEsAsync(string query, string? scopePath = null, int maxResults = 500)
        {
            var results = new List<EsSearchHit>();
            if (string.IsNullOrWhiteSpace(query))
                return results;

            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var oemEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);

            var psi = new ProcessStartInfo
            {
                FileName = "es.exe",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = oemEncoding,
                StandardErrorEncoding = oemEncoding
            };

            psi.ArgumentList.Add("-n");
            psi.ArgumentList.Add(maxResults.ToString());
            psi.ArgumentList.Add("-tsv");
            psi.ArgumentList.Add("-no-header");
            psi.ArgumentList.Add("-size");
            psi.ArgumentList.Add("-dm");
            psi.ArgumentList.Add("-attributes");
            psi.ArgumentList.Add("-date-format");
            psi.ArgumentList.Add("1");

            if (!string.IsNullOrWhiteSpace(scopePath))
            {
                string cleanPath = scopePath.TrimEnd('\\');
                psi.ArgumentList.Add($"{cleanPath}\\");
            }

            foreach (var token in query.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                psi.ArgumentList.Add(token);

            using var proc = Process.Start(psi) ?? throw new InvalidOperationException("Kunde inte starta es.exe.");

            var errorTask = proc.StandardError.ReadToEndAsync();
            string? line;
            while ((line = await proc.StandardOutput.ReadLineAsync()) is not null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var hit = ParseEsTsvLine(line);
                if (hit != null)
                    results.Add(hit);
            }

            await proc.WaitForExitAsync();
            string err = await errorTask;
            if (proc.ExitCode != 0 && results.Count == 0 && !string.IsNullOrWhiteSpace(err))
                throw new InvalidOperationException(err.Trim());

            return results;
        }

        private static EsSearchHit? ParseEsTsvLine(string line)
        {
            var parts = line.Split('\t', 4);
            if (parts.Length < 4) return null;

            long.TryParse(parts[0].Trim(), out long size);
            string date = parts[1].Trim().Replace('T', ' ');
            if (date.Length > 16) date = date[..16];
            string attrs = parts[2].Trim();
            string path = parts[3].Trim().Trim('"');

            bool isDir = attrs.Contains('D');
            return new EsSearchHit
            {
                FullPath = path,
                IsDirectory = isDir,
                Size = size,
                Modified = date
            };
        }

        private static void DirectoryCopy(string sourceDirName, string destDirName, bool overwrite, IProgress<TransferProgress>? progress, Stopwatch sw, ref long copiedBytes, long totalBytes, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var dirInfo = new DirectoryInfo(sourceDirName);
            if (!dirInfo.Exists) return;

            Directory.CreateDirectory(destDirName);

            foreach (var file in dirInfo.GetFiles())
                CopyFileWithProgress(file.FullName, Path.Combine(destDirName, file.Name), overwrite, progress, sw, ref copiedBytes, totalBytes, ct);

            foreach (var subdir in dirInfo.GetDirectories())
                DirectoryCopy(subdir.FullName, Path.Combine(destDirName, subdir.Name), overwrite, progress, sw, ref copiedBytes, totalBytes, ct);
        }

        private static void CopyFileWithProgress(string sourceFile, string destFile, bool overwrite, IProgress<TransferProgress>? progress, Stopwatch sw, ref long copiedBytes, long totalBytes, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var fileMode = overwrite ? FileMode.Create : FileMode.CreateNew;
            var buffer = new byte[1024 * 1024];
            string fileName = Path.GetFileName(sourceFile);
            long lastReportMs = 0;

            try
            {
                using var src = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read, buffer.Length, FileOptions.SequentialScan);
                using var dst = new FileStream(destFile, fileMode, FileAccess.Write, FileShare.None, buffer.Length);

                int read;
                while ((read = src.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    dst.Write(buffer, 0, read);
                    copiedBytes += read;

                    long nowMs = sw.ElapsedMilliseconds;
                    if (nowMs - lastReportMs >= 150 || copiedBytes >= totalBytes)
                    {
                        lastReportMs = nowMs;
                        double sec = Math.Max(0.001, sw.Elapsed.TotalSeconds);
                        progress?.Report(new TransferProgress
                        {
                            CurrentFile = fileName,
                            SpeedBytesPerSec = copiedBytes / sec,
                            BytesCopied = copiedBytes,
                            TotalBytes = totalBytes
                        });
                    }
                }
            }
            catch (OperationCanceledException)
            {
                try { if (File.Exists(destFile)) File.Delete(destFile); } catch { }
                throw;
            }
        }
    }
}
