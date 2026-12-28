using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using ExchangeTroubleshooter.Core;

namespace ExchangeTroubleshooter.Logs
{
    public class LogFilter
    {
        public string Kind = "", User = "", Server = "", VDir = "", Text = "";
        public string Mode = "All"; // All, Errors, Proxy, Redirect

        public IEnumerable<LogEntry> Apply(IEnumerable<LogEntry> src)
        {
            foreach (LogEntry e in src)
            {
                if (Mode == "Errors" && !e.IsError) continue;
                if (Mode == "Proxy" && !e.IsProxy) continue;
                if (Mode == "Redirect" && !e.IsRedirect) continue;
                if (Kind != "" && e.Kind != Kind) continue;
                if (Server != "" && e.Server != Server) continue;
                if (VDir != "" && e.VDir != VDir) continue;
                if (User != "" && (e.User ?? "").IndexOf(User, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (Text != "" && ((e.Url ?? "") + " " + e.Details + " " + e.ErrorCode + " " + e.ClientIp + " " + e.TargetServer).IndexOf(Text, StringComparison.OrdinalIgnoreCase) < 0) continue;
                yield return e;
            }
        }
    }

    public static class Analyzer
    {
        public static string Summary(IList<LogEntry> items)
        {
            StringBuilder sb = new StringBuilder();
            int err = items.Count(x => x.IsError), prx = items.Count(x => x.IsProxy), red = items.Count(x => x.IsRedirect);
            sb.AppendLine("Requests: " + items.Count + "   Errors: " + err + "   Proxied: " + prx + "   Redirects: " + red);
            sb.AppendLine("Users impacted: " + items.Where(x => x.IsError && !string.IsNullOrEmpty(x.User)).Select(x => x.User.ToLowerInvariant()).Distinct().Count());
            Section(sb, "Top error kinds", items.Where(x => x.IsError).GroupBy(x => x.Kind));
            Section(sb, "Errors by virtual directory", items.Where(x => x.IsError).GroupBy(x => x.VDir));
            Section(sb, "Errors by server", items.Where(x => x.IsError).GroupBy(x => x.Server));
            Section(sb, "Top impacted users", items.Where(x => x.IsError && !string.IsNullOrEmpty(x.User)).GroupBy(x => x.User));
            Section(sb, "Redirect/Proxy by target server", items.Where(x => (x.IsProxy || x.IsRedirect) && !string.IsNullOrEmpty(x.TargetServer)).GroupBy(x => x.TargetServer));
            return sb.ToString();
        }

        private static void Section(StringBuilder sb, string title, IEnumerable<IGrouping<string, LogEntry>> g)
        {
            sb.AppendLine();
            sb.AppendLine("== " + title + " ==");
            foreach (var x in g.OrderByDescending(a => a.Count()).Take(10))
                sb.AppendLine("  " + x.Count().ToString().PadLeft(7) + "  " + x.Key);
        }
    }

    public static class Exporter
    {
        public static void Csv(string path, DataTable t)
        {
            StringBuilder sb = new StringBuilder();
            List<string> h = new List<string>();
            foreach (DataColumn c in t.Columns) h.Add(Esc(c.ColumnName));
            sb.AppendLine(string.Join(",", h.ToArray()));
            foreach (DataRow r in t.Rows)
            {
                List<string> v = new List<string>();
                foreach (object o in r.ItemArray) v.Add(Esc(Convert.ToString(o)));
                sb.AppendLine(string.Join(",", v.ToArray()));
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        public static void Html(string path, string title, DataTable t, string summary)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<html><head><meta charset='utf-8'><title>" + WebUtility.HtmlEncode(title) + "</title><style>body{font-family:Segoe UI;font-size:12px}table{border-collapse:collapse}td,th{border:1px solid #ccc;padding:3px 6px}th{background:#0b5cad;color:#fff}tr.err td{background:#fde2e2}tr.red td{background:#ffe9c7}tr.prx td{background:#e3f0ff}</style></head><body>");
            sb.Append("<h2>" + WebUtility.HtmlEncode(title) + "</h2><p>Generated " + DateTime.Now + "</p>");
            if (!string.IsNullOrEmpty(summary)) sb.Append("<pre>" + WebUtility.HtmlEncode(summary) + "</pre>");
            sb.Append("<table><tr>");
            foreach (DataColumn c in t.Columns) sb.Append("<th>" + WebUtility.HtmlEncode(c.ColumnName) + "</th>");
            sb.Append("</tr>");
            foreach (DataRow r in t.Rows)
            {
                string cls = "";
                if (t.Columns.Contains("IsError") && Convert.ToString(r["IsError"]) == "True") cls = "err";
                else if (t.Columns.Contains("IsRedirect") && Convert.ToString(r["IsRedirect"]) == "True") cls = "red";
                else if (t.Columns.Contains("IsProxy") && Convert.ToString(r["IsProxy"]) == "True") cls = "prx";
                sb.Append("<tr class='" + cls + "'>");
                foreach (object o in r.ItemArray) sb.Append("<td>" + WebUtility.HtmlEncode(Convert.ToString(o)) + "</td>");
                sb.Append("</tr>");
            }
            sb.Append("</table></body></html>");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        public static DataTable ToTable(IEnumerable<LogEntry> items)
        {
            DataTable t = new DataTable("Logs");
            string[] cols = { "Time", "Server", "Tier", "Source", "VDir", "User", "ClientIp", "Method", "Url", "Status", "BackendStatus", "ErrorCode", "ProxyAction", "TargetServer", "Latency", "Kind", "IsError", "IsRedirect", "IsProxy", "Details" };
            foreach (string c in cols) t.Columns.Add(c, typeof(string));
            foreach (LogEntry e in items)
                t.Rows.Add(e.Time.ToString("yyyy-MM-dd HH:mm:ss"), e.Server, e.Tier, e.Source, e.VDir, e.User, e.ClientIp, e.Method, e.Url,
                    e.Status, e.BackendStatus, e.ErrorCode, e.ProxyAction, e.TargetServer, e.Latency, e.Kind, e.IsError, e.IsRedirect, e.IsProxy, e.Details);
            return t;
        }

        public static DataTable AutodiscoverToTable(AutodiscoverSimulationResult res)
        {
            DataTable t = new DataTable("AutodiscoverSteps");
            string[] cols = { "Step", "Stage", "TargetUrl", "ResolvedIps", "HttpStatus", "TimeMs", "Result", "BackendServer", "FrontendServer", "RequestId" };
            foreach (string c in cols) t.Columns.Add(c, typeof(string));
            if (res != null)
            {
                foreach (AutodiscoverStepResult s in res.Steps)
                {
                    t.Rows.Add(s.StepNumber, s.StageName, s.TargetUrl, s.ResolvedIps, s.HttpStatusDescription, s.TotalTimeMs, s.ResultSummary, s.CalculatedBETarget, s.FrontendServer, s.RequestId);
                }
            }
            return t;
        }

        public static void AutodiscoverCsv(string path, AutodiscoverSimulationResult res)
        {
            Csv(path, AutodiscoverToTable(res));
        }

        public static void AutodiscoverHtml(string path, AutodiscoverSimulationResult res)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>Autodiscover Diagnostic Report - " + WebUtility.HtmlEncode(res.EmailAddress) + "</title>");
            sb.Append("<style>");
            sb.Append("body{font-family:'Segoe UI',sans-serif;font-size:13px;line-height:1.5;color:#333;margin:20px;background:#f8f9fa}");
            sb.Append(".card{background:#fff;border-radius:4px;box-shadow:0 1px 3px rgba(0,0,0,0.12);padding:18px;margin-bottom:18px;border-left:4px solid #0078d4}");
            sb.Append(".card-success{border-left-color:#107c41}.card-danger{border-left-color:#d83b01}");
            sb.Append("h1{margin-top:0;font-size:20px;color:#106ebe}h2{font-size:16px;color:#323130;margin-top:16px;border-bottom:1px solid #edebe9;padding-bottom:6px}");
            sb.Append("table{border-collapse:collapse;width:100%;margin-top:8px;margin-bottom:12px;background:#fff}");
            sb.Append("th,td{border:1px solid #e1dfdd;padding:7px 10px;text-align:left;vertical-align:top}");
            sb.Append("th{background:#f3f2f1;font-weight:600;color:#323130}");
            sb.Append("tr.success{background:#eaf7ee}tr.warning{background:#fff9e6}tr.danger{background:#fde7e9}");
            sb.Append(".badge{display:inline-block;padding:2px 7px;border-radius:3px;font-size:11px;font-weight:600;text-transform:uppercase}");
            sb.Append(".badge-success{background:#107c41;color:#fff}.badge-danger{background:#d83b01;color:#fff}.badge-warning{background:#ffaa44;color:#201f1e}");
            sb.Append("pre{background:#f3f2f1;border:1px solid #e1dfdd;border-radius:3px;padding:10px;overflow:auto;font-family:Consolas,monospace;font-size:12px;max-height:350px}");
            sb.Append(".trace-block{background:#faf9f8;border:1px solid #edebe9;padding:12px;margin-top:10px;border-radius:4px}");
            sb.Append("</style></head><body>");

            // Header Banner
            string bannerClass = res.Succeeded ? "card card-success" : "card card-danger";
            sb.Append("<div class='" + bannerClass + "'>");
            sb.Append("<h1>Outlook Autodiscover Diagnostic Report</h1>");
            sb.Append("<p><strong>Target Email:</strong> " + WebUtility.HtmlEncode(res.EmailAddress) + " &nbsp;|&nbsp; <strong>Date:</strong> " + res.Timestamp.ToString("yyyy-MM-dd HH:mm:ss") + "</p>");
            sb.Append("<p><strong>Status:</strong> <span class='badge " + (res.Succeeded ? "badge-success'>SUCCESS" : "badge-danger'>FAILED") + "</span> &nbsp; " + WebUtility.HtmlEncode(res.OverallSummary) + "</p>");
            sb.Append("</div>");

            // Discovered Configuration (if available)
            if (res.ParsedResponse != null)
            {
                sb.Append("<div class='card'>");
                sb.Append("<h2>Discovered Exchange Configuration</h2>");
                sb.Append("<table><tr><th width='25%'>Setting</th><th>Value</th></tr>");
                if (!string.IsNullOrEmpty(res.ParsedResponse.UserDisplayName))
                    sb.Append("<tr><td>User Display Name</td><td>" + WebUtility.HtmlEncode(res.ParsedResponse.UserDisplayName) + "</td></tr>");
                if (!string.IsNullOrEmpty(res.ParsedResponse.UserEmail))
                    sb.Append("<tr><td>User Primary SMTP</td><td>" + WebUtility.HtmlEncode(res.ParsedResponse.UserEmail) + "</td></tr>");
                if (!string.IsNullOrEmpty(res.ParsedResponse.UserLegacyDN))
                    sb.Append("<tr><td>User LegacyDN</td><td>" + WebUtility.HtmlEncode(res.ParsedResponse.UserLegacyDN) + "</td></tr>");
                if (!string.IsNullOrEmpty(res.ParsedResponse.MailboxServer))
                    sb.Append("<tr><td>Mailbox Server</td><td>" + WebUtility.HtmlEncode(res.ParsedResponse.MailboxServer) + "</td></tr>");
                if (!string.IsNullOrEmpty(res.ParsedResponse.MailboxDatabase))
                    sb.Append("<tr><td>Mailbox Database</td><td>" + WebUtility.HtmlEncode(res.ParsedResponse.MailboxDatabase) + "</td></tr>");
                if (!string.IsNullOrEmpty(res.ParsedResponse.RedirectTarget))
                    sb.Append("<tr><td>Redirect Target (" + res.ParsedResponse.Action + ")</td><td>" + WebUtility.HtmlEncode(res.ParsedResponse.RedirectTarget) + "</td></tr>");

                foreach (var kvp in res.ParsedResponse.InternalUrls)
                    sb.Append("<tr><td>" + WebUtility.HtmlEncode(kvp.Key) + "</td><td><code>" + WebUtility.HtmlEncode(kvp.Value) + "</code></td></tr>");
                foreach (var kvp in res.ParsedResponse.ExternalUrls)
                    sb.Append("<tr><td>" + WebUtility.HtmlEncode(kvp.Key) + "</td><td><code>" + WebUtility.HtmlEncode(kvp.Value) + "</code></td></tr>");
                foreach (var kvp in res.ParsedResponse.ProtocolSettings)
                    sb.Append("<tr><td>" + WebUtility.HtmlEncode(kvp.Key) + "</td><td>" + WebUtility.HtmlEncode(kvp.Value) + "</td></tr>");

                sb.Append("</table></div>");
            }

            // Steps Pipeline
            sb.Append("<div class='card'>");
            sb.Append("<h2>Outlook Discovery Pipeline & Results</h2>");
            sb.Append("<table><tr><th>#</th><th>Stage</th><th>Target URL / Host</th><th>Resolved IPs</th><th>HTTP Status</th><th>Latency</th><th>Result</th></tr>");
            foreach (AutodiscoverStepResult s in res.Steps)
            {
                string rowCls = s.Success ? "success" : (s.HttpStatusCode == 401 || s.HttpStatusCode == 302 ? "warning" : "danger");
                sb.Append("<tr class='" + rowCls + "'>");
                sb.Append("<td>" + s.StepNumber + "</td>");
                sb.Append("<td><strong>" + WebUtility.HtmlEncode(s.StageName) + "</strong></td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(s.TargetUrl) + "</td>");
                sb.Append("<td><code>" + WebUtility.HtmlEncode(s.ResolvedIps) + "</code></td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(s.HttpStatusDescription) + "</td>");
                sb.Append("<td>" + s.TotalTimeMs + " ms</td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(s.ResultSummary) + "</td>");
                sb.Append("</tr>");
            }
            sb.Append("</table></div>");

            // Deep Network & HTTP Traffic Trace per step
            sb.Append("<div class='card'>");
            sb.Append("<h2>Network Traffic, SSL & HTTP Details</h2>");
            foreach (AutodiscoverStepResult s in res.Steps)
            {
                sb.Append("<div class='trace-block'>");
                sb.Append("<h3>Step " + s.StepNumber + ": " + WebUtility.HtmlEncode(s.StageName) + " (" + WebUtility.HtmlEncode(s.TargetUrl) + ")</h3>");
                sb.Append("<p><strong>Host:</strong> " + WebUtility.HtmlEncode(s.Host) + " &nbsp;|&nbsp; <strong>Resolved IP(s):</strong> " + WebUtility.HtmlEncode(s.ResolvedIps) + " (DNS: " + s.DnsTimeMs + " ms) &nbsp;|&nbsp; <strong>Latency:</strong> " + s.TotalTimeMs + " ms</p>");

                if (s.SslCert != null)
                {
                    sb.Append("<p><strong>SSL/TLS Certificate:</strong> " + (s.SslCert.IsValid ? "<span class='badge badge-success'>Trusted</span>" : "<span class='badge badge-danger'>Validation Issue</span>") + " " + WebUtility.HtmlEncode(s.SslCert.ValidationErrors) + "</p>");
                    sb.Append("<pre>" + WebUtility.HtmlEncode(s.SslCert.ToString()) + "</pre>");
                }

                if (s.RequestHeaders.Count > 0)
                {
                    sb.Append("<h4>HTTP Request Sent</h4>");
                    StringBuilder reqText = new StringBuilder();
                    reqText.AppendLine(s.RequestMethod + " " + s.TargetUrl + " HTTP/1.1");
                    foreach (var h in s.RequestHeaders) reqText.AppendLine(h.Key + ": " + h.Value);
                    if (!string.IsNullOrEmpty(s.RequestBody)) reqText.AppendLine("\r\n" + s.RequestBody);
                    sb.Append("<pre>" + WebUtility.HtmlEncode(reqText.ToString()) + "</pre>");
                }

                if (s.ResponseHeaders.Count > 0 || !string.IsNullOrEmpty(s.ResponseBody))
                {
                    sb.Append("<h4>HTTP Response Received (" + WebUtility.HtmlEncode(s.HttpStatusDescription) + ")</h4>");
                    StringBuilder respText = new StringBuilder();
                    if (!string.IsNullOrEmpty(s.CalculatedBETarget)) respText.AppendLine("X-CalculatedBETarget (Backend): " + s.CalculatedBETarget);
                    if (!string.IsNullOrEmpty(s.FrontendServer)) respText.AppendLine("X-FEServer (Frontend CAS): " + s.FrontendServer);
                    if (!string.IsNullOrEmpty(s.BackendServer)) respText.AppendLine("X-BEServer: " + s.BackendServer);
                    if (!string.IsNullOrEmpty(s.RequestId)) respText.AppendLine("request-id: " + s.RequestId);
                    foreach (var h in s.ResponseHeaders) respText.AppendLine(h.Key + ": " + h.Value);
                    if (!string.IsNullOrEmpty(s.ResponseBody)) respText.AppendLine("\r\n" + s.ResponseBody);
                    sb.Append("<pre>" + WebUtility.HtmlEncode(respText.ToString()) + "</pre>");
                }
                sb.Append("</div>");
            }
            sb.Append("</div>");

            // Raw response if available
            if (res.SuccessfulStep != null && !string.IsNullOrEmpty(res.SuccessfulStep.ResponseBody))
            {
                sb.Append("<div class='card'>");
                sb.Append("<h2>Raw Autodiscover Response XML/JSON</h2>");
                sb.Append("<pre>" + WebUtility.HtmlEncode(res.SuccessfulStep.ResponseBody) + "</pre>");
                sb.Append("</div>");
            }

            sb.Append("</body></html>");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        public static DataTable UserTraceToTable(UserTraceResult res)
        {
            DataTable t = new DataTable("UserConnectionTrace");
            string[] cols = { "Hop", "Tier", "Stage", "TargetServer", "Port", "LocalSocket", "RemoteSocket", "HttpStatus", "LatencyMs", "ExchangeBackend", "Result", "ReasonBehindError" };
            foreach (string c in cols) t.Columns.Add(c, typeof(string));
            if (res != null)
            {
                foreach (TraceHop h in res.Hops)
                {
                    t.Rows.Add(
                        h.HopNumber,
                        h.Tier,
                        h.StageName,
                        h.TargetServer,
                        h.TargetPort,
                        h.LocalEndpoint,
                        h.RemoteEndpoint,
                        h.HttpStatusDescription,
                        h.TotalLatencyMs,
                        h.ExchangeBackend ?? "-",
                        h.ErrorSummary,
                        h.HighlightedReason
                    );
                }
            }
            return t;
        }

        public static void UserTraceCsv(string path, UserTraceResult res)
        {
            Csv(path, UserTraceToTable(res));
        }

        public static void UserTraceHtml(string path, UserTraceResult res)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>User Connection Trace (FE-to-BE) - " + WebUtility.HtmlEncode(res.UserIdentity) + "</title>");
            sb.Append("<style>");
            sb.Append("body{font-family:'Segoe UI',sans-serif;font-size:13px;line-height:1.5;color:#333;margin:20px;background:#f8f9fa}");
            sb.Append(".card{background:#fff;border-radius:4px;box-shadow:0 1px 3px rgba(0,0,0,0.12);padding:18px;margin-bottom:18px;border-left:4px solid #0078d4}");
            sb.Append(".card-success{border-left-color:#107c41}.card-danger{border-left-color:#d83b01}.card-warn{border-left-color:#ffaa44}");
            sb.Append("h1{margin-top:0;font-size:20px;color:#106ebe}h2{font-size:16px;color:#323130;margin-top:16px;border-bottom:1px solid #edebe9;padding-bottom:6px}");
            sb.Append("table{border-collapse:collapse;width:100%;margin-top:8px;margin-bottom:12px;background:#fff}");
            sb.Append("th,td{border:1px solid #e1dfdd;padding:7px 10px;text-align:left;vertical-align:top;font-size:12px}");
            sb.Append("th{background:#f3f2f1;font-weight:600;color:#323130}");
            sb.Append("tr.success{background:#eaf7ee}tr.danger{background:#fde7e9}tr.warning{background:#fff9e6}");
            sb.Append(".badge{display:inline-block;padding:2px 7px;border-radius:3px;font-size:11px;font-weight:600;text-transform:uppercase}");
            sb.Append(".badge-success{background:#107c41;color:#fff}.badge-danger{background:#d83b01;color:#fff}.badge-warning{background:#ffaa44;color:#201f1e}");
            sb.Append("pre{background:#f3f2f1;border:1px solid #e1dfdd;border-radius:3px;padding:10px;overflow:auto;font-family:Consolas,monospace;font-size:11.5px;max-height:300px}");
            sb.Append(".trace-block{background:#faf9f8;border:1px solid #edebe9;padding:12px;margin-top:10px;border-radius:4px}");
            sb.Append(".reason-box{background:#fdf3f2;border:1px solid #f1c2be;padding:12px;border-radius:4px;margin-top:8px;color:#a80000}");
            sb.Append(".remediation-box{background:#e8f4fc;border:1px solid #bce1f8;padding:12px;border-radius:4px;margin-top:8px;color:#004e8c}");
            sb.Append("</style></head><body>");

            string bannerClass = res.OverallSuccess ? "card card-success" : "card card-danger";
            sb.Append("<div class='" + bannerClass + "'>");
            sb.Append("<h1>Exchange User Connection Trace: Frontend to Backend</h1>");
            sb.Append("<p><strong>Target User:</strong> " + WebUtility.HtmlEncode(res.UserIdentity) +
                      " &nbsp;|&nbsp; <strong>Service:</strong> " + WebUtility.HtmlEncode(res.Service.Name) +
                      " &nbsp;|&nbsp; <strong>Frontend CAS:</strong> " + WebUtility.HtmlEncode(res.TargetFrontend ?? "-") +
                      " &nbsp;|&nbsp; <strong>Backend Mailbox:</strong> " + WebUtility.HtmlEncode(res.TargetBackend ?? "-") +
                      " &nbsp;|&nbsp; <strong>Date:</strong> " + res.Timestamp.ToString("yyyy-MM-dd HH:mm:ss") + "</p>");
            sb.Append("<p><strong>Verdict:</strong> <span class='badge " + (res.OverallSuccess ? "badge-success'>SUCCESS" : "badge-danger'>FAILED") + "</span> &nbsp; " +
                      "<strong>" + WebUtility.HtmlEncode(res.HighlightVerdict) + "</strong></p>");
            sb.Append("</div>");

            // Error & Reason Banner if failed
            if (!string.IsNullOrEmpty(res.ReasonBehindError))
            {
                sb.Append("<div class='card'>");
                sb.Append("<h2>Root Cause Diagnosis & Reason Behind Error</h2>");
                sb.Append("<div class='reason-box'><strong>Reason Behind Error:</strong><br/><pre style='background:none;border:none;color:#a80000;padding:4px 0;margin:0;'>" + WebUtility.HtmlEncode(res.ReasonBehindError) + "</pre></div>");
                if (!string.IsNullOrEmpty(res.RecommendedAction))
                {
                    sb.Append("<div class='remediation-box'><strong>Recommended Remediation:</strong><br/><pre style='background:none;border:none;color:#004e8c;padding:4px 0;margin:0;'>" + WebUtility.HtmlEncode(res.RecommendedAction) + "</pre></div>");
                }
                sb.Append("</div>");
            }

            // Hops Sequence Table
            sb.Append("<div class='card'>");
            sb.Append("<h2>Frontend-to-Backend Call Sequence</h2>");
            sb.Append("<table><tr><th>#</th><th>Tier</th><th>Stage</th><th>Target Server</th><th>Port</th><th>Client Socket</th><th>Server Socket</th><th>Status</th><th>Latency</th><th>Backend Server</th><th>Result</th></tr>");
            foreach (TraceHop h in res.Hops)
            {
                string rowCls = h.Success ? "success" : "danger";
                sb.Append("<tr class='" + rowCls + "'>");
                sb.Append("<td>" + h.HopNumber + "</td>");
                sb.Append("<td><strong>" + WebUtility.HtmlEncode(h.Tier) + "</strong></td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(h.StageName) + "</td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(h.TargetServer) + "</td>");
                sb.Append("<td>" + h.TargetPort + "</td>");
                sb.Append("<td><code>" + WebUtility.HtmlEncode(h.LocalEndpoint) + "</code></td>");
                sb.Append("<td><code>" + WebUtility.HtmlEncode(h.RemoteEndpoint) + "</code></td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(h.HttpStatusDescription) + "</td>");
                sb.Append("<td>" + h.TotalLatencyMs + "ms</td>");
                sb.Append("<td><code>" + WebUtility.HtmlEncode(h.ExchangeBackend ?? "-") + "</code></td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(h.ErrorSummary) + "</td>");
                sb.Append("</tr>");
            }
            sb.Append("</table></div>");

            // Technical Details per Hop
            sb.Append("<div class='card'>");
            sb.Append("<h2>Detailed Network & Protocol Inspection</h2>");
            foreach (TraceHop h in res.Hops)
            {
                sb.Append("<div class='trace-block'>");
                sb.Append("<h3>Hop " + h.HopNumber + ": " + WebUtility.HtmlEncode(h.StageName) + "</h3>");
                sb.Append("<p><strong>Target:</strong> " + WebUtility.HtmlEncode(h.TargetUrl) + " &nbsp;|&nbsp; <strong>Socket:</strong> " +
                    WebUtility.HtmlEncode(h.LocalEndpoint) + " -&gt; " + WebUtility.HtmlEncode(h.RemoteEndpoint) + " &nbsp;|&nbsp; <strong>Status:</strong> " + WebUtility.HtmlEncode(h.HttpStatusDescription) + "</p>");

                if (!string.IsNullOrEmpty(h.HighlightedReason))
                {
                    sb.Append("<div class='reason-box'><strong>Diagnosis for Hop " + h.HopNumber + ":</strong> " + WebUtility.HtmlEncode(h.HighlightedReason) + "</div>");
                }

                if (h.SslCertificate != null)
                {
                    sb.Append("<h4>SSL / TLS Certificate</h4><pre>" + WebUtility.HtmlEncode(h.SslCertificate.ToString()) + "</pre>");
                }

                if (h.RequestHeaders.Count > 0)
                {
                    sb.Append("<h4>HTTP Request (" + WebUtility.HtmlEncode(h.Method) + ")</h4><pre>");
                    sb.AppendLine(h.Method + " " + h.TargetUrl + " HTTP/1.1");
                    foreach (var kvp in h.RequestHeaders) sb.AppendLine(kvp.Key + ": " + kvp.Value);
                    if (!string.IsNullOrEmpty(h.RequestBody)) sb.AppendLine("\r\n" + h.RequestBody);
                    sb.Append("</pre>");
                }

                if (h.ResponseHeaders.Count > 0 || !string.IsNullOrEmpty(h.ResponseBody))
                {
                    sb.Append("<h4>HTTP Response</h4><pre>");
                    sb.AppendLine(h.HttpStatusDescription);
                    if (!string.IsNullOrEmpty(h.ExchangeBackend)) sb.AppendLine("X-CalculatedBETarget: " + h.ExchangeBackend);
                    if (!string.IsNullOrEmpty(h.ExchangeFrontend)) sb.AppendLine("X-FEServer: " + h.ExchangeFrontend);
                    if (!string.IsNullOrEmpty(h.RequestId)) sb.AppendLine("request-id: " + h.RequestId);
                    if (!string.IsNullOrEmpty(h.BackendHttpStatus)) sb.AppendLine("X-BackEndHttpStatus: " + h.BackendHttpStatus);
                    foreach (var kvp in h.ResponseHeaders) sb.AppendLine(kvp.Key + ": " + kvp.Value);
                    if (!string.IsNullOrEmpty(h.ResponseBody)) sb.AppendLine("\r\n" + h.ResponseBody);
                    sb.Append("</pre>");
                }

                sb.Append("</div>");
            }
            sb.Append("</div>");

            // Correlated Logs if present
            if (res.CorrelatedLogEntries.Count > 0)
            {
                sb.Append("<div class='card'>");
                sb.Append("<h2>Correlated Log Records (" + res.CorrelatedLogEntries.Count + " entries)</h2>");
                sb.Append("<table><tr><th>Time</th><th>Server</th><th>Tier</th><th>Source</th><th>VDir</th><th>Status</th><th>BE Status</th><th>Error Code</th><th>Target Backend</th></tr>");
                foreach (LogEntry le in res.CorrelatedLogEntries)
                {
                    string rowCls = le.IsError ? "danger" : (le.IsRedirect ? "warning" : "success");
                    sb.Append("<tr class='" + rowCls + "'>");
                    sb.Append("<td>" + le.Time.ToString("yyyy-MM-dd HH:mm:ss") + "</td>");
                    sb.Append("<td>" + WebUtility.HtmlEncode(le.Server) + "</td>");
                    sb.Append("<td>" + WebUtility.HtmlEncode(le.Tier) + "</td>");
                    sb.Append("<td>" + WebUtility.HtmlEncode(le.Source) + "</td>");
                    sb.Append("<td>" + WebUtility.HtmlEncode(le.VDir) + "</td>");
                    sb.Append("<td>" + le.Status + "</td>");
                    sb.Append("<td>" + (le.BackendStatus > 0 ? le.BackendStatus.ToString() : "-") + "</td>");
                    sb.Append("<td>" + WebUtility.HtmlEncode(le.ErrorCode) + "</td>");
                    sb.Append("<td><code>" + WebUtility.HtmlEncode(le.TargetServer ?? "-") + "</code></td>");
                    sb.Append("</tr>");
                }
                sb.Append("</table></div>");
            }

            sb.Append("</body></html>");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static string Esc(string s)
        {
            s = s ?? "";
            // neutralise CSV/Excel formula injection
            if (s.Length > 0 && (s[0] == '=' || s[0] == '+' || s[0] == '@')) s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}
