<p align="center"><img src="edgebridge-mark.png" width="80" height="80" alt=""></p>
<h1 align="center">EdgeBridge</h1>
<p align="center"><strong>Play Silver Palace on PC with a wired DualSense Edge</strong></p>
<p align="center">
  <a href="https://github.com/gnspanos/EdgeBridge/releases/download/v1.1.1/EdgeBridge-1.1.1-Setup-x64.exe"><strong>Download Windows installer</strong></a> ·
  <a href="https://github.com/gnspanos/EdgeBridge/releases/download/v1.1.1/EdgeBridge-1.1.1-win-x64.zip">Portable ZIP</a> ·
  <a href="https://github.com/gnspanos/EdgeBridge/releases/latest">Release notes &amp; checksums</a>
</p>

EdgeBridge is a free, open-source Windows app that makes your **DualSense Edge** appear as an Xbox 360 controller. Launch Silver Palace from its usual shortcut without Steam Input or DS4Windows. Games that use XInput see the virtual controller and display Xbox button prompts.

**Before downloading** — You need a DualSense **Edge**, a USB data cable and 64-bit Windows 10 or 11 (x64). The standard PS5 DualSense and Bluetooth connections are unsupported.

[Quick start](#quick-start) · [Automatic startup](#automatic-startup-for-silver-palace) · [Button mapping](#controls) · [Troubleshooting](#troubleshooting) · [Report a problem](https://github.com/gnspanos/EdgeBridge/issues)

## Quick start

1. **Run the installer.** Setup keeps an existing ViGEmBus driver. If it's missing, Setup downloads the [official driver](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0), checks its SHA-256 hash and asks for Windows administrator approval for **Nefarius Software Solutions e.U.**
2. **Connect the Edge by USB.** Open EdgeBridge and look for **USB LIVE**. Move a stick to check that the dashboard responds.
3. **Select Start Xbox.** Once you see **Xbox 360 output active**, leave EdgeBridge open or minimized and launch Silver Palace. For automatic startup, [enable the watcher](#automatic-startup-for-silver-palace).

![EdgeBridge dashboard showing stick positions, Xbox button mappings and the Silver Palace startup option](dashboard.png)

### Which download should I use?

| Download | Best for | Driver setup |
| --- | --- | --- |
| Windows installer | First install or updating an installed copy | Installs ViGEmBus if missing. Adds a Start menu shortcut and optional desktop shortcut. |
| Portable ZIP | Running from a folder or checking USB input first | Extract the ZIP and run EdgeBridge.exe. Preview works on its own. Xbox output requires ViGEmBus. |

Both versions require .NET Framework 4.8 or newer. EdgeBridge and its installer are unsigned. ViGEmBus 1.22.0 is a separate, signed system driver whose developer has [ended maintenance](https://docs.nefarius.at/projects/ViGEm/End-of-Life/). Setup needs internet access only to download a missing driver.

## Why I built EdgeBridge

After a Silver Palace update, my DualSense Edge still passed Steam's controller test, but the game stopped responding to it. I wanted to plug in my controller, open the game from its usual shortcut and play. That's why I built EdgeBridge.

**I was able to play without rebooting.** EdgeBridge itself doesn't require a restart. It uses ViGEmBus instead of the VIIPER and USB/IP setup used by [DS4Windows Nexus](https://github.com/hbashton/DS4Windows/blob/main/docs/getting-started.md). If Windows requests a restart after installing the driver, Setup tells you and leaves the timing to you.

I tested this with a wired DualSense Edge in Silver Palace. EdgeBridge is an independent community project. It reads the controller locally and leaves the game files alone. Other XInput games may work, but compatibility varies.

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

EdgeBridge reads one wired Edge (USB 054C:0DF2). Touchpad gestures, gyro, adaptive triggers, vibration and separate paddle bindings are unsupported. Hardware profiles can map paddles to regular buttons.

## Troubleshooting

- **Waiting for USB** — Check the cable and USB port. If HidHide is enabled, allow the exact path to EdgeBridge.exe. The app does not configure HidHide.
- **DualSense Edge works in Windows but Silver Palace ignores it** — Check for **Xbox 360 output active**. USB LIVE alone means EdgeBridge can read the controller. Press Windows + R, enter `joy.cpl` and open the Xbox 360 controller’s properties to test its buttons. If they respond, try launching the game again with Xbox output already active.
- **One press moves two menu items** — Close other controller translators and check whether the game is receiving both physical and virtual input.
- **Cable disconnected** — Output stops when the USB signal is lost. In manual mode, reconnect and choose Start Xbox again. Automatic mode retries while the game is running.
- **Updating or removing** — Close the dashboard and run Setup again to update. Use Windows Settings → Apps → Installed apps to remove EdgeBridge. The uninstaller keeps the shared ViGEmBus driver. If switching from a portable copy in a different folder, turn off its watcher before installing, then re-enable automatic startup in the new copy.

## Build from source

Use x64 Windows with .NET Framework 4.8, PowerShell and Visual Studio Build Tools with the Roslyn C# compiler. Run `.\Build.ps1` in the repository root. If needed, pass `-Compiler` with the path to Roslyn's csc.exe. The first build downloads [Nefarius.ViGEm.Client 1.21.256](https://www.nuget.org/packages/Nefarius.ViGEm.Client/1.21.256) from NuGet and checks both package and DLL hashes. The app embeds the client. The build also runs mapping and game-session tests. Run `.\Probe.exe 10` for a ten-second read-only USB check.

To build the installer after building the app, run `ISCC.exe EdgeBridge.iss` with [Inno Setup 7.1.1](https://jrsoftware.org/inno-setup/downloads). Output goes to `dist`. Setup pins the driver to the [WinGet 1.22.0 checksum](https://github.com/microsoft/winget-pkgs/blob/master/manifests/v/ViGEm/ViGEmBus/1.22.0/ViGEm.ViGEmBus.installer.yaml).

EdgeBridge processes controller reports locally. It has no telemetry, game file changes, game process injection or network service. The optional watcher checks process names and session IDs. Its only startup setting is the `EdgeBridge.SilverPalace` value in the current user's Windows Run key.

[MIT license](LICENSE) · [Third-party notices](NOTICE.txt)
