# HelpDesk Pro Tools

IT help-desk toolkit for running admin tasks against domain PCs.
Avalonia UI 12 · .NET 10 · MVVM (CommunityToolkit.Mvvm) · Designed by Hiram Martinez.

## Download

**[Download the latest release](https://github.com/hiramatx/HelpDesk-Pro-Tools/releases/latest)** (Windows x64 zip)

Extract the zip and run `HelpDeskProTools.exe`, then log in with your admin account (see [App login](#app-login)). The release is self-contained (.NET is included), so nothing needs to be installed, and it can run straight from a file share.

## Features

The main window opens as tall as the monitor's usable area (screen minus taskbar); on short screens the cards scroll.

| Card | What it does |
|---|---|
| **Header** | Light / dark theme toggle (neutral grey), the account the app runs as with a dot (green = member of Domain Admins, red = not). Hover the name to see the Windows user too |
| **Remote PC** | Editable PC name box with saved history (last 30, stored in `%AppData%\HelpDeskProTools\settings.json`). **Get PC Details** (or Enter) opens the details window |
| **Remote Tools** | SFC Scan, Remote PS, Cleanup Temp Folders, Download Log Files, Ping, c$ Share, Remote Assist, Remote Admin (RDP), Process Manager, Reboot (with confirmation), Add / Remove Temporary Admin, Add Remote Desktop, Send Message, Computer Management. Every tool except Remove Temporary Admin checks that a valid PC name is entered first |
| **Local Tools** | AD Users & Computers, Windows Terminal |
| **Scripts** | Tabs (listed in `site.json`) built from `scripts.json`; each entry becomes a button that opens the `.ps1` in Windows PowerShell (`powershell.exe`) |

### App login

Double-click the exe or a shortcut and a login box opens. Log in with the account to run the tools as (e.g. `CORP\jdoe-adm`, `jdoe-adm` or a UPN): the app starts again as that account, the same way "Run as different user" does, and the login box closes. **Run as &lt;you&gt; instead** opens the app as the Windows user without logging in. Starting the app with "Run as different user" still works and skips the box.

- **Keep me logged in** saves the login in Windows Credential Manager (entry `HelpDeskProTools/AppLogin`, encrypted by Windows for your Windows account on this PC). Next time the app starts as that account straight away, without the box. `settings.json` only keeps the last user name and the checkbox state, never the password.
- **Hold Shift** while starting the app to get the box anyway (to use another account, or untick Keep me logged in to forget the saved login).
- If the saved password stops working (changed, expired, account locked) it is deleted and the box opens with the reason, so an old password isn't retried on every start.
- The account needs read access to the app's folder (matters when it runs from a file share).
- The header shows the account the app runs as, with a green dot when it is in **Domain Admins** (checked in AD, nested groups count, matched by SID so a renamed group still works) and red when it isn't or AD can't be reached (hover the dot for why). Hover the name to see the Windows user too.

### How each remote tool runs

| Tool | Implementation |
|---|---|
| SFC Scan | `Invoke-Command` → `DISM /RestoreHealth` + `sfc /scannow`, output streamed live into a pop-up (the only one using PowerShell because DISM and SFC have no managed API). DISM takes its repair files from Windows Update unless `dismSource` in `site.json` names your own source files |
| Cleanup Temp Folders | C# over `\\PC\c$`: Windows Temp, each user's Temp, Recycle Bin, Edge and Chrome caches, with a freed-space report. Junctions and symbolic links are never followed |
| Download Log Files | C# `EventLogSession` exports System/Application/Setup `.evtx` on the PC, then copies them plus CBS, DISM, Panther and CCM logs to `Desktop\RemoteLogs\PC_timestamp` |
| Ping PC | C# `Ping` + DNS lookup, continuous (like `ping -t`) with timestamps until **Stop**, then shows statistics |
| Process Manager | C# WMI `Win32_Process`: name, PID, user, memory (working set) and description/publisher (read from the exe over `\\PC\c$`). Filter box, click a column header to sort. **Show Microsoft services** (off by default) shows Windows and Microsoft background processes: Microsoft exes in the Windows folder or running as SYSTEM / LOCAL SERVICE / NETWORK SERVICE, plus System and protected system processes. Microsoft apps the user runs (Outlook, Teams, Edge) and `explorer.exe` are always shown. **End Task** (or Delete) ends the selected process with `Win32_Process.Terminate` after a confirmation (System and System Idle Process can't be ended); F5 refreshes |
| Reboot PC | C# WMI `Win32_OperatingSystem.Win32Shutdown` (forced restart), then watches the PC go offline and come back |
| Add Temporary Admin | Adds a domain user (`jdoe` = your own domain, or `DOMAIN\jdoe`) to the local Administrators group via `WinNT://PC/Administrators` and logs date, PC and user in `temp_admin_users.json`. A user who was already an admin is not logged |
| Remove Temporary Admin | Lists every entry in `temp_admin_users.json` (any PC); removes the selected users from Administrators on their PC and from the file. An entry whose removal fails (e.g. PC offline) stays in the file |
| Add Remote Desktop | Adds a domain user to the local Remote Desktop Users and/or Direct Access group (named in `site.json`) on the PC |
| Send Message | `msg.exe * /server:PC` (gives up after 30 seconds if the PC doesn't answer) |
| Remote PS | `pwsh` → `Enter-PSSession` |
| c$ Share | Opens [Dockett](https://github.com/hiramatx/dockett), a dual pane file manager, with the Windows logged-in user's profile on this PC (e.g. `C:\Users\d.smith`, even when the app runs as another account) on the left and `\\PC\c$` on the right. Dockett runs as the account the app runs as, also when the app is started with "Run as different user". The build downloads Dockett's portable release (pinned version, SHA-256 checked) into `Tools\Dockett\` next to the exe; without it the button opens two folder windows instead |
| Remote Assist / Remote Admin / Computer Mgmt | `msra /offerra`, `mstsc /admin`, `compmgmt.msc /computer:` |

The main window fills the right half of its screen and **PC Details** opens filling the left half of the same screen (taskbar excluded). Data comes from WMI via `System.Management`, remote registry via the Remote Registry service when it is reachable (otherwise WMI `StdRegProv`, which works without the service), the `c$` share and AD via `System.DirectoryServices`. The sections are read in parallel and each card fills in as soon as its data arrives; the header shows how long the whole load took (hover it for the time of each section):

| Section | Fields |
|---|---|
| Utilization | Liquid-fill gauges for CPU / RAM / C: (green up to 50%, yellow 51-85%, red 86-100%) |
| PC | Name, model, OS with version and build (e.g. 25H2), serial, UAC/LUA, domain controller, IP (orange on the ranges listed in `site.json`, green otherwise), network speed in Gbits/sec, last boot, uptime (green / yellow / red; 48 h and 96 h by default, set in `site.json`), OU |
| Users | Logged-in user (no domain) and OU, console or remote (RDP), members of local Administrators, Remote Desktop Users and the Direct Access group (local group, or the AD group if there is no local one), minus anyone in `excluded_users.json`. Names are shown without the domain; local admins are red, Remote Desktop and Direct Access members orange |
| Hardware | Processor, total RAM, RAM sticks per slot, MAC, each video card (minus those in `excluded_video_cards.json`), monitor (name, resolution) and fixed drive (total / used / free) |
| Software | Programs listed in `software.json`, coloured against `baselines.json` (green = up to date, red = outdated or required but missing, orange = couldn't check; hover for details), plus GPO system and user dates: when Group Policy last applied to the PC and the logged-in user (green within the last 7 days by default, today included; red otherwise) |
| Device Manager | Devices with errors, if any |

## Requirements on the admin PC / targets

- Domain-joined workstation, app logged in as your admin account
- RSAT: Active Directory tools (for **AD Console**)
- PowerShell 7 (`pwsh`) recommended; Windows PowerShell 5.1 is used as a fallback
- Targets: WinRM enabled (SFC Scan, Remote PS), admin share `c$`, WMI/RPC reachable through the firewall
- **Send Message**: the target needs `HKLM\SYSTEM\CurrentControlSet\Control\Terminal Server\AllowRemoteRPC = 1`

## Config folder

All settings files live in `Config\` next to `HelpDeskProTools.exe`. When the app runs from a file share, everyone uses the same files. Each file explains its options in comments at the top.

| File | Controls |
|---|---|
| `site.json` | Everything specific to your organization: Direct Access group, highlighted IP ranges, uptime and Group Policy thresholds, DISM repair source, Scripts tabs. Read at startup |
| `scripts.json` | Script buttons in the Scripts tabs. Edit it from the app (**Edit scripts.json**) and press **Reload** |
| `software.json` | Programs in the PC Details Software card, and where to find each version |
| `baselines.json` | Minimum version per program (green / red colouring) |
| `excluded_users.json` | Members hidden from the Local Admin / Remote Desktop / Direct Access lists |
| `excluded_video_cards.json` | Video cards hidden from the Hardware card (e.g. virtual display adapters) |
| `temp_admin_users.json` | Written by the app: users added with **Add Temporary Admin** (date, PC, user). Created on first use; keep it when upgrading |

Changes to `software.json`, `baselines.json` and the two `excluded_*.json` files apply the next time PC Details is opened or refreshed. Changes to `site.json` apply after restarting the app. PC-name history and the theme choice stay per user in `%AppData%\HelpDeskProTools\settings.json`; unexpected errors are recorded in `crash.log` in the same folder.

### site.json

```jsonc
{
  "directAccessGroup": "Direct Access Users",
  "highlightIpPrefixes": [ "10.99." ],      // these IPs show in orange; [] = no colouring
  "uptimeCautionHours": 48,                // yellow above this
  "uptimeBadHours": 96,                    // red above this
  "gpoFreshDays": 7,
  "dismSource": "wim:C:\\Sources\\install.wim:1",   // SFC Scan repair source; "" = Windows Update
  "dismLimitAccess": true,                 // with a source: don't contact Windows Update
  "scriptTabs": [ "Testing", "Tools", "Fixes", "Utilities", "Installs" ]
}
```

Every value is optional; a missing file or value uses the built-in default. `dismSource` is DISM's `/Source` as seen from the remote PC: `wim:<file>:<index>`, `esd:<file>:<index>` or a folder, matching the PC's Windows version and build.

### scripts.json

```jsonc
{
  "Tools": [
    {
      "name": "Get Installed Apps",
      "path": "Scripts\\Tools\\Get-Apps.ps1",   // absolute, UNC or relative to the exe's folder
      "arguments": "-ComputerName {PC}",           // optional; {PC} = current Remote PC
      "description": "Tooltip text"                // optional
    }
  ]
}
```

A category name that isn't listed in `scriptTabs` in `site.json` becomes an extra tab at the end.

`path` can also be an `https://` URL:

```jsonc
{
  "name": "Fix Spooler",
  "path": "https://raw.githubusercontent.com/you/scripts/main/Fix-Spooler.ps1",
  "arguments": "-ComputerName {PC}"
}
```

- A URL ending in `.ps1` is downloaded to `%TEMP%\HelpDeskProTools\Scripts` on every click and run like a local script, with the same `arguments` and `{PC}`. Use a link to the raw file (e.g. `raw.githubusercontent.com`), not to a web page that shows it.
- Any other URL (a web page, a KB article) opens in the default browser.
- Only `https://` is accepted. The script runs with `-ExecutionPolicy Bypass` as your admin account, so only point it at a source you control.

### software.json

Each program is checked in this order, and the first source that finds a version wins:

| Option | Finds the version from |
|---|---|
| `builtIn: "Office"` | Microsoft 365 / Click-to-Run or MSI Office (product, version and channel) |
| `files` | The version of an exe on the PC (`C:\...` is read through `\\PC\c$`) |
| `registry` | An HKLM value: `{ "key": "SOFTWARE\\...", "value": "pv" }` |
| `content` | Text inside a file: `{ "path": "C:\\...\\version.txt", "pattern": "Version=([0-9.]+)" }`; the part in `( )` is the version |
| `uninstall` | The start of the Programs & Features name, e.g. `"Zoom"` |

`"required": true` shows "Not installed" in red instead of normal text.

Two more options:
- `"label"` shows that text exactly, instead of "<name> Version".
- `"process": "nschill.exe"` checks for a running process instead of a version. If it's running, it shows **Running / user** in green (several users are comma-separated). If not, it shows **NA / NA** in red.

```jsonc
{ "name": "NSCHILL", "label": "NSCHILL status/user", "process": "nschill.exe" }
```

```jsonc
{ "software": [
  { "name": "Chrome", "files": [ "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe" ] },
  { "name": "MS Office", "builtIn": "Office" },
  { "name": "Zoom", "uninstall": "Zoom Workplace" },
  { "name": "Vendor Agent", "required": true,
    "content": { "path": "C:\\ProgramData\\Vendor\\Agent\\version.txt", "pattern": "Version\\s*=\\s*([0-9.]+)" } }
] }
```

### baselines.json

```jsonc
{ "Chrome": "150.0.0.0", "MS Office": "16.0.19000.0", "Vendor Agent": "4.10.0" }
```

Keys are the `name` values from `software.json`. Versions compare number by number (4.10.2 is newer than 4.9.8).

### excluded_users.json

```jsonc
{
  "allGroups": [ "Domain Admins", "S-1-5-21-*" ],   // hidden from every list
  "localAdmins": [ "Administrator" ],
  "remoteDesktopUsers": [],
  "directAccessUsers": []
}
```

Not case-sensitive. `Domain Admins` also matches `CORP\Domain Admins`, and `*` is a wildcard.

### excluded_video_cards.json

```jsonc
{ "excluded": [ "Microsoft Basic Display Adapter", "*Remote Display*", "Citrix*" ] }
```

Not case-sensitive, and `*` is a wildcard.

## Project layout

```
Controls/     LiquidFillGauge (custom-drawn animated gauge)
Models/       AppSettings, PcDetails, ScriptEntry, ConfigModels (software / exclusions / site)
Services/     RemoteOperations, PcInfoService, SoftwareInventoryService, ActiveDirectoryService,
              LocalGroupService, TempAdminLog, UserExclusions, RemoteRegistry, ProcessLauncher, DialogService,
              SettingsService, ScriptCatalogService, ConfigFiles, SiteSettings, ThemeService, WmiHelper, AppIcon,
              RemoteProcessManager, RemoteProcessList, RemotePath, AccountName, HostName, Wildcard, CrashLog
ViewModels/   MainViewModel, PcDetailsViewModel, OutputViewModel, SendMessageViewModel, ScriptCategoryViewModel,
              AddTempAdminViewModel, RemoveTempAdminViewModel, AddRemoteDesktopViewModel, ProcessManagerViewModel
Views/        MainWindow, PcDetailsWindow, OutputWindow, SendMessageWindow, MessageDialog,
              AddTempAdminWindow, RemoveTempAdminWindow, AddRemoteDesktopWindow, ProcessManagerWindow
Themes/       AppStyles.axaml (cards, flat buttons, tabs); theme colours are in App.axaml
Config/       site.json, scripts.json, software.json, baselines.json, excluded_users.json, excluded_video_cards.json (copied next to the exe)
Scripts/      Sample .ps1 files referenced by scripts.json
Resources/    hdpt.ico app icon (window, taskbar and exe; falls back to Assets\ when missing)
```
