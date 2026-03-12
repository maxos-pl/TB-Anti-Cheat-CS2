using System;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TBAntiCheat.GUI
{
    public class WebServer
    {
        private HttpListener? _listener;
        private CancellationTokenSource? _cts;
        private bool _isRunning;
        private int _port;
        private MainForm? _mainForm;

        public bool IsRunning => _isRunning;
        public int Port => _port;

        public async Task StartAsync(int port, MainForm form)
        {
            if (_isRunning) return;

            _port = port;
            _mainForm = form;
            _cts = new CancellationTokenSource();

            // Try multiple ports
            int[] portsToTry = { 8080, 8081, 8082, 8083, 8084, 8085 };
            
            foreach (int tryPort in portsToTry)
            {
                try
                {
                    _listener = new HttpListener();
                    _listener.Prefixes.Add($"http://*:{tryPort}/");
                    _listener.Prefixes.Add($"http://localhost:{tryPort}/");
                    _listener.Start();

                    _port = tryPort;
                    _isRunning = true;
                    break;
                }
                catch (HttpListenerException ex) when (ex.ErrorCode == 5)
                {
                    continue;
                }
                catch (Exception ex)
                {
                    continue;
                }
            }

            if (!_isRunning)
            {
                return;
            }

            try
            {
                while (!_cts.Token.IsCancellationRequested)
                {
                    try
                    {
                        var context = await _listener.GetContextAsync();
                        _ = HandleRequestAsync(context);
                    }
                    catch (HttpListenerException)
                    {
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                _isRunning = false;
            }
        }

        public void Stop()
        {
            _cts?.Cancel();
            _listener?.Stop();
            _listener?.Close();
            _isRunning = false;
        }

        private async Task HandleRequestAsync(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            // CORS
            response.Headers.Add("Access-Control-Allow-Origin", "*");
            response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            response.Headers.Add("Access-Control-Allow-Headers", "Content-Type");

            if (request.HttpMethod == "OPTIONS")
            {
                response.StatusCode = 200;
                response.Close();
                return;
            }

            try
            {
                var path = request.Url!.AbsolutePath;

                if (path == "/api/status")
                {
                    await SendJson(response, new
                    {
                        status = "running",
                        version = "0.8.0",
                        uptime = Environment.TickCount64 / 1000,
                        processes = _mainForm?.GetScannedCount() ?? 0,
                        threats = _mainForm?.GetThreatsCount() ?? 0
                    });
                }
                else if (path == "/api/players")
                {
                    await SendJson(response, new object[] { });
                }
                else if (path == "/api/stats")
                {
                    await SendJson(response, new
                    {
                        totalScans = _mainForm?.GetScannedCount() ?? 0,
                        totalThreats = _mainForm?.GetThreatsCount() ?? 0,
                        uptime = Environment.TickCount64 / 1000
                    });
                }
                else if (path == "/api/bans")
                {
                    await SendJson(response, new object[] { });
                }
                else if (path == "/api/modules")
                {
                    await SendJson(response, new[]
                    {
                        new { name = "Aimbot", enabled = true, action = "Kick", detections = 0 },
                        new { name = "BunnyHop", enabled = true, action = "Log", detections = 0 },
                        new { name = "Triggerbot", enabled = true, action = "Kick", detections = 0 },
                        new { name = "Spinbot", enabled = true, action = "Ban", detections = 0 },
                        new { name = "NoRecoil", enabled = true, action = "Kick", detections = 0 },
                        new { name = "Wallbang", enabled = true, action = "Log", detections = 0 },
                        new { name = "DMA Detection", enabled = true, action = "Alert", detections = 0 },
                        new { name = "Hidden Process", enabled = true, action = "Alert", detections = 0 }
                    });
                }
                else if (path == "/")
                {
                    await SendHtml(response);
                }
                else
                {
                    response.StatusCode = 404;
                    var error = Encoding.UTF8.GetBytes("{\"error\": \"Not found\"}");
                    response.ContentType = "application/json";
                    response.ContentLength64 = error.Length;
                    await response.OutputStream.WriteAsync(error);
                    response.Close();
                }
            }
            catch (Exception ex)
            {
                response.StatusCode = 500;
                response.Close();
            }
        }

        private async Task SendJson(HttpListenerResponse response, object data)
        {
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            var bytes = Encoding.UTF8.GetBytes(json);
            response.ContentType = "application/json";
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes);
            response.Close();
        }

        private async Task SendHtml(HttpListenerResponse response)
        {
            var html = GetModernHtmlContent();
            var bytes = Encoding.UTF8.GetBytes(html);
            response.ContentType = "text/html";
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes);
            response.Close();
        }

        private string GetModernHtmlContent()
        {
            return @"
<!DOCTYPE html>
<html lang='en'>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>TB Anti-Cheat - Modern Web Panel</title>
    <link href='https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700;800&display=swap' rel='stylesheet'>
    <style>
        * { 
            margin: 0; 
            padding: 0; 
            box-sizing: border-box; 
        }
        
        :root {
            --bg-primary: #0f0f1a;
            --bg-secondary: #1a1a2e;
            --bg-card: #252542;
            --bg-hover: #2d2d4a;
            --text-primary: #ffffff;
            --text-secondary: #a0a0b0;
            --accent-primary: #6c5ce7;
            --accent-secondary: #a29bfe;
            --success: #00b894;
            --warning: #fdcb6e;
            --danger: #e74c3c;
            --info: #0984e3;
            --purple: #9b59b6;
            --orange: #e67e22;
            --border-color: #3a3a5a;
            --shadow: 0 4px 6px rgba(0, 0, 0, 0.3);
            --shadow-lg: 0 10px 40px rgba(0, 0, 0, 0.4);
            --radius: 16px;
            --radius-sm: 8px;
        }
        
        body {
            font-family: 'Inter', -apple-system, BlinkMacSystemFont, sans-serif;
            background: linear-gradient(135deg, #0f0f1a 0%, #1a1a2e 50%, #16213e 100%);
            color: var(--text-primary);
            min-height: 100vh;
            overflow-x: hidden;
        }
        
        /* Animated background */
        body::before {
            content: '';
            position: fixed;
            top: 0;
            left: 0;
            width: 100%;
            height: 100%;
            background: 
                radial-gradient(circle at 20% 50%, rgba(108, 92, 231, 0.1) 0%, transparent 50%),
                radial-gradient(circle at 80% 80%, rgba(0, 184, 148, 0.1) 0%, transparent 50%);
            pointer-events: none;
            z-index: -1;
            animation: pulse 10s ease-in-out infinite;
        }
        
        @keyframes pulse {
            0%, 100% { opacity: 1; }
            50% { opacity: 0.7; }
        }
        
        .container { 
            max-width: 1400px; 
            margin: 0 auto; 
            padding: 30px; 
        }
        
        /* Header */
        header {
            background: rgba(30, 30, 60, 0.6);
            backdrop-filter: blur(20px);
            padding: 30px 40px;
            border-radius: var(--radius);
            margin-bottom: 30px;
            border: 1px solid rgba(108, 92, 231, 0.3);
            box-shadow: var(--shadow-lg);
            position: relative;
            overflow: hidden;
        }
        
        header::before {
            content: '';
            position: absolute;
            top: 0;
            left: 0;
            right: 0;
            height: 3px;
            background: linear-gradient(90deg, var(--accent-primary), var(--success), var(--accent-primary));
            background-size: 200% 100%;
            animation: gradient 3s ease infinite;
        }
        
        @keyframes gradient {
            0%, 100% { background-position: 0% 50%; }
            50% { background-position: 100% 50%; }
        }
        
        .header-content {
            display: flex;
            justify-content: space-between;
            align-items: center;
        }
        
        h1 { 
            font-size: 2.8em; 
            font-weight: 800;
            background: linear-gradient(135deg, var(--accent-primary), var(--accent-secondary));
            -webkit-background-clip: text;
            -webkit-text-fill-color: transparent;
            background-clip: text;
            margin-bottom: 8px;
        }
        
        .subtitle { 
            color: var(--text-secondary);
            font-size: 1.1em;
            font-weight: 400;
        }
        
        .version-badge {
            background: linear-gradient(135deg, var(--accent-primary), var(--accent-secondary));
            padding: 6px 16px;
            border-radius: 20px;
            font-size: 0.85em;
            font-weight: 600;
            display: inline-block;
        }
        
        /* Stats Grid */
        .stats-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
            gap: 24px;
            margin-bottom: 30px;
        }
        
        .stat-card {
            background: rgba(45, 45, 70, 0.6);
            backdrop-filter: blur(10px);
            padding: 30px;
            border-radius: var(--radius);
            border: 1px solid rgba(108, 92, 231, 0.2);
            transition: all 0.3s cubic-bezier(0.4, 0, 0.2, 1);
            position: relative;
            overflow: hidden;
        }
        
        .stat-card::before {
            content: '';
            position: absolute;
            top: 0;
            left: 0;
            right: 0;
            height: 3px;
            background: linear-gradient(90deg, transparent, rgba(108, 92, 231, 0.5), transparent);
            transform: translateX(-100%);
            transition: transform 0.6s ease;
        }
        
        .stat-card:hover {
            transform: translateY(-8px);
            box-shadow: 0 20px 60px rgba(108, 92, 231, 0.3);
            border-color: var(--accent-primary);
        }
        
        .stat-card:hover::before {
            transform: translateX(100%);
        }
        
        .stat-icon {
            font-size: 3em;
            margin-bottom: 15px;
            display: block;
        }
        
        .stat-value { 
            font-size: 3em; 
            font-weight: 800;
            background: linear-gradient(135deg, var(--accent-primary), var(--accent-secondary));
            -webkit-background-clip: text;
            -webkit-text-fill-color: transparent;
            background-clip: text;
            line-height: 1.2;
        }
        
        .stat-label { 
            color: var(--text-secondary);
            margin-top: 8px;
            font-size: 0.95em;
            font-weight: 500;
        }
        
        /* Panels */
        .panel {
            background: rgba(45, 45, 70, 0.6);
            backdrop-filter: blur(10px);
            padding: 30px;
            border-radius: var(--radius);
            border: 1px solid rgba(108, 92, 231, 0.2);
            margin-bottom: 24px;
            box-shadow: var(--shadow);
        }
        
        .panel-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 25px;
            padding-bottom: 20px;
            border-bottom: 1px solid var(--border-color);
        }
        
        .panel h2 {
            font-size: 1.5em;
            font-weight: 700;
            display: flex;
            align-items: center;
            gap: 12px;
        }
        
        .refresh-btn {
            background: linear-gradient(135deg, var(--accent-primary), var(--accent-secondary));
            color: white;
            border: none;
            padding: 12px 24px;
            border-radius: var(--radius-sm);
            cursor: pointer;
            font-size: 0.95em;
            font-weight: 600;
            transition: all 0.3s ease;
            display: flex;
            align-items: center;
            gap: 8px;
        }
        
        .refresh-btn:hover {
            transform: translateY(-2px);
            box-shadow: 0 8px 20px rgba(108, 92, 231, 0.4);
        }
        
        /* Module Grid */
        .module-grid {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
            gap: 20px;
        }
        
        .module-item {
            background: rgba(30, 30, 50, 0.6);
            backdrop-filter: blur(10px);
            padding: 25px;
            border-radius: var(--radius-sm);
            border-left: 4px solid var(--success);
            transition: all 0.3s ease;
        }
        
        .module-item:hover {
            transform: translateX(5px);
            background: rgba(30, 30, 50, 0.8);
        }
        
        .module-name { 
            font-weight: 700; 
            font-size: 1.1em;
            margin-bottom: 10px;
            display: flex;
            align-items: center;
            gap: 8px;
        }
        
        .module-status { 
            font-size: 0.85em; 
            display: flex;
            gap: 15px;
            flex-wrap: wrap;
        }
        
        .status-badge {
            padding: 4px 12px;
            border-radius: 12px;
            font-weight: 600;
            font-size: 0.8em;
        }
        
        .status-active {
            background: rgba(0, 184, 148, 0.2);
            color: var(--success);
        }
        
        .status-action {
            background: rgba(108, 92, 231, 0.2);
            color: var(--accent-primary);
        }
        
        /* Status indicator */
        .status-indicator {
            display: flex;
            align-items: center;
            gap: 10px;
            padding: 15px 25px;
            background: rgba(0, 184, 148, 0.1);
            border-radius: var(--radius-sm);
            margin-bottom: 20px;
        }
        
        .status-dot {
            width: 12px;
            height: 12px;
            border-radius: 50%;
            background: var(--success);
            box-shadow: 0 0 20px var(--success);
            animation: pulse-dot 2s ease-in-out infinite;
        }
        
        @keyframes pulse-dot {
            0%, 100% { opacity: 1; transform: scale(1); }
            50% { opacity: 0.5; transform: scale(1.2); }
        }
        
        /* Responsive */
        @media (max-width: 1024px) {
            .container { padding: 20px; }
            .stats-grid { grid-template-columns: repeat(2, 1fr); }
            h1 { font-size: 2em; }
        }
        
        @media (max-width: 768px) {
            .stats-grid { grid-template-columns: 1fr; }
            .module-grid { grid-template-columns: 1fr; }
            .header-content { flex-direction: column; gap: 15px; }
        }
        
        /* Loading animation */
        .loading {
            display: inline-block;
            width: 20px;
            height: 20px;
            border: 3px solid rgba(108, 92, 231, 0.3);
            border-radius: 50%;
            border-top-color: var(--accent-primary);
            animation: spin 1s ease-in-out infinite;
        }
        
        @keyframes spin {
            to { transform: rotate(360deg); }
        }
    </style>
</head>
<body>
    <div class='container'>
        <header>
            <div class='header-content'>
                <div>
                    <h1>🛡️ TB ANTI-CHEAT</h1>
                    <p class='subtitle'>Advanced Web Control Panel</p>
                </div>
                <div>
                    <span class='version-badge'>v0.8.0 MODERN</span>
                </div>
            </div>
        </header>

        <div class='status-indicator'>
            <div class='status-dot'></div>
            <span style='color: var(--success); font-weight: 600;'>System Online - Real-time Monitoring Active</span>
        </div>

        <div class='stats-grid'>
            <div class='stat-card'>
                <span class='stat-icon'>📊</span>
                <div class='stat-value' id='processes'>0</div>
                <div class='stat-label'>Processes Scanned</div>
            </div>
            <div class='stat-card'>
                <span class='stat-icon'>⚠️</span>
                <div class='stat-value' id='threats'>0</div>
                <div class='stat-label'>Threats Detected</div>
            </div>
            <div class='stat-card'>
                <span class='stat-icon'>⏱️</span>
                <div class='stat-value' id='uptime'>0</div>
                <div class='stat-label'>Uptime (seconds)</div>
            </div>
            <div class='stat-card'>
                <span class='stat-icon'>🟢</span>
                <div class='stat-value' style='color: var(--success); font-size: 1.5em;'>ONLINE</div>
                <div class='stat-label'>System Status</div>
            </div>
        </div>

        <div class='panel'>
            <div class='panel-header'>
                <h2>
                    <span>📦</span> Active Modules
                </h2>
                <button class='refresh-btn' onclick='loadData()'>
                    <span>🔄</span> Refresh
                </button>
            </div>
            <div class='module-grid' id='modulesList'></div>
        </div>

        <div class='panel'>
            <div class='panel-header'>
                <h2>
                    <span>🔒</span> Security Features
                </h2>
            </div>
            <div class='module-grid'>
                <div class='module-item'>
                    <div class='module-name'>👻 Hidden Process Detection</div>
                    <div class='module-status'>
                        <span class='status-badge status-active'>✅ Active</span>
                        <span class='status-badge status-action'>WMI + API Comparison</span>
                    </div>
                </div>
                <div class='module-item'>
                    <div class='module-name'>💉 Memory Scanner</div>
                    <div class='module-status'>
                        <span class='status-badge status-active'>✅ Active</span>
                        <span class='status-badge status-action'>DLL Injection Detection</span>
                    </div>
                </div>
                <div class='module-item'>
                    <div class='module-name'>🌐 Network Monitor</div>
                    <div class='module-status'>
                        <span class='status-badge status-active'>✅ Active</span>
                        <span class='status-badge status-action'>Cheat Server Detection</span>
                    </div>
                </div>
                <div class='module-item'>
                    <div class='module-name'>🔌 DMA Detection</div>
                    <div class='module-status'>
                        <span class='status-badge status-active'>✅ Active</span>
                        <span class='status-badge status-action'>PCI/PCIe Scanner</span>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <script>
        async function loadData() {
            try {
                const status = await fetch('/api/status').then(r => r.json());
                document.getElementById('processes').textContent = status.processes.toLocaleString();
                document.getElementById('threats').textContent = status.threats.toLocaleString();
                document.getElementById('uptime').textContent = status.uptime.toLocaleString();

                const modules = await fetch('/api/modules').then(r => r.json());
                const modulesHtml = modules.map(m => `
                    <div class='module-item'>
                        <div class='module-name'>${getModuleIcon(m.name)} ${m.name}</div>
                        <div class='module-status'>
                            <span class='status-badge status-active'>${m.enabled ? '✅ ' + m.action : '❌ Disabled'}</span>
                            ${m.detections > 0 ? `<span class='status-badge' style='background: rgba(231, 76, 60, 0.2); color: #e74c3c;'>⚠️ ${m.detections} Detections</span>` : ''}
                        </div>
                    </div>
                `).join('');
                document.getElementById('modulesList').innerHTML = modulesHtml;

                const now = new Date();
                document.getElementById('lastUpdate').textContent = 'Last updated: ' + now.toLocaleTimeString();
            } catch (e) {
                console.error('Error loading data:', e);
            }
        }

        function getModuleIcon(name) {
            const icons = {
                'Aimbot': '🎯',
                'BunnyHop': '🐰',
                'Triggerbot': '⚡',
                'Spinbot': '🌀',
                'NoRecoil': '🎮',
                'Wallbang': '🧱',
                'DMA Detection': '🔌',
                'Hidden Process': '👻'
            };
            return icons[name] || '🔧';
        }

        // Initial load
        loadData();
        
        // Auto-refresh every 2 seconds
        setInterval(loadData, 2000);
    </script>
</body>
</html>";
        }
    }
}
