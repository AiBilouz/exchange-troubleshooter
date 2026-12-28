using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.DirectoryServices;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Xml.Linq;

namespace OutlookConnectionSimulator
{
    public class FlowEvent
    {
        public DateTime Timestamp { get; set; }
        public string Phase { get; set; } // DNS, TCP, TLS, HTTP-REQ, HTTP-RESP, PINPOINT
        public string Summary { get; set; }
        public string Details { get; set; }
        public string Status { get; set; } // Success, Warning, Error, Info

        public FlowEvent()
        {
            Timestamp = DateTime.Now;
            Status = "Info";
        }

        public override string ToString()
        {
            return "[" + Timestamp.ToString("HH:mm:ss.fff") + "] [" + Phase.PadRight(9) + "] [" + Status.ToUpper().PadRight(7) + "] " + Summary;
        }
    }

    public class SslCertDetails
    {
        public string Subject { get; set; }
        public string Issuer { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }
        public string Thumbprint { get; set; }
        public List<string> SANs { get; set; }
        public bool IsValid { get; set; }
        public string Errors { get; set; }
        public bool HostnameMatches { get; set; }

        public SslCertDetails()
        {
            SANs = new List<string>();
            Errors = "None";
            HostnameMatches = true;
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Subject   : " + Subject);
            sb.AppendLine("Issuer    : " + Issuer);
            sb.AppendLine("Validity  : " + ValidFrom.ToString("yyyy-MM-dd HH:mm:ss") + " to " + ValidTo.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Status    : " + (IsValid ? "Trusted" : "Untrusted: " + Errors));
            sb.AppendLine("SAN Match : " + (HostnameMatches ? "Hostname covered in SAN list" : "WARNING: Hostname not found in SAN list!"));
            if (SANs.Count > 0)
                sb.AppendLine("SAN List  : " + string.Join(", ", SANs.ToArray()));
            return sb.ToString();
        }
    }

    public class UrlFilterOptions
    {
        public bool EnableScp = true;
        public bool EnableRootDomain = true;
        public bool EnableAutoDDomain = true;
        public bool EnableHttpRedirect = true;
        public bool EnableDnsSrv = true;
        public bool EnableOffice365 = true;

        public bool UseCustomUrlsOnly = false;
        public List<string> CustomUrls = new List<string>();
        public string ExcludeContaining = "";

        public int MaxRedirectHops = 2;
        public int TimeoutSeconds = 12;
        public bool BypassSslErrors = true;
        public bool VerifyDiscoveredEndpoints = true;
    }

    public class SimStepResult
    {
        public int StepNumber { get; set; }
        public string Stage { get; set; }
        public string TargetUrl { get; set; }
        public string Host { get; set; }
        public int Port { get; set; }
        public string LocalEndpoint { get; set; }
        public string RemoteEndpoint { get; set; }
        public string ResolvedIps { get; set; }
        public long DnsTimeMs { get; set; }
        public long TcpConnectTimeMs { get; set; }
        public long TotalTimeMs { get; set; }
        public int HttpStatusCode { get; set; }
        public string HttpStatusDescription { get; set; }
        public SslCertDetails SslCert { get; set; }
        public Dictionary<string, string> RequestHeaders { get; set; }
        public string RequestBody { get; set; }
        public Dictionary<string, string> ResponseHeaders { get; set; }
        public string ResponseBody { get; set; }

        public string ExchangeBackend { get; set; }
        public string ExchangeFrontend { get; set; }
        public string RequestId { get; set; }

        public List<FlowEvent> FlowEvents { get; set; }
        public string PinpointDiagnostic { get; set; }
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }

        public SimStepResult()
        {
            RequestHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ResponseHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            FlowEvents = new List<FlowEvent>();
            ResolvedIps = "-";
            HttpStatusDescription = "-";
            LocalEndpoint = "-";
            RemoteEndpoint = "-";
            PinpointDiagnostic = "";
        }
    }

    public class AutodiscoverParsedResponse
    {
        public string RawContent { get; set; }
        public string UserDisplayName { get; set; }
        public string UserEmail { get; set; }
        public string UserLegacyDN { get; set; }
        public string AutoDiscoverSMTPAddress { get; set; }
        public string MailboxServer { get; set; }
        public string MailboxDatabase { get; set; }
        public string Action { get; set; } // settings, redirectAddr, redirectUrl
        public string RedirectTarget { get; set; }

        public Dictionary<string, string> InternalUrls { get; set; }
        public Dictionary<string, string> ExternalUrls { get; set; }
        public Dictionary<string, string> ProtocolSettings { get; set; }
        public List<string> Errors { get; set; }

        public AutodiscoverParsedResponse()
        {
            InternalUrls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ExternalUrls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ProtocolSettings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Errors = new List<string>();
            Action = "settings";
        }
    }

    public class EndpointCheckResult
    {
        public string ServiceName { get; set; }
        public string Url { get; set; }
        public int StatusCode { get; set; }
        public long LatencyMs { get; set; }
        public string LocalEndpoint { get; set; }
        public string RemoteEndpoint { get; set; }
        public string ResultSummary { get; set; }
        public bool Success { get; set; }
    }

    public class SimulationReport
    {
        public string Email { get; set; }
        public string Domain { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public bool Succeeded { get; set; }
        public string OverallSummary { get; set; }
        public List<SimStepResult> Steps { get; set; }
        public SimStepResult WinningStep { get; set; }
        public AutodiscoverParsedResponse ParsedResponse { get; set; }
        public List<EndpointCheckResult> EndpointChecks { get; set; }

        public SimulationReport()
        {
            Steps = new List<SimStepResult>();
            EndpointChecks = new List<EndpointCheckResult>();
            StartTime = DateTime.Now;
        }
    }

    public class OutlookSimEngine
    {
        private const string OutlookUserAgent = "Microsoft Office/16.0 (Windows NT 10.0; Microsoft Outlook 16.0.14332; Pro)";
        private readonly NetworkCredential _cred;
        private readonly UrlFilterOptions _options;

        public OutlookSimEngine(NetworkCredential cred, UrlFilterOptions options)
        {
            _cred = cred;
            _options = options ?? new UrlFilterOptions();

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | (SecurityProtocolType)12288;
            }
            catch { }
        }

        public SimulationReport Run(string email, Action<SimStepResult> onStep, CancellationToken ct)
        {
            SimulationReport report = new SimulationReport
            {
                Email = email,
                Domain = GetDomain(email)
            };

            int stepNum = 1;

            if (_options.UseCustomUrlsOnly && _options.CustomUrls.Count > 0)
            {
                // Execute only user-specified URL whitelist
                foreach (string customUrl in _options.CustomUrls)
                {
                    ct.ThrowIfCancellationRequested();
                    if (IsExcluded(customUrl)) continue;

                    SimStepResult step = ExecuteProbe(stepNum++, "Whitelisted URL (" + GetHost(customUrl) + ")", customUrl, email, ct);
                    report.Steps.Add(step);
                    if (onStep != null) onStep(step);

                    if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                    {
                        report.WinningStep = step;
                        report.ParsedResponse = ParsePoxResponse(step.ResponseBody);
                        report.Succeeded = report.ParsedResponse != null && report.ParsedResponse.Errors.Count == 0;
                        break;
                    }
                }
            }
            else
            {
                // Standard Outlook Discovery Pipeline with individual URL toggles and exclusion filtering:

                // 1. AD SCP Lookup
                if (_options.EnableScp)
                {
                    ct.ThrowIfCancellationRequested();
                    List<string> scpList = DiscoverAdScpUrls();
                    if (scpList.Count > 0)
                    {
                        foreach (string scp in scpList)
                        {
                            ct.ThrowIfCancellationRequested();
                            if (IsExcluded(scp)) continue;

                            SimStepResult step = ExecuteProbe(stepNum++, "Active Directory SCP (" + GetHost(scp) + ")", scp, email, ct);
                            report.Steps.Add(step);
                            if (onStep != null) onStep(step);

                            if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                            {
                                report.WinningStep = step;
                                report.ParsedResponse = ParsePoxResponse(step.ResponseBody);
                                report.Succeeded = true;
                                break;
                            }
                        }
                    }
                    else
                    {
                        SimStepResult step = new SimStepResult
                        {
                            StepNumber = stepNum++,
                            Stage = "Active Directory SCP Query",
                            TargetUrl = "LDAP://ConfigurationNamingContext",
                            Host = "AD Domain Controller",
                            PinpointDiagnostic = "PINPOINT: No Autodiscover SCP found in Active Directory. Proceeding to DNS/HTTPS lookups.",
                            Success = false
                        };
                        step.FlowEvents.Add(new FlowEvent { Phase = "DNS", Status = "Info", Summary = "AD SCP query returned 0 Service Connection Points" });
                        report.Steps.Add(step);
                        if (onStep != null) onStep(step);
                    }
                }

                // 2. HTTPS Root Domain
                if (!report.Succeeded && _options.EnableRootDomain)
                {
                    ct.ThrowIfCancellationRequested();
                    string url = "https://" + report.Domain + "/autodiscover/autodiscover.xml";
                    if (!IsExcluded(url))
                    {
                        SimStepResult step = ExecuteProbe(stepNum++, "HTTPS Root Domain", url, email, ct);
                        report.Steps.Add(step);
                        if (onStep != null) onStep(step);

                        if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                        {
                            report.WinningStep = step;
                            report.ParsedResponse = ParsePoxResponse(step.ResponseBody);
                            report.Succeeded = true;
                        }
                    }
                }

                // 3. HTTPS Autodiscover Domain
                if (!report.Succeeded && _options.EnableAutoDDomain)
                {
                    ct.ThrowIfCancellationRequested();
                    string url = "https://autodiscover." + report.Domain + "/autodiscover/autodiscover.xml";
                    if (!IsExcluded(url))
                    {
                        SimStepResult step = ExecuteProbe(stepNum++, "HTTPS Autodiscover Domain", url, email, ct);
                        report.Steps.Add(step);
                        if (onStep != null) onStep(step);

                        if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                        {
                            report.WinningStep = step;
                            report.ParsedResponse = ParsePoxResponse(step.ResponseBody);
                            report.Succeeded = true;
                        }
                    }
                }

                // 4. HTTP Unauthenticated Redirect Check
                if (!report.Succeeded && _options.EnableHttpRedirect)
                {
                    ct.ThrowIfCancellationRequested();
                    string url = "http://autodiscover." + report.Domain + "/autodiscover/autodiscover.xml";
                    if (!IsExcluded(url))
                    {
                        SimStepResult step = ExecuteProbe(stepNum++, "HTTP Redirect Check", url, email, ct, isHttpRedirectCheck: true);
                        report.Steps.Add(step);
                        if (onStep != null) onStep(step);

                        string redir = step.ResponseHeaders.ContainsKey("Location") ? step.ResponseHeaders["Location"] : null;
                        if (!string.IsNullOrEmpty(redir) && _options.MaxRedirectHops > 0)
                        {
                            ct.ThrowIfCancellationRequested();
                            if (!IsExcluded(redir))
                            {
                                SimStepResult redirStep = ExecuteProbe(stepNum++, "Followed HTTP Redirect -> " + GetHost(redir), redir, email, ct);
                                report.Steps.Add(redirStep);
                                if (onStep != null) onStep(redirStep);

                                if (redirStep.Success && !string.IsNullOrEmpty(redirStep.ResponseBody))
                                {
                                    report.WinningStep = redirStep;
                                    report.ParsedResponse = ParsePoxResponse(redirStep.ResponseBody);
                                    report.Succeeded = true;
                                }
                            }
                        }
                    }
                }

                // 5. DNS SRV Record Query
                if (!report.Succeeded && _options.EnableDnsSrv)
                {
                    ct.ThrowIfCancellationRequested();
                    string srvName = "_autodiscover._tcp." + report.Domain;
                    string targetHost;
                    int targetPort;
                    string srvDetails;

                    bool foundSrv = QueryDnsSrv(srvName, out targetHost, out targetPort, out srvDetails);
                    SimStepResult srvStep = new SimStepResult
                    {
                        StepNumber = stepNum++,
                        Stage = "DNS SRV Record Query",
                        TargetUrl = srvName,
                        Host = srvName,
                        ResolvedIps = foundSrv ? (targetHost + ":" + targetPort) : "-",
                        Success = foundSrv,
                        PinpointDiagnostic = foundSrv
                            ? "PINPOINT: DNS SRV record located pointing to " + targetHost + ":" + targetPort
                            : "PINPOINT: No DNS SRV record found for " + srvName
                    };
                    srvStep.FlowEvents.Add(new FlowEvent
                    {
                        Phase = "DNS",
                        Status = foundSrv ? "Success" : "Info",
                        Summary = foundSrv ? ("SRV points to " + targetHost + ":" + targetPort) : ("No SRV record: " + srvDetails)
                    });
                    report.Steps.Add(srvStep);
                    if (onStep != null) onStep(srvStep);

                    if (foundSrv && !string.IsNullOrEmpty(targetHost))
                    {
                        ct.ThrowIfCancellationRequested();
                        string srvUrl = "https://" + targetHost + ":" + (targetPort > 0 ? targetPort : 443) + "/autodiscover/autodiscover.xml";
                        if (!IsExcluded(srvUrl))
                        {
                            SimStepResult step = ExecuteProbe(stepNum++, "HTTPS DNS SRV Target (" + targetHost + ")", srvUrl, email, ct);
                            report.Steps.Add(step);
                            if (onStep != null) onStep(step);

                            if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                            {
                                report.WinningStep = step;
                                report.ParsedResponse = ParsePoxResponse(step.ResponseBody);
                                report.Succeeded = true;
                            }
                        }
                    }
                }

                // 6. Office 365 Cloud Endpoint Fallback
                if (!report.Succeeded && _options.EnableOffice365)
                {
                    ct.ThrowIfCancellationRequested();
                    string o365Url = "https://autodiscover-s.outlook.com/autodiscover/autodiscover.xml";
                    if (!IsExcluded(o365Url))
                    {
                        SimStepResult step = ExecuteProbe(stepNum++, "Office 365 Cloud Endpoint", o365Url, email, ct);
                        report.Steps.Add(step);
                        if (onStep != null) onStep(step);

                        if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                        {
                            report.WinningStep = step;
                            report.ParsedResponse = ParsePoxResponse(step.ResponseBody);
                            report.Succeeded = true;
                        }
                    }
                }
            }

            // Post-Autodiscover: Test live Outlook service endpoints discovered
            if (report.Succeeded && report.ParsedResponse != null && _options.VerifyDiscoveredEndpoints)
            {
                TestDiscoveredEndpoints(report, ct);
            }

            report.EndTime = DateTime.Now;
            if (report.Succeeded && report.WinningStep != null)
            {
                report.OverallSummary = "SUCCESS: Outlook Autodiscover completed at Step " +
                    report.WinningStep.StepNumber + " (" + report.WinningStep.Stage + ") -> " + report.WinningStep.TargetUrl;
            }
            else
            {
                report.OverallSummary = "FAILED: All enabled discovery URLs exhausted without receiving a valid configuration.";
            }

            return report;
        }

        private SimStepResult ExecuteProbe(
            int stepNum,
            string stage,
            string url,
            string email,
            CancellationToken ct,
            bool isHttpRedirectCheck = false)
        {
            SimStepResult step = new SimStepResult
            {
                StepNumber = stepNum,
                Stage = stage,
                TargetUrl = url
            };

            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                step.PinpointDiagnostic = "PINPOINT: Invalid URI format: " + url;
                step.Success = false;
                return step;
            }

            step.Host = uri.Host;
            step.Port = uri.Port;

            // ----------------------------------------------------
            // 1. DNS RESOLUTION FLOW
            // ----------------------------------------------------
            IPAddress targetIp = null;
            Stopwatch swDns = Stopwatch.StartNew();
            try
            {
                IPAddress[] ips = Dns.GetHostAddresses(uri.Host);
                swDns.Stop();
                step.DnsTimeMs = swDns.ElapsedMilliseconds;

                if (ips != null && ips.Length > 0)
                {
                    targetIp = ips[0];
                    step.ResolvedIps = string.Join(", ", ips.Select(i => i.ToString()).ToArray());
                    step.FlowEvents.Add(new FlowEvent
                    {
                        Phase = "DNS",
                        Status = "Success",
                        Summary = "Resolved '" + uri.Host + "' -> [" + step.ResolvedIps + "] in " + step.DnsTimeMs + "ms"
                    });
                }
                else
                {
                    step.PinpointDiagnostic = "PINPOINT: DNS query for '" + uri.Host + "' returned 0 IP addresses.";
                    step.FlowEvents.Add(new FlowEvent { Phase = "DNS", Status = "Error", Summary = "No IP addresses returned for " + uri.Host });
                    return step;
                }
            }
            catch (Exception ex)
            {
                swDns.Stop();
                step.DnsTimeMs = swDns.ElapsedMilliseconds;
                step.PinpointDiagnostic = "PINPOINT: DNS resolution FAILED for '" + uri.Host + "': " + ex.Message;
                step.FlowEvents.Add(new FlowEvent { Phase = "DNS", Status = "Error", Summary = "DNS lookup failed: " + ex.Message });
                step.Success = false;
                return step;
            }

            // ----------------------------------------------------
            // 2. TCP SOCKET HANDSHAKE FLOW
            // ----------------------------------------------------
            int timeoutMs = _options.TimeoutSeconds * 1000;
            if (targetIp != null)
            {
                try
                {
                    using (Socket sock = new Socket(targetIp.AddressFamily, SocketType.Stream, ProtocolType.Tcp))
                    {
                        sock.ReceiveTimeout = timeoutMs;
                        sock.SendTimeout = timeoutMs;

                        Stopwatch swTcp = Stopwatch.StartNew();
                        IAsyncResult ar = sock.BeginConnect(targetIp, uri.Port, null, null);
                        bool connected = ar.AsyncWaitHandle.WaitOne(timeoutMs);
                        swTcp.Stop();
                        step.TcpConnectTimeMs = swTcp.ElapsedMilliseconds;

                        if (!connected)
                        {
                            step.PinpointDiagnostic = "PINPOINT: TCP connection to " + targetIp + ":" + uri.Port +
                                " TIMED OUT after " + timeoutMs + "ms. Firewall or port closed.";
                            step.FlowEvents.Add(new FlowEvent
                            {
                                Phase = "TCP",
                                Status = "Error",
                                Summary = "TCP timeout to " + targetIp + ":" + uri.Port + " after " + timeoutMs + "ms"
                            });
                            step.Success = false;
                            return step;
                        }

                        sock.EndConnect(ar);
                        step.LocalEndpoint = sock.LocalEndPoint.ToString();
                        step.RemoteEndpoint = sock.RemoteEndPoint.ToString();
                        step.FlowEvents.Add(new FlowEvent
                        {
                            Phase = "TCP",
                            Status = "Success",
                            Summary = "TCP handshake successful: " + step.LocalEndpoint + " -> " + step.RemoteEndpoint + " in " + step.TcpConnectTimeMs + "ms"
                        });
                    }
                }
                catch (Exception ex)
                {
                    step.PinpointDiagnostic = "PINPOINT: TCP connection FAILED to " + targetIp + ":" + uri.Port + ": " + ex.Message;
                    step.FlowEvents.Add(new FlowEvent
                    {
                        Phase = "TCP",
                        Status = "Error",
                        Summary = "TCP connection refused or unreachable: " + ex.Message
                    });
                    step.Success = false;
                    return step;
                }
            }

            // ----------------------------------------------------
            // 3. HTTP + TLS EXECUTION FLOW
            // ----------------------------------------------------
            Stopwatch swTotal = Stopwatch.StartNew();
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(uri);
            req.UserAgent = OutlookUserAgent;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = false;

            if (isHttpRedirectCheck)
            {
                req.Method = "GET";
            }
            else
            {
                req.Method = "POST";
                req.ContentType = "text/xml; charset=utf-8";
                req.Accept = "text/xml";
                step.RequestBody = BuildPoxRequest(email);
            }

            if (!isHttpRedirectCheck)
            {
                if (_cred != null) req.Credentials = _cred;
                else req.UseDefaultCredentials = true;
            }

            // Capture Request Headers
            step.RequestHeaders["Host"] = uri.Host + (uri.IsDefaultPort ? "" : ":" + uri.Port);
            step.RequestHeaders["User-Agent"] = req.UserAgent;
            if (!string.IsNullOrEmpty(req.ContentType)) step.RequestHeaders["Content-Type"] = req.ContentType;
            if (!string.IsNullOrEmpty(req.Accept)) step.RequestHeaders["Accept"] = req.Accept;
            step.RequestHeaders["Method"] = req.Method;
            step.RequestHeaders["Credentials"] = (_cred != null) ? (_cred.Domain + "\\" + _cred.UserName) : "Current Windows User";

            step.FlowEvents.Add(new FlowEvent
            {
                Phase = "HTTP-REQ",
                Status = "Info",
                Summary = req.Method + " " + uri.PathAndQuery + " (Auth: " + step.RequestHeaders["Credentials"] + ")"
            });

            // TLS / SSL Certificate validation callback
            SslCertDetails certDetails = null;
            if (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
            {
                req.ServerCertificateValidationCallback = delegate(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors sslErrors)
                {
                    if (cert != null)
                    {
                        X509Certificate2 cert2 = cert as X509Certificate2 ?? new X509Certificate2(cert);
                        certDetails = ExtractCert(cert2, sslErrors, uri.Host);
                    }
                    return _options.BypassSslErrors ? true : (sslErrors == SslPolicyErrors.None);
                };
            }

            try
            {
                if (req.Method == "POST" && !string.IsNullOrEmpty(step.RequestBody))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(step.RequestBody);
                    req.ContentLength = bytes.Length;
                    using (Stream stm = req.GetRequestStream())
                    {
                        stm.Write(bytes, 0, bytes.Length);
                    }
                }

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    swTotal.Stop();
                    step.TotalTimeMs = swTotal.ElapsedMilliseconds;
                    step.SslCert = certDetails;
                    ProcessResponse(step, resp, uri);
                }
            }
            catch (WebException wex)
            {
                swTotal.Stop();
                step.TotalTimeMs = swTotal.ElapsedMilliseconds;
                step.SslCert = certDetails;

                if (wex.Response is HttpWebResponse)
                {
                    using (HttpWebResponse errResp = (HttpWebResponse)wex.Response)
                    {
                        ProcessResponse(step, errResp, uri);
                    }
                }
                else
                {
                    step.Success = false;
                    step.HttpStatusCode = 0;
                    step.HttpStatusDescription = "Network Error (" + wex.Status + ")";
                    step.PinpointDiagnostic = "PINPOINT: WebException (" + wex.Status + "): " + wex.Message;
                    step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Error", Summary = "WebException: " + wex.Message });
                }
            }
            catch (Exception ex)
            {
                swTotal.Stop();
                step.TotalTimeMs = swTotal.ElapsedMilliseconds;
                step.SslCert = certDetails;
                step.Success = false;
                step.PinpointDiagnostic = "PINPOINT: Request failed: " + ex.Message;
                step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Error", Summary = "Failure: " + ex.Message });
            }

            // Log TLS event if certificate captured
            if (step.SslCert != null)
            {
                string tlsStatus = step.SslCert.IsValid ? "Success" : (_options.BypassSslErrors ? "Warning" : "Error");
                string tlsSummary = step.SslCert.IsValid ? "TLS certificate valid and trusted (" + step.SslCert.Subject + ")" : "TLS certificate issue: " + step.SslCert.Errors;
                step.FlowEvents.Add(new FlowEvent { Phase = "TLS", Status = tlsStatus, Summary = tlsSummary });
            }

            return step;
        }

        private void ProcessResponse(SimStepResult step, HttpWebResponse resp, Uri uri)
        {
            step.HttpStatusCode = (int)resp.StatusCode;
            step.HttpStatusDescription = resp.StatusCode.ToString() + " (" + (int)resp.StatusCode + ")";

            foreach (string k in resp.Headers.AllKeys)
            {
                step.ResponseHeaders[k] = resp.Headers[k];
            }

            if (step.ResponseHeaders.ContainsKey("X-CalculatedBETarget"))
                step.ExchangeBackend = step.ResponseHeaders["X-CalculatedBETarget"];
            if (step.ResponseHeaders.ContainsKey("X-FEServer"))
                step.ExchangeFrontend = step.ResponseHeaders["X-FEServer"];
            if (step.ResponseHeaders.ContainsKey("request-id"))
                step.RequestId = step.ResponseHeaders["request-id"];

            try
            {
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    step.ResponseBody = reader.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                step.ResponseBody = "<Error reading body: " + ex.Message + ">";
            }

            // Pinpoint analysis based on response status
            if (step.HttpStatusCode == 200)
            {
                bool hasAutodiscover = !string.IsNullOrEmpty(step.ResponseBody) &&
                    (step.ResponseBody.IndexOf("<Autodiscover", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     step.ResponseBody.IndexOf("Protocol", StringComparison.OrdinalIgnoreCase) >= 0);

                if (hasAutodiscover)
                {
                    step.Success = true;
                    step.PinpointDiagnostic = "PINPOINT: SUCCESS! 200 OK with valid Autodiscover configuration payload (" + step.TotalTimeMs + "ms). Backend: " + (step.ExchangeBackend ?? "Exchange");
                    step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Success", Summary = "200 OK: Valid Autodiscover XML payload received" });
                }
                else
                {
                    step.Success = false;
                    step.PinpointDiagnostic = "PINPOINT: HTTP 200 returned, but body is NOT an Autodiscover payload (likely a generic web server or portal page).";
                    step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Warning", Summary = "HTTP 200 OK, but non-Autodiscover response" });
                }
            }
            else if (step.HttpStatusCode == 301 || step.HttpStatusCode == 302 || step.HttpStatusCode == 307)
            {
                string loc = step.ResponseHeaders.ContainsKey("Location") ? step.ResponseHeaders["Location"] : "unknown";
                step.Success = false;
                step.PinpointDiagnostic = "PINPOINT: HTTP " + step.HttpStatusCode + " Redirect to: " + loc;
                step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Warning", Summary = step.HttpStatusCode + " Redirect -> " + loc });
            }
            else if (step.HttpStatusCode == 401)
            {
                string auths = step.ResponseHeaders.ContainsKey("WWW-Authenticate") ? step.ResponseHeaders["WWW-Authenticate"] : "None specified";
                step.Success = false;
                step.PinpointDiagnostic = "PINPOINT: HTTP 401 Unauthorized. Server challenged for credentials. Supported Auth Schemes: " + auths;
                step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Warning", Summary = "401 Unauthorized (Auth: " + auths + ")" });
            }
            else if (step.HttpStatusCode == 403)
            {
                step.Success = false;
                step.PinpointDiagnostic = "PINPOINT: HTTP 403 Forbidden. Access denied by Exchange IIS virtual directory or IP restrictions.";
                step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Error", Summary = "403 Forbidden: Virtual directory access denied" });
            }
            else if (step.HttpStatusCode == 404)
            {
                step.Success = false;
                step.PinpointDiagnostic = "PINPOINT: HTTP 404 Not Found. Autodiscover virtual directory or file does not exist at this path.";
                step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Error", Summary = "404 Not Found at " + uri.PathAndQuery });
            }
            else if (step.HttpStatusCode >= 500)
            {
                step.Success = false;
                step.PinpointDiagnostic = "PINPOINT: HTTP " + step.HttpStatusCode + " Server Error on Exchange Backend (" + (step.ExchangeBackend ?? "Unknown") + "). Check MSExchangeAutodiscoverAppPool.";
                step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Error", Summary = "HTTP " + step.HttpStatusCode + " Server Error (BE: " + step.ExchangeBackend + ")" });
            }
            else
            {
                step.Success = false;
                step.PinpointDiagnostic = "PINPOINT: HTTP " + step.HttpStatusCode + " " + resp.StatusDescription;
                step.FlowEvents.Add(new FlowEvent { Phase = "HTTP-RESP", Status = "Info", Summary = "HTTP " + step.HttpStatusCode });
            }
        }

        private void TestDiscoveredEndpoints(SimulationReport report, CancellationToken ct)
        {
            if (report.ParsedResponse == null) return;

            // Collect unique URLs to test
            Dictionary<string, string> targets = new Dictionary<string, string>();
            foreach (var kvp in report.ParsedResponse.InternalUrls)
            {
                if (kvp.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !targets.ContainsKey(kvp.Key))
                    targets[kvp.Key] = kvp.Value;
            }
            foreach (var kvp in report.ParsedResponse.ExternalUrls)
            {
                if (kvp.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !targets.ContainsKey(kvp.Key))
                    targets[kvp.Key] = kvp.Value;
            }

            foreach (var kvp in targets)
            {
                ct.ThrowIfCancellationRequested();
                EndpointCheckResult check = TestServiceEndpoint(kvp.Key, kvp.Value);
                report.EndpointChecks.Add(check);
            }
        }

        private EndpointCheckResult TestServiceEndpoint(string serviceName, string url)
        {
            EndpointCheckResult res = new EndpointCheckResult
            {
                ServiceName = serviceName,
                Url = url
            };

            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                Uri u = new Uri(url);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(u);
                req.UserAgent = OutlookUserAgent;
                req.Timeout = 8000;
                req.Method = "GET";

                if (_cred != null) req.Credentials = _cred;
                else req.UseDefaultCredentials = true;

                req.ServerCertificateValidationCallback = delegate { return _options.BypassSslErrors; };

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    sw.Stop();
                    res.StatusCode = (int)resp.StatusCode;
                    res.LatencyMs = sw.ElapsedMilliseconds;
                    res.Success = (res.StatusCode >= 200 && res.StatusCode < 400);
                    res.ResultSummary = res.StatusCode + " " + resp.StatusDescription + " (" + res.LatencyMs + "ms)";
                }
            }
            catch (WebException wex)
            {
                sw.Stop();
                res.LatencyMs = sw.ElapsedMilliseconds;
                if (wex.Response is HttpWebResponse)
                {
                    HttpWebResponse r = (HttpWebResponse)wex.Response;
                    res.StatusCode = (int)r.StatusCode;
                    // For services like EWS or MAPI, a 401 or 405 or 400 means the endpoint is live and answering!
                    res.Success = (res.StatusCode == 401 || res.StatusCode == 405 || res.StatusCode == 400);
                    res.ResultSummary = res.StatusCode + " " + r.StatusDescription + " (" + res.LatencyMs + "ms)";
                }
                else
                {
                    res.StatusCode = 0;
                    res.Success = false;
                    res.ResultSummary = "Failed (" + wex.Status + "): " + wex.Message;
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                res.StatusCode = 0;
                res.Success = false;
                res.ResultSummary = "Error: " + ex.Message;
            }
            return res;
        }

        private static SslCertDetails ExtractCert(X509Certificate2 cert, SslPolicyErrors errors, string host)
        {
            SslCertDetails details = new SslCertDetails
            {
                Subject = cert.Subject,
                Issuer = cert.Issuer,
                ValidFrom = cert.NotBefore,
                ValidTo = cert.NotAfter,
                Thumbprint = cert.Thumbprint,
                IsValid = (errors == SslPolicyErrors.None),
                Errors = errors.ToString()
            };

            foreach (X509Extension ext in cert.Extensions)
            {
                if (ext.Oid != null && ext.Oid.Value == "2.5.29.17")
                {
                    try
                    {
                        string formatted = ext.Format(false);
                        if (!string.IsNullOrEmpty(formatted))
                        {
                            string[] parts = formatted.Split(new string[] { ", ", ",", "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                            foreach (string p in parts)
                            {
                                string trimmed = p.Trim();
                                if (!string.IsNullOrEmpty(trimmed) && !details.SANs.Contains(trimmed))
                                    details.SANs.Add(trimmed);
                            }
                        }
                    }
                    catch { }
                }
            }

            // Check if host matches Subject CN or SANs
            details.HostnameMatches = false;
            string cleanHost = host.ToLowerInvariant();
            foreach (string san in details.SANs)
            {
                string s = san.ToLowerInvariant().Replace("dns name=", "").Trim();
                if (s == cleanHost || (s.StartsWith("*.") && cleanHost.EndsWith(s.Substring(1))))
                {
                    details.HostnameMatches = true;
                    break;
                }
            }
            if (!details.HostnameMatches && details.Subject.ToLowerInvariant().Contains("cn=" + cleanHost))
                details.HostnameMatches = true;

            return details;
        }

        private static string BuildPoxRequest(string email)
        {
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
                   "<Autodiscover xmlns=\"http://schemas.microsoft.com/exchange/autodiscover/outlook/requestschema/2006\">\r\n" +
                   "  <Request>\r\n" +
                   "    <EMailAddress>" + CleanXml(email) + "</EMailAddress>\r\n" +
                   "    <AcceptableResponseSchema>http://schemas.microsoft.com/exchange/autodiscover/outlook/responseschema/2006a</AcceptableResponseSchema>\r\n" +
                   "  </Request>\r\n" +
                   "</Autodiscover>";
        }

        private static string CleanXml(string s)
        {
            return (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
        }

        private static AutodiscoverParsedResponse ParsePoxResponse(string xml)
        {
            if (string.IsNullOrEmpty(xml)) return null;
            AutodiscoverParsedResponse parsed = new AutodiscoverParsedResponse { RawContent = xml };

            try
            {
                XDocument doc = XDocument.Parse(xml);

                XElement user = doc.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("User", StringComparison.OrdinalIgnoreCase));
                if (user != null)
                {
                    parsed.UserDisplayName = GetVal(user, "DisplayName");
                    parsed.UserEmail = GetVal(user, "EMailAddress");
                    parsed.UserLegacyDN = GetVal(user, "LegacyDN");
                    parsed.AutoDiscoverSMTPAddress = GetVal(user, "AutoDiscoverSMTPAddress");
                }

                XElement acct = doc.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("Account", StringComparison.OrdinalIgnoreCase));
                if (acct != null)
                {
                    string act = GetVal(acct, "Action");
                    if (!string.IsNullOrEmpty(act)) parsed.Action = act;
                    if (act.Equals("redirectAddr", StringComparison.OrdinalIgnoreCase))
                        parsed.RedirectTarget = GetVal(acct, "RedirectAddr");
                    else if (act.Equals("redirectUrl", StringComparison.OrdinalIgnoreCase))
                        parsed.RedirectTarget = GetVal(acct, "Server");
                }

                foreach (XElement err in doc.Descendants().Where(e => e.Name.LocalName.Equals("Error", StringComparison.OrdinalIgnoreCase)))
                {
                    parsed.Errors.Add("Error " + GetVal(err, "ErrorCode") + ": " + GetVal(err, "Message"));
                }

                foreach (XElement p in doc.Descendants().Where(e => e.Name.LocalName.Equals("Protocol", StringComparison.OrdinalIgnoreCase)))
                {
                    string type = GetVal(p, "Type");
                    if (string.IsNullOrEmpty(type)) continue;

                    if (type.Equals("EX", StringComparison.OrdinalIgnoreCase))
                    {
                        parsed.MailboxServer = GetVal(p, "Server");
                        parsed.MailboxDatabase = GetVal(p, "MdbDN");
                        AddVal(parsed.InternalUrls, "EWS (Internal)", GetVal(p, "EwsUrl"));
                        AddVal(parsed.InternalUrls, "OAB (Internal)", GetVal(p, "OABUrl"));
                    }
                    else if (type.Equals("EXPR", StringComparison.OrdinalIgnoreCase))
                    {
                        AddVal(parsed.ExternalUrls, "RPC Proxy (Outlook Anywhere)", GetVal(p, "Server"));
                        AddVal(parsed.ExternalUrls, "EWS (External)", GetVal(p, "EwsUrl"));
                        AddVal(parsed.ExternalUrls, "OAB (External)", GetVal(p, "OABUrl"));
                        AddVal(parsed.ProtocolSettings, "EXPR SSL", GetVal(p, "SSL"));
                        AddVal(parsed.ProtocolSettings, "EXPR AuthPackage", GetVal(p, "AuthPackage"));
                    }
                    else if (type.Equals("mapiHttp", StringComparison.OrdinalIgnoreCase))
                    {
                        AddVal(parsed.InternalUrls, "MAPI Mailbox URL", GetVal(p, "MailboxUrl"));
                        AddVal(parsed.InternalUrls, "MAPI AddressBook URL", GetVal(p, "AddressBookUrl"));
                    }
                    else if (type.Equals("WEB", StringComparison.OrdinalIgnoreCase))
                    {
                        XElement i = p.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("Internal", StringComparison.OrdinalIgnoreCase));
                        if (i != null)
                        {
                            AddVal(parsed.InternalUrls, "OWA (Internal)", GetVal(i, "OWAUrl"));
                            AddVal(parsed.InternalUrls, "ECP (Internal)", GetVal(i, "ECPUrl"));
                        }
                        XElement ex = p.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("External", StringComparison.OrdinalIgnoreCase));
                        if (ex != null)
                        {
                            AddVal(parsed.ExternalUrls, "OWA (External)", GetVal(ex, "OWAUrl"));
                            AddVal(parsed.ExternalUrls, "ECP (External)", GetVal(ex, "ECPUrl"));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                parsed.Errors.Add("Parse error: " + ex.Message);
            }
            return parsed;
        }

        private static string GetVal(XElement parent, string name)
        {
            if (parent == null) return "";
            XElement child = parent.Elements().FirstOrDefault(e => e.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase));
            return child != null ? child.Value.Trim() : "";
        }

        private static void AddVal(Dictionary<string, string> d, string k, string v)
        {
            if (!string.IsNullOrEmpty(v) && !d.ContainsKey(k)) d[k] = v;
        }

        private List<string> DiscoverAdScpUrls()
        {
            List<string> list = new List<string>();
            try
            {
                DirectoryEntry rootEntry = _cred != null
                    ? new DirectoryEntry("LDAP://RootDSE", _cred.UserName, _cred.Password, AuthenticationTypes.Secure)
                    : new DirectoryEntry("LDAP://RootDSE");

                string cfg;
                using (rootEntry)
                {
                    if (rootEntry.Properties["configurationNamingContext"] == null ||
                        rootEntry.Properties["configurationNamingContext"].Count == 0) return list;
                    cfg = Convert.ToString(rootEntry.Properties["configurationNamingContext"].Value);
                }

                DirectoryEntry cfgEntry = _cred != null
                    ? new DirectoryEntry("LDAP://" + cfg, _cred.UserName, _cred.Password, AuthenticationTypes.Secure)
                    : new DirectoryEntry("LDAP://" + cfg);

                using (cfgEntry)
                using (DirectorySearcher ds = new DirectorySearcher(cfgEntry))
                {
                    ds.Filter = "(&(objectCategory=serviceConnectionPoint)(|(keywords=67661d7F-8CD4-4475-BB5F-2625E60866A3)(keywords=77370562-de96-450c-a222-91883307b33b)))";
                    ds.PropertiesToLoad.Add("serviceBindingInformation");
                    ds.PageSize = 50;

                    foreach (SearchResult r in ds.FindAll())
                    {
                        foreach (object o in r.Properties["serviceBindingInformation"])
                        {
                            string s = Convert.ToString(o);
                            if (!string.IsNullOrEmpty(s) && !list.Contains(s)) list.Add(s);
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        private static bool QueryDnsSrv(string srv, out string host, out int port, out string details)
        {
            host = ""; port = 0; details = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("nslookup.exe", "-type=SRV " + srv)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    string outStr = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(4000);
                    details = outStr;
                    foreach (string line in outStr.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string t = line.Trim();
                        if (t.IndexOf("svr hostname", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("hostname", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            int eq = t.IndexOf('=');
                            if (eq > 0) host = t.Substring(eq + 1).Trim().TrimEnd('.');
                        }
                        else if (t.IndexOf("port", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            int eq = t.IndexOf('=');
                            if (eq > 0) { int pt; if (int.TryParse(t.Substring(eq + 1).Trim(), out pt)) port = pt; }
                        }
                    }
                    return !string.IsNullOrEmpty(host);
                }
            }
            catch (Exception ex) { details = ex.Message; return false; }
        }

        private bool IsExcluded(string url)
        {
            if (string.IsNullOrEmpty(_options.ExcludeContaining)) return false;
            return url.IndexOf(_options.ExcludeContaining.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string GetDomain(string email)
        {
            int i = email.LastIndexOf('@');
            return (i >= 0 && i < email.Length - 1) ? email.Substring(i + 1).Trim() : email.Trim();
        }

        private static string GetHost(string url)
        {
            try { return new Uri(url).Host; } catch { return url; }
        }
    }
}
