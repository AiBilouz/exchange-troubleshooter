using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using ExchangeTroubleshooter.Logs;

namespace ExchangeTroubleshooter.Core
{
    public class ServiceDefinition
    {
        public string Name { get; set; }
        public string Key { get; set; }
        public string FrontendPath { get; set; }
        public string BackendPath { get; set; }
        public int FrontendPort { get; set; }
        public int BackendPort { get; set; }
        public string Method { get; set; }
        public string ExpectedAppPool { get; set; }
        public string Description { get; set; }

        public ServiceDefinition()
        {
            FrontendPort = 443;
            BackendPort = 444;
            Method = "GET";
        }

        public static List<ServiceDefinition> GetAll()
        {
            return new List<ServiceDefinition>
            {
                new ServiceDefinition
                {
                    Name = "OWA (Outlook on the Web)",
                    Key = "OWA",
                    FrontendPath = "/owa/healthcheck.htm",
                    BackendPath = "/owa/healthcheck.htm",
                    Method = "GET",
                    ExpectedAppPool = "MSExchangeOWABackEndAppPool",
                    Description = "Exchange Web Access client interface"
                },
                new ServiceDefinition
                {
                    Name = "ECP (Exchange Control Panel / Admin Center)",
                    Key = "ECP",
                    FrontendPath = "/ecp/healthcheck.htm",
                    BackendPath = "/ecp/healthcheck.htm",
                    Method = "GET",
                    ExpectedAppPool = "MSExchangeECPBackEndAppPool",
                    Description = "Exchange Admin Center administration portal"
                },
                new ServiceDefinition
                {
                    Name = "EWS (Exchange Web Services)",
                    Key = "EWS",
                    FrontendPath = "/EWS/Exchange.asmx",
                    BackendPath = "/EWS/Exchange.asmx",
                    Method = "GET",
                    ExpectedAppPool = "MSExchangeServicesAppPool",
                    Description = "Messaging, calendar, and contacts web service interface"
                },
                new ServiceDefinition
                {
                    Name = "MAPI Mailbox (MAPI over HTTP)",
                    Key = "MAPI",
                    FrontendPath = "/mapi/emsmdb/",
                    BackendPath = "/mapi/emsmdb/",
                    Method = "POST",
                    ExpectedAppPool = "MSExchangeMapiMailboxAppPool",
                    Description = "Primary Outlook email sync and RPC transport protocol"
                },
                new ServiceDefinition
                {
                    Name = "MAPI AddressBook (NSPI)",
                    Key = "MAPI-AB",
                    FrontendPath = "/mapi/nspi/",
                    BackendPath = "/mapi/nspi/",
                    Method = "POST",
                    ExpectedAppPool = "MSExchangeMapiAddressBookAppPool",
                    Description = "Global Address List (GAL) and address book lookups"
                },
                new ServiceDefinition
                {
                    Name = "ActiveSync (EAS / Mobile Devices)",
                    Key = "ActiveSync",
                    FrontendPath = "/Microsoft-Server-ActiveSync/default.eas",
                    BackendPath = "/Microsoft-Server-ActiveSync/default.eas",
                    Method = "OPTIONS",
                    ExpectedAppPool = "MSExchangeSyncAppPool",
                    Description = "Mobile phone and tablet push synchronization protocol"
                },
                new ServiceDefinition
                {
                    Name = "OAB (Offline Address Book)",
                    Key = "OAB",
                    FrontendPath = "/OAB/",
                    BackendPath = "/OAB/",
                    Method = "GET",
                    ExpectedAppPool = "MSExchangeOABBackEndAppPool",
                    Description = "Offline Address Book web distribution service"
                },
                new ServiceDefinition
                {
                    Name = "Autodiscover (POX XML)",
                    Key = "Autodiscover",
                    FrontendPath = "/autodiscover/autodiscover.xml",
                    BackendPath = "/autodiscover/autodiscover.xml",
                    Method = "POST",
                    ExpectedAppPool = "MSExchangeAutodiscoverAppPool",
                    Description = "Automated Outlook client configuration and discovery engine"
                },
                new ServiceDefinition
                {
                    Name = "PowerShell (Remote Exchange EMS)",
                    Key = "PowerShell",
                    FrontendPath = "/PowerShell/",
                    BackendPath = "/PowerShell/",
                    Method = "POST",
                    ExpectedAppPool = "MSExchangePowerShellBackEndAppPool",
                    Description = "Remote WinRM Exchange Management Shell endpoint"
                },
                new ServiceDefinition
                {
                    Name = "RPC/HTTP (Outlook Anywhere)",
                    Key = "RpcHttp",
                    FrontendPath = "/rpc/rpcproxy.dll",
                    BackendPath = "/rpc/rpcproxy.dll",
                    Method = "GET",
                    ExpectedAppPool = "MSExchangeRpcHttpBackEndAppPool",
                    Description = "Legacy RPC-over-HTTP encapsulation proxy"
                }
            };
        }
    }

    public class TraceHop
    {
        public int HopNumber { get; set; }
        public string Tier { get; set; }            // Frontend (CAS), Routing/AD, Backend (Mailbox)
        public string StageName { get; set; }       // Descriptive name
        public string TargetServer { get; set; }    // Hostname/IP
        public int TargetPort { get; set; }         // 443 or 444
        public string TargetUrl { get; set; }
        public string Method { get; set; }
        public string LocalEndpoint { get; set; }   // Client socket
        public string RemoteEndpoint { get; set; }  // Server socket
        public long DnsLatencyMs { get; set; }
        public long TcpHandshakeMs { get; set; }
        public long TotalLatencyMs { get; set; }
        public int HttpStatusCode { get; set; }
        public string HttpStatusDescription { get; set; }

        public SslCertInfo SslCertificate { get; set; }
        public Dictionary<string, string> RequestHeaders { get; set; }
        public Dictionary<string, string> ResponseHeaders { get; set; }
        public string RequestBody { get; set; }
        public string ResponseBody { get; set; }

        // Exchange Correlation and Routing Headers
        public string ExchangeFrontend { get; set; }      // X-FEServer
        public string ExchangeBackend { get; set; }       // X-CalculatedBETarget / X-BEServer
        public string RequestId { get; set; }             // request-id / client-request-id
        public string BackendHttpStatus { get; set; }     // X-BackEndHttpStatus
        public string WwwAuthenticate { get; set; }

        public bool Success { get; set; }
        public bool HasError { get; set; }
        public string ErrorSummary { get; set; }
        public string HighlightedReason { get; set; }     // Deep explanation of the reason behind the error
        public string RecommendedAction { get; set; }     // Concrete fix steps

        public TraceHop()
        {
            RequestHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ResponseHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            LocalEndpoint = "-";
            RemoteEndpoint = "-";
            HttpStatusDescription = "-";
            HighlightedReason = "";
            RecommendedAction = "";
        }
    }

    public class UserTraceResult
    {
        public string UserIdentity { get; set; }
        public ServiceDefinition Service { get; set; }
        public string TargetFrontend { get; set; }
        public string TargetBackend { get; set; }
        public string CorrelationRequestId { get; set; }
        public DateTime Timestamp { get; set; }

        public bool OverallSuccess { get; set; }
        public string FailureTier { get; set; }          // Frontend, Routing, Backend
        public string HighlightVerdict { get; set; }
        public string ReasonBehindError { get; set; }
        public string RecommendedAction { get; set; }

        public List<TraceHop> Hops { get; set; }
        public List<LogEntry> CorrelatedLogEntries { get; set; }

        public UserTraceResult()
        {
            Timestamp = DateTime.Now;
            Hops = new List<TraceHop>();
            CorrelatedLogEntries = new List<LogEntry>();
            HighlightVerdict = "In Progress...";
            ReasonBehindError = "";
            RecommendedAction = "";
        }
    }

    public class UserConnectionTracerEngine
    {
        private const string UserAgent = "ExchangeTroubleshooter-UserTracer/2.0 (Windows NT 10.0; Win64; x64; Exchange Admin Tool)";
        private readonly NetworkCredential _credentials;
        private readonly bool _bypassSsl;

        public UserConnectionTracerEngine(NetworkCredential cred, bool bypassSsl = true)
        {
            _credentials = cred;
            _bypassSsl = bypassSsl;

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | (SecurityProtocolType)12288;
            }
            catch { }
        }

        /// <summary>
        /// Executes a live end-to-end user connection trace from Frontend CAS to Backend Mailbox Server.
        /// </summary>
        public UserTraceResult TraceLiveUserConnection(
            string user,
            ServiceDefinition service,
            string frontendHost,
            string backendOverride,
            Action<TraceHop> onHopProgress,
            CancellationToken ct)
        {
            UserTraceResult result = new UserTraceResult
            {
                UserIdentity = user,
                Service = service,
                TargetFrontend = frontendHost
            };

            string clientRequestId = Guid.NewGuid().ToString();
            result.CorrelationRequestId = clientRequestId;

            // =========================================================================
            // HOP 1: Client -> Frontend CAS (Port 443)
            // =========================================================================
            ct.ThrowIfCancellationRequested();
            string feUrl = BuildUrl(frontendHost, service.FrontendPort, service.FrontendPath);
            Uri feUri = new Uri(feUrl);
            TraceHop hop1 = ExecuteHttpProbe(
                hopNum: 1,
                tier: "Frontend (CAS)",
                stageName: "1. Client Connection to Frontend CAS (" + feUri.Host + ":" + feUri.Port + ")",
                targetServer: feUri.Host,
                targetPort: feUri.Port,
                url: feUrl,
                method: service.Method,
                user: user,
                requestId: clientRequestId,
                service: service,
                isBackendDirect: false,
                ct: ct);

            result.Hops.Add(hop1);
            if (onHopProgress != null) onHopProgress(hop1);

            // Extract routing headers from Frontend response
            string resolvedBackend = null;
            if (!string.IsNullOrEmpty(hop1.ExchangeBackend))
            {
                resolvedBackend = hop1.ExchangeBackend;
            }
            else if (!string.IsNullOrEmpty(backendOverride))
            {
                resolvedBackend = backendOverride.Trim();
            }

            result.TargetBackend = resolvedBackend;

            // =========================================================================
            // HOP 2: Frontend-to-Backend Routing & Active Directory Resolution Inspection
            // =========================================================================
            ct.ThrowIfCancellationRequested();
            TraceHop hop2 = InspectRoutingHop(hop1, user, service, resolvedBackend);
            result.Hops.Add(hop2);
            if (onHopProgress != null) onHopProgress(hop2);

            // =========================================================================
            // HOP 3: Direct Backend Mailbox Role Probe (Port 444)
            // =========================================================================
            if (!string.IsNullOrEmpty(resolvedBackend))
            {
                ct.ThrowIfCancellationRequested();
                string beHost = CleanServerHost(resolvedBackend);
                int bePort = service.BackendPort;
                string beUrl = BuildUrl(resolvedBackend, bePort, service.BackendPath, feUri.Scheme);
                Uri beUri = new Uri(beUrl);
                TraceHop hop3 = ExecuteHttpProbe(
                    hopNum: 3,
                    tier: "Backend (Mailbox Role)",
                    stageName: "3. Direct Backend Verification (" + beUri.Host + ":" + beUri.Port + ")",
                    targetServer: beUri.Host,
                    targetPort: beUri.Port,
                    url: beUrl,
                    method: service.Method,
                    user: user,
                    requestId: clientRequestId,
                    service: service,
                    isBackendDirect: true,
                    ct: ct);

                result.Hops.Add(hop3);
                if (onHopProgress != null) onHopProgress(hop3);
            }

            // Synthesize end-to-end diagnosis
            SynthesizeDiagnosis(result);
            return result;
        }

        private TraceHop ExecuteHttpProbe(
            int hopNum,
            string tier,
            string stageName,
            string targetServer,
            int targetPort,
            string url,
            string method,
            string user,
            string requestId,
            ServiceDefinition service,
            bool isBackendDirect,
            CancellationToken ct)
        {
            TraceHop hop = new TraceHop
            {
                HopNumber = hopNum,
                Tier = tier,
                StageName = stageName,
                TargetServer = targetServer,
                TargetPort = targetPort,
                TargetUrl = url,
                Method = method,
                RequestId = requestId
            };

            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                hop.HasError = true;
                hop.ErrorSummary = "Invalid URL format: " + url;
                hop.HighlightedReason = "The generated endpoint URL is malformed. Verify server host name.";
                return hop;
            }

            // 1. DNS Resolution
            IPAddress targetIp = null;
            Stopwatch swDns = Stopwatch.StartNew();
            try
            {
                IPAddress[] ips = Dns.GetHostAddresses(uri.Host);
                swDns.Stop();
                hop.DnsLatencyMs = swDns.ElapsedMilliseconds;
                if (ips != null && ips.Length > 0)
                {
                    targetIp = ips[0];
                }
                else
                {
                    hop.HasError = true;
                    hop.ErrorSummary = "DNS lookup for '" + uri.Host + "' returned 0 IP addresses.";
                    hop.HighlightedReason = "DNS Server could not resolve hostname '" + uri.Host + "'. Verify forward lookup zone in Active Directory DNS.";
                    hop.RecommendedAction = "Run: Resolve-DnsName " + uri.Host + " to test DNS records.";
                    return hop;
                }
            }
            catch (Exception ex)
            {
                swDns.Stop();
                hop.DnsLatencyMs = swDns.ElapsedMilliseconds;
                hop.HasError = true;
                hop.ErrorSummary = "DNS lookup failed for '" + uri.Host + "': " + ex.Message;
                hop.HighlightedReason = "DNS failure: The host '" + uri.Host + "' could not be resolved from this machine. " + NetworkDiag.Explain(ex);
                hop.RecommendedAction = "Verify DNS server configuration and ensure the server's FQDN has a valid Host (A) record in Active Directory DNS.";
                return hop;
            }

            // 2. TCP Socket Connection Handshake
            int timeoutMs = 8000;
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
                    hop.TcpHandshakeMs = swTcp.ElapsedMilliseconds;

                    if (!connected)
                    {
                        hop.HasError = true;
                        hop.ErrorSummary = "TCP handshake to " + targetIp + ":" + uri.Port + " timed out after " + timeoutMs + "ms.";
                        if (isBackendDirect)
                        {
                            hop.HighlightedReason = "Backend port " + uri.Port + " is unreachable. The 'Exchange Back End' website in IIS on " + uri.Host +
                                " may be stopped, or Windows Firewall is blocking inbound TCP 444 between Frontend and Backend.";
                            hop.RecommendedAction = "1. Verify Windows Firewall on " + uri.Host + " permits inbound TCP 444.\r\n" +
                                "2. In IIS Manager on " + uri.Host + ", ensure site 'Exchange Back End' is Started with binding on port 444.";
                        }
                        else
                        {
                            hop.HighlightedReason = "Frontend port " + uri.Port + " is unreachable. Check network routing and ensure 'Default Web Site' in IIS on " + uri.Host + " is started.";
                            hop.RecommendedAction = "Verify TCP port 443 is open on " + uri.Host + " and IIS Default Web Site is running.";
                        }
                        return hop;
                    }

                    sock.EndConnect(ar);
                    hop.LocalEndpoint = sock.LocalEndPoint.ToString();
                    hop.RemoteEndpoint = sock.RemoteEndPoint.ToString();
                }
            }
            catch (Exception ex)
            {
                hop.HasError = true;
                hop.ErrorSummary = "TCP connection refused on " + targetIp + ":" + uri.Port + ": " + ex.Message;
                hop.HighlightedReason = "Connection Refused: Target machine " + targetIp + " rejected the TCP handshake on port " + uri.Port + ". The IIS site is stopped or not bound to this port.";
                hop.RecommendedAction = isBackendDirect
                    ? "Start the 'Exchange Back End' website in IIS on " + uri.Host + " and confirm binding https://*:" + uri.Port
                    : "Start the 'Default Web Site' in IIS on " + uri.Host + " and confirm binding https://*:" + uri.Port;
                return hop;
            }

            // 3. HTTP Request & SSL Certificate Capture
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(uri);
            req.Method = method;
            req.UserAgent = UserAgent;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = false;

            // Injected user and tracking headers
            req.Headers["client-request-id"] = requestId;
            req.Headers["return-client-request-id"] = "true";
            req.Headers["X-AnchorMailbox"] = user;
            req.Headers["X-User-Identity"] = user;

            if (_credentials != null) req.Credentials = _credentials;
            else req.UseDefaultCredentials = true;

            // Payload for POST requests
            if (method.Equals("POST", StringComparison.OrdinalIgnoreCase))
            {
                req.ContentType = "text/xml; charset=utf-8";
                if (service.Key.Equals("Autodiscover", StringComparison.OrdinalIgnoreCase))
                {
                    hop.RequestBody = BuildPoxRequest(user);
                }
                else
                {
                    hop.RequestBody = "<Request user=\"" + WebUtility.HtmlEncode(user) + "\" service=\"" + service.Key + "\" />";
                }
            }

            // Capture Request Headers
            hop.RequestHeaders["Host"] = uri.Host + (uri.IsDefaultPort ? "" : ":" + uri.Port);
            hop.RequestHeaders["User-Agent"] = req.UserAgent;
            hop.RequestHeaders["client-request-id"] = requestId;
            hop.RequestHeaders["X-AnchorMailbox"] = user;
            if (!string.IsNullOrEmpty(req.ContentType)) hop.RequestHeaders["Content-Type"] = req.ContentType;
            hop.RequestHeaders["Credentials"] = (_credentials != null) ? (_credentials.Domain + "\\" + _credentials.UserName) : "Current Windows User";

            // SSL Certificate Inspection
            SslCertInfo certInfo = null;
            if (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
            {
                req.ServerCertificateValidationCallback = delegate(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors sslErrors)
                {
                    if (cert != null)
                    {
                        X509Certificate2 cert2 = cert as X509Certificate2 ?? new X509Certificate2(cert);
                        certInfo = ExtractSslCert(cert2, sslErrors);
                    }
                    return _bypassSsl ? true : (sslErrors == SslPolicyErrors.None);
                };
            }

            Stopwatch swTotal = Stopwatch.StartNew();
            try
            {
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(hop.RequestBody))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(hop.RequestBody);
                    req.ContentLength = bytes.Length;
                    using (Stream stm = req.GetRequestStream())
                    {
                        stm.Write(bytes, 0, bytes.Length);
                    }
                }

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    swTotal.Stop();
                    hop.TotalLatencyMs = swTotal.ElapsedMilliseconds;
                    hop.SslCertificate = certInfo;
                    ProcessHopResponse(hop, resp, service, isBackendDirect, user);
                }
            }
            catch (WebException wex)
            {
                swTotal.Stop();
                hop.TotalLatencyMs = swTotal.ElapsedMilliseconds;
                hop.SslCertificate = certInfo;

                if (wex.Response is HttpWebResponse)
                {
                    using (HttpWebResponse errResp = (HttpWebResponse)wex.Response)
                    {
                        ProcessHopResponse(hop, errResp, service, isBackendDirect, user);
                    }
                }
                else
                {
                    hop.HasError = true;
                    hop.HttpStatusCode = 0;
                    hop.HttpStatusDescription = "Network Error (" + wex.Status + ")";
                    hop.ErrorSummary = "WebException (" + wex.Status + "): " + wex.Message;
                    hop.HighlightedReason = ExplainWebException(wex, isBackendDirect, uri.Host, uri.Port);
                    hop.RecommendedAction = isBackendDirect
                        ? "Verify port 444 connectivity, self-signed Exchange certificate on port 444, and backend AppPool status."
                        : "Verify port 443 connectivity, public SSL certificate, and CAS Default Web Site status.";
                }
            }
            catch (Exception ex)
            {
                swTotal.Stop();
                hop.TotalLatencyMs = swTotal.ElapsedMilliseconds;
                hop.SslCertificate = certInfo;
                hop.HasError = true;
                hop.ErrorSummary = "Probe failed: " + ex.Message;
                hop.HighlightedReason = ex.Message;
            }

            return hop;
        }

        private void ProcessHopResponse(TraceHop hop, HttpWebResponse resp, ServiceDefinition service, bool isBackendDirect, string user)
        {
            hop.HttpStatusCode = (int)resp.StatusCode;
            hop.HttpStatusDescription = resp.StatusCode.ToString() + " (" + (int)resp.StatusCode + ")";

            foreach (string k in resp.Headers.AllKeys)
            {
                hop.ResponseHeaders[k] = resp.Headers[k];
            }

            // Extract routing headers
            if (hop.ResponseHeaders.ContainsKey("X-CalculatedBETarget"))
                hop.ExchangeBackend = hop.ResponseHeaders["X-CalculatedBETarget"];
            else if (hop.ResponseHeaders.ContainsKey("X-BEServer"))
                hop.ExchangeBackend = hop.ResponseHeaders["X-BEServer"];

            if (hop.ResponseHeaders.ContainsKey("X-FEServer"))
                hop.ExchangeFrontend = hop.ResponseHeaders["X-FEServer"];
            if (hop.ResponseHeaders.ContainsKey("request-id"))
                hop.RequestId = hop.ResponseHeaders["request-id"];
            if (hop.ResponseHeaders.ContainsKey("X-BackEndHttpStatus"))
                hop.BackendHttpStatus = hop.ResponseHeaders["X-BackEndHttpStatus"];
            if (hop.ResponseHeaders.ContainsKey("WWW-Authenticate"))
                hop.WwwAuthenticate = hop.ResponseHeaders["WWW-Authenticate"];

            // Read Body
            try
            {
                using (Stream stm = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stm, Encoding.UTF8))
                {
                    hop.ResponseBody = reader.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                hop.ResponseBody = "<Error reading body: " + ex.Message + ">";
            }

            // Determine Success / Error status for this hop
            // Note: For services like MAPI, EWS, or ActiveSync, unauthenticated probe returning 401 or 405 means endpoint is ALIVE and reachable!
            if (hop.HttpStatusCode >= 200 && hop.HttpStatusCode < 400)
            {
                hop.Success = true;
                hop.HasError = false;
                hop.ErrorSummary = "OK";
            }
            else if (hop.HttpStatusCode == 401)
            {
                // Challenge step: normal for Windows Auth endpoints if user requested authentication challenge test
                hop.Success = true; // Reachable, but challenged
                hop.HasError = false;
                hop.ErrorSummary = "Challenged for authentication (Supported: " + (hop.WwwAuthenticate ?? "NTLM/Negotiate") + ")";
            }
            else if (hop.HttpStatusCode == 405 || hop.HttpStatusCode == 400)
            {
                // Method Not Allowed or Bad Request is common when sending GET to POST-only endpoint (e.g. MAPI or EWS), meaning endpoint answered!
                hop.Success = true;
                hop.HasError = false;
                hop.ErrorSummary = "Service endpoint answered (" + hop.HttpStatusDescription + ")";
            }
            else
            {
                hop.Success = false;
                hop.HasError = true;
                hop.ErrorSummary = hop.HttpStatusDescription;
            }

            // Generate deep diagnostic reason for error
            if (hop.HasError)
            {
                ExplainHttpError(hop, service, isBackendDirect, user);
            }
        }

        private static void ExplainHttpError(TraceHop hop, ServiceDefinition service, bool isBackendDirect, string user)
        {
            int code = hop.HttpStatusCode;

            if (code == 403)
            {
                hop.HighlightedReason = "HTTP 403 Forbidden: Access to virtual directory '" + service.FrontendPath +
                    "' was rejected by IIS. This typically occurs when SSL Settings in IIS are set to 'Require SSL' while accessing over HTTP, " +
                    "or client certificate authentication is enforced, or IP and Domain Restrictions rule is blocking the client IP.";
                hop.RecommendedAction = "In IIS Manager on " + hop.TargetServer + ", navigate to the virtual directory '" + service.FrontendPath +
                    "', open 'SSL Settings', and verify 'Require SSL' and client certificate options.";
            }
            else if (code == 404)
            {
                hop.HighlightedReason = "HTTP 404 Not Found: The virtual directory or handler '" + service.FrontendPath +
                    "' does not exist on " + hop.TargetServer + ". The Exchange virtual directory may be missing or corrupt in IIS.";
                hop.RecommendedAction = "Run in Exchange Management Shell: Get-" + GetVDirCmdletPrefix(service.Key) + "VirtualDirectory -Server " + hop.TargetServer +
                    "\r\nIf missing, recreate it using: New-" + GetVDirCmdletPrefix(service.Key) + "VirtualDirectory";
            }
            else if (code == 440)
            {
                hop.HighlightedReason = "HTTP 440 Login Timeout: Forms-Based Authentication (FBA) session cookie expired or was not accepted.";
                hop.RecommendedAction = "Verify time synchronization between client and server (Kerberos / FBA ticket clock skew must be < 5 minutes).";
            }
            else if (code == 500)
            {
                if (isBackendDirect)
                {
                    hop.HighlightedReason = "HTTP 500 Internal Server Error ON BACKEND (" + hop.TargetServer + "): The backend worker process encountered an unhandled exception. " +
                        "Common causes include:\r\n" +
                        "1. Mailbox Database for '" + user + "' is dismounted or failing over.\r\n" +
                        "2. RPC / Store worker process failure (RPC_S_SERVER_UNAVAILABLE).\r\n" +
                        "3. Corrupt web.config or invalid URL rewrite rules on site 'Exchange Back End'.";
                    hop.RecommendedAction = "1. Run: Get-MailboxDatabaseCopyStatus -Server " + hop.TargetServer + " to verify active database status.\r\n" +
                        "2. Check Application Event Log on " + hop.TargetServer + " for Event ID 1000 / 4999 (Watson crashes).";
                }
                else
                {
                    string be = hop.ExchangeBackend ?? "Unknown Backend";
                    hop.HighlightedReason = "HTTP 500 Internal Server Error returned by Frontend CAS (" + hop.TargetServer + "). " +
                        "Frontend CAS attempted to proxy to backend '" + be + "', but the backend returned an error or proxying failed.";
                    hop.RecommendedAction = "Inspect the direct backend hop to '" + be + "' below to identify the underlying backend failure.";
                }
            }
            else if (code == 503)
            {
                string appPool = service.ExpectedAppPool;
                if (isBackendDirect)
                {
                    hop.HighlightedReason = "HTTP 503 Service Unavailable ON BACKEND: The Backend IIS Application Pool '" + appPool +
                        "' on " + hop.TargetServer + " is STOPPED or crashed due to Rapid-Fail Protection.";
                    hop.RecommendedAction = "In IIS Manager on " + hop.TargetServer + ":\r\n" +
                        "1. Navigate to Application Pools -> select '" + appPool + "' -> click Start.\r\n" +
                        "2. Run in EMS: Test-ServiceHealth -Server " + hop.TargetServer + "\r\n" +
                        "3. Check System Event Log for WAS (Windows Process Activation Service) Event ID 5002 / 5011.";
                }
                else
                {
                    hop.HighlightedReason = "HTTP 503 Service Unavailable ON FRONTEND: The Frontend Application Pool on " + hop.TargetServer + " is stopped.";
                    hop.RecommendedAction = "In IIS Manager on " + hop.TargetServer + ", start the frontend application pool for " + service.Key + " (e.g. MSExchangeOWAFROntEndAppPool).";
                }
            }
            else if (code == 502 || code == 504)
            {
                hop.HighlightedReason = "HTTP " + code + " Bad Gateway / Gateway Timeout: Frontend CAS (" + hop.TargetServer +
                    ") was unable to establish a timely connection to the Backend Mailbox server (port 444) within the proxy timeout window.";
                hop.RecommendedAction = "Check network connectivity between CAS " + hop.TargetServer + " and the Mailbox backend server on port 444. Verify backend server CPU and memory load.";
            }
        }

        private static TraceHop InspectRoutingHop(TraceHop hop1, string user, ServiceDefinition service, string resolvedBackend)
        {
            TraceHop hop = new TraceHop
            {
                HopNumber = 2,
                Tier = "Routing & AD Mailbox Resolution",
                StageName = "2. Frontend Routing & Active Directory Mailbox Resolution",
                TargetServer = hop1.TargetServer,
                TargetPort = hop1.TargetPort
            };

            if (!string.IsNullOrEmpty(resolvedBackend))
            {
                hop.Success = true;
                hop.HasError = false;
                hop.ExchangeBackend = resolvedBackend;
                hop.ExchangeFrontend = hop1.ExchangeFrontend;
                hop.HttpStatusDescription = "Routed -> " + resolvedBackend;
                hop.ErrorSummary = "Active Directory Mailbox Resolution SUCCESS";
                hop.HighlightedReason = "Frontend CAS successfully queried Active Directory Mailbox Location Cache and determined that mailbox '" +
                    user + "' is active on Backend Mailbox Server '" + resolvedBackend + "'. CAS proxied the connection to " + resolvedBackend + ":444.";
            }
            else
            {
                // Check why backend was not resolved
                hop.Success = false;
                hop.HasError = true;
                hop.HttpStatusDescription = "Resolution Failed";
                hop.ErrorSummary = "Could not resolve active Mailbox Server";

                if (hop1.HttpStatusCode == 500 || hop1.HttpStatusCode == 503)
                {
                    hop.HighlightedReason = "Frontend CAS was unable to resolve a backend mailbox server for user '" + user + "'. " +
                        "Possible root causes:\r\n" +
                        "1. Mailbox Not Found: The user account '" + user + "' does not possess an Exchange mailbox or active database.\r\n" +
                        "2. Active Manager Routing Failure: The mailbox database is dismounted on all DAG nodes, so no healthy backend server can be calculated.\r\n" +
                        "3. AD Topology / RPC Latency: The MSExchangeADTopology service on " + hop1.TargetServer + " is unable to reach a Domain Controller.";
                    hop.RecommendedAction = "Run in Exchange Management Shell:\r\n" +
                        "  Get-Mailbox '" + user + "' | Format-List Database, ServerName, ExchangeGuid\r\n" +
                        "  Get-MailboxDatabaseCopyStatus -Identity (Get-Mailbox '" + user + "').Database";
                }
                else
                {
                    hop.HighlightedReason = "Header 'X-CalculatedBETarget' was not returned by Frontend CAS. This is common if the endpoint does not require mailbox affinity or if authentication was challenged.";
                    hop.RecommendedAction = "If testing an unauthenticated endpoint, provide valid user credentials to trace mailbox-routed requests.";
                }
            }

            return hop;
        }

        private static void SynthesizeDiagnosis(UserTraceResult result)
        {
            TraceHop hop1 = result.Hops.FirstOrDefault(h => h.HopNumber == 1);
            TraceHop hop2 = result.Hops.FirstOrDefault(h => h.HopNumber == 2);
            TraceHop hop3 = result.Hops.FirstOrDefault(h => h.HopNumber == 3);

            // Check if any hop has an error
            if (hop1 != null && hop1.HasError)
            {
                result.OverallSuccess = false;
                result.FailureTier = "Frontend (CAS)";
                result.HighlightVerdict = "FAILED AT FRONTEND: " + hop1.ErrorSummary;
                result.ReasonBehindError = hop1.HighlightedReason;
                result.RecommendedAction = hop1.RecommendedAction;
                return;
            }

            if (hop3 != null && hop3.HasError)
            {
                result.OverallSuccess = false;
                result.FailureTier = "Backend (Mailbox Role)";
                result.HighlightVerdict = "FAILED AT BACKEND: " + hop3.TargetServer + ":444 returned " + hop3.HttpStatusDescription;
                result.ReasonBehindError = hop3.HighlightedReason;
                result.RecommendedAction = hop3.RecommendedAction;
                return;
            }

            if (hop2 != null && hop2.HasError && hop3 == null)
            {
                result.OverallSuccess = false;
                result.FailureTier = "Routing & AD Mailbox Resolution";
                result.HighlightVerdict = "ROUTING RESOLUTION FAILED: CAS could not resolve target mailbox server.";
                result.ReasonBehindError = hop2.HighlightedReason;
                result.RecommendedAction = hop2.RecommendedAction;
                return;
            }

            // Both hops healthy!
            result.OverallSuccess = true;
            result.FailureTier = "None (Healthy)";
            string be = (hop3 != null ? hop3.TargetServer : (result.TargetBackend ?? "Backend"));
            result.HighlightVerdict = "SUCCESS: User connection to " + result.Service.Name + " successfully traced from Frontend (" +
                result.TargetFrontend + ") to Backend (" + be + ")!";
            result.ReasonBehindError = "The Frontend CAS accepted the connection on port 443, correctly resolved user mailbox routing in Active Directory, " +
                "and verified backend connectivity to " + be + ":444 (" + result.Service.ExpectedAppPool + ") without protocol or network errors.";
            result.RecommendedAction = "No action required. End-to-end user request pipeline is fully operational.";
        }

        /// <summary>
        /// Correlates and traces a user connection from collected HttpProxy and IIS logs.
        /// </summary>
        public UserTraceResult TraceFromCollectedLogs(string userOrRequestId, IList<LogEntry> logs)
        {
            UserTraceResult result = new UserTraceResult
            {
                UserIdentity = userOrRequestId,
                Service = new ServiceDefinition { Name = "Log Correlated Service", Key = "Logs" }
            };

            if (logs == null || logs.Count == 0)
            {
                result.HighlightVerdict = "No logs available. Please collect logs in Tab 2 first.";
                result.ReasonBehindError = "No log records found in memory.";
                return result;
            }

            string filter = userOrRequestId.Trim();
            List<LogEntry> matched = logs.Where(e =>
                (!string.IsNullOrEmpty(e.User) && e.User.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (!string.IsNullOrEmpty(e.Details) && e.Details.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (!string.IsNullOrEmpty(e.Url) && e.Url.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
            ).OrderBy(e => e.Time).ToList();

            result.CorrelatedLogEntries = matched;

            if (matched.Count == 0)
            {
                result.HighlightVerdict = "No matching log entries found for '" + filter + "'.";
                result.ReasonBehindError = "Neither HttpProxy nor IIS logs contain requests referencing user or ID '" + filter + "'.";
                result.RecommendedAction = "Collect logs covering a wider time window (e.g. 24 or 72 hours) or verify user identity.";
                return result;
            }

            // Group into Frontend HttpProxy vs Frontend IIS vs Backend IIS
            LogEntry feProxy = matched.FirstOrDefault(e => e.Source == "HttpProxy");
            LogEntry feIis = matched.FirstOrDefault(e => e.Source == "IIS" && e.Tier == "Frontend");
            LogEntry beIis = matched.FirstOrDefault(e => e.Source == "IIS" && e.Tier == "Backend");

            int hopIndex = 1;

            // Hop 1: Frontend IIS
            if (feIis != null)
            {
                TraceHop h1 = new TraceHop
                {
                    HopNumber = hopIndex++,
                    Tier = "Frontend (IIS W3SVC1)",
                    StageName = "1. Incoming Request at Frontend IIS (" + feIis.Server + ")",
                    TargetServer = feIis.Server,
                    TargetPort = 443,
                    TargetUrl = feIis.Url,
                    Method = feIis.Method,
                    HttpStatusCode = feIis.Status,
                    HttpStatusDescription = ParserUtil.StatusText(feIis.Status),
                    TotalLatencyMs = ParserUtil.ToInt(feIis.Latency),
                    Success = feIis.Status < 400,
                    HasError = feIis.Status >= 400
                };
                if (h1.HasError)
                {
                    h1.HighlightedReason = "Frontend IIS returned HTTP " + feIis.Status + " (" + feIis.ErrorCode + "). Request was rejected before reaching Exchange HttpProxy.";
                }
                result.Hops.Add(h1);
            }

            // Hop 2: Frontend HttpProxy
            if (feProxy != null)
            {
                result.TargetBackend = feProxy.TargetServer;
                result.TargetFrontend = feProxy.Server;

                TraceHop h2 = new TraceHop
                {
                    HopNumber = hopIndex++,
                    Tier = "Frontend (HttpProxy)",
                    StageName = "2. CAS HttpProxy Routing & Proxy Engine (" + feProxy.Server + " -> " + (feProxy.TargetServer ?? "Backend") + ")",
                    TargetServer = feProxy.Server,
                    TargetPort = 443,
                    TargetUrl = feProxy.Url,
                    Method = feProxy.Method,
                    HttpStatusCode = feProxy.Status,
                    HttpStatusDescription = ParserUtil.StatusText(feProxy.Status),
                    BackendHttpStatus = feProxy.BackendStatus > 0 ? feProxy.BackendStatus.ToString() : "-",
                    ExchangeBackend = feProxy.TargetServer,
                    ExchangeFrontend = feProxy.Server,
                    TotalLatencyMs = ParserUtil.ToInt(feProxy.Latency),
                    Success = feProxy.Status < 400 && (feProxy.BackendStatus < 400 || feProxy.BackendStatus == 0) && !feProxy.IsError,
                    HasError = feProxy.IsError || feProxy.Status >= 400 || feProxy.BackendStatus >= 400
                };

                if (h2.HasError)
                {
                    h2.HighlightedReason = ExplainLogProxyError(feProxy);
                    h2.RecommendedAction = ExplainLogProxyRemediation(feProxy);
                }
                result.Hops.Add(h2);
            }

            // Hop 3: Backend IIS
            if (beIis != null)
            {
                TraceHop h3 = new TraceHop
                {
                    HopNumber = hopIndex++,
                    Tier = "Backend (IIS W3SVC2)",
                    StageName = "3. Backend IIS Processing (" + beIis.Server + ":444)",
                    TargetServer = beIis.Server,
                    TargetPort = 444,
                    TargetUrl = beIis.Url,
                    Method = beIis.Method,
                    HttpStatusCode = beIis.Status,
                    HttpStatusDescription = ParserUtil.StatusText(beIis.Status),
                    TotalLatencyMs = ParserUtil.ToInt(beIis.Latency),
                    Success = beIis.Status < 400,
                    HasError = beIis.Status >= 400
                };
                if (h3.HasError)
                {
                    h3.HighlightedReason = "Backend IIS on " + beIis.Server + " returned HTTP " + beIis.Status + " (" + beIis.ErrorCode + ").";
                }
                result.Hops.Add(h3);
            }

            // Summary
            TraceHop errHop = result.Hops.FirstOrDefault(h => h.HasError);
            if (errHop != null)
            {
                result.OverallSuccess = false;
                result.FailureTier = errHop.Tier;
                result.HighlightVerdict = "ERROR DETECTED IN LOGS: " + errHop.Tier + " failed with " + errHop.HttpStatusDescription;
                result.ReasonBehindError = errHop.HighlightedReason;
                result.RecommendedAction = errHop.RecommendedAction;
            }
            else
            {
                result.OverallSuccess = true;
                result.FailureTier = "None";
                result.HighlightVerdict = "SUCCESS: " + matched.Count + " correlated log entries traced without errors.";
                result.ReasonBehindError = "Frontend and Backend logs show successful HTTP status codes and normal latency.";
            }

            return result;
        }

        private static string ExplainLogProxyError(LogEntry e)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("HttpProxy Error Classification: " + (e.Kind ?? "Unspecified Error"));
            sb.AppendLine("Frontend Status: " + e.Status + " | Backend Status: " + e.BackendStatus + " | Error Code: " + e.ErrorCode);
            if (!string.IsNullOrEmpty(e.TargetServer)) sb.AppendLine("Target Backend Mailbox Server: " + e.TargetServer);
            if (!string.IsNullOrEmpty(e.Details)) sb.AppendLine("Proxy Engine Details: " + e.Details);

            string ec = (e.ErrorCode ?? "").ToLowerInvariant();
            if (ec.Contains("backendtimeout") || ec.Contains("timeout"))
            {
                sb.AppendLine("\r\nREASON BEHIND ERROR: The Frontend CAS attempted to forward the user request to Backend '" + e.TargetServer +
                    ":444', but the connection timed out. Port 444 may be blocked by a firewall, or the backend server is overwhelmed.");
            }
            else if (ec.Contains("mailboxnotfound") || ec.Contains("usernotfound"))
            {
                sb.AppendLine("\r\nREASON BEHIND ERROR: CAS queried Active Directory for the user's mailbox location, but the recipient object could not be resolved. " +
                    "Verify user UPN, primary SMTP address, and AD replication.");
            }
            else if (ec.Contains("databasenotfound"))
            {
                sb.AppendLine("\r\nREASON BEHIND ERROR: The active database copy for this mailbox is dismounted or in a failed state across all DAG members.");
            }
            else if (ec.Contains("overbudget") || ec.Contains("throttl"))
            {
                sb.AppendLine("\r\nREASON BEHIND ERROR: User exceeded Exchange Throttling Policy limits (MaxConcurrency or CPU consumption).");
            }
            else if (e.BackendStatus == 503)
            {
                sb.AppendLine("\r\nREASON BEHIND ERROR: Backend returned HTTP 503 Service Unavailable. The Backend Application Pool on " + e.TargetServer + " is stopped or crashed.");
            }
            else if (e.BackendStatus == 500)
            {
                sb.AppendLine("\r\nREASON BEHIND ERROR: Backend returned HTTP 500 Internal Server Error. Unhandled exception in backend worker process or database dismounted.");
            }

            return sb.ToString();
        }

        private static string ExplainLogProxyRemediation(LogEntry e)
        {
            if (e.BackendStatus == 503)
                return "Start the corresponding Backend Application Pool in IIS on " + (e.TargetServer ?? "the backend server") + " and run Test-ServiceHealth.";
            if (e.BackendStatus == 500)
                return "Run Get-MailboxDatabaseCopyStatus on " + (e.TargetServer ?? "the backend server") + " and inspect Application Event Log Event 1000/4999.";
            if ((e.ErrorCode ?? "").IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Test TCP port 444 connectivity to " + e.TargetServer + " and verify Windows Firewall rules.";
            return "Review the detailed log entries and verify Exchange service states.";
        }

        private static string ExplainWebException(WebException wex, bool isBackendDirect, string host, int port)
        {
            if (wex.Status == WebExceptionStatus.ConnectFailure)
            {
                return "Connection Failure: Unable to connect to " + host + ":" + port + ". " +
                    (isBackendDirect
                        ? "Confirm the 'Exchange Back End' website in IIS on " + host + " is listening on port 444 and Windows Firewall allows inbound TCP 444."
                        : "Confirm the 'Default Web Site' in IIS on " + host + " is running on port 443 and DNS resolves to the correct IP.");
            }
            if (wex.Status == WebExceptionStatus.Timeout)
            {
                return "Connection Timeout: Server " + host + ":" + port + " did not respond within the timeout period. Check firewall, routing, and server load.";
            }
            if (wex.Status == WebExceptionStatus.TrustFailure)
            {
                return "SSL/TLS Trust Failure: The SSL certificate on " + host + ":" + port + " is not trusted. " +
                    (isBackendDirect
                        ? "Note: The Exchange Back End site uses a self-signed certificate. Enable 'Bypass SSL Errors' for testing."
                        : "Verify the certificate chain and ensure the issuing CA is present in Trusted Root Certification Authorities.");
            }
            return "WebException (" + wex.Status + "): " + wex.Message;
        }

        private static SslCertInfo ExtractSslCert(X509Certificate2 cert, SslPolicyErrors sslErrors)
        {
            SslCertInfo info = new SslCertInfo
            {
                Subject = cert.Subject,
                Issuer = cert.Issuer,
                ValidFrom = cert.NotBefore,
                ValidTo = cert.NotAfter,
                Thumbprint = cert.Thumbprint,
                IsValid = (sslErrors == SslPolicyErrors.None),
                ValidationErrors = sslErrors.ToString()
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

        private static string CleanServerHost(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            int colon = raw.IndexOf(':');
            return colon > 0 ? raw.Substring(0, colon).Trim() : raw.Trim();
        }

        private static string GetVDirCmdletPrefix(string key)
        {
            switch (key)
            {
                case "OWA": return "Owa";
                case "ECP": return "Ecp";
                case "EWS": return "WebServices";
                case "MAPI":
                case "MAPI-AB": return "Mapi";
                case "ActiveSync": return "ActiveSync";
                case "OAB": return "Oab";
                case "Autodiscover": return "Autodiscover";
                case "PowerShell": return "PowerShell";
                default: return key;
            }
        }

        private static string BuildPoxRequest(string email)
        {
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
                   "<Autodiscover xmlns=\"http://schemas.microsoft.com/exchange/autodiscover/outlook/requestschema/2006\">\r\n" +
                   "  <Request>\r\n" +
                   "    <EMailAddress>" + WebUtility.HtmlEncode(email) + "</EMailAddress>\r\n" +
                   "    <AcceptableResponseSchema>http://schemas.microsoft.com/exchange/autodiscover/outlook/responseschema/2006a</AcceptableResponseSchema>\r\n" +
                   "  </Request>\r\n" +
                   "</Autodiscover>";
        }

        private static string BuildUrl(string hostOrUrl, int defaultPort, string path, string defaultScheme = null)
        {
            string h = (hostOrUrl ?? "").Trim();
            string scheme = defaultScheme ?? "https";
            int port = defaultPort;

            if (h.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                scheme = "http";
                h = h.Substring(7);
            }
            else if (h.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                scheme = "https";
                h = h.Substring(8);
            }
            else if (defaultPort == 80)
            {
                scheme = "http";
            }

            int colon = h.IndexOf(':');
            if (colon > 0)
            {
                int p;
                if (int.TryParse(h.Substring(colon + 1).TrimEnd('/'), out p))
                    port = p;
                h = h.Substring(0, colon);
            }

            h = h.TrimEnd('/');
            if (!path.StartsWith("/")) path = "/" + path;

            bool isDefaultPort = (scheme == "https" && port == 443) || (scheme == "http" && port == 80);
            return scheme + "://" + h + (isDefaultPort ? "" : ":" + port) + path;
        }
    }
}
