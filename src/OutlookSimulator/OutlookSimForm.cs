using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OutlookConnectionSimulator
{
    public class OutlookSimForm : Form
    {
        // Core state
        private SimulationReport _lastReport;
        private List<SimStepResult> _stepsList = new List<SimStepResult>();
        private CancellationTokenSource _cts;

        // Credentials & Targets
        private TextBox txtEmail = new TextBox();
        private TextBox txtDomain = new TextBox();
        private TextBox txtUser = new TextBox();
        private TextBox txtPass = new TextBox();

        // Action buttons
        private Button btnRun = new Button();
        private Button btnCancel = new Button();
        private Button btnExportHtml = new Button();
        private Button btnExportCsv = new Button();

        // URL Limits & Filter controls
        private CheckBox chkScp = new CheckBox();
        private CheckBox chkRoot = new CheckBox();
        private CheckBox chkAutoD = new CheckBox();
        private CheckBox chkHttpRedir = new CheckBox();
        private CheckBox chkSrv = new CheckBox();
        private CheckBox chkO365 = new CheckBox();

        private CheckBox chkUseCustomUrls = new CheckBox();
        private TextBox txtCustomUrls = new TextBox();
        private TextBox txtExcludeSubstring = new TextBox();
        private NumericUpDown numMaxRedirects = new NumericUpDown();
        private NumericUpDown numTimeoutSec = new NumericUpDown();
        private CheckBox chkBypassSsl = new CheckBox();
        private CheckBox chkVerifyEndpoints = new CheckBox();

        // Summary Bar & Grid
        private Label lblPinpointSummary = new Label();
        private DataGridView gridSteps = new DataGridView();

        // Details tabs & controls
        private TabControl tabDetails = new TabControl();
        private ListView lvFlow = new ListView();
        private TextBox txtDnsTcpSsl = new TextBox();
        private TextBox txtRequest = new TextBox();
        private TextBox txtResponse = new TextBox();
        private DataGridView gridConfig = new DataGridView();
        private DataGridView gridServiceChecks = new DataGridView();
        private TextBox txtRawResponse = new TextBox();
        private TextBox txtRawRequest = new TextBox();
        private TextBox txtFeToBe = new TextBox();

        public OutlookSimForm()
        {
            Text = "Outlook Connection & Autodiscover Simulator - Network Flow & Pinpointer";
            Width = 1350;
            Height = 880;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);

            BuildUi();
        }

        private void BuildUi()
        {
            // 1. Top Header Banner
            Panel header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.FromArgb(0, 114, 198) };
            Label lblTitle = new Label
            {
                Text = "Outlook Connection && Autodiscover Simulator",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(14, 8),
                AutoSize = true
            };
            Label lblSub = new Label
            {
                Text = "Simulates Outlook connection flow, captures network traffic (DNS, TCP, TLS, HTTP), pinpoints connectivity issues, and limits probe URLs.",
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(220, 238, 255),
                Location = new Point(16, 32),
                AutoSize = true
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            // 2. Credentials & Target Bar
            Panel topBar = new Panel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6, 6, 6, 6) };
            FlowLayoutPanel flowTop = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };

            flowTop.Controls.Add(new Label { Text = "User E-mail:", AutoSize = true, Margin = new Padding(2, 7, 2, 0), Font = new Font("Segoe UI", 9f, FontStyle.Bold) });
            txtEmail.Width = 185; txtEmail.Text = "user@domain.com"; flowTop.Controls.Add(txtEmail);

            flowTop.Controls.Add(new Label { Text = "Credentials (Domain/User/Pass):", AutoSize = true, Margin = new Padding(8, 7, 2, 0), ForeColor = Color.DarkSlateGray });
            txtDomain.Width = 80; flowTop.Controls.Add(txtDomain);
            txtUser.Width = 95; flowTop.Controls.Add(txtUser);
            txtPass.Width = 85; txtPass.UseSystemPasswordChar = true; flowTop.Controls.Add(txtPass);

            btnRun.Text = "Simulate Connection";
            btnRun.Width = 142;
            btnRun.Height = 26;
            btnRun.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnRun.FlatStyle = FlatStyle.System;
            btnRun.Margin = new Padding(8, 1, 4, 0);
            btnRun.Click += delegate { StartSimulation(); };
            flowTop.Controls.Add(btnRun);

            btnCancel.Text = "Cancel";
            btnCancel.Width = 60;
            btnCancel.Height = 26;
            btnCancel.Enabled = false;
            btnCancel.FlatStyle = FlatStyle.System;
            btnCancel.Margin = new Padding(2, 1, 4, 0);
            btnCancel.Click += delegate { if (_cts != null) _cts.Cancel(); };
            flowTop.Controls.Add(btnCancel);

            btnExportHtml.Text = "Export HTML";
            btnExportHtml.Width = 88;
            btnExportHtml.Height = 26;
            btnExportHtml.FlatStyle = FlatStyle.System;
            btnExportHtml.Margin = new Padding(6, 1, 4, 0);
            btnExportHtml.Click += delegate { ExportReport(true); };
            flowTop.Controls.Add(btnExportHtml);

            btnExportCsv.Text = "Export CSV";
            btnExportCsv.Width = 78;
            btnExportCsv.Height = 26;
            btnExportCsv.FlatStyle = FlatStyle.System;
            btnExportCsv.Margin = new Padding(2, 1, 4, 0);
            btnExportCsv.Click += delegate { ExportReport(false); };
            flowTop.Controls.Add(btnExportCsv);

            topBar.Controls.Add(flowTop);

            // 3. URL Limiter & Filter Panel (Expandable GroupBox)
            GroupBox grpLimits = BuildUrlLimitsBox();

            // 4. Pinpoint Diagnosis & Summary Card
            Panel pnlSummary = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.FromArgb(240, 244, 248), Padding = new Padding(10, 7, 10, 5) };
            lblPinpointSummary.Text = "PINPOINT: Ready. Select URL limits, enter email address, and click 'Simulate Connection'.";
            lblPinpointSummary.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblPinpointSummary.ForeColor = Color.FromArgb(0, 70, 140);
            lblPinpointSummary.Dock = DockStyle.Fill;
            pnlSummary.Controls.Add(lblPinpointSummary);

            // 5. Main Split Container
            SplitContainer splitMain = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 210
            };

            // Steps Grid (Panel 1)
            GroupBox grpSteps = new GroupBox { Text = "Outlook Autodiscover Discovery Steps && Network Sequence", Dock = DockStyle.Fill };
            SetupStepsGrid();
            grpSteps.Controls.Add(gridSteps);
            splitMain.Panel1.Controls.Add(grpSteps);

            // Details Tabs (Panel 2)
            SetupDetailsTabs();
            splitMain.Panel2.Controls.Add(tabDetails);

            // Add all controls to Form
            Controls.Add(splitMain);
            Controls.Add(pnlSummary);
            Controls.Add(grpLimits);
            Controls.Add(topBar);
            Controls.Add(header);
        }

        private GroupBox BuildUrlLimitsBox()
        {
            GroupBox grp = new GroupBox
            {
                Text = "URL Selection, Limits && Network Scope Controls (Customize which URLs Outlook will probe)",
                Dock = DockStyle.Top,
                Height = 110,
                Padding = new Padding(8, 6, 8, 6)
            };

            FlowLayoutPanel flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true
            };

            // Standard URL checkboxes
            chkScp.Text = "AD SCP"; chkScp.Checked = true; chkScp.AutoSize = true; flow.Controls.Add(chkScp);
            chkRoot.Text = "Root Domain (https://domain.com)"; chkRoot.Checked = true; chkRoot.AutoSize = true; flow.Controls.Add(chkRoot);
            chkAutoD.Text = "Autodiscover Domain (https://autodiscover.domain.com)"; chkAutoD.Checked = true; chkAutoD.AutoSize = true; flow.Controls.Add(chkAutoD);
            chkHttpRedir.Text = "HTTP Redirect (port 80)"; chkHttpRedir.Checked = true; chkHttpRedir.AutoSize = true; flow.Controls.Add(chkHttpRedir);
            chkSrv.Text = "DNS SRV (_autodiscover._tcp)"; chkSrv.Checked = true; chkSrv.AutoSize = true; flow.Controls.Add(chkSrv);
            chkO365.Text = "Office 365 Cloud Endpoint"; chkO365.Checked = true; chkO365.AutoSize = true; flow.Controls.Add(chkO365);

            // Preset buttons
            Button btnAll = new Button { Text = "All URLs", Width = 65, Height = 23, FlatStyle = FlatStyle.System };
            btnAll.Click += delegate { SetAllUrls(true); };
            flow.Controls.Add(btnAll);

            Button btnSkipRoot = new Button { Text = "Skip Root Domain", Width = 110, Height = 23, FlatStyle = FlatStyle.System };
            btnSkipRoot.Click += delegate { chkScp.Checked = true; chkRoot.Checked = false; chkAutoD.Checked = true; chkHttpRedir.Checked = true; chkSrv.Checked = true; chkO365.Checked = true; };
            flow.Controls.Add(btnSkipRoot);

            Button btnAutoDOnly = new Button { Text = "Autodiscover Domain Only", Width = 150, Height = 23, FlatStyle = FlatStyle.System };
            btnAutoDOnly.Click += delegate { chkScp.Checked = false; chkRoot.Checked = false; chkAutoD.Checked = true; chkHttpRedir.Checked = false; chkSrv.Checked = false; chkO365.Checked = false; };
            flow.Controls.Add(btnAutoDOnly);

            // Line 2: Advanced filters & limits
            FlowLayoutPanel line2 = new FlowLayoutPanel { Width = 1250, Height = 36, WrapContents = false, Margin = new Padding(0, 4, 0, 0) };

            chkUseCustomUrls.Text = "Custom URL Whitelist:";
            chkUseCustomUrls.AutoSize = true;
            chkUseCustomUrls.Margin = new Padding(0, 6, 2, 0);
            line2.Controls.Add(chkUseCustomUrls);

            txtCustomUrls.Width = 195;
            txtCustomUrls.Text = "";
            txtCustomUrls.Enabled = false;
            line2.Controls.Add(txtCustomUrls);

            chkUseCustomUrls.CheckedChanged += delegate { txtCustomUrls.Enabled = chkUseCustomUrls.Checked; };

            line2.Controls.Add(new Label { Text = "Exclude:", AutoSize = true, Margin = new Padding(8, 6, 2, 0) });
            txtExcludeSubstring.Width = 100;
            line2.Controls.Add(txtExcludeSubstring);

            line2.Controls.Add(new Label { Text = "Max Redirects:", AutoSize = true, Margin = new Padding(8, 6, 2, 0) });
            numMaxRedirects.Minimum = 0; numMaxRedirects.Maximum = 5; numMaxRedirects.Value = 2; numMaxRedirects.Width = 40;
            line2.Controls.Add(numMaxRedirects);

            line2.Controls.Add(new Label { Text = "Timeout (s):", AutoSize = true, Margin = new Padding(6, 6, 2, 0) });
            numTimeoutSec.Minimum = 2; numTimeoutSec.Maximum = 60; numTimeoutSec.Value = 12; numTimeoutSec.Width = 45;
            line2.Controls.Add(numTimeoutSec);

            chkBypassSsl.Text = "Bypass SSL"; chkBypassSsl.Checked = true; chkBypassSsl.AutoSize = true; chkBypassSsl.Margin = new Padding(6, 6, 0, 0);
            line2.Controls.Add(chkBypassSsl);

            chkVerifyEndpoints.Text = "Verify EWS/MAPI/OAB/OWA"; chkVerifyEndpoints.Checked = true; chkVerifyEndpoints.AutoSize = true; chkVerifyEndpoints.Margin = new Padding(6, 6, 0, 0);
            line2.Controls.Add(chkVerifyEndpoints);

            flow.Controls.Add(line2);
            grp.Controls.Add(flow);
            return grp;
        }

        private void SetAllUrls(bool enable)
        {
            chkScp.Checked = enable;
            chkRoot.Checked = enable;
            chkAutoD.Checked = enable;
            chkHttpRedir.Checked = enable;
            chkSrv.Checked = enable;
            chkO365.Checked = enable;
            chkUseCustomUrls.Checked = false;
        }

        private void SetupStepsGrid()
        {
            gridSteps.Dock = DockStyle.Fill;
            gridSteps.ReadOnly = true;
            gridSteps.AllowUserToAddRows = false;
            gridSteps.AllowUserToDeleteRows = false;
            gridSteps.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridSteps.RowHeadersVisible = false;
            gridSteps.BackgroundColor = SystemColors.Window;
            gridSteps.AutoGenerateColumns = false;

            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Step", HeaderText = "#", Width = 40 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Stage", HeaderText = "Discovery Stage", Width = 180 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "TargetUrl", HeaderText = "Target URL / Query", Width = 280 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "ResolvedIps", HeaderText = "Resolved IP(s)", Width = 140 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "LocalEndpoint", HeaderText = "Local Client Socket", Width = 130 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "RemoteEndpoint", HeaderText = "Remote Server Socket", Width = 140 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "TcpHandshake", HeaderText = "TCP (ms)", Width = 65 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "HttpStatus", HeaderText = "HTTP Status", Width = 110 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Latency", HeaderText = "Total (ms)", Width = 70 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Backend", HeaderText = "Exchange Backend", Width = 120 });
            gridSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Pinpoint", HeaderText = "Pinpoint Analysis", Width = 300 });

            gridSteps.SelectionChanged += delegate
            {
                if (gridSteps.SelectedRows.Count > 0)
                {
                    int idx = gridSteps.SelectedRows[0].Index;
                    if (idx >= 0 && idx < _stepsList.Count)
                    {
                        DisplayStepDetails(_stepsList[idx]);
                    }
                }
            };

            gridSteps.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e)
            {
                if (e.RowIndex < 0 || e.RowIndex >= _stepsList.Count) return;
                SimStepResult step = _stepsList[e.RowIndex];
                if (step.Success) e.CellStyle.BackColor = Color.FromArgb(220, 245, 220); // soft green
                else if (step.HttpStatusCode == 401 || step.HttpStatusCode == 301 || step.HttpStatusCode == 302 || step.HttpStatusCode == 307)
                    e.CellStyle.BackColor = Color.FromArgb(255, 238, 204); // soft orange
                else if (step.HttpStatusCode > 0 || !string.IsNullOrEmpty(step.ErrorMessage) || step.FlowEvents.Any(f => f.Status == "Error"))
                    e.CellStyle.BackColor = Color.FromArgb(254, 226, 226); // soft red
            };
        }

        private void SetupDetailsTabs()
        {
            tabDetails.Dock = DockStyle.Fill;

            // Tab 1: Chronological Network Flow Events
            TabPage tabFlow = new TabPage("Network Flow Trace (Chronological)");
            lvFlow.Dock = DockStyle.Fill;
            lvFlow.View = View.Details;
            lvFlow.FullRowSelect = true;
            lvFlow.GridLines = true;
            lvFlow.Font = new Font("Consolas", 9f);
            lvFlow.Columns.Add("Time", 100);
            lvFlow.Columns.Add("Phase", 90);
            lvFlow.Columns.Add("Status", 75);
            lvFlow.Columns.Add("Network Flow Event Details", 800);
            tabFlow.Controls.Add(lvFlow);
            tabDetails.TabPages.Add(tabFlow);

            // Tab 2: TCP Socket, DNS & TLS Certificate
            TabPage tabDnsSsl = new TabPage("TCP Socket, DNS & TLS Certificate");
            txtDnsTcpSsl.Multiline = true;
            txtDnsTcpSsl.ReadOnly = true;
            txtDnsTcpSsl.Dock = DockStyle.Fill;
            txtDnsTcpSsl.Font = new Font("Consolas", 9.5f);
            txtDnsTcpSsl.ScrollBars = ScrollBars.Both;
            tabDnsSsl.Controls.Add(txtDnsTcpSsl);
            tabDetails.TabPages.Add(tabDnsSsl);

            // Tab 3: HTTP Request & Response
            TabPage tabHttp = new TabPage("HTTP Request & Response Flow");
            SplitContainer splitHttp = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 620 };

            GroupBox grpReq = new GroupBox { Text = "HTTP Request Sent (Outlook Client)", Dock = DockStyle.Fill };
            txtRequest.Multiline = true; txtRequest.ReadOnly = true; txtRequest.Dock = DockStyle.Fill; txtRequest.Font = new Font("Consolas", 9f); txtRequest.ScrollBars = ScrollBars.Both;
            grpReq.Controls.Add(txtRequest);
            splitHttp.Panel1.Controls.Add(grpReq);

            GroupBox grpResp = new GroupBox { Text = "HTTP Response Received (Exchange Server)", Dock = DockStyle.Fill };
            txtResponse.Multiline = true; txtResponse.ReadOnly = true; txtResponse.Dock = DockStyle.Fill; txtResponse.Font = new Font("Consolas", 9f); txtResponse.ScrollBars = ScrollBars.Both;
            grpResp.Controls.Add(txtResponse);
            splitHttp.Panel2.Controls.Add(grpResp);

            tabHttp.Controls.Add(splitHttp);
            tabDetails.TabPages.Add(tabHttp);

            // Tab: Frontend -> Backend Call Trace & Routing Inspection
            TabPage tabFeBe = new TabPage("Frontend -> Backend Call Trace");
            txtFeToBe.Multiline = true;
            txtFeToBe.ReadOnly = true;
            txtFeToBe.Dock = DockStyle.Fill;
            txtFeToBe.Font = new Font("Consolas", 9.5f);
            txtFeToBe.ScrollBars = ScrollBars.Both;
            tabFeBe.Controls.Add(txtFeToBe);
            tabDetails.TabPages.Add(tabFeBe);

            // Tab 4: Discovered Configuration & Live Service Endpoints
            TabPage tabConfig = new TabPage("Discovered Outlook Configuration & Services");
            SplitContainer splitCfg = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 160 };

            GroupBox grpCfg = new GroupBox { Text = "Autodiscover Discovered Configuration (User, Mailbox Server, Protocols)", Dock = DockStyle.Fill };
            SetupGrid(gridConfig);
            gridConfig.Columns.Add("Setting", "Setting / Parameter");
            gridConfig.Columns.Add("Value", "Value / URL");
            gridConfig.Columns.Add("Scope", "Scope");
            gridConfig.Columns[0].Width = 240; gridConfig.Columns[1].Width = 450; gridConfig.Columns[2].Width = 110;
            grpCfg.Controls.Add(gridConfig);
            splitCfg.Panel1.Controls.Add(grpCfg);

            GroupBox grpSvc = new GroupBox { Text = "Live Post-Autodiscover Service Connectivity Checks (MAPI, EWS, OAB, OWA)", Dock = DockStyle.Fill };
            SetupGrid(gridServiceChecks);
            gridServiceChecks.Columns.Add("Service", "Service Name");
            gridServiceChecks.Columns.Add("Url", "Target Service URL");
            gridServiceChecks.Columns.Add("Status", "HTTP Status");
            gridServiceChecks.Columns.Add("Latency", "Latency (ms)");
            gridServiceChecks.Columns.Add("Result", "Connectivity Verification Result");
            gridServiceChecks.Columns[0].Width = 180; gridServiceChecks.Columns[1].Width = 380; gridServiceChecks.Columns[2].Width = 110; gridServiceChecks.Columns[3].Width = 80; gridServiceChecks.Columns[4].Width = 300;
            grpSvc.Controls.Add(gridServiceChecks);
            splitCfg.Panel2.Controls.Add(grpSvc);

            tabConfig.Controls.Add(splitCfg);
            tabDetails.TabPages.Add(tabConfig);

            // Tab 5: Raw XML/JSON Response
            TabPage tabRaw = new TabPage("Raw Autodiscover Response");
            FlowLayoutPanel barRaw = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, Padding = new Padding(2) };
            Button btnCopyRaw = new Button { Text = "Copy Response to Clipboard", Width = 180, Height = 25, FlatStyle = FlatStyle.System };
            btnCopyRaw.Click += delegate { if (!string.IsNullOrEmpty(txtRawResponse.Text)) Clipboard.SetText(txtRawResponse.Text); };
            barRaw.Controls.Add(btnCopyRaw);
            txtRawResponse.Multiline = true; txtRawResponse.ReadOnly = true; txtRawResponse.Dock = DockStyle.Fill; txtRawResponse.Font = new Font("Consolas", 9f); txtRawResponse.ScrollBars = ScrollBars.Both;
            tabRaw.Controls.Add(txtRawResponse);
            tabRaw.Controls.Add(barRaw);
            tabDetails.TabPages.Add(tabRaw);

            // Tab 6: Raw XML Request
            TabPage tabReq = new TabPage("Outlook Request Body");
            FlowLayoutPanel barReq = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, Padding = new Padding(2) };
            Button btnCopyReq = new Button { Text = "Copy Request to Clipboard", Width = 180, Height = 25, FlatStyle = FlatStyle.System };
            btnCopyReq.Click += delegate { if (!string.IsNullOrEmpty(txtRawRequest.Text)) Clipboard.SetText(txtRawRequest.Text); };
            barReq.Controls.Add(btnCopyReq);
            txtRawRequest.Multiline = true; txtRawRequest.ReadOnly = true; txtRawRequest.Dock = DockStyle.Fill; txtRawRequest.Font = new Font("Consolas", 9f); txtRawRequest.ScrollBars = ScrollBars.Both;
            tabReq.Controls.Add(txtRawRequest);
            tabReq.Controls.Add(barReq);
            tabDetails.TabPages.Add(tabReq);
        }

        private static void SetupGrid(DataGridView g)
        {
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.RowHeadersVisible = false;
            g.BackgroundColor = SystemColors.Window;
            g.AutoGenerateColumns = false;
        }

        private void StartSimulation()
        {
            string email = txtEmail.Text.Trim();
            if (string.IsNullOrEmpty(email) || email.IndexOf('@') < 0)
            {
                MessageBox.Show("Please enter a valid user email address (e.g. user@domain.com).", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;

            btnRun.Enabled = false;
            btnCancel.Enabled = true;
            _stepsList.Clear();
            gridSteps.Rows.Clear();
            lvFlow.Items.Clear();
            txtDnsTcpSsl.Clear();
            txtRequest.Clear();
            txtResponse.Clear();
            gridConfig.Rows.Clear();
            gridServiceChecks.Rows.Clear();
            txtRawResponse.Clear();
            txtRawRequest.Clear();
            txtFeToBe.Clear();

            lblPinpointSummary.Text = "PINPOINT: Simulating Outlook connection flow for " + email + "...";
            lblPinpointSummary.ForeColor = Color.FromArgb(0, 70, 140);

            // Configure URL limits & filter options
            UrlFilterOptions opts = new UrlFilterOptions
            {
                EnableScp = chkScp.Checked,
                EnableRootDomain = chkRoot.Checked,
                EnableAutoDDomain = chkAutoD.Checked,
                EnableHttpRedirect = chkHttpRedir.Checked,
                EnableDnsSrv = chkSrv.Checked,
                EnableOffice365 = chkO365.Checked,

                UseCustomUrlsOnly = chkUseCustomUrls.Checked,
                ExcludeContaining = txtExcludeSubstring.Text.Trim(),
                MaxRedirectHops = (int)numMaxRedirects.Value,
                TimeoutSeconds = (int)numTimeoutSec.Value,
                BypassSslErrors = chkBypassSsl.Checked,
                VerifyDiscoveredEndpoints = chkVerifyEndpoints.Checked
            };

            if (opts.UseCustomUrlsOnly)
            {
                string[] lines = txtCustomUrls.Text.Split(new char[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string t = line.Trim();
                    if (!string.IsNullOrEmpty(t)) opts.CustomUrls.Add(t);
                }
            }

            NetworkCredential cred = null;
            if (!string.IsNullOrWhiteSpace(txtUser.Text))
            {
                cred = new NetworkCredential(txtUser.Text.Trim(), txtPass.Text, txtDomain.Text.Trim());
            }

            OutlookSimEngine engine = new OutlookSimEngine(cred, opts);

            Task.Factory.StartNew(delegate
            {
                _lastReport = engine.Run(email, delegate(SimStepResult step)
                {
                    BeginInvoke((Action)delegate
                    {
                        _stepsList.Add(step);
                        int rowIdx = gridSteps.Rows.Add(
                            step.StepNumber,
                            step.Stage,
                            step.TargetUrl,
                            step.ResolvedIps,
                            step.LocalEndpoint,
                            step.RemoteEndpoint,
                            step.TcpConnectTimeMs > 0 ? step.TcpConnectTimeMs.ToString() : "-",
                            step.HttpStatusDescription,
                            step.TotalTimeMs,
                            step.ExchangeBackend ?? "-",
                            step.PinpointDiagnostic
                        );
                        gridSteps.ClearSelection();
                        gridSteps.Rows[rowIdx].Selected = true;
                        DisplayStepDetails(step);
                        lblPinpointSummary.Text = step.PinpointDiagnostic;
                    });
                }, ct);
            }).ContinueWith(t =>
            {
                BeginInvoke((Action)delegate
                {
                    btnRun.Enabled = true;
                    btnCancel.Enabled = false;

                    if (t.IsFaulted)
                    {
                        Exception ex = t.Exception.GetBaseException();
                        lblPinpointSummary.Text = "PINPOINT: Simulation error: " + ex.Message;
                        lblPinpointSummary.ForeColor = Color.DarkRed;
                        MessageBox.Show("Simulation failed: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else if (_lastReport != null)
                    {
                        lblPinpointSummary.Text = _lastReport.OverallSummary;
                        lblPinpointSummary.ForeColor = _lastReport.Succeeded ? Color.FromArgb(16, 124, 65) : Color.FromArgb(216, 59, 1);

                        DisplayDiscoveredConfig(_lastReport.ParsedResponse);
                        DisplayServiceChecks(_lastReport.EndpointChecks);

                        if (_lastReport.WinningStep != null)
                        {
                            int idx = _stepsList.IndexOf(_lastReport.WinningStep);
                            if (idx >= 0 && idx < gridSteps.Rows.Count)
                            {
                                gridSteps.ClearSelection();
                                gridSteps.Rows[idx].Selected = true;
                                DisplayStepDetails(_lastReport.WinningStep);
                            }
                        }
                    }
                });
            });
        }

        private void DisplayStepDetails(SimStepResult step)
        {
            if (step == null) return;

            // 1. Flow Events List
            lvFlow.Items.Clear();
            foreach (FlowEvent fe in step.FlowEvents)
            {
                ListViewItem item = new ListViewItem(fe.Timestamp.ToString("HH:mm:ss.fff"));
                item.SubItems.Add(fe.Phase);
                item.SubItems.Add(fe.Status);
                item.SubItems.Add(fe.Summary);

                if (fe.Status == "Success") item.ForeColor = Color.DarkGreen;
                else if (fe.Status == "Warning") item.ForeColor = Color.DarkOrange;
                else if (fe.Status == "Error") item.ForeColor = Color.Red;

                lvFlow.Items.Add(item);
            }

            // 2. DNS, TCP Socket & SSL Certificate Text
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== STEP " + step.StepNumber + ": " + step.Stage + " ===");
            sb.AppendLine("Target URL       : " + step.TargetUrl);
            sb.AppendLine("Target Host:Port : " + step.Host + ":" + step.Port);
            sb.AppendLine("DNS Resolution   : " + step.ResolvedIps + " (DNS query time: " + step.DnsTimeMs + "ms)");
            sb.AppendLine("TCP Handshake    : " + (step.TcpConnectTimeMs > 0 ? (step.TcpConnectTimeMs + "ms") : "N/A"));
            sb.AppendLine("Client Socket    : " + step.LocalEndpoint + " (Local Endpoint)");
            sb.AppendLine("Server Socket    : " + step.RemoteEndpoint + " (Remote Endpoint)");
            sb.AppendLine("Total Latency    : " + step.TotalTimeMs + "ms");
            sb.AppendLine("HTTP Status      : " + step.HttpStatusDescription);
            sb.AppendLine();
            sb.AppendLine("--- PINPOINT CONNECTIVITY DIAGNOSIS ---");
            sb.AppendLine(step.PinpointDiagnostic);
            sb.AppendLine();
            sb.AppendLine("--- TLS / SSL CERTIFICATE INSPECTION ---");
            if (step.SslCert != null) sb.AppendLine(step.SslCert.ToString());
            else sb.AppendLine("TLS/SSL Certificate: N/A (Plain HTTP or connection not established)");

            txtDnsTcpSsl.Text = sb.ToString();

            // 3. HTTP Request
            StringBuilder sbReq = new StringBuilder();
            sbReq.AppendLine(step.TargetUrl);
            foreach (var kvp in step.RequestHeaders) sbReq.AppendLine(kvp.Key + ": " + kvp.Value);
            if (!string.IsNullOrEmpty(step.RequestBody))
            {
                sbReq.AppendLine();
                sbReq.AppendLine(step.RequestBody);
            }
            txtRequest.Text = sbReq.ToString();

            // 4. HTTP Response
            StringBuilder sbResp = new StringBuilder();
            sbResp.AppendLine(step.HttpStatusDescription);
            if (!string.IsNullOrEmpty(step.ExchangeBackend)) sbResp.AppendLine("X-CalculatedBETarget (Backend): " + step.ExchangeBackend);
            if (!string.IsNullOrEmpty(step.ExchangeFrontend)) sbResp.AppendLine("X-FEServer (Frontend CAS): " + step.ExchangeFrontend);
            if (!string.IsNullOrEmpty(step.RequestId)) sbResp.AppendLine("request-id: " + step.RequestId);
            foreach (var kvp in step.ResponseHeaders) sbResp.AppendLine(kvp.Key + ": " + kvp.Value);
            if (!string.IsNullOrEmpty(step.ResponseBody))
            {
                sbResp.AppendLine();
                sbResp.AppendLine(step.ResponseBody);
            }
            txtResponse.Text = sbResp.ToString();

            // 5. Raw texts
            txtRawResponse.Text = step.ResponseBody ?? "";
            txtRawRequest.Text = step.RequestBody ?? "";

            // 6. Frontend to Backend Call Trace & Routing Inspection
            StringBuilder sbFeBe = new StringBuilder();
            sbFeBe.AppendLine("================================================================================");
            sbFeBe.AppendLine(" FRONTEND TO BACKEND CALL TRACE & ROUTING INSPECTION");
            sbFeBe.AppendLine("================================================================================");
            sbFeBe.AppendLine("Step #" + step.StepNumber + ": " + step.Stage);
            sbFeBe.AppendLine("Target URL            : " + step.TargetUrl);
            sbFeBe.AppendLine("Target Host:Port      : " + step.Host + ":" + step.Port);
            sbFeBe.AppendLine();
            sbFeBe.AppendLine("--- HOP 1: CLIENT TO FRONTEND CAS (PORT 443) ---");
            sbFeBe.AppendLine("Client Socket         : " + step.LocalEndpoint);
            sbFeBe.AppendLine("Server Socket         : " + step.RemoteEndpoint);
            sbFeBe.AppendLine("TCP Handshake Latency : " + (step.TcpConnectTimeMs > 0 ? (step.TcpConnectTimeMs + "ms") : "N/A"));
            sbFeBe.AppendLine("Frontend CAS Server   : " + (step.ExchangeFrontend ?? "Unknown / Not Returned"));
            sbFeBe.AppendLine("Frontend HTTP Status  : " + step.HttpStatusDescription);
            sbFeBe.AppendLine("Request Tracking GUID : " + (step.RequestId ?? "None"));
            sbFeBe.AppendLine();
            sbFeBe.AppendLine("--- HOP 2: FRONTEND CAS TO BACKEND MAILBOX ROLE (PORT 444) ---");
            if (!string.IsNullOrEmpty(step.ExchangeBackend))
            {
                sbFeBe.AppendLine("Calculated Backend    : " + step.ExchangeBackend + " (Header: X-CalculatedBETarget)");
                sbFeBe.AppendLine("Routing Status        : SUCCESS - CAS successfully resolved active Mailbox Database in AD.");
                sbFeBe.AppendLine("Backend Direct Port   : 444 (IIS Exchange Back End)");
            }
            else
            {
                sbFeBe.AppendLine("Calculated Backend    : NOT RESOLVED (No X-CalculatedBETarget header)");
                if (step.HttpStatusCode == 200)
                    sbFeBe.AppendLine("Routing Status        : Endpoint answered without returning backend routing header.");
                else
                    sbFeBe.AppendLine("Routing Status        : CAS was unable to calculate backend mailbox server or connection failed before routing.");
            }
            sbFeBe.AppendLine();
            sbFeBe.AppendLine("--- ERROR PINPOINTING & ROOT CAUSE ANALYSIS ---");
            sbFeBe.AppendLine(step.PinpointDiagnostic);
            if (!string.IsNullOrEmpty(step.ExchangeBackend) && step.HttpStatusCode >= 500)
            {
                sbFeBe.AppendLine("\r\nREASON BEHIND ERROR: The Frontend CAS reached Backend '" + step.ExchangeBackend +
                    "', but the Backend worker process returned HTTP " + step.HttpStatusCode + ". " +
                    "Verify the corresponding MSExchange application pool and database mount state on " + step.ExchangeBackend + ".");
            }
            else if (string.IsNullOrEmpty(step.ExchangeBackend) && step.HttpStatusCode >= 500)
            {
                sbFeBe.AppendLine("\r\nREASON BEHIND ERROR: Frontend CAS failed to resolve the user's mailbox location in Active Directory, or AD Topology service is not responding.");
            }
            else if (step.HttpStatusCode == 401)
            {
                sbFeBe.AppendLine("\r\nREASON BEHIND ERROR: Authentication challenge. If credentials were provided, verify user account is active, password is valid, and Kerberos SPN is registered.");
            }
            txtFeToBe.Text = sbFeBe.ToString();
        }

        private void DisplayDiscoveredConfig(AutodiscoverParsedResponse parsed)
        {
            gridConfig.Rows.Clear();
            if (parsed == null) return;

            if (!string.IsNullOrEmpty(parsed.UserDisplayName)) gridConfig.Rows.Add("User Display Name", parsed.UserDisplayName, "User");
            if (!string.IsNullOrEmpty(parsed.UserEmail)) gridConfig.Rows.Add("Primary SMTP Address", parsed.UserEmail, "User");
            if (!string.IsNullOrEmpty(parsed.UserLegacyDN)) gridConfig.Rows.Add("Legacy DN", parsed.UserLegacyDN, "User");
            if (!string.IsNullOrEmpty(parsed.AutoDiscoverSMTPAddress)) gridConfig.Rows.Add("AutoDiscover SMTP", parsed.AutoDiscoverSMTPAddress, "User");
            if (!string.IsNullOrEmpty(parsed.MailboxServer)) gridConfig.Rows.Add("Mailbox Server", parsed.MailboxServer, "Mailbox");
            if (!string.IsNullOrEmpty(parsed.MailboxDatabase)) gridConfig.Rows.Add("Mailbox Database", parsed.MailboxDatabase, "Mailbox");
            if (!string.IsNullOrEmpty(parsed.RedirectTarget)) gridConfig.Rows.Add("Redirect Target (" + parsed.Action + ")", parsed.RedirectTarget, "Action");

            foreach (var kvp in parsed.InternalUrls) gridConfig.Rows.Add(kvp.Key, kvp.Value, "Internal");
            foreach (var kvp in parsed.ExternalUrls) gridConfig.Rows.Add(kvp.Key, kvp.Value, "External");
            foreach (var kvp in parsed.ProtocolSettings) gridConfig.Rows.Add(kvp.Key, kvp.Value, "Protocol");
        }

        private void DisplayServiceChecks(List<EndpointCheckResult> checks)
        {
            gridServiceChecks.Rows.Clear();
            if (checks == null) return;

            foreach (EndpointCheckResult c in checks)
            {
                int rowIdx = gridServiceChecks.Rows.Add(
                    c.ServiceName,
                    c.Url,
                    c.StatusCode > 0 ? c.StatusCode.ToString() : "Error",
                    c.LatencyMs + " ms",
                    c.ResultSummary
                );
                if (c.Success) gridServiceChecks.Rows[rowIdx].DefaultCellStyle.BackColor = Color.FromArgb(220, 245, 220);
                else gridServiceChecks.Rows[rowIdx].DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
            }
        }

        private void ExportReport(bool html)
        {
            if (_lastReport == null || _stepsList.Count == 0)
            {
                MessageBox.Show("Please run a connection simulation first.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string exportFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "exports");
            try { Directory.CreateDirectory(exportFolder); } catch { }

            string safeEmail = (_lastReport.Email ?? "outlook").Replace("@", "_at_").Replace(".", "_");
            using (SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = html ? "HTML Report (*.html)|*.html|All Files (*.*)|*.*" : "CSV Report (*.csv)|*.csv|All Files (*.*)|*.*",
                FileName = "OutlookConnectivity_" + safeEmail + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + (html ? ".html" : ".csv"),
                InitialDirectory = exportFolder,
                RestoreDirectory = true
            })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    if (html)
                        GenerateHtmlReport(sfd.FileName, _lastReport);
                    else
                        GenerateCsvReport(sfd.FileName, _lastReport);

                    MessageBox.Show("Report successfully exported to:\r\n\r\n" + sfd.FileName, "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Export failed: " + ex.Message, "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private static void GenerateCsvReport(string path, SimulationReport rep)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Step,Stage,TargetUrl,Host,Port,ResolvedIps,LocalEndpoint,RemoteEndpoint,TcpHandshakeMs,HttpStatus,TotalMs,Backend,PinpointAnalysis");
            foreach (SimStepResult s in rep.Steps)
            {
                sb.AppendLine(string.Join(",", new string[] {
                    s.StepNumber.ToString(),
                    EscCsv(s.Stage),
                    EscCsv(s.TargetUrl),
                    EscCsv(s.Host),
                    s.Port.ToString(),
                    EscCsv(s.ResolvedIps),
                    EscCsv(s.LocalEndpoint),
                    EscCsv(s.RemoteEndpoint),
                    s.TcpConnectTimeMs.ToString(),
                    EscCsv(s.HttpStatusDescription),
                    s.TotalTimeMs.ToString(),
                    EscCsv(s.ExchangeBackend ?? ""),
                    EscCsv(s.PinpointDiagnostic)
                }));
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        private static void GenerateHtmlReport(string path, SimulationReport rep)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>Outlook Connectivity Simulation Report - " + WebUtility.HtmlEncode(rep.Email) + "</title>");
            sb.Append("<style>");
            sb.Append("body{font-family:'Segoe UI',sans-serif;font-size:13px;line-height:1.5;color:#333;margin:20px;background:#f8f9fa}");
            sb.Append(".card{background:#fff;border-radius:4px;box-shadow:0 1px 3px rgba(0,0,0,0.12);padding:18px;margin-bottom:18px;border-left:4px solid #0072c6}");
            sb.Append(".card-success{border-left-color:#107c41}.card-danger{border-left-color:#d83b01}");
            sb.Append("h1{margin-top:0;font-size:20px;color:#0072c6}h2{font-size:16px;color:#323130;margin-top:14px;border-bottom:1px solid #edebe9;padding-bottom:5px}");
            sb.Append("table{border-collapse:collapse;width:100%;margin-top:8px;margin-bottom:12px;background:#fff}");
            sb.Append("th,td{border:1px solid #e1dfdd;padding:6px 9px;text-align:left;vertical-align:top;font-size:12px}");
            sb.Append("th{background:#f3f2f1;font-weight:600;color:#323130}");
            sb.Append("tr.success{background:#eaf7ee}tr.warning{background:#fff9e6}tr.danger{background:#fde7e9}");
            sb.Append(".badge{display:inline-block;padding:2px 7px;border-radius:3px;font-size:11px;font-weight:600;text-transform:uppercase}");
            sb.Append(".badge-success{background:#107c41;color:#fff}.badge-danger{background:#d83b01;color:#fff}.badge-warning{background:#ffaa44;color:#201f1e}");
            sb.Append("pre{background:#f3f2f1;border:1px solid #e1dfdd;border-radius:3px;padding:8px;overflow:auto;font-family:Consolas,monospace;font-size:11.5px;max-height:300px}");
            sb.Append(".trace-block{background:#faf9f8;border:1px solid #edebe9;padding:12px;margin-top:10px;border-radius:4px}");
            sb.Append("</style></head><body>");

            string bannerClass = rep.Succeeded ? "card card-success" : "card card-danger";
            sb.Append("<div class='" + bannerClass + "'>");
            sb.Append("<h1>Outlook Connection & Autodiscover Simulation Report</h1>");
            sb.Append("<p><strong>Target Email:</strong> " + WebUtility.HtmlEncode(rep.Email) + " &nbsp;|&nbsp; <strong>Domain:</strong> " + WebUtility.HtmlEncode(rep.Domain) + " &nbsp;|&nbsp; <strong>Timestamp:</strong> " + rep.StartTime.ToString("yyyy-MM-dd HH:mm:ss") + "</p>");
            sb.Append("<p><strong>Status:</strong> <span class='badge " + (rep.Succeeded ? "badge-success'>SUCCESS" : "badge-danger'>FAILED") + "</span> &nbsp; " + WebUtility.HtmlEncode(rep.OverallSummary) + "</p>");
            sb.Append("</div>");

            // Steps Table
            sb.Append("<div class='card'>");
            sb.Append("<h2>Autodiscover Sequence & Network Flow Pipeline</h2>");
            sb.Append("<table><tr><th>#</th><th>Stage</th><th>Target URL</th><th>Resolved IPs</th><th>Client Socket</th><th>Server Socket</th><th>TCP</th><th>Status</th><th>Total</th><th>Pinpoint Diagnosis</th></tr>");
            foreach (SimStepResult s in rep.Steps)
            {
                string rowCls = s.Success ? "success" : (s.HttpStatusCode == 401 || s.HttpStatusCode == 302 ? "warning" : "danger");
                sb.Append("<tr class='" + rowCls + "'>");
                sb.Append("<td>" + s.StepNumber + "</td>");
                sb.Append("<td><strong>" + WebUtility.HtmlEncode(s.Stage) + "</strong></td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(s.TargetUrl) + "</td>");
                sb.Append("<td><code>" + WebUtility.HtmlEncode(s.ResolvedIps) + "</code></td>");
                sb.Append("<td><code>" + WebUtility.HtmlEncode(s.LocalEndpoint) + "</code></td>");
                sb.Append("<td><code>" + WebUtility.HtmlEncode(s.RemoteEndpoint) + "</code></td>");
                sb.Append("<td>" + (s.TcpConnectTimeMs > 0 ? (s.TcpConnectTimeMs + "ms") : "-") + "</td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(s.HttpStatusDescription) + "</td>");
                sb.Append("<td>" + s.TotalTimeMs + "ms</td>");
                sb.Append("<td>" + WebUtility.HtmlEncode(s.PinpointDiagnostic) + "</td>");
                sb.Append("</tr>");
            }
            sb.Append("</table></div>");

            // Service Checks
            if (rep.EndpointChecks.Count > 0)
            {
                sb.Append("<div class='card'>");
                sb.Append("<h2>Live Post-Autodiscover Service Connectivity Checks</h2>");
                sb.Append("<table><tr><th>Service</th><th>Target URL</th><th>HTTP Status</th><th>Latency</th><th>Verification Result</th></tr>");
                foreach (EndpointCheckResult c in rep.EndpointChecks)
                {
                    string cls = c.Success ? "success" : "danger";
                    sb.Append("<tr class='" + cls + "'>");
                    sb.Append("<td><strong>" + WebUtility.HtmlEncode(c.ServiceName) + "</strong></td>");
                    sb.Append("<td><code>" + WebUtility.HtmlEncode(c.Url) + "</code></td>");
                    sb.Append("<td>" + (c.StatusCode > 0 ? c.StatusCode.ToString() : "Error") + "</td>");
                    sb.Append("<td>" + c.LatencyMs + " ms</td>");
                    sb.Append("<td>" + WebUtility.HtmlEncode(c.ResultSummary) + "</td>");
                    sb.Append("</tr>");
                }
                sb.Append("</table></div>");
            }

            // Discovered Config
            if (rep.ParsedResponse != null)
            {
                sb.Append("<div class='card'>");
                sb.Append("<h2>Discovered Outlook Configuration</h2>");
                sb.Append("<table><tr><th width='25%'>Setting</th><th>Value</th></tr>");
                if (!string.IsNullOrEmpty(rep.ParsedResponse.UserDisplayName)) sb.Append("<tr><td>User Display Name</td><td>" + WebUtility.HtmlEncode(rep.ParsedResponse.UserDisplayName) + "</td></tr>");
                if (!string.IsNullOrEmpty(rep.ParsedResponse.UserEmail)) sb.Append("<tr><td>User Primary SMTP</td><td>" + WebUtility.HtmlEncode(rep.ParsedResponse.UserEmail) + "</td></tr>");
                if (!string.IsNullOrEmpty(rep.ParsedResponse.MailboxServer)) sb.Append("<tr><td>Mailbox Server</td><td>" + WebUtility.HtmlEncode(rep.ParsedResponse.MailboxServer) + "</td></tr>");
                if (!string.IsNullOrEmpty(rep.ParsedResponse.MailboxDatabase)) sb.Append("<tr><td>Mailbox Database</td><td>" + WebUtility.HtmlEncode(rep.ParsedResponse.MailboxDatabase) + "</td></tr>");
                foreach (var kvp in rep.ParsedResponse.InternalUrls) sb.Append("<tr><td>" + WebUtility.HtmlEncode(kvp.Key) + "</td><td><code>" + WebUtility.HtmlEncode(kvp.Value) + "</code></td></tr>");
                foreach (var kvp in rep.ParsedResponse.ExternalUrls) sb.Append("<tr><td>" + WebUtility.HtmlEncode(kvp.Key) + "</td><td><code>" + WebUtility.HtmlEncode(kvp.Value) + "</code></td></tr>");
                sb.Append("</table></div>");
            }

            // Technical Details per step
            sb.Append("<div class='card'>");
            sb.Append("<h2>Detailed Network Flow, SSL Certificate & HTTP Traffic</h2>");
            foreach (SimStepResult s in rep.Steps)
            {
                sb.Append("<div class='trace-block'>");
                sb.Append("<h3>Step " + s.StepNumber + ": " + WebUtility.HtmlEncode(s.Stage) + " (" + WebUtility.HtmlEncode(s.TargetUrl) + ")</h3>");
                sb.Append("<p><strong>Host:</strong> " + WebUtility.HtmlEncode(s.Host) + " &nbsp;|&nbsp; <strong>Resolved IP(s):</strong> " + WebUtility.HtmlEncode(s.ResolvedIps) + " &nbsp;|&nbsp; <strong>Socket:</strong> " + WebUtility.HtmlEncode(s.LocalEndpoint) + " -&gt; " + WebUtility.HtmlEncode(s.RemoteEndpoint) + " (TCP: " + s.TcpConnectTimeMs + "ms)</p>");
                sb.Append("<p><strong>Pinpoint Diagnosis:</strong> " + WebUtility.HtmlEncode(s.PinpointDiagnostic) + "</p>");

                if (s.FlowEvents.Count > 0)
                {
                    sb.Append("<h4>Chronological Flow Events</h4><pre>");
                    foreach (FlowEvent fe in s.FlowEvents) sb.AppendLine(fe.ToString());
                    sb.Append("</pre>");
                }

                if (s.SslCert != null)
                {
                    sb.Append("<h4>SSL/TLS Certificate</h4>");
                    sb.Append("<pre>" + WebUtility.HtmlEncode(s.SslCert.ToString()) + "</pre>");
                }

                if (s.RequestHeaders.Count > 0)
                {
                    sb.Append("<h4>HTTP Request</h4><pre>");
                    sb.AppendLine(s.TargetUrl);
                    foreach (var h in s.RequestHeaders) sb.AppendLine(h.Key + ": " + h.Value);
                    if (!string.IsNullOrEmpty(s.RequestBody)) sb.AppendLine("\r\n" + s.RequestBody);
                    sb.Append("</pre>");
                }

                if (s.ResponseHeaders.Count > 0 || !string.IsNullOrEmpty(s.ResponseBody))
                {
                    sb.Append("<h4>HTTP Response (" + WebUtility.HtmlEncode(s.HttpStatusDescription) + ")</h4><pre>");
                    if (!string.IsNullOrEmpty(s.ExchangeBackend)) sb.AppendLine("X-CalculatedBETarget: " + s.ExchangeBackend);
                    if (!string.IsNullOrEmpty(s.ExchangeFrontend)) sb.AppendLine("X-FEServer: " + s.ExchangeFrontend);
                    if (!string.IsNullOrEmpty(s.RequestId)) sb.AppendLine("request-id: " + s.RequestId);
                    foreach (var h in s.ResponseHeaders) sb.AppendLine(h.Key + ": " + h.Value);
                    if (!string.IsNullOrEmpty(s.ResponseBody)) sb.AppendLine("\r\n" + s.ResponseBody);
                    sb.Append("</pre>");
                }

                sb.Append("</div>");
            }
            sb.Append("</div>");

            sb.Append("</body></html>");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static string EscCsv(string s)
        {
            s = s ?? "";
            if (s.Length > 0 && (s[0] == '=' || s[0] == '+' || s[0] == '@')) s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}
