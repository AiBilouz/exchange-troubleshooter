using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using ExchangeTroubleshooter.Core;

namespace ExchangeTroubleshooter.Logs
{
    public class CollectOptions
    {
        public int Hours = 4;
        public bool IncludeIis = true;
        public List<string> VDirs = new List<string>();
        public string DefaultInstallPath = @"C:\Program Files\Microsoft\Exchange Server\V15";
        public string IisLogPath = @"C:\inetpub\logs\LogFiles";
        public string LocalFolder = Log.CollectedFolder;
    }

    public class CollectResult
    {
        public List<LogEntry> Entries = new List<LogEntry>();
        public List<string> Problems = new List<string>();
        public int Files;
    }

    /// <summary>Copies frontend/backend logs from remote servers via admin shares and parses them.</summary>
    public static class LogCollector
    {
        public static readonly string[] ProxyVDirs = { "Autodiscover", "Eas", "Ecp", "Ews", "Mapi", "Oab", "Owa", "OwaCalendar", "PowerShell", "RpcHttp", "OutlookService", "Rest" };

        public static string ToUnc(string server, string localPath)
        {
            if (localPath.Length > 2 && localPath[1] == ':')
                return @"\\" + server + @"\" + localPath[0] + "$" + localPath.Substring(2);
            return localPath;
        }

        public static CollectResult Collect(ExchangeServerInfo srv, CollectOptions o, Action<string> progress, CancellationToken ct)
        {
            CollectResult res = new CollectResult();
            string host = srv.Fqdn;
            DateTime since = DateTime.UtcNow.AddHours(-o.Hours);
            string install = string.IsNullOrEmpty(srv.InstallPath) ? o.DefaultInstallPath : srv.InstallPath;

            // Frontend/proxy logs (HttpProxy\<vdir>) - these are the Frontend tier and (on Mailbox role) Backend tier
            string proxyRoot = ToUnc(host, Path.Combine(install, @"Logging\HttpProxy"));
            foreach (string vd in o.VDirs)
            {
                ct.ThrowIfCancellationRequested();
                string dir = Path.Combine(proxyRoot, vd);
                CollectDir(srv, dir, "*.LOG", "Frontend", "HttpProxy", vd, o, since, res, progress, ct);
            }
            if (o.IncludeIis)
            {
                string iisRoot = ToUnc(host, o.IisLogPath);
                CollectDir(srv, Path.Combine(iisRoot, "W3SVC1"), "*.log", "Frontend", "IIS", "", o, since, res, progress, ct);
                CollectDir(srv, Path.Combine(iisRoot, "W3SVC2"), "*.log", "Backend", "IIS", "", o, since, res, progress, ct);
            }
            return res;
        }

        private static void CollectDir(ExchangeServerInfo srv, string dir, string pattern, string tier, string source, string vdir,
            CollectOptions o, DateTime since, CollectResult res, Action<string> progress, CancellationToken ct)
        {
            try
            {
                if (!Directory.Exists(dir))
                {
                    res.Problems.Add(srv.Fqdn + ": folder not found or inaccessible: " + dir);
                    Log.Warn("Folder missing: " + dir);
                    return;
                }
                string local = Path.Combine(o.LocalFolder, srv.Name, tier, string.IsNullOrEmpty(vdir) ? source : vdir);
                Directory.CreateDirectory(local);
                foreach (string f in Directory.GetFiles(dir, pattern))
                {
                    ct.ThrowIfCancellationRequested();
                    FileInfo fi = new FileInfo(f);
                    if (fi.LastWriteTimeUtc < since) continue;
                    try
                    {
                        string dest = Path.Combine(local, fi.Name);
                        if (progress != null) progress(srv.Name + ": " + tier + "/" + (vdir == "" ? source : vdir) + "/" + fi.Name);
                        try { File.Copy(f, dest, true); }
                        catch (IOException) { dest = f; } // file locked by writer: parse in place
                        res.Files++;
                        res.Entries.AddRange(LogParser.ParseFile(dest, srv.Name, tier, source, vdir, since, ct));
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        res.Problems.Add(srv.Fqdn + ": " + fi.Name + ": " + NetworkDiag.Explain(ex));
                        Log.Error("Collect file failed " + f, ex);
                    }
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                res.Problems.Add(srv.Fqdn + ": " + NetworkDiag.Explain(ex));
                Log.Error("Collect dir failed " + dir, ex);
            }
        }
    }
}
