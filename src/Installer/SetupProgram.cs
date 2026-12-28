using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace ExchangeTroubleshooter.Installer
{
    public class SetupForm : Form
    {
        private TextBox txtTarget;
        private CheckBox chkDesktop;
        private CheckBox chkStartMenu;
        private CheckBox chkLaunch;
        private ProgressBar progress;
        private Label lblStatus;
        private Button btnInstall;
        private Button btnCancel;
        private Button btnBrowse;

        private const string DefaultTarget = @"C:\ExchangeTroubleshooter";

        public SetupForm(string initialTarget = null)
        {
            Text = "Exchange Troubleshooter - Self-Extracting Setup";
            Width = 600;
            Height = 420;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 9f);

            BuildUi(string.IsNullOrEmpty(initialTarget) ? DefaultTarget : initialTarget);
        }

        private void BuildUi(string targetPath)
        {
            // Header Banner
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = Color.FromArgb(16, 110, 190) // Exchange/Office blue
            };
            Label lblTitle = new Label
            {
                Text = "Exchange Troubleshooter Setup",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(18, 12),
                AutoSize = true
            };
            Label lblSub = new Label
            {
                Text = "Self-Extracting Installation && Diagnostics Suite Configuration",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(220, 235, 252),
                Location = new Point(20, 38),
                AutoSize = true
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            // Target folder group
            GroupBox grpTarget = new GroupBox
            {
                Text = "Destination Folder",
                Location = new Point(18, 85),
                Size = new Size(548, 75)
            };
            txtTarget = new TextBox
            {
                Text = targetPath,
                Location = new Point(16, 30),
                Size = new Size(420, 25)
            };
            btnBrowse = new Button
            {
                Text = "Browse...",
                Location = new Point(444, 28),
                Size = new Size(90, 27),
                FlatStyle = FlatStyle.System
            };
            btnBrowse.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Select target folder for Exchange Troubleshooter";
                    fbd.SelectedPath = txtTarget.Text;
                    if (fbd.ShowDialog() == DialogResult.OK)
                    {
                        txtTarget.Text = fbd.SelectedPath;
                    }
                }
            };
            grpTarget.Controls.Add(txtTarget);
            grpTarget.Controls.Add(btnBrowse);

            // Options group
            GroupBox grpOptions = new GroupBox
            {
                Text = "Installation Options",
                Location = new Point(18, 170),
                Size = new Size(548, 105)
            };
            chkDesktop = new CheckBox
            {
                Text = "Create Desktop shortcut",
                Checked = true,
                Location = new Point(18, 24),
                AutoSize = true
            };
            chkStartMenu = new CheckBox
            {
                Text = "Create Start Menu shortcut",
                Checked = true,
                Location = new Point(18, 50),
                AutoSize = true
            };
            chkLaunch = new CheckBox
            {
                Text = "Launch Exchange Troubleshooter when finished",
                Checked = true,
                Location = new Point(18, 76),
                AutoSize = true
            };
            grpOptions.Controls.Add(chkDesktop);
            grpOptions.Controls.Add(chkStartMenu);
            grpOptions.Controls.Add(chkLaunch);

            // Progress & Status
            lblStatus = new Label
            {
                Text = "Click 'Extract && Install' to begin installation under " + targetPath,
                Location = new Point(18, 285),
                Size = new Size(548, 20),
                AutoEllipsis = true
            };
            progress = new ProgressBar
            {
                Location = new Point(18, 308),
                Size = new Size(548, 20),
                Style = ProgressBarStyle.Blocks,
                Value = 0
            };

            // Buttons
            btnInstall = new Button
            {
                Text = "Extract && Install",
                Location = new Point(340, 342),
                Size = new Size(125, 30),
                FlatStyle = FlatStyle.System,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btnInstall.Click += delegate { DoInstall(); };

            btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(475, 342),
                Size = new Size(90, 30),
                FlatStyle = FlatStyle.System
            };
            btnCancel.Click += delegate { Close(); };

            Controls.Add(header);
            Controls.Add(grpTarget);
            Controls.Add(grpOptions);
            Controls.Add(lblStatus);
            Controls.Add(progress);
            Controls.Add(btnInstall);
            Controls.Add(btnCancel);
        }

        private void DoInstall()
        {
            string targetDir = txtTarget.Text.Trim();
            if (string.IsNullOrEmpty(targetDir))
            {
                MessageBox.Show("Please specify a valid destination folder.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnInstall.Enabled = false;
            btnCancel.Enabled = false;
            btnBrowse.Enabled = false;
            txtTarget.ReadOnly = true;
            progress.Style = ProgressBarStyle.Marquee;

            bool createDesktop = chkDesktop.Checked;
            bool createStart = chkStartMenu.Checked;
            bool launchApp = chkLaunch.Checked;

            Thread t = new Thread(delegate()
            {
                string error = null;
                try
                {
                    SetupInstaller.ExtractPayload(targetDir, delegate(string statusText)
                    {
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((Action)delegate { lblStatus.Text = statusText; });
                        }
                    });

                    if (createDesktop) SetupInstaller.CreateShortcut(targetDir, true);
                    if (createStart) SetupInstaller.CreateShortcut(targetDir, false);
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }

                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)delegate
                    {
                        progress.Style = ProgressBarStyle.Blocks;
                        progress.Value = 100;

                        if (error != null)
                        {
                            lblStatus.Text = "Installation failed: " + error;
                            btnInstall.Enabled = true;
                            btnCancel.Enabled = true;
                            btnBrowse.Enabled = true;
                            txtTarget.ReadOnly = false;
                            MessageBox.Show("Error during installation:\r\n\r\n" + error, "Installation Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                        else
                        {
                            lblStatus.Text = "Installation completed successfully!";
                            btnCancel.Text = "Close";
                            btnCancel.Enabled = true;

                            if (launchApp)
                            {
                                SetupInstaller.Launch(targetDir);
                            }

                            MessageBox.Show("Exchange Troubleshooter has been successfully installed to:\r\n\r\n" + targetDir +
                                "\r\n\r\nLogs, collected files, and exports will be written to this same folder.",
                                "Installation Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);

                            Close();
                        }
                    });
                }
            });
            t.IsBackground = true;
            t.Start();
        }
    }

    public static class SetupInstaller
    {
        public static void ExtractPayload(string targetDir, Action<string> onProgress)
        {
            if (onProgress != null) onProgress("Preparing destination folder: " + targetDir);
            Directory.CreateDirectory(targetDir);

            // Pre-create standard subfolders so logs and exports are localized immediately
            string logsDir = Path.Combine(targetDir, "logs");
            string exportsDir = Path.Combine(targetDir, "exports");
            string collectedDir = Path.Combine(targetDir, "collected");

            Directory.CreateDirectory(logsDir);
            Directory.CreateDirectory(exportsDir);
            Directory.CreateDirectory(collectedDir);

            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream resStream = asm.GetManifestResourceStream("payload.zip"))
            {
                if (resStream == null)
                {
                    throw new InvalidOperationException("Embedded installation package 'payload.zip' was not found in setup executable.");
                }

                using (ZipArchive archive = new ZipArchive(resStream, ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name)) continue; // skip folder entries

                        string destPath = Path.Combine(targetDir, entry.FullName);
                        string parentDir = Path.GetDirectoryName(destPath);
                        if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                        {
                            Directory.CreateDirectory(parentDir);
                        }

                        if (onProgress != null) onProgress("Extracting " + entry.Name + "...");

                        // Overwrite target file
                        entry.ExtractToFile(destPath, true);
                    }
                }
            }

            if (onProgress != null) onProgress("Extraction complete. Configuring directories...");
        }

        public static void CreateShortcut(string targetDir, bool desktop)
        {
            try
            {
                string folder = desktop
                    ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Exchange Troubleshooter");

                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                CreateSingleShortcut(folder, targetDir, "ExchangeTroubleshooter.exe", "Exchange Troubleshooter.lnk", "Exchange Troubleshooter - Diagnostics and Log Analyzer");
                CreateSingleShortcut(folder, targetDir, "OutlookConnectionSimulator.exe", "Outlook Connection Simulator.lnk", "Outlook Connection & Autodiscover Simulator - Network Flow & Pinpointer");
            }
            catch (Exception ex)
            {
                try
                {
                    File.AppendAllText(Path.Combine(targetDir, "setup.log"), "Shortcut error: " + ex.Message + Environment.NewLine);
                }
                catch { }
            }
        }

        private static void CreateSingleShortcut(string folder, string targetDir, string exeName, string linkName, string description)
        {
            string exePath = Path.Combine(targetDir, exeName);
            if (!File.Exists(exePath)) return;

            string shortcutPath = Path.Combine(folder, linkName);
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType != null)
            {
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                if (shortcut != null)
                {
                    Type scType = shortcut.GetType();
                    scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { exePath });
                    scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { targetDir });
                    scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
                    scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, new object[0]);
                }
            }
        }

        public static void Launch(string targetDir)
        {
            try
            {
                string exePath = Path.Combine(targetDir, "ExchangeTroubleshooter.exe");
                if (File.Exists(exePath))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(exePath)
                    {
                        WorkingDirectory = targetDir,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                }
            }
            catch { }
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            bool silent = false;
            string targetDir = @"C:\ExchangeTroubleshooter";
            bool launch = false;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].Trim();
                if (a.Equals("/s", StringComparison.OrdinalIgnoreCase) ||
                    a.Equals("/silent", StringComparison.OrdinalIgnoreCase) ||
                    a.Equals("/quiet", StringComparison.OrdinalIgnoreCase) ||
                    a.Equals("-silent", StringComparison.OrdinalIgnoreCase) ||
                    a.Equals("-s", StringComparison.OrdinalIgnoreCase))
                {
                    silent = true;
                }
                else if (a.StartsWith("/dir=", StringComparison.OrdinalIgnoreCase) ||
                         a.StartsWith("-dir=", StringComparison.OrdinalIgnoreCase))
                {
                    targetDir = a.Substring(5).Trim('\"');
                }
                else if (a.Equals("/launch", StringComparison.OrdinalIgnoreCase) ||
                         a.Equals("-launch", StringComparison.OrdinalIgnoreCase))
                {
                    launch = true;
                }
            }

            if (silent)
            {
                try
                {
                    SetupInstaller.ExtractPayload(targetDir, null);
                    SetupInstaller.CreateShortcut(targetDir, true);
                    SetupInstaller.CreateShortcut(targetDir, false);
                    if (launch) SetupInstaller.Launch(targetDir);
                    return 0;
                }
                catch (Exception ex)
                {
                    try
                    {
                        File.WriteAllText(Path.Combine(targetDir, "install_error.log"), ex.ToString());
                    }
                    catch { }
                    return 1;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm(targetDir));
            return 0;
        }
    }
}
