# EdgeBridge

Play XInput games with a **DualSense Edge connected over USB**. EdgeBridge reads the controller and sends the mapped buttons, sticks and triggers to a virtual Xbox 360 controller on Windows. It works independently of Steam and DS4Windows.

[**Download EdgeBridge Setup for Windows x64**](https://github.com/gnspanos/EdgeBridge/releases/download/v1.1.1/EdgeBridge-1.1.1-Setup-x64.exe) · [Portable ZIP and checksums](https://github.com/gnspanos/EdgeBridge/releases/latest) · [Report a problem](https://github.com/gnspanos/EdgeBridge/issues)

## Why I built EdgeBridge

After a Silver Palace update, my DualSense Edge still passed Steam's controller test, but the game stopped responding to it. I wanted to plug in my controller, open the game from its usual shortcut and play. That's why I built EdgeBridge.

**I was able to play without rebooting.** EdgeBridge doesn't require a restart of its own. Unlike the [DS4Windows Nexus setup](https://github.com/hbashton/DS4Windows/blob/main/docs/getting-started.md), which uses VIIPER and USB/IP, EdgeBridge uses ViGEmBus. If Windows requests a restart after a driver installation, Setup tells you and lets you choose when. It never reboots your PC automatically.

![EdgeBridge dashboard with USB status, analog sticks, triggers and Xbox button preview](dashboard.png)

## First run

1. Run **EdgeBridge-1.1.1-Setup-x64.exe** on x64 Windows 10 or 11 with .NET Framework 4.8 or newer. The community installer and app are unsigned. Setup creates a Start menu shortcut and offers an optional desktop shortcut.
2. Setup keeps your installed **ViGEmBus** driver. If it is missing, Setup needs internet access to download the [official 1.22.0 installer](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0). It checks the SHA-256 hash before asking for administrator approval for **Nefarius Software Solutions e.U.** This shared driver provides Xbox output. Its developer has [ended maintenance](https://docs.nefarius.at/projects/ViGEm/End-of-Life/).
3. Plug in a DualSense Edge with a USB data cable and open EdgeBridge. Look for **USB LIVE**. Try the sticks and buttons.
4. Choose **Start Xbox**. When the dashboard shows **Xbox 360 output active**, launch your game. Keep EdgeBridge open or minimized. Expect Xbox prompts.

**Portable option** — Extract the ZIP and open EdgeBridge.exe. The portable app does not install drivers. USB preview works without ViGEmBus. Xbox output needs the driver.

Tested with a wired DualSense Edge in Silver Palace. This is an independent community project. Compatibility with other games and future game updates can vary.

## Automatic startup for Silver Palace

Select **Start Xbox output with Silver Palace** once. You can then close the dashboard and use your normal game shortcut. The tray watcher starts immediately and at subsequent Windows sign-ins. It checks for the Silver Palace game client in your session every 1.5 seconds. Opening just the launcher does not start emulation.

When the client starts, EdgeBridge opens minimized and starts Xbox output once the controller connects. It waits about 12 seconds after the game exits before closing an automatically opened dashboard. A dashboard you opened yourself stays open. If you already started output manually, it stays on. To stop early, press **Stop output** or close the dashboard.

Clear the checkbox or right-click the tray icon and choose **Disable Silver Palace startup** before moving or removing the app. This removes its current-user Windows Run entry. **Exit watcher until next sign-in** only pauses the watcher. To resume early, toggle the checkbox off and on.

## Controls

| DualSense Edge | Xbox 360 |
| --- | --- |
| Cross, Circle, Square, Triangle | A, B, X, Y |
| L1, R1 | LB, RB |
| L2, R2 | Analog LT, RT |
| Left and right sticks, L3 and R3 | Left and right sticks and clicks |
| D-pad | D-pad |
| Create, Options, PS | Back, Start, Guide |

One wired Edge (USB 054C:0DF2) is supported. The standard DualSense, Bluetooth, touchpad gestures, gyro, adaptive triggers, vibration and separate paddle bindings are outside this release. Hardware profiles can map paddles to regular buttons.

## Troubleshooting

- **Waiting for USB** — Check the cable and USB port. If HidHide is enabled, allow the exact path to EdgeBridge.exe. The app does not configure HidHide.
- **No input in game** — Check for an Xbox 360 controller in Windows Game Controllers (`joy.cpl`). Try starting Xbox output manually before launching the game. Close other input translators if you get duplicate controls.
- **Cable disconnected** — Output stops when the USB signal is lost. In manual mode, reconnect and choose Start Xbox again. Automatic mode retries while the game is running.
- **Updating or removing** — Close the dashboard and run Setup again to update. Use Windows Settings → Apps → Installed apps to remove EdgeBridge. The uninstaller keeps the shared ViGEmBus driver. If switching from a portable copy in a different folder, turn off its watcher before installing, then re-enable automatic startup in the new copy.

## Build from source

Use x64 Windows with .NET Framework 4.8, PowerShell and Visual Studio Build Tools with the Roslyn C# compiler. Run `.\Build.ps1` in the repository root. If needed, pass `-Compiler` with the path to Roslyn's csc.exe. The first build downloads [Nefarius.ViGEm.Client 1.21.256](https://www.nuget.org/packages/Nefarius.ViGEm.Client/1.21.256) from NuGet and checks both package and DLL hashes. The app embeds the client. The build also runs mapping and game-session tests. Run `.\Probe.exe 10` for a ten-second read-only USB check.

To build the installer after building the app, run `ISCC.exe EdgeBridge.iss` with [Inno Setup 7.1.1](https://jrsoftware.org/inno-setup/downloads). Output goes to `dist`. Setup pins the driver to the [WinGet 1.22.0 checksum](https://github.com/microsoft/winget-pkgs/blob/master/manifests/v/ViGEm/ViGEmBus/1.22.0/ViGEm.ViGEmBus.installer.yaml).

EdgeBridge processes controller reports locally. It has no telemetry, game file changes, game process injection or network service. The optional watcher checks process names and session IDs. Its only startup setting is the `EdgeBridge.SilverPalace` value in the current user's Windows Run key.

[MIT license](LICENSE) · [Third-party notices](NOTICE.txt)
