================================================================================
           EXCHANGE TROUBLESHOOTER - NATIVE WINDOWS DIAGNOSTICS & ANALYZER
================================================================================

Overview:
Exchange Troubleshooter is a native Windows application built for Exchange
Administrators and Engineers. It automates Exchange server discovery, collects
and analyzes HttpProxy and IIS logs across all virtual directories, validates
network connectivity, executes diagnostic tests via Remote Exchange PowerShell,
simulates Outlook Autodiscover connectivity with deep network/traffic tracing,
and configures virtual directory properties with full RBAC & AD integration.

Key Capabilities:
-----------------
1. Environment & Active Directory Discovery:
   - Queries Active Directory Configuration Naming Context for all Exchange servers.
   - Automatically detects server roles (Mailbox, ClientAccess, HubTransport, Edge).
   - Allows manual server addition by hostname or FQDN.
   - Integrated network probe: tests DNS resolution, HTTPS 443, HTTP 80, SMB 445,
     and WinRM 5985 with human-friendly error translation.

2. Comprehensive Log Collection:
   - Collects HttpProxy frontend logs for all virtual directories:
     Autodiscover, EAS (ActiveSync), ECP, EWS, MAPI, OAB, OWA, OwaCalendar,
     PowerShell, RpcHttp, OutlookService, and REST.
   - Collects IIS Frontend (W3SVC1) and Backend (W3SVC2) logs.
   - Copies logs via admin shares (C$) or parses active logs in-place if locked.
   - Time-range filtering (1 to 720 hours back).

3. Visual Log Analysis & Highlighting:
   - Categorizes requests into Errors (red), Redirects (orange), and Proxied (blue).
   - Filters by Error Kind (e.g. 500, 502, 503, 401, 403, 440, BackEnd errors),
     Impacted User, Target Server, Virtual Directory, and keyword search.
   - Statistical summary pane displaying impacted users, error distributions,
     and top proxy/redirect destinations.

4. Exchange Tests & Remote PowerShell (EMS):
   - Service Health, Replication Health, Database Copy status, Component states.
   - MAPI connectivity, OWA connectivity, EWS connectivity, ActiveSync connectivity.
   - Mailbox diagnostics: properties, mailbox statistics, CAS mailbox protocols,
     mobile devices, and permissions.
   - Virtual directory configuration viewer and URL setter (Set-*VirtualDirectory).
   - Built-in RBAC permission check before command execution.

5. Outlook Autodiscover Simulation & Network Traffic Trace:
   - Full standard Outlook Discovery Sequence:
     * Active Directory SCP (Service Connection Point) lookup
     * HTTPS Root Domain: https://<domain>/autodiscover/autodiscover.xml
     * HTTPS Autodiscover Domain: https://autodiscover.<domain>/autodiscover/autodiscover.xml
     * HTTP 302 Redirect Check: http://autodiscover.<domain>/autodiscover/autodiscover.xml
     * DNS SRV Record Query: _autodiscover._tcp.<domain>
     * Office 365 Cloud Endpoint fallback
     * Direct Server / Custom Endpoint mode
   - Full Network & Traffic Inspection:
     * Resolved DNS IP addresses (IPv4 & IPv6) and DNS latency
     * TLS/SSL Handshake & Certificate inspection: Subject, Issuer, Validity,
       Subject Alternative Names (SANs) list, and SSL policy error breakdown
     * Full HTTP Request Line, Request Headers, and POX XML / JSON Body
     * Full HTTP Response Status, Response Headers (including Exchange routing headers:
       X-CalculatedBETarget, X-FEServer, X-BEServer, request-id), and Response Body
   - Parsed Configuration Extraction:
     * Discovered User Identity (DisplayName, LegacyDN, AutoDiscoverSMTPAddress)
     * Mailbox Server & Database assignments
     * Internal & External Endpoints: MAPI-over-HTTP Mailbox/AddressBook, EWS, OAB, OWA, ECP
     * Outlook Anywhere (RPC/HTTP) proxy server, SSL flags, and auth packages
   - Export reports to standalone interactive HTML or CSV under exports\

6. User Connection & Service Tracer (Frontend to Backend Call Tracing):
   - Traces authentic user requests across 10 Exchange services:
     OWA, ECP, EWS, MAPI Mailbox, MAPI AddressBook, ActiveSync (EAS), OAB,
     Autodiscover, Remote PowerShell, and RPC/HTTP.
   - Multi-Tier End-to-End Tracing:
     * Hop 1: Client -> Frontend CAS (Port 443) with DNS, TCP handshake, TLS certificate,
       and HTTP protocol inspection.
     * Hop 2: CAS Routing & Active Directory Mailbox Resolution. Inspects the
       X-CalculatedBETarget, X-FEServer, and request-id correlation headers.
     * Hop 3: Frontend CAS -> Backend Mailbox Role (Port 444 direct probe). Verifies
       IIS Exchange Back End site health, TCP 444 socket connectivity, and target AppPool.
   - Comprehensive Error Highlighting & Root Cause Reason Engine:
     * High-visibility color-coded status badges and alert cards.
     * Pinpoints the exact failure tier: Frontend (CAS), Routing/AD, or Backend (Mailbox).
     * Explains the technical reason behind the error:
       - 503 Backend AppPool crash / stopped (MSExchangeOWABackEndAppPool, MSExchangeServicesAppPool, etc.)
       - 500 Backend Internal Error (Database dismounted, Store worker crash, Watson exceptions)
       - 401 Authentication challenge & Kerberos SPN delegation loops
       - BackEndTimeout / 504 Gateway Timeout (port 444 blocked by firewall or backend overwhelmed)
       - MailboxNotFound / UserNotFound (Active Directory lookup failure, missing mailbox, stale cache)
       - HttpProxyOverBudget (User exceeded Exchange Throttling Policy)
       - 403 Forbidden / 404 Missing virtual directory
     * Actionable remediation guidance with specific PowerShell cmdlets and IIS steps.
   - Dual Execution Modes:
     * Live Connection Tracing: Probe frontend and backend in real time for any user and service.
     * Log-Correlated Tracing: Correlate user requests across collected HttpProxy, W3SVC1, and W3SVC2 logs.
   - Export reports to interactive HTML or CSV under exports\

7. Standalone Outlook Connection & Autodiscover Simulator (OutlookConnectionSimulator.exe):
   - A dedicated, lightweight (< 150 KB) standalone application specifically
     designed to simulate Outlook connection and Autodiscover responses without
     requiring Exchange PowerShell or Remote Management tools.
   - Comprehensive Network Flow Capture:
     * DNS Query & Timing: Resolves all IPv4 and IPv6 addresses and records DNS lookup duration.
     * TCP Socket Handshake: Measures connection handshake time and captures local client socket
       (IP:Port) and remote server socket (IP:Port).
     * TLS/SSL Handshake & Certificate Validation: Inspects Subject, Issuer, Validity window,
       Thumbprint, Subject Alternative Names (SANs) match, and detailed SSL policy error reasons.
     * HTTP Request & Response Flow: Full headers, POX XML request payload, response status,
       Exchange routing headers (X-CalculatedBETarget, X-FEServer, request-id, WWW-Authenticate),
       and full response body.
     * Pinpoint Diagnostic Engine: Real-time automated human-readable diagnostic sentence
       identifying the exact failure layer (DNS, TCP timeout, port closed, SSL cert mismatch,
       HTTP 401 challenge, 403 forbidden, 404 not found, or 500 backend crash).
     * Live Service Verification: Tests post-Autodiscover service endpoints (EWS, MAPI-over-HTTP,
       OAB, OWA) to verify full connectivity.
   - URL Limiting & Filtering Capabilities:
     * Individual Discovery Stage Toggles: AD SCP, Root Domain (https://domain.com/),
       Autodiscover Domain (https://autodiscover.domain.com/), HTTP Redirect (port 80),
       DNS SRV (_autodiscover._tcp), and Office 365 Cloud Endpoint.
     * Quick Presets: "All URLs", "Skip Root Domain", "Autodiscover Domain Only".
     * Custom URL Whitelist: Test only user-specified probe URLs.
     * URL Exclusion Filter: Exclude probe URLs containing specific substrings.
     * Max Redirects Limiter: Limit redirect hops (0 to 5) or disable following redirects.
     * Configurable probe timeout (2s to 60s) and SSL bypass options.
   - HTML and CSV diagnostic report exports to the exports\ directory.

8. Self-Contained & Localized Data:
   - All binaries, logs, and exports are stored directly in this folder:
     * ExchangeTroubleshooter.exe        - Full Exchange Admin Diagnostics & Log Analyzer
     * OutlookConnectionSimulator.exe   - Dedicated Outlook Connection & Autodiscover Simulator
     * logs\                            - Application runtime logs (app_YYYYMMDD.log)
     * exports\                         - Exported CSV and HTML reports
     * collected\                       - Harvested HttpProxy & IIS log files

Required Permissions:
---------------------
- For ExchangeTroubleshooter.exe: Exchange Organization Management / View-Only; SMB/WinRM access.
- For OutlookConnectionSimulator.exe: Standard user network credentials. Runs without admin privileges!

Self-Extracting Setup:
----------------------
Run ExchangeTroubleshooter_Setup.exe at any time to reinstall or extract fresh
binaries and shortcuts to C:\ExchangeTroubleshooter or any custom location.
Silent extraction is supported via:
    ExchangeTroubleshooter_Setup.exe /silent
================================================================================
