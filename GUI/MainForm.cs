using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TBAntiCheat.GUI
{
    public partial class MainForm : Form
    {
        private ProcessScanner scanner = new();
        private WebServer webServer = new();
        private System.Windows.Forms.Timer updateTimer = null!;
        private CancellationTokenSource? cts;
        private int scanCount;
        private bool isRunning;

        // UI Controls
        private Label lblStatus = null!;
        private Panel lblProcessCount = null!;
        private Panel lblThreatCount = null!;
        private Button btnStart = null!;
        private Button btnStop = null!;
        private Button btnWeb = null!;
        private ProgressBar progressBar = null!;
        private int uptimeSeconds = 0;

        public MainForm()
        {
            InitializeComponent();
            updateTimer = new System.Windows.Forms.Timer { Interval = 200 };
            updateTimer.Tick += UpdateTimer_Tick;
            InitializeAsync();
        }

        public int GetScannedCount() => scanner.ScannedCount;
        public int GetThreatsCount() => scanner.ThreatsDetected;

        private async void InitializeAsync()
        {
            btnStart.Enabled = true;
        }

        private void UpdateTimer_Tick(object? sender, EventArgs e)
        {
            if (!isRunning) return;
            scanCount++;
            uptimeSeconds++;
            
            // Update status
            lblStatus.Text = $"● Running";
            
            // Update stats
            ((Label)lblProcessCount.Controls[0]).Text = scanner.ScannedCount.ToString("N0");
            ((Label)lblThreatCount.Controls[0]).Text = scanner.ThreatsDetected.ToString("N0");
            
            // Update uptime
            ((Label)lblProcessCount.Parent.Controls[2].Controls[0]).Text = $"{uptimeSeconds}s";
            
            // Update progress
            progressBar.Value = Math.Min(scanCount % 100, 100);
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            
            // Form - Minimalist Dark
            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new Size(800, 400);
            this.MinimumSize = new Size(700, 350);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "MainForm";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "TB Anti-Cheat";
            this.FormClosing += MainForm_FormClosing;
            this.BackColor = Color.FromArgb(20, 20, 20);
            
            // Title
            var lblTitle = new Label
            {
                Text = "TB Anti-Cheat",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(30, 25),
                AutoSize = true
            };
            
            // Version
            var lblVersion = new Label
            {
                Text = "v0.8.2",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(80, 80, 80),
                Location = new Point(30, 55),
                AutoSize = true
            };
            
            // Status indicator
            lblStatus = new Label
            {
                Text = "● Ready",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(0, 184, 148),
                Location = new Point(30, 90),
                AutoSize = true
            };
            
            // Stats grid
            var statsPanel = new TableLayoutPanel
            {
                Location = new Point(30, 130),
                Size = new Size(740, 60),
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.None
            };
            statsPanel.ColumnStyles.Clear();
            statsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            statsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            statsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            
            lblProcessCount = CreateStatBox("0", "Scanned");
            lblThreatCount = CreateStatBox("0", "Threats");
            var lblUptime = CreateStatBox("0s", "Uptime");
            
            statsPanel.Controls.Add(lblProcessCount, 0, 0);
            statsPanel.Controls.Add(lblThreatCount, 1, 0);
            statsPanel.Controls.Add(lblUptime, 2, 0);
            
            // Progress - very thin line
            var progressPanel = new Panel
            {
                Location = new Point(30, 220),
                Size = new Size(740, 1),
                BackColor = Color.FromArgb(30, 30, 30)
            };
            progressBar = new ProgressBar
            {
                Location = new Point(0, 0),
                Size = new Size(740, 1),
                Minimum = 0,
                Maximum = 100,
                Style = ProgressBarStyle.Continuous
            };
            progressPanel.Controls.Add(progressBar);
            
            // Buttons - simple circles
            btnStart = CreateCircleButton("Start", Color.FromArgb(0, 184, 148), 30);
            btnStart.Click += BtnStart_Click;
            
            btnStop = CreateCircleButton("Stop", Color.FromArgb(50, 50, 50), 150);
            btnStop.Click += BtnStop_Click;
            btnStop.Enabled = false;
            
            btnWeb = CreateCircleButton("Web", Color.FromArgb(50, 50, 50), 270);
            btnWeb.Click += BtnWeb_Click;
            
            // Add controls
            this.Controls.Add(lblTitle);
            this.Controls.Add(lblVersion);
            this.Controls.Add(lblStatus);
            this.Controls.Add(statsPanel);
            this.Controls.Add(progressPanel);
            this.Controls.Add(btnStart);
            this.Controls.Add(btnStop);
            this.Controls.Add(btnWeb);
            
            this.ResumeLayout(false);
        }

        private Panel CreateStatBox(string value, string label)
        {
            var panel = new Panel
            {
                Size = new Size(200, 60),
                BackColor = Color.FromArgb(25, 25, 25),
                Margin = new Padding(0)
            };
            
            var valueLbl = new Label
            {
                Text = value,
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(20, 8),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            
            var labelLbl = new Label
            {
                Text = label,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(80, 80, 80),
                Location = new Point(20, 38),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            
            panel.Controls.Add(valueLbl);
            panel.Controls.Add(labelLbl);
            return panel;
        }

        private Button CreateCircleButton(string text, Color color, int x)
        {
            return new Button
            {
                Text = text,
                Location = new Point(x, 260),
                Size = new Size(100, 100),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
        }

        private async void BtnStart_Click(object? sender, EventArgs e)
        {
            if (isRunning) return;
            btnStart.Enabled = false;
            btnStop.Enabled = true;
            btnStop.BackColor = Color.FromArgb(231, 76, 60);
            isRunning = true;
            scanCount = 0;
            uptimeSeconds = 0;
            cts = new CancellationTokenSource();
            _ = scanner.StartScanningAsync(cts.Token, this);
            if (!webServer.IsRunning) _ = webServer.StartAsync(8080, this);
            updateTimer.Start();
        }

        private void BtnStop_Click(object? sender, EventArgs e)
        {
            if (!isRunning || cts == null) return;
            cts.Cancel();
            updateTimer.Stop();
            webServer.Stop();
            btnStart.Enabled = true;
            btnStop.Enabled = false;
            btnStop.BackColor = Color.FromArgb(50, 50, 50);
            isRunning = false;
            lblStatus.Text = "● Stopped";
            lblStatus.ForeColor = Color.FromArgb(100, 100, 100);
        }

        private void BtnWeb_Click(object? sender, EventArgs e)
        {
            if (webServer.IsRunning)
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = $"http://localhost:{webServer.Port}",
                    UseShellExecute = true
                });
            }
            else
            {
                MessageBox.Show("Start first!", "Web", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (isRunning)
            {
                var result = MessageBox.Show("Stop?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result == DialogResult.No) { e.Cancel = true; return; }
                cts?.Cancel();
            }
        }

        private bool IsVirtualMachine()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("Select * from Win32_ComputerSystem");
                foreach (var item in searcher.Get())
                {
                    string m = item["Manufacturer"]?.ToString().ToLower() ?? "";
                    if (m.Contains("microsoft") && item["Model"].ToString().ToLower().Contains("virtual"))
                        return true;
                }
            }
            catch { }
            return false;
        }
    }

    // Process Scanner - Silent mode (no logging)
    class ProcessScanner
    {
        public int ScannedCount { get; private set; }
        public int ThreatsDetected { get; private set; }

        private static readonly string[] ExactBlacklist = {
            "cheatengine", "artmoney", "aimbot", "wallhack", "esp", "injector", "vhook",
            "neverlose", "skeet", "gamesense", "primordial", "moonload", "wearedevs",
            "pandora", "onetap", "csgo_external", "cs2_hack", "manualmap", "kernelinjector",
            "blackinjector", "stratum", "vapeinjector", "vacbypass", "faceitbypass",
            "autohotkey", "ahk", "x64dbg", "ida", "vmware", "virtualbox", "skinchanger"
        };

        private static readonly string[] DllWhitelist = {
            "kernel32", "ntdll", "msvcrt", "msvcp", "vcruntime", "user32", "gdi32",
            "shell32", "advapi32", "ole32", "d3d", "dxgi", "opengl32", "libegl",
            "libgles", "dxil", "dxcompiler", "D3DCompiler", "microsoft.", "system.",
            "steamclient", "browser.dll", "browser_elf.dll", "msys-2.0", "explorer",
            "translucent", "mintty", "bash", "cs-demo", "vbcscompiler", "msedgewebview"
        };

        private static readonly string[] PartialBlacklist = {
            "cheat", "hack", "exploit", "inject", "bypass", "external", "internal",
            "legit", "rage", "silent", "trigger", "csgo_", "cs2_", "aim_", "esp_"
        };

        private static readonly string[] Whitelist = {
            "obs", "discord", "steam", "epicgames", "nvidia", "amd", "razer",
            "logitech", "msiafterburner", "hwinfo", "reshade", "tenoshare"
        };

        private static readonly string[] CriticalThreats = {
            "cheatengine", "neverlose", "skeet", "gamesense", "vacbypass", "faceitbypass"
        };

        private static readonly string[] DmaBlacklist = {
            "silex", "pcileech", "fpga", "xilinx", "dma_pcie", "rtcore64", "gdrv", "giveio"
        };

        public async Task StartScanningAsync(CancellationToken token, MainForm form)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    ScanProcesses();
                    ScanHiddenProcesses();
                    ScanMemoryRegions();
                    ScanNetworkConnections();
                    await Task.Delay(500, token);
                }
                catch (OperationCanceledException) { break; }
            }
        }

        private void ScanProcesses()
        {
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    string processName = process.ProcessName.ToLower();
                    string processPath = "";
                    try { processPath = process.MainModule?.FileName?.ToLower() ?? ""; } catch { }
                    
                    bool isDll = processPath.EndsWith(".dll");
                    if (isDll && DllWhitelist.Any(w => processName.Contains(w) || processPath.Contains(w))) continue;
                    if (Whitelist.Any(w => processName.Contains(w))) continue;
                    
                    foreach (var blacklisted in ExactBlacklist)
                    {
                        if (processName == blacklisted || processPath.Contains(blacklisted))
                        {
                            ThreatsDetected++;
                            break;
                        }
                    }
                    
                    foreach (var partial in PartialBlacklist)
                    {
                        if ((processName.Contains(partial) || processPath.Contains(partial)) &&
                            !(isDll && !processName.Contains("hack") && !processName.Contains("cheat")))
                        {
                            ThreatsDetected++;
                            break;
                        }
                    }
                    
                    if ((processPath.Contains("\\temp\\") || processPath.Contains("\\appdata\\local\\temp\\")) &&
                        (processName.Contains("inject") || processName.Contains("load") || processName.Contains("hook")))
                    {
                        ThreatsDetected++;
                    }
                    
                    if (processPath.Length > 0 && DmaBlacklist.Any(d => processName.Contains(d) || processPath.Contains(d)))
                    {
                        ThreatsDetected++;
                    }
                }
                catch { }
            }
            ScannedCount += Process.GetProcesses().Length;
        }

        private void ScanHiddenProcesses()
        {
            try
            {
                var processesWMI = new ManagementObjectSearcher("SELECT * FROM Win32_Process").Get();
                var processesAPI = Process.GetProcesses();
                var apiNames = new HashSet<string>(processesAPI.Select(p => p.ProcessName.ToLower()));
                
                foreach (var proc in processesWMI)
                {
                    string name = proc["Name"]?.ToString()?.ToLower() ?? "";
                    if (!apiNames.Contains(name) && !string.IsNullOrEmpty(name) && !name.Contains("system") && !name.Contains("idle"))
                    {
                        ThreatsDetected++;
                    }
                }
            }
            catch { }
        }

        private void ScanMemoryRegions()
        {
            try
            {
                string[] dllWhiteList = {
                    "kernel32", "ntdll", "d3d", "dxgi", "libegl", "libgles", "dxil",
                    "dxcompiler", "D3DCompiler", "microsoft.", "browser.", "msys-",
                    "explorer", "translucent", "toast", "upgrade", "microsoft.extensions"
                };
                
                foreach (var proc in Process.GetProcesses())
                {
                    try
                    {
                        if (proc.Id == 0 || proc.Id == 4) continue;
                        string procName = proc.ProcessName.ToLower();
                        if (procName.Contains("explorer") || procName.Contains("browser") || 
                            procName.Contains("mintty") || procName.Contains("bash") ||
                            procName.Contains("cs-demo") || procName.Contains("vbcscompiler") ||
                            procName.Contains("msedgewebview"))
                            continue;
                        
                        foreach (ProcessModule module in proc.Modules)
                        {
                            try
                            {
                                string path = module.FileName?.ToLower() ?? "";
                                string moduleName = module.ModuleName.ToLower();
                                
                                bool isWhitelisted = false;
                                foreach (var white in dllWhiteList)
                                {
                                    if (path.Contains(white) || moduleName.Contains(white))
                                    {
                                        isWhitelisted = true;
                                        break;
                                    }
                                }
                                if (isWhitelisted) continue;
                                
                                if ((path.Contains("\\temp\\") || path.Contains("\\appdata\\local\\temp\\")) &&
                                    (moduleName.Contains("inject") || moduleName.Contains("hook") || 
                                     moduleName.Contains("cheat") || moduleName.Contains("hack")))
                                {
                                    ThreatsDetected++;
                                }
                            }
                            catch { }
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void ScanNetworkConnections()
        {
            try
            {
                int[] suspiciousPorts = { 6666, 6667, 7777, 8888, 9999, 1337, 31337, 55555 };
                var tcpTable = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections();
                
                foreach (var conn in tcpTable)
                {
                    if (suspiciousPorts.Contains(conn.LocalEndPoint.Port) || suspiciousPorts.Contains(conn.RemoteEndPoint.Port))
                    {
                        ThreatsDetected++;
                    }
                }
            }
            catch { }
        }
    }
}
