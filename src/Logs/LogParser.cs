using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace ExchangeTroubleshooter.Logs
{
    public class LogEntry
    {
        public DateTime Time { get; set; }
        public string Server { get; set; }
        public string Tier { get; set; }        // Frontend / Backend
        public string Source { get; set; }      // HttpProxy / IIS
        public string VDir { get; set; }
        public string User { get; set; }
        public string ClientIp { get; set; }
        public string Method { get; set; }
        public string Url { get; set; }
        public int Status { get; set; }
        public int BackendStatus { get; set; }
        public string ErrorCode { get; set; }
        public string ProxyAction { get; set; }
        public string TargetServer { get; set; }
        public string Latency { get; set; }
        public string Kind { get; set; }        // error classification, "" when OK
        public bool IsError { get; set; }
        public bool IsRedirect { get; set; }
        public bool IsProxy { get; set; }
        public string Details { get; set; }
        public string File { get; set; }
    }

    public static class ParserUtil
    {
        public static List<string> SplitCsv(string line)
        {
            List<string> r = new List<string>();
            StringBuilder sb = new StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; }
                else if (c == ',' && !q) { r.Add(sb.ToString()); sb.Length = 0; }
                else sb.Append(c);
            }
            r.Add(sb.ToString());
            return r;
        }

        public static int ToInt(string s) { int v; return int.TryParse(s, out v) ? v : 0; }

        public static string StatusText(int s)
        {
            switch (s)
            {
                case 400: return "400 Bad Request";
                case 401: return "401 Unauthorized";
                case 403: return "403 Forbidden";
                case 404: return "404 Not Found";
                case 408: return "408 Timeout";
                case 440: return "440 Login Timeout";
                case 500: return "500 Server Error";
                case 502: return "502 Bad Gateway";
                case 503: return "503 Unavailable";
                case 504: return "504 Gateway Timeout";
            }
            return s.ToString();
        }

        public static string VDirFromUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return "Other";
            string u = url.TrimStart('/').ToLowerInvariant();
            int i = u.IndexOfAny(new char[] { '/', '?' });
            string seg = i < 0 ? u : u.Substring(0, i);
            switch (seg)
            {
                case "ews": return "Ews";
                case "owa": return "Owa";
                case "ecp": return "Ecp";
                case "mapi": return "Mapi";
                case "oab": return "Oab";
                case "autodiscover": return "Autodiscover";
                case "microsoft-server-activesync": return "Eas";
                case "powershell": return "PowerShell";
                case "rpc": return "RpcHttp";
                case "rest": return "Rest";
                case "api": return "OwaApi";
            }
            return "Other";
        }
    }

    /// <summary>Parses Exchange HttpProxy CSV logs and IIS W3C logs into <see cref="LogEntry"/>.</summary>
    public static class LogParser
    {
        public static List<LogEntry> ParseFile(string path, string server, string tier, string source, string vdir, DateTime since, CancellationToken ct)
        {
            List<LogEntry> list = new List<LogEntry>();
            bool csv = source == "HttpProxy";
            string[] fields = null;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader sr = new StreamReader(fs))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    ct.ThrowIfCancellationRequested();
                    if (line.Length == 0) continue;
                    if (line[0] == '#')
                    {
                        if (line.StartsWith("#Fields:", StringComparison.OrdinalIgnoreCase))
                            fields = csv ? line.Substring(8).Trim().Split(',') : line.Substring(8).Trim().Split(' ');
                        continue;
                    }
                    if (fields == null) continue;
                    try
                    {
                        string[] v = csv ? ParserUtil.SplitCsv(line).ToArray() : line.Split(' ');
                        Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        for (int i = 0; i < fields.Length && i < v.Length; i++) d[fields[i]] = v[i];
                        LogEntry e = csv ? FromProxy(d) : FromIis(d);
                        if (e == null || e.Time < since) continue;
                        e.Server = server; e.Tier = tier; e.Source = source; e.File = Path.GetFileName(path);
                        if (csv) e.VDir = vdir;
                        Classify(e);
                        list.Add(e);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch { /* skip malformed line */ }
                }
            }
            return list;
        }

        private static string G(Dictionary<string, string> d, string k)
        {
            string v; return d.TryGetValue(k, out v) ? v : "";
        }

        private static LogEntry FromProxy(Dictionary<string, string> d)
        {
            DateTime t;
            if (!DateTime.TryParse(G(d, "DateTime"), null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out t)) return null;
            LogEntry e = new LogEntry();
            e.Time = t;
            e.User = G(d, "AuthenticatedUser"); if (e.User == "") e.User = G(d, "AnchorMailbox");
            e.ClientIp = G(d, "ClientIpAddress");
            e.Method = G(d, "Method");
            e.Url = G(d, "UrlStem");
            e.Status = ParserUtil.ToInt(G(d, "HttpStatus"));
            e.BackendStatus = ParserUtil.ToInt(G(d, "BackEndStatus"));
            e.ErrorCode = G(d, "ErrorCode");
            e.ProxyAction = G(d, "ProxyAction");
            e.TargetServer = G(d, "TargetServer");
            e.Latency = G(d, "TotalRequestTime");
            string ge = G(d, "GenericErrors");
            e.Details = (G(d, "RoutingHint") + " " + ge + " " + G(d, "UserAgent")).Trim();
            if (ge != "") e.ErrorCode = (e.ErrorCode + " " + ge).Trim();
            return e;
        }

        private static LogEntry FromIis(Dictionary<string, string> d)
        {
            DateTime t;
            if (!DateTime.TryParse(G(d, "date") + " " + G(d, "time"), null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out t)) return null;
            LogEntry e = new LogEntry();
            e.Time = t;
            e.User = G(d, "cs-username"); if (e.User == "-") e.User = "";
            e.ClientIp = G(d, "c-ip");
            e.Method = G(d, "cs-method");
            e.Url = G(d, "cs-uri-stem");
            e.Status = ParserUtil.ToInt(G(d, "sc-status"));
            e.BackendStatus = 0;
            string sub = G(d, "sc-substatus"), win = G(d, "sc-win32-status");
            e.ErrorCode = (sub != "" && sub != "0" ? "sub=" + sub : "") + (win != "" && win != "0" ? " win32=" + win : "");
            e.ErrorCode = e.ErrorCode.Trim();
            e.Latency = G(d, "time-taken");
            e.VDir = ParserUtil.VDirFromUrl(e.Url);
            e.Details = G(d, "cs(User-Agent)").Replace('+', ' ');
            return e;
        }

        private static void Classify(LogEntry e)
        {
            bool noErrCode = string.IsNullOrEmpty(e.ErrorCode) || e.ErrorCode.Trim().Equals("None", StringComparison.OrdinalIgnoreCase);
            e.IsRedirect = (e.Status >= 300 && e.Status < 400 && e.Status != 304) ||
                (e.ProxyAction != null && e.ProxyAction.IndexOf("redirect", StringComparison.OrdinalIgnoreCase) >= 0);
            e.IsProxy = e.Source == "HttpProxy" && !string.IsNullOrEmpty(e.TargetServer) &&
                (e.ProxyAction == null || e.ProxyAction.IndexOf("redirect", StringComparison.OrdinalIgnoreCase) < 0);
            if (e.Status >= 400 || e.BackendStatus >= 400)
            {
                e.IsError = true;
                int s = e.Status >= 400 ? e.Status : e.BackendStatus;
                e.Kind = (e.Status < 400 ? "Backend " : "") + ParserUtil.StatusText(s);
            }
            else if (e.Source == "HttpProxy" && !noErrCode)
            {
                e.IsError = true;
                e.Kind = "ProxyError " + e.ErrorCode.Split(' ')[0];
            }
            else e.Kind = "";
        }
    }
}
