using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExchangeTroubleshooter.Core;
using ExchangeTroubleshooter.Logs;

namespace ExchangeTroubleshooter.UI
{
    public class MainForm : Form
    {
        // shared state
        private List<ExchangeServerInfo> _servers = new List<ExchangeServerInfo>();
        private List<LogEntry> _all = new List<LogEntry>();
        private List<LogEntry> _view = new List<LogEntry>();
        private CancellationTokenSource _cts;
        private DataTable _lastTestResult;

        // top
        private TextBox txtUser = new TextBox(), txtPass = new TextBox(), txtDomain = new TextBox();
        private ToolStripStatusLabel status = new ToolStripStatusLabel("Ready");
        private ToolStripProgressBar progress = new ToolStripProgressBar();
        private TabControl tabs = new TabControl();

        // servers tab
        private DataGridView gridServers = new DataGridView();
        private TextBox txtNet = new TextBox();
        private TextBox txtManual = new TextBox();

        // logs tab
        private NumericUpDown numHours = new NumericUpDown();
        private CheckedListBox lstVDirs = new CheckedListBox();
        private CheckBox chkIis = new CheckBox();
        private TextBox txtInstall = new TextBox(), txtIis = new TextBox();
        private TextBox txtProblems = new TextBox();
        private Button btnCollect = new Button(), btnCancel = new Button();

        // analysis tab
        private ComboBox cmbMode = new ComboBox(), cmbKind = new ComboBox(), cmbServer = new ComboBox(), cmbVDir = new ComboBox();
        private TextBox txtUserFilter = new TextBox(), txtSearch = new TextBox(), txtSummary = new TextBox();
        private DataGridView gridLogs = new DataGridView();
        private Label lblCount = new Label();

        // tests tab
        private ComboBox cmbTestServer = new ComboBox();
        private TextBox txtMailbox = new TextBox();
        private CheckedListBox lstTests = new CheckedListBox();
        private List<ExchangeTest> _tests = TestCatalog.All();
        private DataGridView gridTest = new DataGridView();
        private TextBox txtTestMsg = new TextBox();
        private ComboBox cmbVType = new ComboBox();
        private TextBox txtVId = new TextBox(), txtVInt = new TextBox(), txtVExt = new TextBox();

        // autodiscover tab
        private AutodiscoverSimulationResult _lastAutodiscoverResult;
        private List<AutodiscoverStepResult> _autoStepsList = new List<AutodiscoverStepResult>();
        private CancellationTokenSource _autoCts;
        private TextBox txtAutoEmail = new TextBox();
        private ComboBox cmbAutoMode = new ComboBox();
        private ComboBox cmbAutoServer = new ComboBox();
        private ComboBox cmbAutoProtocol = new ComboBox();
        private CheckBox chkAutoBypassSsl = new CheckBox();
        private Button btnAutoRun = new Button();
        private Button btnAutoCancel = new Button();
        private Button btnAutoExportHtml = new Button();
        private Button btnAutoExportCsv = new Button();
        private Label lblAutoSummary = new Label();
        private DataGridView gridAutoSteps = new DataGridView();
        private TabControl tabAutoDetails = new TabControl();
        private TextBox txtAutoDnsCert = new TextBox();
        private TextBox txtAutoRequest = new TextBox();
        private TextBox txtAutoResponse = new TextBox();
        private DataGridView gridAutoConfig = new DataGridView();
        private TextBox txtAutoErrors = new TextBox();
        private TextBox txtAutoRaw = new TextBox();
        private TextBox txtAutoReqBody = new TextBox();

        // user connection tracer (frontend -> backend)
        private UserTraceResult _lastUserTraceResult;
        private List<TraceHop> _traceHopsList = new List<TraceHop>();
        private CancellationTokenSource _traceCts;
        private TextBox txtTraceUser = new TextBox();
        private ComboBox cmbTraceService = new ComboBox();
        private ComboBox cmbTraceFrontend = new ComboBox();
        private TextBox txtTraceBackend = new TextBox();
        private CheckBox chkTraceBypassSsl = new CheckBox();
        private Button btnTraceLive = new Button();
        private Button btnTraceLogs = new Button();
        private Button btnTraceCancel = new Button();
        private Button btnTraceExportHtml = new Button();
        private Button btnTraceExportCsv = new Button();
        private Panel pnlTraceVerdict = new Panel();
        private Label lblTraceVerdict = new Label();
        private Label lblTraceSub = new Label();
        private DataGridView gridTraceHops = new DataGridView();
        private TabControl tabTraceDetails = new TabControl();
        private TextBox txtTraceDiagnosis = new TextBox();
        private TextBox txtTraceFeReqResp = new TextBox();
        private TextBox txtTraceBeReqResp = new TextBox();
        private TextBox txtTraceSocketsCerts = new TextBox();
        private DataGridView gridTraceCorrelatedLogs = new DataGridView();

        // log tab
        private TextBox txtAppLog = new TextBox();

        public MainForm()
        {
            Text = "Exchange Troubleshooter";
            Width = 1300; Height = 820;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            BuildUi();
            Log.Written += OnLog;
            FormClosed += delegate { Log.Written -= OnLog; };
            Log.Info("Application started. Log file: " + Log.FilePath);
        }

        // ---------------------------------------------------------------- UI construction
        private void BuildUi()
        {
            Panel top = new Panel { Dock = DockStyle.Top, Height = 38 };
            top.Controls.Add(new Label { Text = "Alternate credentials (optional - blank = current Windows account):", AutoSize = true, Left = 8, Top = 11 });
            txtDomain.SetBounds(400, 8, 110, 22); SetCue(txtDomain);
            txtUser.SetBounds(515, 8, 140, 22);
            txtPass.SetBounds(660, 8, 140, 22); txtPass.UseSystemPasswordChar = true;
            top.Controls.AddRange(new Control[] { txtDomain, txtUser, txtPass,
                new Label { Text = "Domain  /  User  /  Password", AutoSize = true, Left = 808, Top = 11, ForeColor = Color.Gray } });

            StatusStrip ss = new StatusStrip();
            progress.Style = ProgressBarStyle.Marquee; progress.Visible = false;
            ss.Items.Add(status); ss.Items.Add(progress);

            tabs.Dock = DockStyle.Fill;
            tabs.TabPages.Add(BuildServersTab());
            tabs.TabPages.Add(BuildLogsTab());
            tabs.TabPages.Add(BuildAnalysisTab());
            tabs.TabPages.Add(BuildTestsTab());
            tabs.TabPages.Add(BuildUserTracerTab());
            tabs.TabPages.Add(BuildAutodiscoverTab());
            tabs.TabPages.Add(BuildAppLogTab());

            Controls.Add(tabs); Controls.Add(top); Controls.Add(ss);
        }

        private static void SetCue(TextBox t) { }

        private static Button Btn(string text, int w, EventHandler h)
        {
            Button b = new Button { Text = text, Width = w, Height = 28, FlatStyle = FlatStyle.System };
            b.Click += h;
            return b;
        }

        private static void StyleGrid(DataGridView g)
        {
            g.Dock = DockStyle.Fill; g.ReadOnly = true; g.AllowUserToAddRows = false; g.AllowUserToDeleteRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect; g.RowHeadersVisible = false;
            g.BackgroundColor = SystemColors.Window; g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        }

        private TabPage BuildServersTab()
        {
            TabPage p = new TabPage("1. Environment");
            FlowLayoutPanel bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(4) };
            bar.Controls.Add(Btn("Discover from AD", 130, delegate { DiscoverServers(); }));
            bar.Controls.Add(new Label { Text = "or add manually:", AutoSize = true, Margin = new Padding(12, 8, 0, 0) });
            txtManual.Width = 200; bar.Controls.Add(txtManual);
            bar.Controls.Add(Btn("Add", 50, delegate { AddManual(); }));
            bar.Controls.Add(Btn("Network check selected", 150, delegate { NetworkCheck(); }));
            bar.Controls.Add(Btn("Select all", 70, delegate { foreach (ExchangeServerInfo s in _servers) s.Selected = true; RefreshServers(); }));

            StyleGrid(gridServers);
            gridServers.ReadOnly = false;
            gridServers.AutoGenerateColumns = false;
            gridServers.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = "Selected", HeaderText = "Use", Width = 40 });
            foreach (string c in new string[] { "Name", "Fqdn", "Roles", "Version", "InstallPath", "Reachable" })
                gridServers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = c, HeaderText = c, ReadOnly = true });
            gridServers.CurrentCellDirtyStateChanged += delegate { if (gridServers.IsCurrentCellDirty) gridServers.CommitEdit(DataGridViewDataErrorContexts.Commit); };

            txtNet.Multiline = true; txtNet.ReadOnly = true; txtNet.ScrollBars = ScrollBars.Vertical; txtNet.Dock = DockStyle.Bottom; txtNet.Height = 190;
            txtNet.Font = new Font("Consolas", 9f);
            p.Controls.Add(gridServers); p.Controls.Add(txtNet); p.Controls.Add(bar);
            return p;
        }

        private TabPage BuildLogsTab()
        {
            TabPage p = new TabPage("2. Collect logs");
            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Top, Height = 250, ColumnCount = 2, Padding = new Padding(8) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220)); t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            numHours.Minimum = 1; numHours.Maximum = 720; numHours.Value = 4;
            chkIis.Text = "Include IIS logs (W3SVC1 frontend, W3SVC2 backend)"; chkIis.Checked = true; chkIis.AutoSize = true;
            txtInstall.Text = @"C:\Program Files\Microsoft\Exchange Server\V15"; txtIis.Text = @"C:\inetpub\logs\LogFiles";
            foreach (string v in LogCollector.ProxyVDirs) lstVDirs.Items.Add(v, true);
            lstVDirs.Height = 120; lstVDirs.CheckOnClick = true; lstVDirs.MultiColumn = true; lstVDirs.ColumnWidth = 130;
            t.Controls.Add(new Label { Text = "Hours back", AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, 0, 0); t.Controls.Add(numHours, 1, 0);
            t.Controls.Add(new Label { Text = "Virtual directories (HttpProxy)", AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, 0, 1); t.Controls.Add(lstVDirs, 1, 1);
            t.Controls.Add(new Label { Text = "", AutoSize = true }, 0, 2); t.Controls.Add(chkIis, 1, 2);
            t.Controls.Add(new Label { Text = "Exchange install path (fallback)", AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, 0, 3); txtInstall.Width = 500; t.Controls.Add(txtInstall, 1, 3);
            t.Controls.Add(new Label { Text = "IIS log root", AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, 0, 4); txtIis.Width = 500; t.Controls.Add(txtIis, 1, 4);
            FlowLayoutPanel f = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(8, 4, 4, 4) };
            btnCollect.Text = "Collect && analyze selected servers"; btnCollect.Width = 230; btnCollect.Height = 28; btnCollect.Click += delegate { CollectLogs(); };
            btnCancel.Text = "Cancel"; btnCancel.Enabled = false; btnCancel.Height = 28; btnCancel.Click += delegate { if (_cts != null) _cts.Cancel(); };
            f.Controls.Add(btnCollect); f.Controls.Add(btnCancel);
            txtProblems.Multiline = true; txtProblems.ReadOnly = true; txtProblems.Dock = DockStyle.Fill; txtProblems.ScrollBars = ScrollBars.Both;
            p.Controls.Add(txtProblems); p.Controls.Add(f); p.Controls.Add(t);
            return p;
        }

        private TabPage BuildAnalysisTab()
        {
            TabPage p = new TabPage("3. Analysis");
            FlowLayoutPanel bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 66, Padding = new Padding(4) };
            cmbMode.DropDownStyle = ComboBoxStyle.DropDownList; cmbMode.Items.AddRange(new object[] { "All", "Errors", "Proxy", "Redirect" }); cmbMode.SelectedIndex = 1;
            foreach (ComboBox c in new ComboBox[] { cmbKind, cmbServer, cmbVDir }) { c.DropDownStyle = ComboBoxStyle.DropDownList; c.Width = 150; }
            cmbMode.Width = 90; txtUserFilter.Width = 130; txtSearch.Width = 160;
            AddLabeled(bar, "Show", cmbMode); AddLabeled(bar, "Error kind", cmbKind); AddLabeled(bar, "Server", cmbServer);
            AddLabeled(bar, "Virtual directory", cmbVDir); AddLabeled(bar, "User contains", txtUserFilter); AddLabeled(bar, "Text", txtSearch);
            Button apply = Btn("Apply", 60, delegate { ApplyFilter(); }); apply.Margin = new Padding(6, 16, 0, 0); bar.Controls.Add(apply);
            Button csv = Btn("Export CSV", 80, delegate { ExportLogs(false); }); csv.Margin = new Padding(6, 16, 0, 0); bar.Controls.Add(csv);
            Button html = Btn("Export HTML", 85, delegate { ExportLogs(true); }); html.Margin = new Padding(6, 16, 0, 0); bar.Controls.Add(html);
            lblCount.AutoSize = true; lblCount.Margin = new Padding(10, 21, 0, 0); bar.Controls.Add(lblCount);
            foreach (ComboBox c in new ComboBox[] { cmbMode, cmbKind, cmbServer, cmbVDir }) c.SelectionChangeCommitted += delegate { ApplyFilter(); };
            txtSearch.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) ApplyFilter(); };
            txtUserFilter.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) ApplyFilter(); };

            txtSummary.Multiline = true; txtSummary.ReadOnly = true; txtSummary.Dock = DockStyle.Right; txtSummary.Width = 380;
            txtSummary.Font = new Font("Consolas", 9f); txtSummary.ScrollBars = ScrollBars.Vertical;

            StyleGrid(gridLogs);
            gridLogs.VirtualMode = true;
            gridLogs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            foreach (string c in new string[] { "Time", "Server", "Tier", "Source", "VDir", "User", "ClientIp", "Method", "Url", "Status", "BackendStatus", "ErrorCode", "ProxyAction", "TargetServer", "Latency", "Kind" })
                gridLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = c, HeaderText = c, Width = c == "Url" || c == "User" ? 190 : 100 });
            gridLogs.CellValueNeeded += GridLogs_CellValueNeeded;
            gridLogs.CellFormatting += GridLogs_CellFormatting;
            gridLogs.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0 && e.RowIndex < _view.Count)
                    MessageBox.Show(_view[e.RowIndex].Details + "\r\n\r\nFile: " + _view[e.RowIndex].File, "Details");
            };
            Label legend = new Label { Dock = DockStyle.Bottom, Height = 22, Text = "  Legend: red = error, orange = redirect, blue = proxied to backend.  Double-click a row for details." };
            p.Controls.Add(gridLogs); p.Controls.Add(txtSummary); p.Controls.Add(legend); p.Controls.Add(bar);
            return p;
        }

        private static void AddLabeled(FlowLayoutPanel f, string label, Control c)
        {
            FlowLayoutPanel col = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
            col.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0) });
            col.Controls.Add(c);
            f.Controls.Add(col);
        }

        private TabPage BuildTestsTab()
        {
            TabPage p = new TabPage("4. Tests && configuration");
            Panel left = new Panel { Dock = DockStyle.Left, Width = 370 };
            cmbTestServer.DropDownStyle = ComboBoxStyle.DropDownList; cmbTestServer.Dock = DockStyle.Top;
            txtMailbox.Dock = DockStyle.Top;
            foreach (ExchangeTest t in _tests) lstTests.Items.Add(t, false);
            lstTests.Dock = DockStyle.Fill; lstTests.CheckOnClick = true;
            FlowLayoutPanel b = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 36 };
            b.Controls.Add(Btn("Run checked tests", 120, delegate { RunTests(); }));
            b.Controls.Add(Btn("Export CSV", 80, delegate { ExportTest(false); }));
            b.Controls.Add(Btn("Export HTML", 85, delegate { ExportTest(true); }));

            GroupBox cfg = new GroupBox { Text = "Configure virtual directory URLs (Set-*VirtualDirectory)", Dock = DockStyle.Bottom, Height = 190 };
            cmbVType.DropDownStyle = ComboBoxStyle.DropDownList; cmbVType.Items.AddRange(TestCatalog.VDirTypes); cmbVType.SelectedIndex = 0;
            TableLayoutPanel tl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90)); tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tl.Controls.Add(new Label { Text = "Type", AutoSize = true }, 0, 0); cmbVType.Dock = DockStyle.Fill; tl.Controls.Add(cmbVType, 1, 0);
            tl.Controls.Add(new Label { Text = "Identity", AutoSize = true }, 0, 1); txtVId.Dock = DockStyle.Fill; tl.Controls.Add(txtVId, 1, 1);
            tl.Controls.Add(new Label { Text = "InternalUrl", AutoSize = true }, 0, 2); txtVInt.Dock = DockStyle.Fill; tl.Controls.Add(txtVInt, 1, 2);
            tl.Controls.Add(new Label { Text = "ExternalUrl", AutoSize = true }, 0, 3); txtVExt.Dock = DockStyle.Fill; tl.Controls.Add(txtVExt, 1, 3);
            Button apply = Btn("Apply change", 110, delegate { ApplyVDir(); });
            tl.Controls.Add(apply, 1, 4);
            cfg.Controls.Add(tl);

            left.Controls.Add(lstTests); left.Controls.Add(txtMailbox); left.Controls.Add(new Label { Text = "Mailbox (for mailbox tests - alias / SMTP):", Dock = DockStyle.Top, Height = 18 });
            left.Controls.Add(cmbTestServer); left.Controls.Add(new Label { Text = "Target Exchange server:", Dock = DockStyle.Top, Height = 18 });
            left.Controls.Add(b); left.Controls.Add(cfg);
            // ensure dock order: fill last added first
            lstTests.BringToFront();

            StyleGrid(gridTest);
            gridTest.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0 && gridTest.Columns.Contains("Identity")) txtVId.Text = Convert.ToString(gridTest.Rows[e.RowIndex].Cells["Identity"].Value);
                else if (e.RowIndex >= 0 && gridTest.Columns.Contains("Name") && gridTest.Columns.Contains("Server"))
                    txtVId.Text = gridTest.Rows[e.RowIndex].Cells["Server"].Value + "\\" + gridTest.Rows[e.RowIndex].Cells["Name"].Value;
            };
            txtTestMsg.Multiline = true; txtTestMsg.ReadOnly = true; txtTestMsg.Dock = DockStyle.Bottom; txtTestMsg.Height = 120; txtTestMsg.ScrollBars = ScrollBars.Vertical;
            p.Controls.Add(gridTest); p.Controls.Add(txtTestMsg); p.Controls.Add(left);
            return p;
        }

        private TabPage BuildAppLogTab()
        {
            TabPage p = new TabPage("Application log");
            txtAppLog.Multiline = true; txtAppLog.ReadOnly = true; txtAppLog.Dock = DockStyle.Fill; txtAppLog.ScrollBars = ScrollBars.Both;
            txtAppLog.Font = new Font("Consolas", 9f); txtAppLog.WordWrap = false;
            FlowLayoutPanel b = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36 };
            b.Controls.Add(Btn("Open log folder", 110, delegate {
                try { Directory.CreateDirectory(Log.LogFolder); System.Diagnostics.Process.Start("explorer.exe", Log.LogFolder); } catch { }
            }));
            b.Controls.Add(Btn("Open exports folder", 130, delegate {
                try { Directory.CreateDirectory(Log.ExportFolder); System.Diagnostics.Process.Start("explorer.exe", Log.ExportFolder); } catch { }
            }));
            b.Controls.Add(Btn("Open app folder", 110, delegate {
                try { Directory.CreateDirectory(Log.Folder); System.Diagnostics.Process.Start("explorer.exe", Log.Folder); } catch { }
            }));
            p.Controls.Add(txtAppLog); p.Controls.Add(b);
            return p;
        }

        // ---------------------------------------------------------------- helpers
        private void OnLog(string line)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke((Action)delegate { txtAppLog.AppendText(line + Environment.NewLine); }); } catch { }
        }

        private NetworkCredential Cred()
        {
            if (string.IsNullOrWhiteSpace(txtUser.Text)) return null;
            return new NetworkCredential(txtUser.Text.Trim(), txtPass.Text, txtDomain.Text.Trim());
        }

        private void SetBusy(bool busy, string msg)
        {
            progress.Visible = busy; status.Text = msg;
            UseWaitCursor = busy;
        }

        /// <summary>Runs work on a background thread with unified exception handling.</summary>
        private void RunAsync(string busyMsg, Action work, Action done)
        {
            SetBusy(true, busyMsg);
            Task.Factory.StartNew(work).ContinueWith(t =>
            {
                BeginInvoke((Action)delegate
                {
                    SetBusy(false, "Ready");
                    if (t.IsFaulted)
                    {
                        Exception ex = t.Exception.GetBaseException();
                        Log.Error(busyMsg + " failed", ex);
                        MessageBox.Show(NetworkDiag.Explain(ex), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else if (done != null)
                    {
                        try { done(); } catch (Exception ex) { Log.Error("UI update failed", ex); MessageBox.Show(ex.Message, "Error"); }
                    }
                });
            });
        }

        private List<ExchangeServerInfo> Selected()
        {
            return _servers.Where(s => s.Selected).ToList();
        }

        private void RefreshServers()
        {
            gridServers.DataSource = null;
            gridServers.DataSource = new BindingList<ExchangeServerInfo>(_servers);
            cmbTestServer.Items.Clear();
            cmbAutoServer.Items.Clear();
            cmbTraceFrontend.Items.Clear();
            foreach (ExchangeServerInfo s in _servers)
            {
                cmbTestServer.Items.Add(s);
                cmbAutoServer.Items.Add(s.Fqdn);
                cmbTraceFrontend.Items.Add(s.Fqdn);
            }
            if (cmbTestServer.Items.Count > 0) cmbTestServer.SelectedIndex = 0;
            if (cmbAutoServer.Items.Count > 0 && cmbAutoServer.SelectedIndex < 0) cmbAutoServer.SelectedIndex = 0;
            if (cmbTraceFrontend.Items.Count > 0 && cmbTraceFrontend.SelectedIndex < 0) cmbTraceFrontend.SelectedIndex = 0;
        }

        // ---------------------------------------------------------------- environment
        private void DiscoverServers()
        {
            List<ExchangeServerInfo> found = null;
            NetworkCredential c = Cred();
            RunAsync("Discovering Exchange servers in Active Directory...", delegate
            {
                found = new AdService(c).DiscoverExchangeServers();
            }, delegate
            {
                _servers = found; foreach (ExchangeServerInfo s in _servers) s.Selected = true;
                RefreshServers();
                if (_servers.Count == 0) MessageBox.Show("No Exchange servers found in AD. Add servers manually.", "Discovery");
                status.Text = "Found " + _servers.Count + " server(s)";
            });
        }

        private void AddManual()
        {
            string h = txtManual.Text.Trim();
            if (h.Length == 0) return;
            if (Uri.CheckHostName(h) == UriHostNameType.Unknown) { MessageBox.Show("Invalid host name."); return; }
            _servers.Add(new ExchangeServerInfo { Name = h.Split('.')[0], Fqdn = h, Roles = "Manual", Selected = true });
            txtManual.Clear(); RefreshServers();
        }

        private void NetworkCheck()
        {
            List<ExchangeServerInfo> sel = Selected();
            if (sel.Count == 0) { MessageBox.Show("Select at least one server."); return; }
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            RunAsync("Running network diagnostics...", delegate
            {
                Parallel.ForEach(sel, s =>
                {
                    List<NetResult> r = NetworkDiag.Diagnose(s.Fqdn);
                    bool ok = r.All(x => x.Ok || x.Check.StartsWith("HTTP 80") || x.Check.StartsWith("WinRM"));
                    s.Reachable = ok ? "OK" : "PROBLEM";
                    lock (sb)
                    {
                        sb.AppendLine("[" + s.Fqdn + "]");
                        foreach (NetResult n in r) sb.AppendLine("  " + (n.Ok ? "OK    " : "FAIL  ") + n.Check.PadRight(22) + n.Detail);
                    }
                });
            }, delegate { txtNet.Text = sb.ToString(); RefreshServers(); });
        }

        // ---------------------------------------------------------------- logs
        private void CollectLogs()
        {
            List<ExchangeServerInfo> sel = Selected();
            if (sel.Count == 0) { MessageBox.Show("Select at least one server on the Environment tab."); return; }
            CollectOptions o = new CollectOptions { Hours = (int)numHours.Value, IncludeIis = chkIis.Checked, DefaultInstallPath = txtInstall.Text.Trim(), IisLogPath = txtIis.Text.Trim() };
            foreach (object i in lstVDirs.CheckedItems) o.VDirs.Add(i.ToString());
            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;
            btnCollect.Enabled = false; btnCancel.Enabled = true;
            List<LogEntry> all = new List<LogEntry>(); List<string> problems = new List<string>();
            int files = 0;
            RunAsync("Collecting logs...", delegate
            {
                Parallel.ForEach(sel, new ParallelOptions { CancellationToken = ct, MaxDegreeOfParallelism = 4 }, s =>
                {
                    CollectResult r = LogCollector.Collect(s, o, delegate(string m) { BeginInvoke((Action)delegate { status.Text = m; }); }, ct);
                    lock (all) { all.AddRange(r.Entries); problems.AddRange(r.Problems); files += r.Files; }
                });
            }, delegate
            {
                btnCollect.Enabled = true; btnCancel.Enabled = false;
                _all = all.OrderBy(x => x.Time).ToList();
                txtProblems.Text = "Files processed: " + files + "   Entries: " + _all.Count + Environment.NewLine +
                    (problems.Count == 0 ? "No problems." : string.Join(Environment.NewLine, problems.ToArray()));
                FillFilters(); ApplyFilter();
                tabs.SelectedIndex = 2;
            });
            // re-enable buttons also on failure/cancel
            Task.Factory.StartNew(delegate { while (!_cts.IsCancellationRequested && !btnCollect.Enabled) Thread.Sleep(300); BeginInvoke((Action)delegate { btnCollect.Enabled = true; btnCancel.Enabled = false; }); });
        }

        private void FillCombo(ComboBox c, IEnumerable<string> items)
        {
            c.Items.Clear(); c.Items.Add("");
            foreach (string s in items.Where(x => !string.IsNullOrEmpty(x)).Distinct().OrderBy(x => x)) c.Items.Add(s);
            c.SelectedIndex = 0;
        }

        private void FillFilters()
        {
            FillCombo(cmbKind, _all.Where(x => x.IsError).Select(x => x.Kind));
            FillCombo(cmbServer, _all.Select(x => x.Server));
            FillCombo(cmbVDir, _all.Select(x => x.VDir));
        }

        private void ApplyFilter()
        {
            LogFilter f = new LogFilter { Mode = cmbMode.Text, Kind = cmbKind.Text, Server = cmbServer.Text, VDir = cmbVDir.Text, User = txtUserFilter.Text.Trim(), Text = txtSearch.Text.Trim() };
            _view = f.Apply(_all).ToList();
            gridLogs.RowCount = 0;
            gridLogs.RowCount = Math.Min(_view.Count, 200000);
            lblCount.Text = _view.Count + " of " + _all.Count + " entries";
            txtSummary.Text = Analyzer.Summary(_view);
        }

        private void GridLogs_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            if (e.RowIndex >= _view.Count) return;
            LogEntry x = _view[e.RowIndex];
            switch (gridLogs.Columns[e.ColumnIndex].Name)
            {
                case "Time": e.Value = x.Time.ToString("yyyy-MM-dd HH:mm:ss"); break;
                case "Server": e.Value = x.Server; break;
                case "Tier": e.Value = x.Tier; break;
                case "Source": e.Value = x.Source; break;
                case "VDir": e.Value = x.VDir; break;
                case "User": e.Value = x.User; break;
                case "ClientIp": e.Value = x.ClientIp; break;
                case "Method": e.Value = x.Method; break;
                case "Url": e.Value = x.Url; break;
                case "Status": e.Value = x.Status; break;
                case "BackendStatus": e.Value = x.BackendStatus; break;
                case "ErrorCode": e.Value = x.ErrorCode; break;
                case "ProxyAction": e.Value = x.ProxyAction; break;
                case "TargetServer": e.Value = x.TargetServer; break;
                case "Latency": e.Value = x.Latency; break;
                case "Kind": e.Value = x.Kind; break;
            }
        }

        private void GridLogs_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _view.Count) return;
            LogEntry x = _view[e.RowIndex];
            if (x.IsError) e.CellStyle.BackColor = Color.FromArgb(253, 226, 226);
            else if (x.IsRedirect) e.CellStyle.BackColor = Color.FromArgb(255, 233, 199);
            else if (x.IsProxy) e.CellStyle.BackColor = Color.FromArgb(227, 240, 255);
        }

        private void ExportLogs(bool html)
        {
            if (_view.Count == 0) { MessageBox.Show("Nothing to export."); return; }
            try { Directory.CreateDirectory(Log.ExportFolder); } catch { }
            using (SaveFileDialog d = new SaveFileDialog
            {
                Filter = html ? "HTML files (*.html)|*.html|All files (*.*)|*.*" : "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = "ExchangeLogAnalysis_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + (html ? ".html" : ".csv"),
                InitialDirectory = Log.ExportFolder,
                RestoreDirectory = true
            })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                try
                {
                    DataTable t = Exporter.ToTable(_view);
                    if (html) Exporter.Html(d.FileName, "Exchange log analysis", t, txtSummary.Text); else Exporter.Csv(d.FileName, t);
                    Log.Info("Exported " + t.Rows.Count + " rows to " + d.FileName);
                    status.Text = "Exported to " + d.FileName;
                }
                catch (Exception ex) { Log.Error("Export failed", ex); MessageBox.Show(NetworkDiag.Explain(ex), "Export failed"); }
            }
        }

        // ---------------------------------------------------------------- tests
        private void RunTests()
        {
            ExchangeServerInfo srv = cmbTestServer.SelectedItem as ExchangeServerInfo;
            if (srv == null) { MessageBox.Show("Select a target server (discover or add servers first)."); return; }
            List<ExchangeTest> chosen = lstTests.CheckedItems.Cast<ExchangeTest>().ToList();
            if (chosen.Count == 0) { MessageBox.Show("Check at least one test."); return; }
            string mb = txtMailbox.Text.Trim();
            if (chosen.Any(c => c.NeedsMailbox) && mb.Length == 0) { MessageBox.Show("Enter a mailbox for the mailbox tests."); return; }
            NetworkCredential cred = Cred();
            DataTable combined = new DataTable("Tests");
            System.Text.StringBuilder msgs = new System.Text.StringBuilder();
            RunAsync("Running Exchange tests on " + srv.Fqdn + "...", delegate
            {
                ExchangeShell sh = new ExchangeShell(cred);
                foreach (ExchangeTest t in chosen)
                {
                    try
                    {
                        ShellResult r = sh.Run(srv.Fqdn, t.Build(srv.Fqdn, mb), t.Cmdlet);
                        foreach (string er in r.Errors) msgs.AppendLine("[" + t.Name + "] " + er);
                        Merge(combined, t, r.Table);
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Test failed " + t.Name, ex);
                        msgs.AppendLine("[" + t.Name + "] " + NetworkDiag.Explain(ex));
                        // abort remaining tests if the connection itself is broken
                        if (NetworkDiag.FindInner<System.Management.Automation.Remoting.PSRemotingTransportException>(ex) != null) break;
                    }
                }
            }, delegate
            {
                _lastTestResult = combined;
                gridTest.DataSource = combined;
                txtTestMsg.Text = msgs.Length == 0 ? "Completed without errors." : msgs.ToString();
            });
        }

        private static void Merge(DataTable dest, ExchangeTest t, DataTable src)
        {
            if (!dest.Columns.Contains("Test")) dest.Columns.Add("Test", typeof(string));
            foreach (DataColumn c in src.Columns) if (!dest.Columns.Contains(c.ColumnName)) dest.Columns.Add(c.ColumnName, typeof(string));
            foreach (DataRow r in src.Rows)
            {
                DataRow n = dest.NewRow();
                n["Test"] = t.Name;
                foreach (DataColumn c in src.Columns) n[c.ColumnName] = r[c];
                dest.Rows.Add(n);
            }
            if (src.Rows.Count == 0) { DataRow n = dest.NewRow(); n["Test"] = t.Name + " (no output)"; dest.Rows.Add(n); }
        }

        private void ApplyVDir()
        {
            ExchangeServerInfo srv = cmbTestServer.SelectedItem as ExchangeServerInfo;
            if (srv == null) { MessageBox.Show("Select a target server."); return; }
            string script;
            try { script = TestCatalog.BuildSetVDir(cmbVType.Text, txtVId.Text.Trim(), txtVInt.Text.Trim(), txtVExt.Text.Trim()); }
            catch (ArgumentException ex) { MessageBox.Show(ex.Message, "Invalid input"); return; }
            if (MessageBox.Show("Execute on " + srv.Fqdn + ":\r\n\r\n" + script, "Confirm configuration change", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;
            NetworkCredential cred = Cred();
            string msg = "";
            string cmdlet = "Set-" + cmbVType.Text + "VirtualDirectory";
            RunAsync("Applying configuration...", delegate
            {
                ShellResult r = new ExchangeShell(cred).Run(srv.Fqdn, script, cmdlet);
                msg = r.Errors.Count == 0 ? "Change applied successfully." : string.Join("\r\n", r.Errors.ToArray());
                Log.Info("Config change on " + srv.Fqdn + ": " + script + " -> " + (r.Errors.Count == 0 ? "OK" : "FAILED"));
            }, delegate { txtTestMsg.Text = msg; MessageBox.Show(msg, "Configuration"); });
        }

        private void ExportTest(bool html)
        {
            if (_lastTestResult == null || _lastTestResult.Rows.Count == 0) { MessageBox.Show("Nothing to export."); return; }
            try { Directory.CreateDirectory(Log.ExportFolder); } catch { }
            using (SaveFileDialog d = new SaveFileDialog
            {
                Filter = html ? "HTML files (*.html)|*.html|All files (*.*)|*.*" : "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = "ExchangeTests_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + (html ? ".html" : ".csv"),
                InitialDirectory = Log.ExportFolder,
                RestoreDirectory = true
            })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                try
                {
                    if (html) Exporter.Html(d.FileName, "Exchange test results", _lastTestResult, txtTestMsg.Text); else Exporter.Csv(d.FileName, _lastTestResult);
                    status.Text = "Exported to " + d.FileName;
                }
                catch (Exception ex) { Log.Error("Export failed", ex); MessageBox.Show(NetworkDiag.Explain(ex), "Export failed"); }
            }
        }

        // ---------------------------------------------------------------- autodiscover
        private TabPage BuildAutodiscoverTab()
        {
            TabPage p = new TabPage("6. Outlook Autodiscover");

            // Top Control Bar
            FlowLayoutPanel bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 68,
                Padding = new Padding(4)
            };

            txtAutoEmail.Width = 200;
            txtAutoEmail.Text = "user@domain.com";

            cmbAutoMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbAutoMode.Items.AddRange(new object[] {
                "Full Outlook Sequence (AD SCP -> DNS -> HTTPS -> Redirect -> SRV)",
                "Direct Target Server / URL"
            });
            cmbAutoMode.SelectedIndex = 0;
            cmbAutoMode.Width = 230;

            cmbAutoServer.Width = 170;
            cmbAutoServer.DropDownStyle = ComboBoxStyle.DropDown;

            cmbAutoProtocol.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbAutoProtocol.Items.AddRange(new object[] { "POX XML (Standard Outlook)", "Autodiscover v2 (JSON)" });
            cmbAutoProtocol.SelectedIndex = 0;
            cmbAutoProtocol.Width = 150;

            chkAutoBypassSsl.Text = "Bypass SSL Errors (Analyze Cert)";
            chkAutoBypassSsl.Checked = true;
            chkAutoBypassSsl.AutoSize = true;
            chkAutoBypassSsl.Margin = new Padding(4, 18, 0, 0);

            btnAutoRun.Text = "Simulate Autodiscover";
            btnAutoRun.Width = 150;
            btnAutoRun.Height = 28;
            btnAutoRun.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnAutoRun.Margin = new Padding(6, 14, 0, 0);
            btnAutoRun.Click += delegate { RunAutodiscover(); };

            btnAutoCancel.Text = "Cancel";
            btnAutoCancel.Width = 65;
            btnAutoCancel.Height = 28;
            btnAutoCancel.Enabled = false;
            btnAutoCancel.Margin = new Padding(4, 14, 0, 0);
            btnAutoCancel.Click += delegate { if (_autoCts != null) _autoCts.Cancel(); };

            btnAutoExportHtml.Text = "Export HTML";
            btnAutoExportHtml.Width = 90;
            btnAutoExportHtml.Height = 28;
            btnAutoExportHtml.Margin = new Padding(6, 14, 0, 0);
            btnAutoExportHtml.Click += delegate { ExportAutodiscover(true); };

            btnAutoExportCsv.Text = "Export CSV";
            btnAutoExportCsv.Width = 85;
            btnAutoExportCsv.Height = 28;
            btnAutoExportCsv.Margin = new Padding(4, 14, 0, 0);
            btnAutoExportCsv.Click += delegate { ExportAutodiscover(false); };

            AddLabeled(bar, "User E-mail:", txtAutoEmail);
            AddLabeled(bar, "Discovery Mode:", cmbAutoMode);
            AddLabeled(bar, "Target Server / URL:", cmbAutoServer);
            AddLabeled(bar, "Protocol:", cmbAutoProtocol);
            bar.Controls.Add(chkAutoBypassSsl);
            bar.Controls.Add(btnAutoRun);
            bar.Controls.Add(btnAutoCancel);
            bar.Controls.Add(btnAutoExportHtml);
            bar.Controls.Add(btnAutoExportCsv);

            // Summary Label Panel
            Panel summaryPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = Color.FromArgb(245, 245, 245),
                Padding = new Padding(8, 5, 8, 5)
            };
            lblAutoSummary.Text = "Enter user email and click 'Simulate Autodiscover' to trace the discovery sequence and examine network traffic.";
            lblAutoSummary.AutoSize = true;
            lblAutoSummary.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            summaryPanel.Controls.Add(lblAutoSummary);

            // Split Container
            SplitContainer split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 210
            };

            // Steps Grid
            StyleGrid(gridAutoSteps);
            gridAutoSteps.VirtualMode = false;
            gridAutoSteps.AutoGenerateColumns = false;
            gridAutoSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Step", HeaderText = "#", Width = 40, ReadOnly = true });
            gridAutoSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Stage", HeaderText = "Discovery Stage", Width = 180, ReadOnly = true });
            gridAutoSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "TargetUrl", HeaderText = "Target URL / Query", Width = 280, ReadOnly = true });
            gridAutoSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "ResolvedIps", HeaderText = "Resolved IP(s)", Width = 140, ReadOnly = true });
            gridAutoSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "HttpStatus", HeaderText = "HTTP Status", Width = 110, ReadOnly = true });
            gridAutoSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Latency", HeaderText = "Time (ms)", Width = 70, ReadOnly = true });
            gridAutoSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Result", HeaderText = "Result Summary", Width = 270, ReadOnly = true });
            gridAutoSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Backend", HeaderText = "X-CalculatedBETarget", Width = 120, ReadOnly = true });
            gridAutoSteps.Columns.Add(new DataGridViewTextBoxColumn { Name = "Frontend", HeaderText = "X-FEServer", Width = 100, ReadOnly = true });

            gridAutoSteps.SelectionChanged += delegate
            {
                if (gridAutoSteps.SelectedRows.Count > 0)
                {
                    int idx = gridAutoSteps.SelectedRows[0].Index;
                    if (idx >= 0 && idx < _autoStepsList.Count)
                    {
                        UpdateStepDetails(_autoStepsList[idx]);
                    }
                }
            };

            gridAutoSteps.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e)
            {
                if (e.RowIndex < 0 || e.RowIndex >= _autoStepsList.Count) return;
                AutodiscoverStepResult step = _autoStepsList[e.RowIndex];
                if (step.Success) e.CellStyle.BackColor = Color.FromArgb(220, 245, 220); // soft green
                else if (step.HttpStatusCode == 401 || step.HttpStatusCode == 301 || step.HttpStatusCode == 302 || step.HttpStatusCode == 307)
                    e.CellStyle.BackColor = Color.FromArgb(255, 238, 204); // soft orange
                else if (step.HttpStatusCode > 0 || !string.IsNullOrEmpty(step.ErrorDetails))
                    e.CellStyle.BackColor = Color.FromArgb(254, 226, 226); // soft red
            };

            GroupBox grpSteps = new GroupBox { Text = "Outlook Autodiscover Discovery Steps && Network Pipeline", Dock = DockStyle.Fill };
            grpSteps.Controls.Add(gridAutoSteps);
            split.Panel1.Controls.Add(grpSteps);

            // Details Tabs (Panel 2)
            tabAutoDetails.Dock = DockStyle.Fill;
            tabAutoDetails.TabPages.Add(BuildAutoTrafficTab());
            tabAutoDetails.TabPages.Add(BuildAutoConfigTab());
            tabAutoDetails.TabPages.Add(BuildAutoRawTab());
            tabAutoDetails.TabPages.Add(BuildAutoReqTab());

            split.Panel2.Controls.Add(tabAutoDetails);

            p.Controls.Add(split);
            p.Controls.Add(summaryPanel);
            p.Controls.Add(bar);
            return p;
        }

        private TabPage BuildAutoTrafficTab()
        {
            TabPage p = new TabPage("Network Traffic & HTTP Trace");

            GroupBox grpCert = new GroupBox { Text = "DNS Resolution && SSL/TLS Certificate Analysis", Dock = DockStyle.Top, Height = 120 };
            txtAutoDnsCert.Multiline = true;
            txtAutoDnsCert.ReadOnly = true;
            txtAutoDnsCert.Dock = DockStyle.Fill;
            txtAutoDnsCert.Font = new Font("Consolas", 9f);
            txtAutoDnsCert.ScrollBars = ScrollBars.Vertical;
            grpCert.Controls.Add(txtAutoDnsCert);

            SplitContainer splitHttp = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 600
            };

            GroupBox grpReq = new GroupBox { Text = "HTTP Request Sent (Outlook)", Dock = DockStyle.Fill };
            txtAutoRequest.Multiline = true;
            txtAutoRequest.ReadOnly = true;
            txtAutoRequest.Dock = DockStyle.Fill;
            txtAutoRequest.Font = new Font("Consolas", 9f);
            txtAutoRequest.ScrollBars = ScrollBars.Both;
            grpReq.Controls.Add(txtAutoRequest);
            splitHttp.Panel1.Controls.Add(grpReq);

            GroupBox grpResp = new GroupBox { Text = "HTTP Response Received (Server)", Dock = DockStyle.Fill };
            txtAutoResponse.Multiline = true;
            txtAutoResponse.ReadOnly = true;
            txtAutoResponse.Dock = DockStyle.Fill;
            txtAutoResponse.Font = new Font("Consolas", 9f);
            txtAutoResponse.ScrollBars = ScrollBars.Both;
            grpResp.Controls.Add(txtAutoResponse);
            splitHttp.Panel2.Controls.Add(grpResp);

            p.Controls.Add(splitHttp);
            p.Controls.Add(grpCert);
            return p;
        }

        private TabPage BuildAutoConfigTab()
        {
            TabPage p = new TabPage("Discovered Configuration");

            StyleGrid(gridAutoConfig);
            gridAutoConfig.AutoGenerateColumns = false;
            gridAutoConfig.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Setting", HeaderText = "Setting / Endpoint", Width = 230, ReadOnly = true });
            gridAutoConfig.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Value", HeaderText = "Discovered Value / URL", Width = 450, ReadOnly = true });
            gridAutoConfig.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Scope", HeaderText = "Scope", Width = 110, ReadOnly = true });

            GroupBox grpCfg = new GroupBox { Text = "Parsed Autodiscover Endpoints && Mailbox Settings", Dock = DockStyle.Fill };
            grpCfg.Controls.Add(gridAutoConfig);

            GroupBox grpErr = new GroupBox { Text = "Exchange Autodiscover Notices && Error Elements", Dock = DockStyle.Bottom, Height = 80 };
            txtAutoErrors.Multiline = true;
            txtAutoErrors.ReadOnly = true;
            txtAutoErrors.Dock = DockStyle.Fill;
            txtAutoErrors.Font = new Font("Consolas", 9f);
            txtAutoErrors.ScrollBars = ScrollBars.Vertical;
            grpErr.Controls.Add(txtAutoErrors);

            p.Controls.Add(grpCfg);
            p.Controls.Add(grpErr);
            return p;
        }

        private TabPage BuildAutoRawTab()
        {
            TabPage p = new TabPage("Raw Response");
            FlowLayoutPanel bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(3) };
            bar.Controls.Add(Btn("Copy Response to Clipboard", 180, delegate {
                if (!string.IsNullOrEmpty(txtAutoRaw.Text)) Clipboard.SetText(txtAutoRaw.Text);
            }));

            txtAutoRaw.Multiline = true;
            txtAutoRaw.ReadOnly = true;
            txtAutoRaw.Dock = DockStyle.Fill;
            txtAutoRaw.Font = new Font("Consolas", 9f);
            txtAutoRaw.ScrollBars = ScrollBars.Both;

            p.Controls.Add(txtAutoRaw);
            p.Controls.Add(bar);
            return p;
        }

        private TabPage BuildAutoReqTab()
        {
            TabPage p = new TabPage("Outlook XML Request");
            FlowLayoutPanel bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(3) };
            bar.Controls.Add(Btn("Copy Request to Clipboard", 180, delegate {
                if (!string.IsNullOrEmpty(txtAutoReqBody.Text)) Clipboard.SetText(txtAutoReqBody.Text);
            }));

            txtAutoReqBody.Multiline = true;
            txtAutoReqBody.ReadOnly = true;
            txtAutoReqBody.Dock = DockStyle.Fill;
            txtAutoReqBody.Font = new Font("Consolas", 9f);
            txtAutoReqBody.ScrollBars = ScrollBars.Both;

            p.Controls.Add(txtAutoReqBody);
            p.Controls.Add(bar);
            return p;
        }

        private void RunAutodiscover()
        {
            string email = txtAutoEmail.Text.Trim();
            if (string.IsNullOrEmpty(email) || email.IndexOf('@') < 0)
            {
                MessageBox.Show("Please enter a valid user email address (e.g. user@domain.com).", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _autoCts = new CancellationTokenSource();
            CancellationToken ct = _autoCts.Token;

            btnAutoRun.Enabled = false;
            btnAutoCancel.Enabled = true;
            _autoStepsList.Clear();
            gridAutoSteps.Rows.Clear();
            lblAutoSummary.Text = "Simulating Outlook Autodiscover for " + email + "...";
            lblAutoSummary.ForeColor = Color.Black;

            string mode = cmbAutoMode.SelectedIndex == 1 ? "Direct" : "Auto";
            string targetServer = cmbAutoServer.Text.Trim();
            string protocol = cmbAutoProtocol.SelectedIndex == 1 ? "JSON" : "POX";
            bool bypassSsl = chkAutoBypassSsl.Checked;
            NetworkCredential cred = Cred();

            AutodiscoverService svc = new AutodiscoverService(cred, bypassSsl);

            RunAsync("Simulating Outlook Autodiscover for " + email + "...", delegate
            {
                _lastAutodiscoverResult = svc.RunSimulation(email, mode, targetServer, protocol, delegate(AutodiscoverStepResult step)
                {
                    BeginInvoke((Action)delegate
                    {
                        _autoStepsList.Add(step);
                        int rowIdx = gridAutoSteps.Rows.Add(
                            step.StepNumber,
                            step.StageName,
                            step.TargetUrl,
                            step.ResolvedIps,
                            step.HttpStatusDescription,
                            step.TotalTimeMs,
                            step.ResultSummary,
                            step.CalculatedBETarget,
                            step.FrontendServer
                        );
                        gridAutoSteps.ClearSelection();
                        gridAutoSteps.Rows[rowIdx].Selected = true;
                        UpdateStepDetails(step);
                        status.Text = "Autodiscover Step " + step.StepNumber + ": " + step.StageName + " -> " + step.ResultSummary;
                    });
                }, ct);
            }, delegate
            {
                btnAutoRun.Enabled = true;
                btnAutoCancel.Enabled = false;

                if (_lastAutodiscoverResult != null)
                {
                    lblAutoSummary.Text = _lastAutodiscoverResult.OverallSummary;
                    lblAutoSummary.ForeColor = _lastAutodiscoverResult.Succeeded ? Color.DarkGreen : Color.DarkRed;
                    UpdateConfigView(_lastAutodiscoverResult.ParsedResponse);

                    if (_lastAutodiscoverResult.SuccessfulStep != null)
                    {
                        int idx = _autoStepsList.IndexOf(_lastAutodiscoverResult.SuccessfulStep);
                        if (idx >= 0 && idx < gridAutoSteps.Rows.Count)
                        {
                            gridAutoSteps.ClearSelection();
                            gridAutoSteps.Rows[idx].Selected = true;
                            UpdateStepDetails(_lastAutodiscoverResult.SuccessfulStep);
                        }
                    }
                }
            });
        }

        private void UpdateStepDetails(AutodiscoverStepResult step)
        {
            if (step == null) return;

            // DNS & Certificate
            StringBuilder sbCert = new StringBuilder();
            sbCert.AppendLine("Host: " + step.Host + "   |   Resolved IP(s): " + step.ResolvedIps + " (DNS time: " + step.DnsTimeMs + " ms)   |   Total Latency: " + step.TotalTimeMs + " ms");
            if (step.SslCert != null)
            {
                sbCert.AppendLine("TLS/SSL Certificate: " + (step.SslCert.IsValid ? "[TRUSTED]" : "[VALIDATION ISSUE: " + step.SslCert.ValidationErrors + "]") +
                    " Subject: " + step.SslCert.Subject + " | Issuer: " + step.SslCert.Issuer + " | Valid: " + step.SslCert.ValidFrom.ToString("yyyy-MM-dd") + " to " + step.SslCert.ValidTo.ToString("yyyy-MM-dd"));
                if (step.SslCert.SubjectAlternativeNames.Count > 0)
                {
                    sbCert.AppendLine("Subject Alternative Names (SANs): " + string.Join(", ", step.SslCert.SubjectAlternativeNames.ToArray()));
                }
            }
            else
            {
                sbCert.AppendLine("TLS/SSL Certificate: N/A (Plain HTTP or connection not established)");
            }
            txtAutoDnsCert.Text = sbCert.ToString();

            // Request
            StringBuilder sbReq = new StringBuilder();
            sbReq.AppendLine(step.RequestMethod + " " + step.TargetUrl + " HTTP/1.1");
            foreach (var kvp in step.RequestHeaders)
            {
                sbReq.AppendLine(kvp.Key + ": " + kvp.Value);
            }
            if (!string.IsNullOrEmpty(step.RequestBody))
            {
                sbReq.AppendLine();
                sbReq.AppendLine(step.RequestBody);
            }
            txtAutoRequest.Text = sbReq.ToString();

            // Response
            StringBuilder sbResp = new StringBuilder();
            sbResp.AppendLine("HTTP/1.1 " + step.HttpStatusDescription);
            if (!string.IsNullOrEmpty(step.CalculatedBETarget)) sbResp.AppendLine("X-CalculatedBETarget (Backend): " + step.CalculatedBETarget);
            if (!string.IsNullOrEmpty(step.FrontendServer)) sbResp.AppendLine("X-FEServer (Frontend CAS): " + step.FrontendServer);
            if (!string.IsNullOrEmpty(step.BackendServer)) sbResp.AppendLine("X-BEServer: " + step.BackendServer);
            if (!string.IsNullOrEmpty(step.RequestId)) sbResp.AppendLine("request-id: " + step.RequestId);
            foreach (var kvp in step.ResponseHeaders)
            {
                sbResp.AppendLine(kvp.Key + ": " + kvp.Value);
            }
            if (!string.IsNullOrEmpty(step.ResponseBody))
            {
                sbResp.AppendLine();
                sbResp.AppendLine(step.ResponseBody);
            }
            txtAutoResponse.Text = sbResp.ToString();

            txtAutoRaw.Text = step.ResponseBody ?? "";
            txtAutoReqBody.Text = step.RequestBody ?? "";
        }

        private void UpdateConfigView(AutodiscoverParsedResponse parsed)
        {
            DataTable t = new DataTable("DiscoveredSettings");
            t.Columns.Add("Setting", typeof(string));
            t.Columns.Add("Value", typeof(string));
            t.Columns.Add("Scope", typeof(string));

            if (parsed != null)
            {
                if (!string.IsNullOrEmpty(parsed.UserDisplayName)) t.Rows.Add("User Display Name", parsed.UserDisplayName, "User");
                if (!string.IsNullOrEmpty(parsed.UserEmail)) t.Rows.Add("Primary SMTP Address", parsed.UserEmail, "User");
                if (!string.IsNullOrEmpty(parsed.UserLegacyDN)) t.Rows.Add("Legacy DN", parsed.UserLegacyDN, "User");
                if (!string.IsNullOrEmpty(parsed.AutoDiscoverSMTPAddress)) t.Rows.Add("AutoDiscover SMTP", parsed.AutoDiscoverSMTPAddress, "User");
                if (!string.IsNullOrEmpty(parsed.MailboxServer)) t.Rows.Add("Mailbox Server", parsed.MailboxServer, "Mailbox");
                if (!string.IsNullOrEmpty(parsed.MailboxDatabase)) t.Rows.Add("Mailbox Database", parsed.MailboxDatabase, "Mailbox");
                if (!string.IsNullOrEmpty(parsed.RedirectTarget)) t.Rows.Add("Redirect Target (" + parsed.Action + ")", parsed.RedirectTarget, "Action");

                foreach (var kvp in parsed.InternalUrls) t.Rows.Add(kvp.Key, kvp.Value, "Internal");
                foreach (var kvp in parsed.ExternalUrls) t.Rows.Add(kvp.Key, kvp.Value, "External");
                foreach (var kvp in parsed.ProtocolSettings) t.Rows.Add(kvp.Key, kvp.Value, "Protocol");

                txtAutoErrors.Text = parsed.Errors.Count == 0 ? "No Exchange Autodiscover errors reported." : string.Join(Environment.NewLine, parsed.Errors.ToArray());
            }
            else
            {
                txtAutoErrors.Text = "No response parsed.";
            }

            gridAutoConfig.DataSource = t;
        }

        private void ExportAutodiscover(bool html)
        {
            if (_lastAutodiscoverResult == null || _autoStepsList.Count == 0)
            {
                MessageBox.Show("Please run an Autodiscover simulation first.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try { Directory.CreateDirectory(Log.ExportFolder); } catch { }
            string safeEmail = (_lastAutodiscoverResult.EmailAddress ?? "autodiscover").Replace("@", "_at_").Replace(".", "_");
            using (SaveFileDialog d = new SaveFileDialog
            {
                Filter = html ? "HTML files (*.html)|*.html|All files (*.*)|*.*" : "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = "Autodiscover_" + safeEmail + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + (html ? ".html" : ".csv"),
                InitialDirectory = Log.ExportFolder,
                RestoreDirectory = true
            })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                try
                {
                    if (html)
                        Exporter.AutodiscoverHtml(d.FileName, _lastAutodiscoverResult);
                    else
                        Exporter.AutodiscoverCsv(d.FileName, _lastAutodiscoverResult);

                    Log.Info("Exported Autodiscover report to " + d.FileName);
                    status.Text = "Exported to " + d.FileName;
                    MessageBox.Show("Autodiscover report successfully exported to:\r\n\r\n" + d.FileName, "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    Log.Error("Export failed", ex);
                    MessageBox.Show(NetworkDiag.Explain(ex), "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // ---------------------------------------------------------------- user connection tracer (frontend -> backend)
        private TabPage BuildUserTracerTab()
        {
            TabPage p = new TabPage("5. User Tracer (FE -> BE)");

            // Top Control Bar
            FlowLayoutPanel bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 72,
                Padding = new Padding(4)
            };

            txtTraceUser.Width = 200;
            txtTraceUser.Text = "user@domain.com";

            cmbTraceService.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTraceService.DisplayMember = "Name";
            cmbTraceService.ValueMember = "Key";
            foreach (ServiceDefinition svc in ServiceDefinition.GetAll())
                cmbTraceService.Items.Add(svc);
            cmbTraceService.SelectedIndex = 0;
            cmbTraceService.Width = 230;

            cmbTraceFrontend.Width = 190;
            cmbTraceFrontend.DropDownStyle = ComboBoxStyle.DropDown;

            txtTraceBackend.Width = 150;
            txtTraceBackend.Text = "";

            chkTraceBypassSsl.Text = "Bypass SSL Errors";
            chkTraceBypassSsl.Checked = true;
            chkTraceBypassSsl.AutoSize = true;
            chkTraceBypassSsl.Margin = new Padding(4, 18, 0, 0);

            btnTraceLive.Text = "Trace Live Connection";
            btnTraceLive.Width = 160;
            btnTraceLive.Height = 28;
            btnTraceLive.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnTraceLive.Margin = new Padding(6, 14, 0, 0);
            btnTraceLive.Click += delegate { StartLiveUserTrace(); };

            btnTraceLogs.Text = "Trace from Logs";
            btnTraceLogs.Width = 120;
            btnTraceLogs.Height = 28;
            btnTraceLogs.Margin = new Padding(4, 14, 0, 0);
            btnTraceLogs.Click += delegate { StartLogUserTrace(); };

            btnTraceCancel.Text = "Cancel";
            btnTraceCancel.Width = 65;
            btnTraceCancel.Height = 28;
            btnTraceCancel.Enabled = false;
            btnTraceCancel.Margin = new Padding(4, 14, 0, 0);
            btnTraceCancel.Click += delegate { if (_traceCts != null) _traceCts.Cancel(); };

            btnTraceExportHtml.Text = "Export HTML";
            btnTraceExportHtml.Width = 90;
            btnTraceExportHtml.Height = 28;
            btnTraceExportHtml.Margin = new Padding(6, 14, 0, 0);
            btnTraceExportHtml.Click += delegate { ExportUserTrace(true); };

            btnTraceExportCsv.Text = "Export CSV";
            btnTraceExportCsv.Width = 85;
            btnTraceExportCsv.Height = 28;
            btnTraceExportCsv.Margin = new Padding(4, 14, 0, 0);
            btnTraceExportCsv.Click += delegate { ExportUserTrace(false); };

            AddLabeled(bar, "User Identity / E-mail:", txtTraceUser);
            AddLabeled(bar, "Target Service:", cmbTraceService);
            AddLabeled(bar, "Frontend CAS Server:", cmbTraceFrontend);
            AddLabeled(bar, "Backend Override (optional):", txtTraceBackend);
            bar.Controls.Add(chkTraceBypassSsl);
            bar.Controls.Add(btnTraceLive);
            bar.Controls.Add(btnTraceLogs);
            bar.Controls.Add(btnTraceCancel);
            bar.Controls.Add(btnTraceExportHtml);
            bar.Controls.Add(btnTraceExportCsv);

            // Large Verdict Banner Card
            pnlTraceVerdict.Dock = DockStyle.Top;
            pnlTraceVerdict.Height = 44;
            pnlTraceVerdict.BackColor = Color.FromArgb(240, 244, 248);
            pnlTraceVerdict.Padding = new Padding(10, 5, 10, 5);

            lblTraceVerdict.Text = "Ready to trace user connection. Select service and CAS server, then click 'Trace Live Connection' or 'Trace from Logs'.";
            lblTraceVerdict.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblTraceVerdict.ForeColor = Color.FromArgb(0, 70, 140);
            lblTraceVerdict.Dock = DockStyle.Top;
            lblTraceVerdict.Height = 20;

            lblTraceSub.Text = "Tracing will probe Frontend CAS (port 443), inspect AD mailbox routing (X-CalculatedBETarget), probe Backend (port 444), and pinpoint errors.";
            lblTraceSub.Font = new Font("Segoe UI", 8.5f);
            lblTraceSub.ForeColor = Color.DimGray;
            lblTraceSub.Dock = DockStyle.Bottom;
            lblTraceSub.Height = 16;

            pnlTraceVerdict.Controls.Add(lblTraceVerdict);
            pnlTraceVerdict.Controls.Add(lblTraceSub);

            // Main Split Container
            SplitContainer split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 210
            };

            // Steps Grid
            StyleGrid(gridTraceHops);
            gridTraceHops.VirtualMode = false;
            gridTraceHops.AutoGenerateColumns = false;
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "Hop", HeaderText = "#", Width = 40, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "Tier", HeaderText = "Tier", Width = 150, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "Stage", HeaderText = "Stage / Hop Description", Width = 280, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "TargetServer", HeaderText = "Target Server", Width = 150, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "Port", HeaderText = "Port", Width = 55, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "LocalEndpoint", HeaderText = "Client Socket", Width = 130, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "RemoteEndpoint", HeaderText = "Server Socket", Width = 130, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "HttpStatus", HeaderText = "HTTP Status", Width = 110, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "Latency", HeaderText = "Time (ms)", Width = 70, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "ExchangeBackend", HeaderText = "Backend Target", Width = 140, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "Result", HeaderText = "Hop Result", Width = 200, ReadOnly = true });
            gridTraceHops.Columns.Add(new DataGridViewTextBoxColumn { Name = "Reason", HeaderText = "Reason Behind Error", Width = 350, ReadOnly = true });

            gridTraceHops.SelectionChanged += delegate
            {
                if (gridTraceHops.SelectedRows.Count > 0)
                {
                    int idx = gridTraceHops.SelectedRows[0].Index;
                    if (idx >= 0 && idx < _traceHopsList.Count)
                    {
                        DisplayHopDetails(_traceHopsList[idx]);
                    }
                }
            };

            gridTraceHops.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e)
            {
                if (e.RowIndex < 0 || e.RowIndex >= _traceHopsList.Count) return;
                TraceHop h = _traceHopsList[e.RowIndex];
                if (h.HasError) e.CellStyle.BackColor = Color.FromArgb(254, 226, 226); // red
                else if (h.HttpStatusCode == 401 || h.HttpStatusCode == 301 || h.HttpStatusCode == 302) e.CellStyle.BackColor = Color.FromArgb(255, 238, 204); // orange
                else if (h.Success) e.CellStyle.BackColor = Color.FromArgb(220, 245, 220); // green
            };

            split.Panel1.Controls.Add(gridTraceHops);

            // Setup Details Tabs
            tabTraceDetails.Dock = DockStyle.Fill;

            // Tab 1: Diagnosis & Remediation
            TabPage tabDiag = new TabPage("Diagnosis & Reason Behind Error");
            txtTraceDiagnosis.Multiline = true; txtTraceDiagnosis.ReadOnly = true; txtTraceDiagnosis.Dock = DockStyle.Fill;
            txtTraceDiagnosis.Font = new Font("Consolas", 9.5f); txtTraceDiagnosis.ScrollBars = ScrollBars.Both;
            tabDiag.Controls.Add(txtTraceDiagnosis);
            tabTraceDetails.TabPages.Add(tabDiag);

            // Tab 2: Frontend CAS Hop (443)
            TabPage tabFe = new TabPage("Frontend CAS Hop (Port 443)");
            txtTraceFeReqResp.Multiline = true; txtTraceFeReqResp.ReadOnly = true; txtTraceFeReqResp.Dock = DockStyle.Fill;
            txtTraceFeReqResp.Font = new Font("Consolas", 9f); txtTraceFeReqResp.ScrollBars = ScrollBars.Both;
            tabFe.Controls.Add(txtTraceFeReqResp);
            tabTraceDetails.TabPages.Add(tabFe);

            // Tab 3: Backend Mailbox Hop (444)
            TabPage tabBe = new TabPage("Backend Mailbox Hop (Port 444)");
            txtTraceBeReqResp.Multiline = true; txtTraceBeReqResp.ReadOnly = true; txtTraceBeReqResp.Dock = DockStyle.Fill;
            txtTraceBeReqResp.Font = new Font("Consolas", 9f); txtTraceBeReqResp.ScrollBars = ScrollBars.Both;
            tabBe.Controls.Add(txtTraceBeReqResp);
            tabTraceDetails.TabPages.Add(tabBe);

            // Tab 4: Network Sockets & TLS Certificates
            TabPage tabSock = new TabPage("Network Sockets & TLS Certificates");
            txtTraceSocketsCerts.Multiline = true; txtTraceSocketsCerts.ReadOnly = true; txtTraceSocketsCerts.Dock = DockStyle.Fill;
            txtTraceSocketsCerts.Font = new Font("Consolas", 9.5f); txtTraceSocketsCerts.ScrollBars = ScrollBars.Both;
            tabSock.Controls.Add(txtTraceSocketsCerts);
            tabTraceDetails.TabPages.Add(tabSock);

            // Tab 5: Correlated Log Records
            TabPage tabLogs = new TabPage("Correlated Log Records (HttpProxy + IIS)");
            StyleGrid(gridTraceCorrelatedLogs);
            gridTraceCorrelatedLogs.AutoGenerateColumns = false;
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "Time", HeaderText = "Time (UTC)", Width = 130, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "Server", HeaderText = "Server", Width = 110, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "Tier", HeaderText = "Tier", Width = 90, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "Source", HeaderText = "Source", Width = 90, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "VDir", HeaderText = "VDir", Width = 90, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "User", HeaderText = "User", Width = 140, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Status", Width = 65, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "BEStatus", HeaderText = "BE Status", Width = 75, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "ErrorCode", HeaderText = "Error Code", Width = 140, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "TargetBE", HeaderText = "Target Backend", Width = 130, ReadOnly = true });
            gridTraceCorrelatedLogs.Columns.Add(new DataGridViewTextBoxColumn { Name = "Latency", HeaderText = "Latency", Width = 70, ReadOnly = true });
            tabLogs.Controls.Add(gridTraceCorrelatedLogs);
            tabTraceDetails.TabPages.Add(tabLogs);

            split.Panel2.Controls.Add(tabTraceDetails);

            p.Controls.Add(split);
            p.Controls.Add(pnlTraceVerdict);
            p.Controls.Add(bar);

            return p;
        }

        private void StartLiveUserTrace()
        {
            string user = txtTraceUser.Text.Trim();
            if (string.IsNullOrEmpty(user))
            {
                MessageBox.Show("Please enter a user identity or email address.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ServiceDefinition svc = cmbTraceService.SelectedItem as ServiceDefinition;
            if (svc == null)
            {
                MessageBox.Show("Please select a service.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string feHost = cmbTraceFrontend.Text.Trim();
            if (string.IsNullOrEmpty(feHost))
            {
                MessageBox.Show("Please select or enter a Frontend CAS server.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string beOverride = txtTraceBackend.Text.Trim();

            _traceCts = new CancellationTokenSource();
            CancellationToken ct = _traceCts.Token;

            btnTraceLive.Enabled = false;
            btnTraceLogs.Enabled = false;
            btnTraceCancel.Enabled = true;

            _traceHopsList.Clear();
            gridTraceHops.Rows.Clear();
            gridTraceCorrelatedLogs.Rows.Clear();
            txtTraceDiagnosis.Clear();
            txtTraceFeReqResp.Clear();
            txtTraceBeReqResp.Clear();
            txtTraceSocketsCerts.Clear();

            pnlTraceVerdict.BackColor = Color.FromArgb(240, 244, 248);
            lblTraceVerdict.ForeColor = Color.FromArgb(0, 70, 140);
            lblTraceVerdict.Text = "Tracing user connection for '" + user + "' to " + svc.Name + " on " + feHost + "...";
            lblTraceSub.Text = "Probing Frontend (port 443), evaluating routing headers, and probing Backend (port 444)...";

            NetworkCredential cred = Cred();
            bool bypassSsl = chkTraceBypassSsl.Checked;

            UserConnectionTracerEngine engine = new UserConnectionTracerEngine(cred, bypassSsl);

            Task.Factory.StartNew(delegate
            {
                _lastUserTraceResult = engine.TraceLiveUserConnection(user, svc, feHost, beOverride, delegate(TraceHop hop)
                {
                    BeginInvoke((Action)delegate
                    {
                        _traceHopsList.Add(hop);
                        int rIdx = gridTraceHops.Rows.Add(
                            hop.HopNumber,
                            hop.Tier,
                            hop.StageName,
                            hop.TargetServer,
                            hop.TargetPort,
                            hop.LocalEndpoint,
                            hop.RemoteEndpoint,
                            hop.HttpStatusDescription,
                            hop.TotalLatencyMs,
                            hop.ExchangeBackend ?? "-",
                            hop.ErrorSummary,
                            hop.HighlightedReason
                        );
                        gridTraceHops.ClearSelection();
                        gridTraceHops.Rows[rIdx].Selected = true;
                        DisplayHopDetails(hop);
                    });
                }, ct);
            }).ContinueWith(t =>
            {
                BeginInvoke((Action)delegate
                {
                    btnTraceLive.Enabled = true;
                    btnTraceLogs.Enabled = true;
                    btnTraceCancel.Enabled = false;

                    if (t.IsFaulted)
                    {
                        Exception ex = t.Exception.GetBaseException();
                        lblTraceVerdict.Text = "TRACE ERROR: " + ex.Message;
                        lblTraceVerdict.ForeColor = Color.DarkRed;
                        pnlTraceVerdict.BackColor = Color.FromArgb(254, 226, 226);
                        MessageBox.Show(ex.Message, "Trace Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else if (_lastUserTraceResult != null)
                    {
                        DisplayTraceResult(_lastUserTraceResult);
                    }
                });
            });
        }

        private void StartLogUserTrace()
        {
            string user = txtTraceUser.Text.Trim();
            if (string.IsNullOrEmpty(user))
            {
                MessageBox.Show("Please enter a user identity, email, or request ID to search in logs.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_all == null || _all.Count == 0)
            {
                MessageBox.Show("No logs are currently loaded in memory. Please collect logs in '2. Collect logs' first.", "No Logs", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _traceHopsList.Clear();
            gridTraceHops.Rows.Clear();
            gridTraceCorrelatedLogs.Rows.Clear();
            txtTraceDiagnosis.Clear();

            UserConnectionTracerEngine engine = new UserConnectionTracerEngine(Cred(), true);
            _lastUserTraceResult = engine.TraceFromCollectedLogs(user, _all);

            foreach (TraceHop hop in _lastUserTraceResult.Hops)
            {
                _traceHopsList.Add(hop);
                gridTraceHops.Rows.Add(
                    hop.HopNumber,
                    hop.Tier,
                    hop.StageName,
                    hop.TargetServer,
                    hop.TargetPort,
                    hop.LocalEndpoint,
                    hop.RemoteEndpoint,
                    hop.HttpStatusDescription,
                    hop.TotalLatencyMs,
                    hop.ExchangeBackend ?? "-",
                    hop.ErrorSummary,
                    hop.HighlightedReason
                );
            }

            foreach (LogEntry le in _lastUserTraceResult.CorrelatedLogEntries)
            {
                gridTraceCorrelatedLogs.Rows.Add(
                    le.Time.ToString("yyyy-MM-dd HH:mm:ss"),
                    le.Server,
                    le.Tier,
                    le.Source,
                    le.VDir,
                    le.User,
                    le.Status,
                    le.BackendStatus > 0 ? le.BackendStatus.ToString() : "-",
                    le.ErrorCode,
                    le.TargetServer ?? "-",
                    le.Latency
                );
            }

            DisplayTraceResult(_lastUserTraceResult);
        }

        private void DisplayTraceResult(UserTraceResult res)
        {
            if (res == null) return;

            lblTraceVerdict.Text = res.HighlightVerdict;
            if (res.OverallSuccess)
            {
                pnlTraceVerdict.BackColor = Color.FromArgb(220, 245, 220);
                lblTraceVerdict.ForeColor = Color.FromArgb(16, 124, 65);
                lblTraceSub.Text = "Connection verified from Frontend (" + (res.TargetFrontend ?? "-") + ") to Backend (" + (res.TargetBackend ?? "-") + "). No errors detected.";
            }
            else
            {
                pnlTraceVerdict.BackColor = Color.FromArgb(254, 226, 226);
                lblTraceVerdict.ForeColor = Color.FromArgb(216, 59, 1);
                lblTraceSub.Text = "Failure Tier: " + res.FailureTier + " | Check detailed diagnosis below for root cause and remediation.";
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("================================================================================");
            sb.AppendLine(" USER CONNECTION TRACE VERDICT: " + (res.OverallSuccess ? "SUCCESS" : "ERROR DETECTED"));
            sb.AppendLine("================================================================================");
            sb.AppendLine("Target User      : " + res.UserIdentity);
            sb.AppendLine("Service          : " + (res.Service != null ? res.Service.Name : "-"));
            sb.AppendLine("Frontend CAS     : " + (res.TargetFrontend ?? "-"));
            sb.AppendLine("Backend Mailbox  : " + (res.TargetBackend ?? "-"));
            sb.AppendLine("Correlation ID   : " + (res.CorrelationRequestId ?? "-"));
            sb.AppendLine("Timestamp        : " + res.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();
            sb.AppendLine("--- VERDICT ---");
            sb.AppendLine(res.HighlightVerdict);
            sb.AppendLine();

            if (!string.IsNullOrEmpty(res.ReasonBehindError))
            {
                sb.AppendLine("--- REASON BEHIND ERROR (ROOT CAUSE ANALYSIS) ---");
                sb.AppendLine(res.ReasonBehindError);
                sb.AppendLine();
            }

            if (!string.IsNullOrEmpty(res.RecommendedAction))
            {
                sb.AppendLine("--- RECOMMENDED REMEDIATION ACTION & COMMANDS ---");
                sb.AppendLine(res.RecommendedAction);
                sb.AppendLine();
            }

            sb.AppendLine("--- END-TO-END CALL FLOW SUMMARY ---");
            foreach (TraceHop h in res.Hops)
            {
                sb.AppendLine("[" + h.HopNumber + "] " + h.Tier + " (" + h.TargetServer + ":" + h.TargetPort + ") -> " +
                    h.HttpStatusDescription + " (" + h.TotalLatencyMs + "ms) - " + h.ErrorSummary);
            }

            txtTraceDiagnosis.Text = sb.ToString();

            if (_traceHopsList.Count > 0)
            {
                gridTraceHops.ClearSelection();
                gridTraceHops.Rows[0].Selected = true;
                DisplayHopDetails(_traceHopsList[0]);
            }
        }

        private void DisplayHopDetails(TraceHop hop)
        {
            if (hop == null) return;

            StringBuilder sbSock = new StringBuilder();
            sbSock.AppendLine("=== HOP " + hop.HopNumber + ": " + hop.StageName + " ===");
            sbSock.AppendLine("Target Server:Port : " + hop.TargetServer + ":" + hop.TargetPort);
            sbSock.AppendLine("Target Endpoint    : " + hop.TargetUrl);
            sbSock.AppendLine("Client Socket      : " + hop.LocalEndpoint);
            sbSock.AppendLine("Server Socket      : " + hop.RemoteEndpoint);
            sbSock.AppendLine("DNS Resolution Time: " + hop.DnsLatencyMs + "ms");
            sbSock.AppendLine("TCP Handshake Time : " + hop.TcpHandshakeMs + "ms");
            sbSock.AppendLine("Total Request Time : " + hop.TotalLatencyMs + "ms");
            sbSock.AppendLine("HTTP Status        : " + hop.HttpStatusDescription);
            sbSock.AppendLine();
            sbSock.AppendLine("--- SSL / TLS CERTIFICATE INSPECTION ---");
            if (hop.SslCertificate != null) sbSock.AppendLine(hop.SslCertificate.ToString());
            else sbSock.AppendLine("No SSL Certificate captured (plain HTTP or connection not established).");
            txtTraceSocketsCerts.Text = sbSock.ToString();

            StringBuilder sbReqResp = new StringBuilder();
            sbReqResp.AppendLine("=== " + hop.Method + " " + hop.TargetUrl + " ===");
            sbReqResp.AppendLine("--- REQUEST HEADERS ---");
            foreach (var kvp in hop.RequestHeaders) sbReqResp.AppendLine(kvp.Key + ": " + kvp.Value);
            if (!string.IsNullOrEmpty(hop.RequestBody))
            {
                sbReqResp.AppendLine("\r\n--- REQUEST BODY ---");
                sbReqResp.AppendLine(hop.RequestBody);
            }
            sbReqResp.AppendLine("\r\n--- RESPONSE (" + hop.HttpStatusDescription + ") ---");
            if (!string.IsNullOrEmpty(hop.ExchangeBackend)) sbReqResp.AppendLine("X-CalculatedBETarget: " + hop.ExchangeBackend);
            if (!string.IsNullOrEmpty(hop.ExchangeFrontend)) sbReqResp.AppendLine("X-FEServer: " + hop.ExchangeFrontend);
            if (!string.IsNullOrEmpty(hop.RequestId)) sbReqResp.AppendLine("request-id: " + hop.RequestId);
            if (!string.IsNullOrEmpty(hop.BackendHttpStatus)) sbReqResp.AppendLine("X-BackEndHttpStatus: " + hop.BackendHttpStatus);
            foreach (var kvp in hop.ResponseHeaders) sbReqResp.AppendLine(kvp.Key + ": " + kvp.Value);
            if (!string.IsNullOrEmpty(hop.ResponseBody))
            {
                sbReqResp.AppendLine("\r\n--- RESPONSE BODY ---");
                sbReqResp.AppendLine(hop.ResponseBody);
            }

            if (hop.HopNumber == 1)
                txtTraceFeReqResp.Text = sbReqResp.ToString();
            else if (hop.HopNumber == 3)
                txtTraceBeReqResp.Text = sbReqResp.ToString();
            else
            {
                if (string.IsNullOrEmpty(txtTraceFeReqResp.Text)) txtTraceFeReqResp.Text = sbReqResp.ToString();
            }
        }

        private void ExportUserTrace(bool html)
        {
            if (_lastUserTraceResult == null || _traceHopsList.Count == 0)
            {
                MessageBox.Show("Please run a user connection trace first.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try { Directory.CreateDirectory(Log.ExportFolder); } catch { }
            string safeUser = (_lastUserTraceResult.UserIdentity ?? "user").Replace("@", "_at_").Replace(".", "_");
            using (SaveFileDialog d = new SaveFileDialog
            {
                Filter = html ? "HTML files (*.html)|*.html|All files (*.*)|*.*" : "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = "UserTrace_" + safeUser + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + (html ? ".html" : ".csv"),
                InitialDirectory = Log.ExportFolder,
                RestoreDirectory = true
            })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                try
                {
                    if (html) Exporter.UserTraceHtml(d.FileName, _lastUserTraceResult);
                    else Exporter.UserTraceCsv(d.FileName, _lastUserTraceResult);
                    Log.Info("Exported user connection trace to " + d.FileName);
                    status.Text = "Exported to " + d.FileName;
                    MessageBox.Show("Trace report exported to:\r\n\r\n" + d.FileName, "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    Log.Error("Export failed", ex);
                    MessageBox.Show(NetworkDiag.Explain(ex), "Export Failed");
                }
            }
        }
    }
}
