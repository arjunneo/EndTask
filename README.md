# EndTask — Process Manager

A professional WPF application for Windows that displays all running GUI processes as thumbnail icon tiles, letting you end any process with a single click — similar to "End Task" in Windows Task Manager, but visual and instantly accessible.

---

## Features

| Feature | Details |
|---|---|
| **Live process tiles** | All visible GUI processes shown as icon tiles with the app's real icon |
| **Per-window tiles** | If an app has two open windows (e.g. two Notepad windows), each window gets its own tile |
| **One-click end** | Hover over a tile → click the **✕** button → the process is closed gracefully (WM_CLOSE), then force-killed if it doesn't respond within 5 s |
| **Auto-refresh** | Configurable auto-refresh (3 / 5 / 10 / 15 / 30 s) keeps the tile grid in sync with the OS |
| **Search** | Instant filter by name — Ctrl+F to jump to the search box, Esc to clear |
| **Dark theme** | Modern dark UI with accent colors, drop shadows, and smooth animations |
| **Microsoft Store ready** | Ships as an MSIX package with `runFullTrust` capability |

---

## Architecture

```
EndTask/
├── Controls/
│   └── ProcessTile.xaml(.cs)       — Single tile UserControl
├── Converters/
│   └── Converters.cs               — Value converters (Visibility, Null checks)
├── Helpers/
│   └── NativeMethods.cs            — P/Invoke (EnumWindows, SHGetFileInfo, …)
├── Models/
│   └── ProcessInfo.cs              — Plain data record
├── Services/
│   ├── Interfaces/                 — Abstractions (DI-friendly)
│   ├── IconExtractorService.cs     — Shell32 icon extraction with LRU cache
│   └── ProcessMonitorService.cs    — EnumWindows → ProcessInfo list
├── Themes/
│   ├── Colors.xaml                 — Palette
│   └── Styles.xaml                 — Control styles
├── ViewModels/
│   ├── MainViewModel.cs            — Root VM (collection + timer + search)
│   └── ProcessViewModel.cs        — Per-tile VM (hover, end command)
├── App.xaml(.cs)                   — DI container wiring
└── MainWindow.xaml(.cs)            — Shell with custom chrome
EndTask.Package/
├── Package.appxmanifest            — MSIX manifest (runFullTrust)
└── EndTask.Package.wapproj         — Windows Application Packaging project
```

---

## Building

### Prerequisites
- Visual Studio 2022 (17.8+) with **".NET desktop development"** workload
- Windows 10 SDK 10.0.19041 or later
- .NET 8 SDK

### Run (debug)
```
dotnet run --project EndTask/EndTask.csproj
```

### Build MSIX for Store
1. Open **EndTask.sln** in Visual Studio.
2. Set the active project to **EndTask.Package**.
3. Select **Release | x64** (or x86).
4. Right-click **EndTask.Package** → **Publish** → **Create App Packages**.
5. Follow the Store-upload wizard.

---

## Keyboard shortcuts

| Shortcut | Action |
|---|---|
| **F5** | Refresh now |
| **Ctrl+F** | Focus search box |
| **Esc** | Clear search |

---

## License

MIT — see `LICENSE` for details.
