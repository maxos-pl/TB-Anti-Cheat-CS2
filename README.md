# 🛡️ TB Anti-Cheat v0.8.2

[![Version](https://img.shields.io/badge/version-0.8.2-blue.svg)](https://github.com/killerbigpoint/cs2-anticheat/releases)
[![.NET](https://img.shields.io/badge/.NET-8.0-purple.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![CSSharp](https://img.shields.io/badge/CSSharp-1.0.340+-green.svg)](https://github.com/roflmuffin/CounterStrikeSharp)

**Minimalist anti-cheat for CS2 with web interface**

---

## 📋 Table of Contents

- [Features](#-features)
- [Quick Start](#-quick-start)
- [Installation](#-installation)
- [Web Panel](#-web-panel)
- [Modules](#-modules)
- [Building](#-building)
- [Credits](#-credits)

---

## ✨ Features

### 🎯 Cheat Detection

| Module | Description |
|--------|----------|
| **Aimbot** | Detection of unnatural aim angles |
| **BunnyHop** | Tick-perfect jump detection |
| **Triggerbot** | Superhuman reaction time |
| **Spinbot** | Fast 360° rotation |
| **NoRecoil** | No recoil pattern |
| **Wallbang** | Shots through walls |
| **RapidFire** | Abnormal fire rate |
| **UntrustedAngles** | Invalid eye angles |

### 🔍 Advanced Features

- **DMA Detection** — Hardware cheat detection
- **Hidden Process Scan** — Find hidden processes
- **Memory Scanner** — DLL injection detection
- **Network Monitor** — Cheat server detection

### 🌐 Web Interface

- **Dashboard** — Real-time statistics
- **Logs** — Full detection history
- **Modules** — Management and settings
- **Bans** — History and statistics

---

## 🚀 Quick Start

### Option 1: GUI Application

```bash
# Run
cd GUI\bin\Release\net8.0-windows
TBAntiCheat.exe

# Click "Start"
# Open web: http://localhost:8080
```

### Option 2: Server Plugin

```bash
# Install to
game/csgo/addons/counterstrikesharp/plugins/TBAntiCheat/

# Start server
./srcds_run -game csgo +map de_mirage

# Web panel
!tbac_panel
```

---

## 📦 Installation

### Requirements

1. **.NET 8.0 SDK** — [download](https://dotnet.microsoft.com/download/dotnet/8.0)
2. **CounterStrikeSharp** (for plugin) — [instructions](https://github.com/roflmuffin/CounterStrikeSharp)

### Structure

```
cs2-anticheat/
├── GUI/                        # GUI Application
│   └── bin/Release/
│       └── TBAntiCheat.exe
│
├── TBAntiCheat/                # Server Plugin
│   ├── Core/
│   ├── Detections/
│   ├── Handlers/
│   └── WebPanel/
│
├── Driver/                     # Kernel Driver (WDK)
│   ├── tbac_driver.c
│   └── README.md
│
└── README.md                   # This file
```

---

## 🌐 Web Panel

### Access

```
URL: http://localhost:8080
Password: admin
```

### Features

| Tab | Description |
|-----|-------------|
| **📊 Dashboard** | Statistics, status, uptime |
| **👥 Players** | List of players on server |
| **⚠️ Detections** | Detection history by module |
| **🚫 Bans** | Ban list |
| **🔧 Modules** | Module status and settings |
| **⚙️ Settings** | Panel configuration |

### API Endpoints

```
GET  /api/status     - Server status
GET  /api/players    - Players list
GET  /api/stats      - Detection statistics
GET  /api/bans       - Ban history
GET  /api/modules    - Active modules
POST /api/login      - Authentication
```

---

## 🔧 Modules

### Aimbot
Detects aimbot by:
- Sudden angle changes
- Moving average analysis
- Shots after flick

### BunnyHop
Detects auto-jump:
- Tick-perfect jumps
- Success rate percentage
- Jump history tracking

### Triggerbot
Detects instant reaction:
- Reaction time < 50ms
- Shots on enemy appearance

### DMA Detection
Detects hardware cheats:
- Silex Digital
- PCILeech
- FPGA devices
- Suspicious PCIe devices

### Hidden Process
Finds hidden processes:
- WMI vs API comparison
- Nameless processes
- Suspicious start time

---

## 🛠️ Building

### GUI Application

```bash
cd GUI
dotnet build --configuration Release

# EXE file:
GUI/bin/Release/net8.0-windows/TBAntiCheat.exe
```

### Server Plugin

```bash
cd TBAntiCheat
dotnet build --configuration Release

# DLL file:
TBAntiCheat/bin/Release/net8.0-windows/TBAntiCheat.dll
```

### Kernel Driver

```bash
# Requires Windows Driver Kit (WDK)
cd Driver

# Build with WDK
build -cZG

# Or with Visual Studio
msbuild tbac_driver.vcxproj
```

📖 **Full instructions:** [Driver/README.md](Driver/README.md)

---

## 📊 Version Comparison

| Version | GUI | Web | Logs | Details |
|---------|-----|-----|------|---------|
| **GUI App** | ✅ | ✅ | ❌ | Web only |
| **Server Plugin** | ❌ | ✅ | ✅ | In console |
| **Standalone** | ❌ | ❌ | ✅ | In console |

---

## 🎨 Minimalist Design

### GUI Application

**Principles:**
- ⚫ **No logs** — only numbers
- ⚫ **No names** — only statistics
- ⚫ **No details** — only status

**Elements:**
- Status (Ready/Running/Stopped)
- 3 cards (Scanned/Threats/Uptime)
- 3 buttons (Start/Stop/Web)

**All detailed information — only in web interface!**

---

## 🐛 Troubleshooting

### Web panel not opening

1. Check that anti-cheat is running
2. Click "Start" in the application
3. Try another port (8081-8085)

### False positives

Anti-cheat ignores:
- System processes (explorer, svchost)
- Browsers and launchers
- System DLLs

### Driver not loading

1. Enable test signing: `bcdedit /set testsigning on`
2. Reboot
3. Run as administrator

---

## 🙏 Credits

### Based On

This project is heavily inspired by and based on:

| Project | Author | Contribution |
|---------|--------|--------------|
| **[SMAC (SourceMod Anti-Cheat)](https://github.com/Silenci0/SMAC)** | Silenci0 / AlliedModders | Core detection concepts, module architecture |
| **[CounterStrikeSharp](https://github.com/roflmuffin/CounterStrikeSharp)** | Michael Wilson (roflmuffin) | CS2 plugin framework |

### Original SMAC Team

- **Original Concept**: AlliedModders SMAC Team
- **Fork/Maintenance**: Silenci0
- **Reference**: [SMAC GitHub](https://github.com/Silenci0/SMAC)

### Dependencies

| Library | Author | License |
|---------|--------|---------|
| CounterStrikeSharp.API | Michael Wilson | MIT |
| System.Management | Microsoft | MIT |
| Microsoft.Data.Sqlite | Microsoft | MIT |

### Additional Thanks

- [AlliedModders Community](https://forums.alliedmods.net/) — Original SMAC development
- [CounterStrikeSharp Discord](https://discord.gg/counterstrikesharp) — Support and documentation

---

## 📄 License

MIT License — see [LICENSE](LICENSE)

---

## 🗺️ Roadmap

- [x] Minimalist GUI
- [x] Web interface
- [x] DMA Detection
- [x] Hidden Process Scan
- [ ] Kernel Driver (full version)
- [ ] MySQL support
- [ ] Discord bot
- [ ] Mobile app

---

**Last updated:** March 2026  
**Current version:** 0.8.2  
**Design:** Minimalism ⚫

---

## 📞 Contacts

- **GitHub**: [killerbigpoint/cs2-anticheat](https://github.com/killerbigpoint/cs2-anticheat)
- **Issues**: [Report a problem](https://github.com/killerbigpoint/cs2-anticheat/issues)
- **Releases**: [Download latest version](https://github.com/killerbigpoint/cs2-anticheat/releases)

---

## ⚖️ Legal Notice

This project is for educational purposes only. The authors are not responsible for any misuse of this software. Always follow server rules and game terms of service.

**Original SMAC Project:** https://github.com/Silenci0/SMAC  
**CounterStrikeSharp:** https://github.com/roflmuffin/CounterStrikeSharp
