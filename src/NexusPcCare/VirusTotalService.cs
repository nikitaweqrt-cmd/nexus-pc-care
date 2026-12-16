using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace NexusPcCare
{
    internal sealed class VirusTotalCancellation
    {
        private readonly object sync = new object();
        private HttpWebRequest activeRequest;
        private volatile bool cancelled;

        public bool IsCancellationRequested { get { return cancelled; } }

        public void Cancel()
        {
            cancelled = true;
            lock (sync)
            {
                if (activeRequest != null)
                {
                    try { activeRequest.Abort(); }
                    catch (ObjectDisposedException) { }
                }
            }
        }

        public void ThrowIfCancellationRequested()
        {
            if (cancelled) throw new OperationCanceledException("The VirusTotal operation was cancelled.");
        }

        public void SetRequest(HttpWebRequest request)
        {
            lock (sync)
            {
                ThrowIfCancellationRequested();
                activeRequest = request;
            }
        }

        public void ClearRequest(HttpWebRequest request)
        {
            lock (sync)
            {
                if (Object.ReferenceEquals(activeRequest, request)) activeRequest = null;
            }
        }
    }

    internal sealed class VirusTotalEngineResult
    {
        public string Engine;
        public string Category;
        public string Result;
        public string Method;
    }

    internal sealed class VirusTotalScanResult
    {
        public string Sha256;
        public string AnalysisId;
        public string Status;
        public bool ReportFound;
        public bool Uploaded;
        public DateTime? ScanDate;
        public int Malicious;
        public int Suspicious;
        public int Undetected;
        public int Harmless;
        public int Other;
        public readonly List<VirusTotalEngineResult> Engines = new List<VirusTotalEngineResult>();
        public string ReportUrl
        {
            get { return "https://www.virustotal.com/gui/file/" + Uri.EscapeDataString(Sha256 ?? ""); }
        }
    }

    internal static class VirusTotalService
    {
        private const string ApiRoot = "https://www.virustotal.com/api/v3";
        private const long DirectUploadLimit = 32L * 1024L * 1024L;
        private const long MaximumUploadSize = 650L * 1024L * 1024L;
        private const int RequestTimeoutMs = 20000;
        private const int UploadTimeoutMs = 300000;
        private const int MinimumRequestIntervalMs = 16000;
        private const int MaximumPolls = 12;
        private static readonly object RateLock = new object();
        private static DateTime nextRequestUtc = DateTime.MinValue;
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Clean-VirusTotal-credential-v1");
        private static readonly string KeyPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NexusPcCare", "virustotal.dpapi");

        public static bool HasSavedApiKey
        {
            get { return File.Exists(KeyPath); }
        }

        public static void SaveApiKey(string value)
        {
            string key = (value ?? "").Trim();
            if (key.Length == 0) throw new ArgumentException("Enter a VirusTotal API key first.");
            if (key.Length > 4096) throw new ArgumentException("The API key is longer than expected.");
            byte[] clear = Encoding.UTF8.GetBytes(key);
            byte[] protectedBytes = null;
            string temporary = KeyPath + ".new";
            try
            {
                protectedBytes = ProtectedData.Protect(clear, Entropy, DataProtectionScope.CurrentUser);
                Directory.CreateDirectory(Path.GetDirectoryName(KeyPath));
                using (FileStream stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                    stream.Write(protectedBytes, 0, protectedBytes.Length);
                if (File.Exists(KeyPath)) File.Replace(temporary, KeyPath, null);
                else File.Move(temporary, KeyPath);
            }
            finally
            {
                Array.Clear(clear, 0, clear.Length);
                if (protectedBytes != null) Array.Clear(protectedBytes, 0, protectedBytes.Length);
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        public static string LoadApiKey()
        {
            if (!File.Exists(KeyPath)) return null;
            byte[] protectedBytes = File.ReadAllBytes(KeyPath);
            byte[] clear = null;
            try
            {
                clear = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(clear).Trim();
            }
            finally
            {
                Array.Clear(protectedBytes, 0, protectedBytes.Length);
                if (clear != null) Array.Clear(clear, 0, clear.Length);
            }
        }

        public static void DeleteApiKey()
        {
            if (File.Exists(KeyPath)) File.Delete(KeyPath);
        }

        public static string ComputeSha256(string path, VirusTotalCancellation cancellation, Action<long, long> progress)
        {
            if (String.IsNullOrEmpty(path)) throw new ArgumentException("Choose a file first.");
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (SHA256 sha = SHA256.Create())
            {
                long total = stream.Length;
                long readTotal = 0;
                byte[] buffer = new byte[128 * 1024];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (cancellation != null) cancellation.ThrowIfCancellationRequested();
                    sha.TransformBlock(buffer, 0, read, buffer, 0);
                    readTotal += read;
                    if (progress != null) progress(readTotal, total);
                }
                sha.TransformFinalBlock(new byte[0], 0, 0);
                return BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant();
            }
        }

        public static VirusTotalScanResult LookupFileReport(string sha256, string apiKey, VirusTotalCancellation cancellation)
        {
            ValidateKeyAndHash(apiKey, sha256);
            string url = ApiRoot + "/files/" + Uri.EscapeDataString(sha256);
            string json = RequestText(url, "GET", apiKey, cancellation, true);
            if (json == null) return null;
            return ParseResult(json, sha256, false);
        }

        public static VirusTotalScanResult UploadAndAnalyze(
            string path,
            string expectedSha256,
            string apiKey,
            VirusTotalCancellation cancellation,
            Action<string, int> progress)
        {
            ValidateKeyAndHash(apiKey, expectedSha256);
            FileInfo file = new FileInfo(path);
            if (!file.Exists) throw new FileNotFoundException("The selected file is no longer available.", path);
            if (file.Length > MaximumUploadSize)
                throw new InvalidOperationException("VirusTotal's documented upload limit is 650 MB. This file is larger.");

            ReportProgress(progress, "Verifying the selected file", 3);
            string actualHash = ComputeSha256(path, cancellation, delegate(long read, long total)
            {
                int value = total <= 0 ? 8 : 3 + (int)(5L * read / total);
                ReportProgress(progress, "Verifying the selected file", value);
            });
            if (!String.Equals(actualHash, expectedSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The file changed after the hash lookup. Select it again before uploading.");

            cancellation.ThrowIfCancellationRequested();
            string uploadUrl = ApiRoot + "/files";
            if (file.Length > DirectUploadLimit) uploadUrl = GetLargeUploadUrl(apiKey, cancellation);
            ReportProgress(progress, "Uploading the file to VirusTotal", 8);
            string json = UploadMultipart(uploadUrl, path, apiKey, cancellation, progress);
            string analysisId = ReadAnalysisId(json);
            if (String.IsNullOrEmpty(analysisId))
                throw new InvalidDataException("VirusTotal accepted the request without returning an analysis identifier.");
            return PollAnalysis(analysisId, expectedSha256, apiKey, cancellation, progress);
        }

        public static VirusTotalScanResult ParseResult(string json, string fallbackHash, bool uploaded)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 12 * 1024 * 1024;
            IDictionary<string, object> root = AsDictionary(serializer.DeserializeObject(json));
            IDictionary<string, object> data = GetDictionary(root, "data");
            IDictionary<string, object> attributes = GetDictionary(data, "attributes");
            if (attributes == null) throw new InvalidDataException("VirusTotal returned a report without file attributes.");

            VirusTotalScanResult result = new VirusTotalScanResult();
            result.Sha256 = GetString(attributes, "sha256");
            if (String.IsNullOrEmpty(result.Sha256)) result.Sha256 = fallbackHash;
            result.Status = GetString(attributes, "status");
            result.ReportFound = true;
            result.Uploaded = uploaded;
            result.ScanDate = ReadDate(attributes, uploaded ? "date" : "last_analysis_date");
            IDictionary<string, object> stats = GetDictionary(attributes, uploaded ? "stats" : "last_analysis_stats");
            result.Malicious = GetInt(stats, "malicious");
            result.Suspicious = GetInt(stats, "suspicious");
            result.Undetected = GetInt(stats, "undetected");
            result.Harmless = GetInt(stats, "harmless");
            result.Other = GetInt(stats, "timeout") + GetInt(stats, "confirmed-timeout")
                + GetInt(stats, "failure") + GetInt(stats, "type-unsupported");

            IDictionary<string, object> engines = GetDictionary(attributes, uploaded ? "results" : "last_analysis_results");
            if (engines != null)
            {
                foreach (KeyValuePair<string, object> pair in engines)
                {
                    IDictionary<string, object> engine = AsDictionary(pair.Value);
                    VirusTotalEngineResult item = new VirusTotalEngineResult();
                    item.Engine = pair.Key;
                    item.Category = GetString(engine, "category");
                    item.Result = GetString(engine, "result");
                    item.Method = GetString(engine, "method");
                    result.Engines.Add(item);
                }
            }
            result.Engines.Sort(delegate(VirusTotalEngineResult a, VirusTotalEngineResult b)
            {
                int category = Severity(a.Category).CompareTo(Severity(b.Category));
                return category != 0 ? category : StringComparer.OrdinalIgnoreCase.Compare(a.Engine, b.Engine);
            });
            return result;
        }

        private static string GetLargeUploadUrl(string apiKey, VirusTotalCancellation cancellation)
        {
            string json = RequestText(ApiRoot + "/files/upload_url", "GET", apiKey, cancellation, false);
            IDictionary<string, object> root = AsDictionary(ParseJson(json));
            string uploadUrl = GetString(root, "data");
            if (String.IsNullOrEmpty(uploadUrl))
                throw new InvalidDataException("VirusTotal did not return a large-file upload URL.");
            Uri uri;
            if (!Uri.TryCreate(uploadUrl, UriKind.Absolute, out uri))
                throw new InvalidDataException("VirusTotal returned an invalid upload URL.");
            if (!String.Equals(uri.Host, "www.virustotal.com", StringComparison.OrdinalIgnoreCase)
                && !String.Equals(uri.Host, "virustotal.com", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("VirusTotal returned an upload URL outside its verified domain.");
            if (uri.Scheme != Uri.UriSchemeHttps)
            {
                UriBuilder secure = new UriBuilder(uri);
                secure.Scheme = Uri.UriSchemeHttps;
                secure.Port = 443;
                uri = secure.Uri;
            }
            return uri.AbsoluteUri;
        }

        private static string UploadMultipart(
            string url,
            string path,
            string apiKey,
            VirusTotalCancellation cancellation,
            Action<string, int> progress)
        {
            WaitForRequestSlot(cancellation);
            string boundary = "----------------Clean" + Guid.NewGuid().ToString("N");
            string filename = Path.GetFileName(path).Replace("\"", "_").Replace("\r", "_").Replace("\n", "_");
            byte[] prefix = Encoding.UTF8.GetBytes("--" + boundary + "\r\n"
                + "Content-Disposition: form-data; name=\"file\"; filename=\"" + filename + "\"\r\n"
                + "Content-Type: application/octet-stream\r\n\r\n");
            byte[] suffix = Encoding.UTF8.GetBytes("\r\n--" + boundary + "--\r\n");

            HttpWebRequest request = CreateRequest(url, "POST", apiKey, UploadTimeoutMs);
            request.ContentType = "multipart/form-data; boundary=" + boundary;
            request.AllowWriteStreamBuffering = false;
            request.SendChunked = false;

            using (FileStream source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                request.ContentLength = prefix.LongLength + source.Length + suffix.LongLength;
                cancellation.SetRequest(request);
                try
                {
                    using (Stream destination = request.GetRequestStream())
                    {
                        destination.Write(prefix, 0, prefix.Length);
                        byte[] buffer = new byte[128 * 1024];
                        long sent = 0;
                        int read;
                        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            cancellation.ThrowIfCancellationRequested();
                            destination.Write(buffer, 0, read);
                            sent += read;
                            int percent = source.Length == 0 ? 70 : 8 + (int)(62L * sent / source.Length);
                            ReportProgress(progress, "Uploading the file to VirusTotal", percent);
                        }
                        destination.Write(suffix, 0, suffix.Length);
                    }
                    ReportProgress(progress, "Waiting for VirusTotal to accept the upload", 72);
                    using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                        return reader.ReadToEnd();
                }
                catch (WebException ex)
                {
                    if (cancellation.IsCancellationRequested) throw new OperationCanceledException("The VirusTotal upload was cancelled.");
                    throw BuildHttpError(ex);
                }
                finally
                {
                    cancellation.ClearRequest(request);
                }
            }
        }

        private static VirusTotalScanResult PollAnalysis(
            string analysisId,
            string sha256,
            string apiKey,
            VirusTotalCancellation cancellation,
            Action<string, int> progress)
        {
            string url = ApiRoot + "/analyses/" + Uri.EscapeDataString(analysisId);
            for (int attempt = 0; attempt < MaximumPolls; attempt++)
            {
                cancellation.ThrowIfCancellationRequested();
                string json = RequestText(url, "GET", apiKey, cancellation, false);
                VirusTotalScanResult result = ParseResult(json, sha256, true);
                result.AnalysisId = analysisId;
                result.Sha256 = sha256;
                if (String.Equals(result.Status, "completed", StringComparison.OrdinalIgnoreCase))
                {
                    ReportProgress(progress, "VirusTotal analysis completed", 100);
                    return result;
                }
                ReportProgress(progress, "VirusTotal analysis: " + (String.IsNullOrEmpty(result.Status) ? "in progress" : result.Status),
                    Math.Min(96, 74 + (attempt * 2)));
            }
            throw new TimeoutException("VirusTotal has not completed this analysis yet. Check the report again later.");
        }

        private static string ReadAnalysisId(string json)
        {
            IDictionary<string, object> root = AsDictionary(ParseJson(json));
            return GetString(GetDictionary(root, "data"), "id");
        }

        private static string RequestText(string url, string method, string apiKey, VirusTotalCancellation cancellation, bool notFoundIsEmpty)
        {
            WaitForRequestSlot(cancellation);
            HttpWebRequest request = CreateRequest(url, method, apiKey, RequestTimeoutMs);
            cancellation.SetRequest(request);
            try
            {
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    return reader.ReadToEnd();
            }
            catch (WebException ex)
            {
                if (cancellation.IsCancellationRequested) throw new OperationCanceledException("The VirusTotal request was cancelled.");
                HttpWebResponse response = ex.Response as HttpWebResponse;
                if (notFoundIsEmpty && response != null && response.StatusCode == HttpStatusCode.NotFound)
                {
                    response.Close();
                    return null;
                }
                throw BuildHttpError(ex);
            }
            finally
            {
                cancellation.ClearRequest(request);
            }
        }

        private static HttpWebRequest CreateRequest(string url, string method, string apiKey, int timeout)
        {
            Uri uri = new Uri(url, UriKind.Absolute);
            if (uri.Scheme != Uri.UriSchemeHttps
                || (!String.Equals(uri.Host, "www.virustotal.com", StringComparison.OrdinalIgnoreCase)
                    && !String.Equals(uri.Host, "virustotal.com", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("VirusTotal requests must use its verified HTTPS domain.");
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = method;
            request.Headers["x-apikey"] = apiKey;
            request.Accept = "application/json";
            request.UserAgent = "Clean-PC-Care/1.6.1";
            request.Timeout = timeout;
            request.ReadWriteTimeout = timeout;
            request.KeepAlive = false;
            return request;
        }

        private static InvalidOperationException BuildHttpError(WebException exception)
        {
            HttpWebResponse response = exception.Response as HttpWebResponse;
            if (response == null)
                return new InvalidOperationException("VirusTotal could not be reached. Check the network connection and try again.");
            int status = (int)response.StatusCode;
            string message;
            if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
                message = "VirusTotal rejected the API key or this endpoint is not available to the account.";
            else if (status == 429)
            {
                string retry = response.Headers["Retry-After"];
                message = String.IsNullOrEmpty(retry)
                    ? "VirusTotal rate limit reached. Wait before trying again."
                    : "VirusTotal rate limit reached. Retry after " + retry + " seconds.";
            }
            else if (status >= 500) message = "VirusTotal is temporarily unavailable (HTTP " + status + ").";
            else message = "VirusTotal returned HTTP " + status + ".";
            response.Close();
            return new InvalidOperationException(message);
        }

        private static void WaitForRequestSlot(VirusTotalCancellation cancellation)
        {
            int remaining;
            lock (RateLock)
            {
                DateTime now = DateTime.UtcNow;
                if (nextRequestUtc <= now) nextRequestUtc = now;
                TimeSpan wait = nextRequestUtc - now;
                remaining = (int)Math.Ceiling(Math.Max(0, wait.TotalMilliseconds));
                nextRequestUtc = (wait > TimeSpan.Zero ? nextRequestUtc : now).AddMilliseconds(MinimumRequestIntervalMs);
            }
            while (remaining > 0)
            {
                cancellation.ThrowIfCancellationRequested();
                int step = Math.Min(250, remaining);
                Thread.Sleep(step);
                remaining -= step;
            }
        }

        private static void ReportProgress(Action<string, int> callback, string text, int percent)
        {
            if (callback != null) callback(text, Math.Max(0, Math.Min(100, percent)));
        }

        private static void ValidateKeyAndHash(string apiKey, string hash)
        {
            if (String.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("Configure a VirusTotal API key first.");
            if (String.IsNullOrWhiteSpace(hash) || hash.Length != 64)
                throw new ArgumentException("A SHA-256 hash must contain exactly 64 hexadecimal characters.");
            for (int i = 0; i < hash.Length; i++)
                if (!Uri.IsHexDigit(hash[i])) throw new ArgumentException("The SHA-256 hash contains an invalid character.");
        }

        private static object ParseJson(string json)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 12 * 1024 * 1024;
            return serializer.DeserializeObject(json);
        }

        private static IDictionary<string, object> AsDictionary(object value)
        {
            return value as IDictionary<string, object>;
        }

        private static IDictionary<string, object> GetDictionary(IDictionary<string, object> source, string key)
        {
            if (source == null || !source.ContainsKey(key)) return null;
            return AsDictionary(source[key]);
        }

        private static string GetString(IDictionary<string, object> source, string key)
        {
            if (source == null || !source.ContainsKey(key) || source[key] == null) return null;
            return Convert.ToString(source[key], CultureInfo.InvariantCulture);
        }

        private static int GetInt(IDictionary<string, object> source, string key)
        {
            if (source == null || !source.ContainsKey(key) || source[key] == null) return 0;
            int value;
            return Int32.TryParse(Convert.ToString(source[key], CultureInfo.InvariantCulture), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out value) ? value : 0;
        }

        private static DateTime? ReadDate(IDictionary<string, object> source, string key)
        {
            if (source == null || !source.ContainsKey(key) || source[key] == null) return null;
            long seconds;
            if (!Int64.TryParse(Convert.ToString(source[key], CultureInfo.InvariantCulture), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out seconds) || seconds < 0) return null;
            try { return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds).ToLocalTime(); }
            catch (ArgumentOutOfRangeException) { return null; }
        }

        private static int Severity(string category)
        {
            if (String.Equals(category, "malicious", StringComparison.OrdinalIgnoreCase)) return 0;
            if (String.Equals(category, "suspicious", StringComparison.OrdinalIgnoreCase)) return 1;
            if (String.Equals(category, "undetected", StringComparison.OrdinalIgnoreCase)) return 2;
            if (String.Equals(category, "harmless", StringComparison.OrdinalIgnoreCase)) return 3;
            return 4;
        }
    }
}
