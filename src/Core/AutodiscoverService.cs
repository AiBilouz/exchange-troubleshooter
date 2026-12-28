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

namespace ExchangeTroubleshooter.Core
{
    public class SslCertInfo
    {
        public string Subject { get; set; }
        public string Issuer { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }
        public string Thumbprint { get; set; }
        public List<string> SubjectAlternativeNames { get; set; }
        public bool IsValid { get; set; }
        public string ValidationErrors { get; set; }

        public SslCertInfo()
        {
            SubjectAlternativeNames = new List<string>();
            ValidationErrors = "None";
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Subject: " + Subject);
            sb.AppendLine("Issuer: " + Issuer);
            sb.AppendLine("Valid From: " + ValidFrom.ToString("yyyy-MM-dd HH:mm:ss") + " to " + ValidTo.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Thumbprint: " + Thumbprint);
            sb.AppendLine("Status: " + (IsValid ? "Trusted / Valid" : "Validation Problem: " + ValidationErrors));
            if (SubjectAlternativeNames.Count > 0)
            {
                sb.AppendLine("Subject Alternative Names (SANs):");
                foreach (string san in SubjectAlternativeNames)
                    sb.AppendLine("  - " + san);
            }
            return sb.ToString();
        }
    }

    public class AutodiscoverStepResult
    {
        public int StepNumber { get; set; }
        public string StageName { get; set; }
        public string TargetUrl { get; set; }
        public string Host { get; set; }
        public string ResolvedIps { get; set; }
        public long DnsTimeMs { get; set; }
        public long TotalTimeMs { get; set; }
        public int HttpStatusCode { get; set; }
        public string HttpStatusDescription { get; set; }
        public string TlsProtocol { get; set; }
        public SslCertInfo SslCert { get; set; }
        public string RequestMethod { get; set; }
        public Dictionary<string, string> RequestHeaders { get; set; }
        public string RequestBody { get; set; }
        public Dictionary<string, string> ResponseHeaders { get; set; }
        public string ResponseBody { get; set; }
        public bool Success { get; set; }
        public string ResultSummary { get; set; }
        public string ErrorDetails { get; set; }

        // Exchange specific routing headers
        public string CalculatedBETarget { get; set; }
        public string FrontendServer { get; set; }
        public string BackendServer { get; set; }
        public string RequestId { get; set; }

        public AutodiscoverStepResult()
        {
            RequestHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ResponseHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ResolvedIps = "-";
            HttpStatusDescription = "-";
        }
    }

    public class AutodiscoverParsedResponse
    {
        public string RawContent { get; set; }
        public string ResponseType { get; set; } // POX XML, JSON v2, SOAP
        public string Action { get; set; }       // settings, redirectAddr, redirectUrl, error
        public string UserDisplayName { get; set; }
        public string UserEmail { get; set; }
        public string UserLegacyDN { get; set; }
        public string AutoDiscoverSMTPAddress { get; set; }
        public string MailboxServer { get; set; }
        public string MailboxDatabase { get; set; }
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
            ResponseType = "POX XML";
        }
    }

    public class AutodiscoverSimulationResult
    {
        public string EmailAddress { get; set; }
        public DateTime Timestamp { get; set; }
        public List<AutodiscoverStepResult> Steps { get; set; }
        public AutodiscoverStepResult SuccessfulStep { get; set; }
        public AutodiscoverParsedResponse ParsedResponse { get; set; }
        public bool Succeeded { get; set; }
        public string OverallSummary { get; set; }

        public AutodiscoverSimulationResult()
        {
            Steps = new List<AutodiscoverStepResult>();
            Timestamp = DateTime.Now;
        }
    }

    /// <summary>
    /// Simulates Outlook Autodiscover discovery workflow with full network and protocol tracing.
    /// </summary>
    public class AutodiscoverService
    {
        private const string OutlookUserAgent = "Microsoft Office/16.0 (Windows NT 10.0; Microsoft Outlook 16.0.14332; Pro)";
        private readonly NetworkCredential _credentials;
        private readonly bool _bypassSsl;

        public AutodiscoverService(NetworkCredential credentials, bool bypassSsl = true)
        {
            _credentials = credentials;
            _bypassSsl = bypassSsl;

            // Ensure modern TLS protocol support (TLS 1.1, TLS 1.2, TLS 1.3)
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | (SecurityProtocolType)12288;
            }
            catch { }
        }

        public AutodiscoverSimulationResult RunSimulation(
            string email,
            string mode,
            string specificServerOrUrl,
            string protocolType,
            Action<AutodiscoverStepResult> onStepCompleted,
            CancellationToken ct)
        {
            AutodiscoverSimulationResult simResult = new AutodiscoverSimulationResult
            {
                EmailAddress = email
            };

            string domain = GetDomainFromEmail(email);
            int stepNum = 1;

            Log.Info("Starting Autodiscover simulation for: " + email + " (Mode=" + mode + ", Protocol=" + protocolType + ")");

            if (mode == "Direct" && !string.IsNullOrEmpty(specificServerOrUrl))
            {
                // Direct mode targeting specific server or endpoint
                string targetUrl = specificServerOrUrl.Trim();
                if (!targetUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                    !targetUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    targetUrl = "https://" + targetUrl + "/autodiscover/autodiscover.xml";
                }

                AutodiscoverStepResult step = ExecuteStep(stepNum++, "Direct Target Server", targetUrl, email, protocolType, ct);
                simResult.Steps.Add(step);
                if (onStepCompleted != null) onStepCompleted(step);

                if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                {
                    simResult.SuccessfulStep = step;
                    simResult.ParsedResponse = ParseResponse(step.ResponseBody, protocolType);
                    simResult.Succeeded = simResult.ParsedResponse != null && simResult.ParsedResponse.Errors.Count == 0;
                }
            }
            else
            {
                // Full Outlook Sequence:
                // Step 1: AD SCP Lookup
                ct.ThrowIfCancellationRequested();
                List<string> scpUrls = DiscoverAdScpUrls();
                if (scpUrls.Count > 0)
                {
                    foreach (string scpUrl in scpUrls)
                    {
                        ct.ThrowIfCancellationRequested();
                        AutodiscoverStepResult step = ExecuteStep(stepNum++, "Active Directory SCP (" + GetHostFromUrl(scpUrl) + ")", scpUrl, email, protocolType, ct);
                        simResult.Steps.Add(step);
                        if (onStepCompleted != null) onStepCompleted(step);

                        if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                        {
                            simResult.SuccessfulStep = step;
                            simResult.ParsedResponse = ParseResponse(step.ResponseBody, protocolType);
                            simResult.Succeeded = true;
                            break;
                        }
                    }
                }
                else
                {
                    AutodiscoverStepResult scpStep = new AutodiscoverStepResult
                    {
                        StepNumber = stepNum++,
                        StageName = "Active Directory SCP Lookup",
                        TargetUrl = "LDAP://ConfigurationNamingContext",
                        Host = "AD Domain Controller",
                        ResultSummary = "No Autodiscover SCP found in Active Directory (client outside domain or standalone).",
                        Success = false
                    };
                    simResult.Steps.Add(scpStep);
                    if (onStepCompleted != null) onStepCompleted(scpStep);
                }

                // Step 2: HTTPS Root Domain (https://domain.com/autodiscover/autodiscover.xml)
                if (!simResult.Succeeded)
                {
                    ct.ThrowIfCancellationRequested();
                    string rootUrl = "https://" + domain + "/autodiscover/autodiscover.xml";
                    AutodiscoverStepResult step = ExecuteStep(stepNum++, "HTTPS Root Domain", rootUrl, email, protocolType, ct);
                    simResult.Steps.Add(step);
                    if (onStepCompleted != null) onStepCompleted(step);

                    if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                    {
                        simResult.SuccessfulStep = step;
                        simResult.ParsedResponse = ParseResponse(step.ResponseBody, protocolType);
                        simResult.Succeeded = true;
                    }
                }

                // Step 3: HTTPS Autodiscover Domain (https://autodiscover.domain.com/autodiscover/autodiscover.xml)
                if (!simResult.Succeeded)
                {
                    ct.ThrowIfCancellationRequested();
                    string autoDUrl = "https://autodiscover." + domain + "/autodiscover/autodiscover.xml";
                    AutodiscoverStepResult step = ExecuteStep(stepNum++, "HTTPS Autodiscover Domain", autoDUrl, email, protocolType, ct);
                    simResult.Steps.Add(step);
                    if (onStepCompleted != null) onStepCompleted(step);

                    if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                    {
                        simResult.SuccessfulStep = step;
                        simResult.ParsedResponse = ParseResponse(step.ResponseBody, protocolType);
                        simResult.Succeeded = true;
                    }
                }

                // Step 4: HTTP Unauthenticated Redirect Check (http://autodiscover.domain.com/autodiscover/autodiscover.xml)
                if (!simResult.Succeeded)
                {
                    ct.ThrowIfCancellationRequested();
                    string httpUrl = "http://autodiscover." + domain + "/autodiscover/autodiscover.xml";
                    AutodiscoverStepResult step = ExecuteStep(stepNum++, "HTTP Redirect Check", httpUrl, email, protocolType, ct, isRedirectCheck: true);
                    simResult.Steps.Add(step);
                    if (onStepCompleted != null) onStepCompleted(step);

                    // If redirected to HTTPS endpoint, test that redirected target
                    string redirectUrl = null;
                    if (step.ResponseHeaders.ContainsKey("Location"))
                    {
                        redirectUrl = step.ResponseHeaders["Location"];
                    }

                    if (!string.IsNullOrEmpty(redirectUrl))
                    {
                        ct.ThrowIfCancellationRequested();
                        AutodiscoverStepResult redirStep = ExecuteStep(stepNum++, "Followed HTTP Redirect -> " + GetHostFromUrl(redirectUrl), redirectUrl, email, protocolType, ct);
                        simResult.Steps.Add(redirStep);
                        if (onStepCompleted != null) onStepCompleted(redirStep);

                        if (redirStep.Success && !string.IsNullOrEmpty(redirStep.ResponseBody))
                        {
                            simResult.SuccessfulStep = redirStep;
                            simResult.ParsedResponse = ParseResponse(redirStep.ResponseBody, protocolType);
                            simResult.Succeeded = true;
                        }
                    }
                }

                // Step 5: DNS SRV Record Query (_autodiscover._tcp.domain.com)
                if (!simResult.Succeeded)
                {
                    ct.ThrowIfCancellationRequested();
                    string srvRecordName = "_autodiscover._tcp." + domain;
                    string srvHost;
                    int srvPort;
                    string srvDetails;

                    bool srvFound = QueryDnsSrv(srvRecordName, out srvHost, out srvPort, out srvDetails);
                    AutodiscoverStepResult srvStep = new AutodiscoverStepResult
                    {
                        StepNumber = stepNum++,
                        StageName = "DNS SRV Record Query",
                        TargetUrl = srvRecordName,
                        Host = srvRecordName,
                        ResolvedIps = srvFound ? (srvHost + ":" + srvPort) : "-",
                        ResultSummary = srvFound ? ("SRV record found: Host=" + srvHost + ", Port=" + srvPort) : ("No SRV record found: " + srvDetails),
                        Success = srvFound
                    };
                    simResult.Steps.Add(srvStep);
                    if (onStepCompleted != null) onStepCompleted(srvStep);

                    if (srvFound && !string.IsNullOrEmpty(srvHost))
                    {
                        ct.ThrowIfCancellationRequested();
                        string srvTargetUrl = "https://" + srvHost + ":" + (srvPort > 0 ? srvPort : 443) + "/autodiscover/autodiscover.xml";
                        AutodiscoverStepResult step = ExecuteStep(stepNum++, "HTTPS DNS SRV Target (" + srvHost + ")", srvTargetUrl, email, protocolType, ct);
                        simResult.Steps.Add(step);
                        if (onStepCompleted != null) onStepCompleted(step);

                        if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                        {
                            simResult.SuccessfulStep = step;
                            simResult.ParsedResponse = ParseResponse(step.ResponseBody, protocolType);
                            simResult.Succeeded = true;
                        }
                    }
                }

                // Step 6: Office 365 Endpoint Fallback (https://autodiscover-s.outlook.com/autodiscover/autodiscover.xml)
                if (!simResult.Succeeded)
                {
                    ct.ThrowIfCancellationRequested();
                    string o365Url = "https://autodiscover-s.outlook.com/autodiscover/autodiscover.xml";
                    AutodiscoverStepResult step = ExecuteStep(stepNum++, "Office 365 Cloud Endpoint", o365Url, email, protocolType, ct);
                    simResult.Steps.Add(step);
                    if (onStepCompleted != null) onStepCompleted(step);

                    if (step.Success && !string.IsNullOrEmpty(step.ResponseBody))
                    {
                        simResult.SuccessfulStep = step;
                        simResult.ParsedResponse = ParseResponse(step.ResponseBody, protocolType);
                        simResult.Succeeded = true;
                    }
                }
            }

            if (simResult.Succeeded && simResult.SuccessfulStep != null)
            {
                simResult.OverallSummary = "SUCCESS: Outlook Autodiscover succeeded at Step " +
                    simResult.SuccessfulStep.StepNumber + " (" + simResult.SuccessfulStep.StageName + ") -> " +
                    simResult.SuccessfulStep.TargetUrl;
            }
            else
            {
                simResult.OverallSummary = "FAILED: All Autodiscover attempts exhausted without retrieving a valid configuration response.";
            }

            Log.Info("Autodiscover simulation finished. Result: " + simResult.OverallSummary);
            return simResult;
        }

        private AutodiscoverStepResult ExecuteStep(
            int stepNum,
            string stageName,
            string url,
            string email,
            string protocolType,
            CancellationToken ct,
            bool isRedirectCheck = false)
        {
            AutodiscoverStepResult step = new AutodiscoverStepResult
            {
                StepNumber = stepNum,
                StageName = stageName,
                TargetUrl = url
            };

            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                step.ResultSummary = "Invalid URL: " + url;
                step.Success = false;
                return step;
            }

            step.Host = uri.Host;

            // 1. DNS Resolution Trace
            Stopwatch swDns = Stopwatch.StartNew();
            try
            {
                IPAddress[] ips = Dns.GetHostAddresses(uri.Host);
                swDns.Stop();
                step.DnsTimeMs = swDns.ElapsedMilliseconds;
                step.ResolvedIps = string.Join(", ", ips.Select(ip => ip.ToString()).ToArray());
            }
            catch (Exception ex)
            {
                swDns.Stop();
                step.DnsTimeMs = swDns.ElapsedMilliseconds;
                step.ResolvedIps = "DNS resolution failed: " + ex.Message;
                step.ResultSummary = "DNS lookup failed: " + ex.Message;
                step.Success = false;
                step.ErrorDetails = NetworkDiag.Explain(ex);
                return step;
            }

            // 2. HTTP Request Execution
            Stopwatch swTotal = Stopwatch.StartNew();
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(uri);
            req.UserAgent = OutlookUserAgent;
            req.Timeout = 15000;
            req.ReadWriteTimeout = 20000;
            req.AllowAutoRedirect = false; // We inspect redirects explicitly like Outlook does

            // Protocol method and body setup
            if (isRedirectCheck)
            {
                req.Method = "GET";
                step.RequestMethod = "GET";
            }
            else if (protocolType == "JSON")
            {
                req.Method = "GET";
                req.Accept = "application/json";
                step.RequestMethod = "GET";
            }
            else
            {
                req.Method = "POST";
                req.ContentType = "text/xml; charset=utf-8";
                req.Accept = "text/xml";
                step.RequestMethod = "POST";
                step.RequestBody = BuildPoxAutodiscoverRequest(email);
            }

            // Authentication setup
            if (!isRedirectCheck)
            {
                if (_credentials != null)
                {
                    req.Credentials = _credentials;
                }
                else
                {
                    req.UseDefaultCredentials = true;
                }
            }

            // Capture request headers for trace
            step.RequestHeaders["Host"] = uri.Host + (uri.IsDefaultPort ? "" : ":" + uri.Port);
            step.RequestHeaders["User-Agent"] = req.UserAgent;
            if (!string.IsNullOrEmpty(req.ContentType)) step.RequestHeaders["Content-Type"] = req.ContentType;
            if (!string.IsNullOrEmpty(req.Accept)) step.RequestHeaders["Accept"] = req.Accept;
            step.RequestHeaders["Method"] = req.Method;
            step.RequestHeaders["Credentials"] = (_credentials != null) ? (_credentials.Domain + "\\" + _credentials.UserName) : "Current Windows User";

            // SSL Certificate Inspection Callback
            SslCertInfo capturedCert = null;
            if (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
            {
                req.ServerCertificateValidationCallback = delegate(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
                {
                    if (certificate != null)
                    {
                        X509Certificate2 cert2 = certificate as X509Certificate2 ?? new X509Certificate2(certificate);
                        capturedCert = ExtractCertificateInfo(cert2, sslPolicyErrors);
                    }
                    return _bypassSsl ? true : (sslPolicyErrors == SslPolicyErrors.None);
                };
            }

            // Send payload if POST
            try
            {
                if (req.Method == "POST" && !string.IsNullOrEmpty(step.RequestBody))
                {
                    byte[] payloadBytes = Encoding.UTF8.GetBytes(step.RequestBody);
                    req.ContentLength = payloadBytes.Length;
                    using (Stream requestStream = req.GetRequestStream())
                    {
                        requestStream.Write(payloadBytes, 0, payloadBytes.Length);
                    }
                }

                // Read response
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    swTotal.Stop();
                    step.TotalTimeMs = swTotal.ElapsedMilliseconds;
                    step.SslCert = capturedCert;
                    PopulateResponseData(step, resp);
                }
            }
            catch (WebException wex)
            {
                swTotal.Stop();
                step.TotalTimeMs = swTotal.ElapsedMilliseconds;
                step.SslCert = capturedCert;

                if (wex.Response is HttpWebResponse)
                {
                    using (HttpWebResponse errResp = (HttpWebResponse)wex.Response)
                    {
                        PopulateResponseData(step, errResp);
                    }
                }
                else
                {
                    step.Success = false;
                    step.HttpStatusCode = 0;
                    step.HttpStatusDescription = "Network Error: " + wex.Status;
                    step.ErrorDetails = NetworkDiag.Explain(wex);
                    step.ResultSummary = "Connection failed (" + wex.Status + "): " + wex.Message;
                }
            }
            catch (Exception ex)
            {
                swTotal.Stop();
                step.TotalTimeMs = swTotal.ElapsedMilliseconds;
                step.SslCert = capturedCert;
                step.Success = false;
                step.HttpStatusCode = 0;
                step.HttpStatusDescription = ex.GetType().Name;
                step.ErrorDetails = NetworkDiag.Explain(ex);
                step.ResultSummary = "Failed: " + ex.Message;
            }

            return step;
        }

        private static void PopulateResponseData(AutodiscoverStepResult step, HttpWebResponse resp)
        {
            step.HttpStatusCode = (int)resp.StatusCode;
            step.HttpStatusDescription = resp.StatusCode.ToString() + " (" + (int)resp.StatusCode + ")";

            // Capture all response headers
            foreach (string headerName in resp.Headers.AllKeys)
            {
                step.ResponseHeaders[headerName] = resp.Headers[headerName];
            }

            // Extract Exchange specific diagnostic headers
            if (step.ResponseHeaders.ContainsKey("X-CalculatedBETarget"))
                step.CalculatedBETarget = step.ResponseHeaders["X-CalculatedBETarget"];
            if (step.ResponseHeaders.ContainsKey("X-FEServer"))
                step.FrontendServer = step.ResponseHeaders["X-FEServer"];
            if (step.ResponseHeaders.ContainsKey("X-BEServer"))
                step.BackendServer = step.ResponseHeaders["X-BEServer"];
            if (step.ResponseHeaders.ContainsKey("request-id"))
                step.RequestId = step.ResponseHeaders["request-id"];

            // Read body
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
                step.ResponseBody = "<Error reading response stream: " + ex.Message + ">";
            }

            // Analyze status and content
            if (step.HttpStatusCode == 200)
            {
                if (!string.IsNullOrEmpty(step.ResponseBody) &&
                    (step.ResponseBody.IndexOf("<Autodiscover", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     step.ResponseBody.IndexOf("Autodiscoverv1", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     step.ResponseBody.IndexOf("Protocol", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    step.Success = true;
                    step.ResultSummary = "200 OK: Valid Autodiscover configuration payload received (" + step.TotalTimeMs + " ms)";
                }
                else
                {
                    step.Success = false;
                    step.ResultSummary = "200 OK, but returned content is not an Autodiscover response";
                }
            }
            else if (step.HttpStatusCode == 301 || step.HttpStatusCode == 302 || step.HttpStatusCode == 307)
            {
                string loc = step.ResponseHeaders.ContainsKey("Location") ? step.ResponseHeaders["Location"] : "unknown";
                step.Success = false;
                step.ResultSummary = (int)resp.StatusCode + " Redirect: Target -> " + loc;
            }
            else if (step.HttpStatusCode == 401)
            {
                string authMethods = step.ResponseHeaders.ContainsKey("WWW-Authenticate") ? step.ResponseHeaders["WWW-Authenticate"] : "None";
                step.Success = false;
                step.ResultSummary = "401 Unauthorized: Authentication required (Challenges: " + authMethods + ")";
            }
            else if (step.HttpStatusCode == 403)
            {
                step.Success = false;
                step.ResultSummary = "403 Forbidden: Access denied by web server or virtual directory";
            }
            else if (step.HttpStatusCode == 404)
            {
                step.Success = false;
                step.ResultSummary = "404 Not Found: Autodiscover endpoint does not exist at this URL";
            }
            else if (step.HttpStatusCode >= 500)
            {
                step.Success = false;
                step.ResultSummary = step.HttpStatusCode + " Server Error: Exchange/IIS failure (BE: " + step.CalculatedBETarget + ")";
            }
            else
            {
                step.Success = false;
                step.ResultSummary = "HTTP " + step.HttpStatusCode + " " + resp.StatusDescription;
            }
        }

        private static SslCertInfo ExtractCertificateInfo(X509Certificate2 cert, SslPolicyErrors errors)
        {
            SslCertInfo info = new SslCertInfo
            {
                Subject = cert.Subject,
                Issuer = cert.Issuer,
                ValidFrom = cert.NotBefore,
                ValidTo = cert.NotAfter,
                Thumbprint = cert.Thumbprint,
                IsValid = (errors == SslPolicyErrors.None),
                ValidationErrors = errors.ToString()
            };

            // Parse SANs
            foreach (X509Extension ext in cert.Extensions)
            {
                if (ext.Oid != null && ext.Oid.Value == "2.5.29.17") // Subject Alternative Name OID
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
                                if (!string.IsNullOrEmpty(trimmed) && !info.SubjectAlternativeNames.Contains(trimmed))
                                    info.SubjectAlternativeNames.Add(trimmed);
                            }
                        }
                    }
                    catch { }
                }
            }

            return info;
        }

        public static string BuildPoxAutodiscoverRequest(string email)
        {
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
                   "<Autodiscover xmlns=\"http://schemas.microsoft.com/exchange/autodiscover/outlook/requestschema/2006\">\r\n" +
                   "  <Request>\r\n" +
                   "    <EMailAddress>" + SecurityElement(email) + "</EMailAddress>\r\n" +
                   "    <AcceptableResponseSchema>http://schemas.microsoft.com/exchange/autodiscover/outlook/responseschema/2006a</AcceptableResponseSchema>\r\n" +
                   "  </Request>\r\n" +
                   "</Autodiscover>";
        }

        private static string SecurityElement(string input)
        {
            return (input ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
        }

        public static AutodiscoverParsedResponse ParseResponse(string rawContent, string protocolType)
        {
            if (string.IsNullOrEmpty(rawContent)) return null;

            AutodiscoverParsedResponse parsed = new AutodiscoverParsedResponse
            {
                RawContent = rawContent,
                ResponseType = protocolType
            };

            try
            {
                XDocument doc = XDocument.Parse(rawContent);

                // User details
                XElement userElem = doc.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("User", StringComparison.OrdinalIgnoreCase));
                if (userElem != null)
                {
                    parsed.UserDisplayName = GetElementValue(userElem, "DisplayName");
                    parsed.UserEmail = GetElementValue(userElem, "EMailAddress");
                    parsed.UserLegacyDN = GetElementValue(userElem, "LegacyDN");
                    parsed.AutoDiscoverSMTPAddress = GetElementValue(userElem, "AutoDiscoverSMTPAddress");
                }

                // Account / Action details
                XElement accountElem = doc.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("Account", StringComparison.OrdinalIgnoreCase));
                if (accountElem != null)
                {
                    string action = GetElementValue(accountElem, "Action");
                    if (!string.IsNullOrEmpty(action)) parsed.Action = action;

                    if (action.Equals("redirectAddr", StringComparison.OrdinalIgnoreCase))
                    {
                        parsed.RedirectTarget = GetElementValue(accountElem, "RedirectAddr");
                    }
                    else if (action.Equals("redirectUrl", StringComparison.OrdinalIgnoreCase))
                    {
                        parsed.RedirectTarget = GetElementValue(accountElem, "Server");
                    }
                }

                // Check for errors
                foreach (XElement errElem in doc.Descendants().Where(e => e.Name.LocalName.Equals("Error", StringComparison.OrdinalIgnoreCase)))
                {
                    string code = GetElementValue(errElem, "ErrorCode");
                    string msg = GetElementValue(errElem, "Message");
                    parsed.Errors.Add("Error " + code + ": " + msg);
                }

                // Protocol Elements (EX, EXPR, WEB, mapiHttp)
                foreach (XElement proto in doc.Descendants().Where(e => e.Name.LocalName.Equals("Protocol", StringComparison.OrdinalIgnoreCase)))
                {
                    string protoType = GetElementValue(proto, "Type");
                    if (string.IsNullOrEmpty(protoType)) continue;

                    if (protoType.Equals("EX", StringComparison.OrdinalIgnoreCase))
                    {
                        parsed.MailboxServer = GetElementValue(proto, "Server");
                        parsed.MailboxDatabase = GetElementValue(proto, "MdbDN");
                        AddIfPresent(parsed.InternalUrls, "EWS (Internal)", GetElementValue(proto, "EwsUrl"));
                        AddIfPresent(parsed.InternalUrls, "OAB (Internal)", GetElementValue(proto, "OABUrl"));
                        AddIfPresent(parsed.InternalUrls, "Unified Messaging", GetElementValue(proto, "UMUrl"));
                    }
                    else if (protoType.Equals("EXPR", StringComparison.OrdinalIgnoreCase))
                    {
                        AddIfPresent(parsed.ExternalUrls, "RPC Proxy (Outlook Anywhere)", GetElementValue(proto, "Server"));
                        AddIfPresent(parsed.ExternalUrls, "EWS (External)", GetElementValue(proto, "EwsUrl"));
                        AddIfPresent(parsed.ExternalUrls, "OAB (External)", GetElementValue(proto, "OABUrl"));
                        AddIfPresent(parsed.ProtocolSettings, "EXPR SSL", GetElementValue(proto, "SSL"));
                        AddIfPresent(parsed.ProtocolSettings, "EXPR AuthPackage", GetElementValue(proto, "AuthPackage"));
                    }
                    else if (protoType.Equals("mapiHttp", StringComparison.OrdinalIgnoreCase))
                    {
                        AddIfPresent(parsed.InternalUrls, "MAPI Mailbox URL", GetElementValue(proto, "MailboxUrl"));
                        AddIfPresent(parsed.InternalUrls, "MAPI AddressBook URL", GetElementValue(proto, "AddressBookUrl"));
                    }
                    else if (protoType.Equals("WEB", StringComparison.OrdinalIgnoreCase))
                    {
                        XElement intElem = proto.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("Internal", StringComparison.OrdinalIgnoreCase));
                        if (intElem != null)
                        {
                            AddIfPresent(parsed.InternalUrls, "OWA (Internal)", GetElementValue(intElem, "OWAUrl"));
                            AddIfPresent(parsed.InternalUrls, "ECP (Internal)", GetElementValue(intElem, "ECPUrl"));
                        }
                        XElement extElem = proto.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("External", StringComparison.OrdinalIgnoreCase));
                        if (extElem != null)
                        {
                            AddIfPresent(parsed.ExternalUrls, "OWA (External)", GetElementValue(extElem, "OWAUrl"));
                            AddIfPresent(parsed.ExternalUrls, "ECP (External)", GetElementValue(extElem, "ECPUrl"));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                parsed.Errors.Add("XML parsing notice: " + ex.Message);
            }

            return parsed;
        }

        private static string GetElementValue(XElement parent, string elementName)
        {
            if (parent == null) return "";
            XElement child = parent.Elements().FirstOrDefault(e => e.Name.LocalName.Equals(elementName, StringComparison.OrdinalIgnoreCase));
            return child != null ? child.Value.Trim() : "";
        }

        private static void AddIfPresent(Dictionary<string, string> dict, string key, string value)
        {
            if (!string.IsNullOrEmpty(value) && !dict.ContainsKey(key))
            {
                dict[key] = value;
            }
        }

        private List<string> DiscoverAdScpUrls()
        {
            List<string> list = new List<string>();
            try
            {
                string cfg;
                DirectoryEntry rootEntry = _credentials != null
                    ? new DirectoryEntry("LDAP://RootDSE", _credentials.UserName, _credentials.Password, AuthenticationTypes.Secure)
                    : new DirectoryEntry("LDAP://RootDSE");

                using (rootEntry)
                {
                    if (rootEntry.Properties["configurationNamingContext"] == null ||
                        rootEntry.Properties["configurationNamingContext"].Count == 0)
                    {
                        return list;
                    }
                    cfg = Convert.ToString(rootEntry.Properties["configurationNamingContext"].Value);
                }

                DirectoryEntry cfgEntry = _credentials != null
                    ? new DirectoryEntry("LDAP://" + cfg, _credentials.UserName, _credentials.Password, AuthenticationTypes.Secure)
                    : new DirectoryEntry("LDAP://" + cfg);

                using (cfgEntry)
                using (DirectorySearcher ds = new DirectorySearcher(cfgEntry))
                {
                    ds.Filter = "(&(objectCategory=serviceConnectionPoint)(|(keywords=67661d7F-8CD4-4475-BB5F-2625E60866A3)(keywords=77370562-de96-450c-a222-91883307b33b)))";
                    ds.PropertiesToLoad.AddRange(new string[] { "name", "serviceBindingInformation", "keywords" });
                    ds.PageSize = 100;

                    foreach (SearchResult res in ds.FindAll())
                    {
                        if (res.Properties["serviceBindingInformation"].Count > 0)
                        {
                            foreach (object val in res.Properties["serviceBindingInformation"])
                            {
                                string url = Convert.ToString(val);
                                if (!string.IsNullOrEmpty(url) && !list.Contains(url))
                                {
                                    list.Add(url);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Info("Active Directory SCP lookup notice: " + ex.Message);
            }
            return list;
        }

        private static bool QueryDnsSrv(string srvRecord, out string targetHost, out int targetPort, out string details)
        {
            targetHost = "";
            targetPort = 0;
            details = "";

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("nslookup.exe", "-type=SRV " + srvRecord)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (Process proc = Process.Start(psi))
                {
                    string output = proc.StandardOutput.ReadToEnd();
                    proc.WaitForExit(4000);

                    details = output;
                    string[] lines = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string line in lines)
                    {
                        string trimmed = line.Trim();
                        if (trimmed.IndexOf("svr hostname", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            trimmed.IndexOf("hostname", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            int eq = trimmed.IndexOf('=');
                            if (eq > 0) targetHost = trimmed.Substring(eq + 1).Trim().TrimEnd('.');
                        }
                        else if (trimmed.IndexOf("port", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            int eq = trimmed.IndexOf('=');
                            if (eq > 0)
                            {
                                int p;
                                if (int.TryParse(trimmed.Substring(eq + 1).Trim(), out p)) targetPort = p;
                            }
                        }
                    }

                    return !string.IsNullOrEmpty(targetHost);
                }
            }
            catch (Exception ex)
            {
                details = ex.Message;
                return false;
            }
        }

        private static string GetDomainFromEmail(string email)
        {
            int at = email.LastIndexOf('@');
            return (at >= 0 && at < email.Length - 1) ? email.Substring(at + 1).Trim() : email.Trim();
        }

        private static string GetHostFromUrl(string url)
        {
            try
            {
                Uri u = new Uri(url);
                return u.Host;
            }
            catch { return url; }
        }
    }
}
