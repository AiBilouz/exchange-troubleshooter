# Exchange Troubleshooter Suite

**Native Windows Diagnostics Suite for Exchange Administrators — Active Directory Server Discovery, HttpProxy & IIS Log Collection and Visual Analysis, End-to-End Frontend-to-Backend User Connection Tracing, Remote Exchange PowerShell Tests, and a Standalone Outlook Autodiscover & Network Flow Simulator.**

[![Release](https://img.shields.io/github/v/release/AiBilouz/exchange-troubleshooter?color=0072c6&style=flat-square)](https://github.com/AiBilouz/exchange-troubleshooter/releases/latest)
[![Platform](https://img.shields.io/badge/platform-Windows%20(.NET%204.5%2B)-0b0c0e?style=flat-square)](https://github.com/AiBilouz/exchange-troubleshooter/releases/latest)
[![Dependencies](https://img.shields.io/badge/dependencies-Zero%20External%20NuGet-107c41?style=flat-square)](#build-from-source)
[![License: MIT](https://img.shields.io/badge/license-MIT-34d399?style=flat-square)](LICENSE)

---

## Download for Windows

Grab the latest standalone builds from **[GitHub Releases](https://github.com/AiBilouz/exchange-troubleshooter/releases/latest)** — compiled natively against the built-in Windows `.NET Framework 4.5+` with zero external runtime installers required:

| Artifact | Best For |
| --- | --- |
| **`ExchangeTroubleshooter_Setup.exe`** | **Recommended** — Self-extracting installer that deploys the full suite (`ExchangeTroubleshooter.exe` + `OutlookConnectionSimulator.exe`) to `C:\ExchangeTroubleshooter` with Desktop & Start Menu shortcuts (supports `/silent`). |
| **`ExchangeTroubleshooter.exe`** | Portable full Exchange Administrator workbench (AD discovery, log collector/analyzer, EMS tests, FE → BE user tracer, Autodiscover simulator). |
| **`OutlookConnectionSimulator.exe`** | Ultra-lightweight (< 90 KB) standalone Outlook connectivity & Autodiscover simulator with URL limiting and packet-level DNS/TCP/TLS/HTTP flow tracing — runs with standard user credentials (no Exchange admin rights required). |
| **`SHA256SUMS.txt`** | Cryptographic SHA-256 verification checksums for all release artifacts. |

---

## Interface Preview

### End-to-End User Connection Tracer (Frontend CAS:443 → AD Routing → Backend Mailbox:444)
Trace any user across 10 Exchange services (OWA, ECP, EWS, MAPI, EAS, OAB, Autodiscover, PowerShell, RPC/HTTP), pinpoint the exact failing tier, inspect `X-CalculatedBETarget` / `request-id` routing headers, and get automated root-cause diagnostics with actionable PowerShell remediation cmdlets.

![User Connection Tracer Frontend to Backend](docs/screenshots/04-user-tracer-febe.png)

### Visual HttpProxy & IIS Log Analysis (Errors, Redirects & Proxied Highlighting)
Harvests Frontend HttpProxy logs across all 12 virtual directories plus IIS Frontend (`W3SVC1`) and Backend (`W3SVC2`) logs, color-coding **Errors (red)**, **Redirects (orange)**, and **Proxied backend requests (blue)** alongside an instant statistical impact summary.

![Visual Log Analysis and Highlighting](docs/screenshots/02-log-analysis.png)

### Standalone Outlook Connection & Autodiscover Simulator (with URL Limiter & Network Flow Capture)
Dedicated lightweight executable that simulates the full Outlook Autodiscover pipeline, enforces granular URL stage toggles / whitelists / exclusion filters / redirect caps, captures local/remote TCP sockets and TLS certificates, and pinpoints connectivity failures in real time.

![Standalone Outlook Connection & Autodiscover Simulator](docs/screenshots/06-outlook-simulator-standalone.png)

### Integrated Outlook Autodiscover Simulation & HTTP/TLS Trace
Inspect the complete Outlook POX XML / JSON v2 request and response bodies, Exchange routing headers (`X-FEServer`, `X-CalculatedBETarget`, `X-BEServer`, `request-id`), and full TLS certificate Subject Alternative Names (SANs).

![Integrated Outlook Autodiscover Simulation](docs/screenshots/05-autodiscover-simulation.png)

### Active Directory Exchange Server Discovery & Network Diagnostics
Automatically discovers Exchange servers from the AD Configuration Naming Context, detects roles/versions/install paths, and runs multi-protocol connectivity checks (DNS, ICMP, HTTPS 443, HTTP 80, SMB 445, WinRM 5985).

![Environment Discovery and Network Diagnostics](docs/screenshots/01-environment-discovery.png)

### Remote Exchange PowerShell Tests, RBAC Verification & Virtual Directory Configuration
Run Exchange health, replication, database copy, MAPI/OWA/EWS/ActiveSync connectivity, and mailbox diagnostics with pre-flight RBAC verification, plus view and update virtual directory internal/external URLs (`Set-*VirtualDirectory`).

![Exchange Tests and Virtual Directory Configuration](docs/screenshots/03-tests-configuration.png)

### Self-Extracting Installer (`ExchangeTroubleshooter_Setup.exe`)
Single-file native installer that extracts binaries and creates localized `logs\`, `exports\`, and `collected\` directories under `C:\ExchangeTroubleshooter` (or any custom path).

![Self-Extracting Setup Wizard](docs/screenshots/07-self-extracting-setup.png)

---

## Key Capabilities

### 1. Environment & Active Directory Discovery
- Queries the Active Directory Configuration Naming Context (`objectCategory=msExchExchangeServer`) to discover Exchange servers, roles (`Mailbox`, `ClientAccess`, `HubTransport`, `Edge`), build versions, and installation paths.
- Supports manual server entry by hostname or FQDN and optional alternate domain credentials.
- Parallel network probe testing **DNS resolution**, **ICMP latency**, **HTTPS (443)**, **HTTP (80)**, **SMB (445)**, and **WinRM (5985)** with human-readable error explanations.

### 2. Multi-Tier HttpProxy & IIS Log Collection
- Collects **HttpProxy** logs across all 12 virtual directories: `Autodiscover`, `Eas`, `Ecp`, `Ews`, `Mapi`, `Oab`, `Owa`, `OwaCalendar`, `PowerShell`, `RpcHttp`, `OutlookService`, and `Rest`.
- Optionally harvests **IIS Frontend (`W3SVC1`)** and **IIS Backend (`W3SVC2`)** logs via admin shares (`\\<server>\c$`) with locked-file handling and configurable lookback window (1 to 720 hours).

### 3. Visual Log Analysis & Filtering
- Virtual-mode grid capable of browsing up to 200,000 parsed entries smoothly with color-coded classification:
  - **Red** — Errors (`401`, `403`, `440`, `500`, `502`, `503`, `504`, `BackEndTimeout`, `BackEndUnhealthy`, etc.)
  - **Orange** — Redirects (`301`, `302`, `307`, cross-site OWA/Autodiscover redirects)
  - **Blue** — Proxied requests forwarded to Backend Mailbox servers
- Filter by mode, error kind, target server, virtual directory, impacted user, or free-text search; view live Top Error Kinds / Virtual Directories / Servers / Impacted Users summaries; export filtered views to **HTML** or **CSV**.

### 4. Remote Exchange PowerShell Tests & Configuration
- Connects to Remote Exchange Management Shell (`http://<server>/PowerShell`) with automatic RBAC role verification.
- Built-in test catalog covering Service Health, Replication Health, Database Copy Status, Server Component States, MAPI/OWA/EWS/ActiveSync connectivity, Mailbox Properties/Statistics/CAS Settings/Mobile Devices/Permissions, and Virtual Directory audits.
- Built-in virtual directory URL configurator (`Set-*VirtualDirectory`) — double-click any discovered virtual directory row to populate its identity.

### 5. End-to-End User Connection & Service Tracer (`FE -> BE`)
- Supports **10 Exchange Services**: OWA, ECP, EWS, MAPI Mailbox (`emsmdb`), MAPI AddressBook (`nspi`), ActiveSync (`EAS`), OAB, Autodiscover, Remote PowerShell, and RPC/HTTP.
- **Dual Modes**:
  - **Live Connection Tracing**: Probes Frontend CAS (port 443), inspects `X-CalculatedBETarget` / `X-FEServer` / `request-id`, evaluates AD mailbox database routing, and executes a direct Backend probe to port 444 (`Exchange Back End`).
  - **Log-Correlated Tracing**: Correlates user identity or `request-id` across collected HttpProxy, Frontend IIS (`W3SVC1`), and Backend IIS (`W3SVC2`) logs.
- **Automated Root-Cause Reason Engine**:

| Detected Condition | Failure Tier | Diagnosed Root Cause & Remediation |
| --- | --- | --- |
| **HTTP 503 Service Unavailable** | Backend (Port 444) | Target backend AppPool (e.g. `MSExchangeOWABackEndAppPool`) stopped or crashed; provides `Start-WebAppPool` / Event ID 4999 inspection steps. |
| **HTTP 500 Internal Server Error** | Backend (Port 444) | Mailbox database dismounted, Store worker failure, or unhandled backend exception (`Get-MailboxDatabase -Status`). |
| **HTTP 401 Unauthorized** | Frontend / Backend | Kerberos SPN loop, duplicate SPN, or NTLM/Negotiate auth mismatch (`setspn -L`). |
| **HTTP 403 Forbidden** | Frontend / Backend | SSL/TLS requirement mismatch or virtual directory client-cert setting. |
| **HTTP 440 Login Timeout** | Frontend CAS | OWA/ECP forms-based authentication session expired or time skew. |
| **BackEndTimeout / HTTP 504** | CAS HttpProxy | Backend port 444 unresponsive, firewall drop, or severe backend latency. |
| **MailboxNotFound / HTTP 404** | Routing / AD | AD mailbox lookup failed or disabled/deleted mailbox. |
| **HttpProxyOverBudget** | Exchange Backend | Workload Management (WLM) user throttling policy exceeded. |

### 6. Standalone Outlook Connection & Autodiscover Simulator (`OutlookConnectionSimulator.exe`)
- Runs standalone without Exchange admin rights or PowerShell dependencies.
- Simulates the complete Outlook discovery sequence (**AD SCP**, **HTTPS Root Domain**, **HTTPS Autodiscover Domain**, **HTTP 302 Redirect**, **DNS SRV `_autodiscover._tcp`**, and **Office 365 Cloud**).
- **Granular URL Limiting & Scope Controls**:
  - Toggle individual discovery stages on/off + quick presets (*All URLs*, *Skip Root Domain*, *Autodiscover Domain Only*).
  - Custom URL whitelist mode, substring exclusion filter, max redirect hop cap (0–5), configurable probe timeout (2–60s), SSL error bypass toggle, and post-Autodiscover live endpoint verification (EWS, MAPI/HTTP, OAB, OWA).
- Captures chronological **DNS → TCP Socket (`ClientIP:Port -> ServerIP:Port`) → TLS Certificate & SANs → HTTP Request/Response → Frontend-to-Backend Routing** trace and exports interactive HTML or CSV reports.

---

## Project Structure

```text
ExchangeTroubleshooter/
├── build.ps1                               # Top-level build entrypoint
├── build-installer.ps1                     # Compiles both apps + packages self-extracting setup
├── build-simulator.ps1                     # Compiles standalone OutlookConnectionSimulator.exe
├── docs/
│   └── screenshots/                        # UI screenshots embedded in documentation
└── src/
    ├── Program.cs                          # Main application entry point & global exception handler
    ├── Core/
    │   ├── AdService.cs                    # Active Directory server & user discovery
    │   ├── AutodiscoverService.cs          # Integrated Outlook Autodiscover simulation engine
    │   ├── ExchangeShell.cs                # Remote Exchange PowerShell (WinRM) & RBAC checks
    │   ├── Logger.cs                       # Thread-safe localized application logger
    │   ├── NetworkDiag.cs                  # Multi-port network probes & socket error translator
    │   ├── TestCatalog.cs                  # Built-in Exchange health, connectivity & mailbox tests
    │   └── UserConnectionTracer.cs         # End-to-end Frontend -> Backend call tracer & diagnosis
    ├── Logs/
    │   ├── Analyzer.cs                     # Log filtering, statistics & HTML/CSV report exporters
    │   ├── LogCollector.cs                 # Multi-threaded SMB/local HttpProxy & IIS collector
    │   └── LogParser.cs                    # HttpProxy CSV & IIS W3C log parsers
    ├── UI/
    │   └── MainForm.cs                     # 7-tab WinForms Exchange Troubleshooter interface
    ├── OutlookSimulator/
    │   ├── Program.cs                      # Standalone simulator entry point
    │   ├── OutlookSimEngine.cs             # Packet-level DNS/TCP/TLS/HTTP flow & URL limiter engine
    │   └── OutlookSimForm.cs               # Dedicated standalone WinForms interface
    └── Installer/
        └── SetupProgram.cs                 # Self-extracting GUI & /silent CLI installer
```

---

## Build from Source

No Visual Studio, NuGet packages, or external SDKs are required — only Windows with built-in **.NET Framework 4.5+** (`csc.exe`) and **Windows PowerShell 5.1**.

```powershell
# Clone the repository
git clone https://github.com/AiBilouz/exchange-troubleshooter.git
cd exchange-troubleshooter

# Build both executables + ExchangeTroubleshooter_Setup.exe
.\build-installer.ps1

# Or compile only the standalone Outlook Connection Simulator
.\build-simulator.ps1
```

Build outputs are placed in the repository root and `bin\`:
- `ExchangeTroubleshooter.exe`
- `OutlookConnectionSimulator.exe`
- `ExchangeTroubleshooter_Setup.exe`

---

## Silent Deployment & Localized Storage

`ExchangeTroubleshooter_Setup.exe` extracts all binaries and creates `logs\`, `exports\`, and `collected\` directly inside the target directory (default: `C:\ExchangeTroubleshooter`).

```cmd
:: Silent install to default C:\ExchangeTroubleshooter with shortcuts
ExchangeTroubleshooter_Setup.exe /silent

:: Silent install to a custom directory and launch immediately
ExchangeTroubleshooter_Setup.exe /silent /dir="D:\Tools\ExchangeTroubleshooter" /launch
```

---

## Requirements & Permissions

- **Operating System**: Windows 10 / 11 or Windows Server 2016 / 2019 / 2022+ with `.NET Framework 4.5+`.
- **`ExchangeTroubleshooter.exe`**: Exchange Organization Management or View-Only Organization Management (for Remote EMS tests), SMB read access to Exchange servers (for remote log collection), and AD read access.
- **`OutlookConnectionSimulator.exe`**: Standard user network credentials — runs without local administrator or Exchange administrator privileges.

---

## License

This project is licensed under the [MIT License](LICENSE).
