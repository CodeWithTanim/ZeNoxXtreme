<div align="center">
  <img src="Assets/logo.png" alt="ZeNox Xtreme Logo" width="120" height="120" />
  <h1>ZeNox Xtreme</h1>
  <p><strong>A lightweight, high-refresh-rate desktop dock, shelf, drawer, and workspace enhancement suite for Windows.</strong></p>

  <p>
    <a href="https://github.com/CodeWithTanim/ZeNoxXtreme/releases/latest">
      <img src="https://img.shields.io/github/v/release/CodeWithTanim/ZeNoxXtreme?style=for-the-badge&color=2563eb&label=Download%20Installer" alt="Download Release" />
    </a>
    <img src="https://img.shields.io/badge/.NET-8.0%20WPF-512BD4?style=for-the-badge&logo=dotnet" alt=".NET 8" />
    <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20(x64)-0078D6?style=for-the-badge&logo=windows" alt="Windows" />
    <img src="https://img.shields.io/badge/Idle%20CPU-~0%25-10B981?style=for-the-badge" alt="Lightweight" />
  </p>

  <p>
    <a href="#-download--installation">Download</a> •
    <a href="#-key-features">Features</a> •
    <a href="#%EF%B8%8F-built-in-widgets--utilities">Widgets & Tools</a> •
    <a href="#-build-from-source">Build</a> •
    <a href="#-developer--support">Developer</a>
  </p>
</div>

---

## 📥 Download & Installation

Pre-built standalone installers (**no external .NET Runtime required**) are published in **[GitHub Releases](https://github.com/CodeWithTanim/ZeNoxXtreme/releases/latest)**:

1. Go to **[Releases](https://github.com/CodeWithTanim/ZeNoxXtreme/releases/latest)** and download **`ZeNoxXtremeSetup.exe`**.
2. Run the installer (`Next → Install → Finish`).
3. *(Optional)* Keep **Launch ZeNox Xtreme automatically at Windows startup** checked during setup.

---

## ✨ Key Features

### 🖥️ Multi-Dock & Multi-Monitor Workspace
- **Unlimited Docks**: Create as many docks as you want across **5+ monitors**.
- **6 Placement Modes**: `Docked - Top`, `Docked - Bottom`, `Docked - Left`, `Docked - Right`, `Floating - Horizontal`, and `Floating - Vertical` (`Ctrl + Drag` anywhere on any screen).
- **Z-Order / Layer Control**: Choose between `Always on Top`, `Normal (Behind maximized apps)`, or `Desktop Only (Always below)`.
- **Auto-Hide & Display Sync**: Smooth edge auto-hide and automatic re-alignment when monitors are connected or disconnected.

### ⚡ Lightweight & On-Demand VSync Engine
- **Zero Idle CPU**: `CompositionTarget.Rendering` unhooks automatically when the dock is idle and activates on-demand up to your display's native refresh rate (60Hz / 120Hz / 144Hz).
- **Low Memory Footprint**: Shared `SystemMetricsService`, PID-to-path caching, lazy icon extraction, and automatic working-set memory trimming.
- **4 Hover Animations**: `Magnify`, `Wave`, `Bounce`, and `Glow` with adjustable zoom scale (`1.00x – 2.40x`), icon size (`24px – 128px`), and spacing (`0px – 32px`).

### 🎨 Themes, Transparency & Visual Polish
- **0% to 100% Opacity**: Set `0%` for a pure floating-icon dock with zero background box, or blend with glassmorphism themes.
- **Built-in & Custom Themes**: Includes `Obsidian Glass`, `Frosted Light`, `Cyber Neon`, `Emerald Velvet`, `Crimson Sunset`, and custom PNG theme backgrounds.
- **Live Icon Reflections**: Optional real-time icon reflections beneath dock items.
- **Colorize User Interface**: Live RGB tinting for the Preferences banner.

### 🗂️ Containers & Drag-and-Drop
- **Drag & Drop Add**: Drop `.exe`, `.lnk`, `.url`, or folders directly onto any dock.
- **Drag-Off-to-Remove & Reorder**: Drag any icon outside the dock to remove it, or drag along the dock to reorder.
- **Drop Document on App**: Drop any document onto a pinned application icon to open it with that app.
- **Sub-Docks & Launch Pads**: Group items into nested sub-docks or launch multiple apps with one click.
- **Shelves & Drawers**: Multi-tabbed Shelves and slide-out Drawers with real-time search filtering.
- **Grid Stacks**: Pop-up 2D folder/item grids with instant search filtering.
- **Skinnable Context Menus**: Right-click `Dock Entry Properties` to edit labels, paths, arguments, or set custom `.png`/`.ico` icons (even for Recycle Bin!).

---

## 🛠️ Built-in Widgets & Utilities

| Category | Included Modules & Tools |
|---|---|
| **Live Widgets** | Clock, CPU & RAM Monitor, Network Speed (`↓/↑ KB/s`), Battery, Disk Meter, Moon Phase, Live Weather (Open-Meteo), Recycle Bin, Wanda Fortune |
| **Desktop Gadgets** | Draggable floating desktop widgets for Clock, CPU/RAM, and Weather |
| **Quick Search (`Alt+Space`)** | Instant Spotlight launcher for pinned apps, Start Menu apps, web search, and inline math (`=25*4`) |
| **Start Menu & Taskbar** | Optional custom Start Menu & Taskbar replacement bar + Screen Corner/Edge Hotspots |
| **Pro Utilities** | **Start Menu Organizer Pro**, **Font Browser**, **Alarm Manager & Task Scheduler**, and **1,080+ Tile Pack Browser** |
| **Backup & Restore** | Export/import `.zxbk` / `.json` backups and direct **Winstep `.wbk` backup import** |
| **Multi-Language UI** | English, Bangla (বাংলা), Arabic, French, German, Spanish |

---

## 🧑‍💻 Build from Source

### Prerequisites
- Windows 10 / 11 (x64)
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- *(Optional)* [Inno Setup 6](https://jrsoftware.org/isinfo.php) to compile `ZeNoxXtremeSetup.exe`

### Build & Publish
```powershell
# Build Release
dotnet build ZeNoxXtreme.csproj -c Release

# Publish standalone self-contained x64 binary
dotnet publish ZeNoxXtreme.csproj -c Release -r win-x64 --self-contained true -o publish
```

### Build Windows Installer
```powershell
iscc installer.iss
```

---

## 📁 Project Structure

```text
ZeNoxXtreme/
├── Assets/              # App icon (app.ico), 3D logo (logo.png), Themes, Wanda quotes, 1,080+ TilePack
├── Models/              # DockConfig, DockProfile, ShelfProfile, Gadgets, Hotspots, Alarms
├── Services/            # ConfigService (.zxbk & .wbk), Win32Interop, SystemMetrics, Theme, Localization, Hotspots
├── Views/               # DockWindow, SettingsWindow, DockEntryProperties, Shelf, GridStack, Spotlight, Tools
├── ZeNoxXtreme.csproj   # .NET 8 WPF project configuration
└── installer.iss        # Inno Setup 6 installer script
```

---

## 👤 Developer & Support

<p>
  <strong>MD SAMIUR RAHMAN TANIM</strong><br/>
  Software Developer • Pabna, Bangladesh
</p>

- 🌐 **Website**: [codewithtanim.is-a.dev](https://codewithtanim.is-a.dev/)
- 💻 **GitHub**: [github.com/CodeWithTanim](https://github.com/CodeWithTanim)
- 🔗 **LinkedIn**: [linkedin.com/in/codewithtanim](https://www.linkedin.com/in/codewithtanim/)
- 📸 **Instagram**: [@codewithtanim](https://www.instagram.com/codewithtanim/)
- 🐦 **X (Twitter)**: [@CodeWithTanim](https://x.com/CodeWithTanim/)
- 💬 **WhatsApp**: [+8801575120682](https://wa.me/8801575120682)

---

<div align="center">
  <sub>Copyright © 2026 MD SAMIUR RAHMAN TANIM. All Rights Reserved.</sub>
</div>
