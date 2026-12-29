# Midnight Desktop 1.1 — Windows installer project

The **user-facing deliverable** after a Windows build is one file: `MidnightDesktop-Setup-x64.exe`. It includes the .NET runtime and a 1920 × 1080 blue image for offline fallback. It installs for the current user, creates an uninstall entry, selects a sign-in shortcut by default (which can be unchecked), and can launch at the end. No compiler is needed on the user's PC.

Version 1.1 can also synchronize the displayed picture from the public GitHub repository. It checks `wallpaper/current.json` on launch and every 5 minutes while running. When its digest changes, it downloads and validates `wallpaper/current.png` and swaps the image without restarting or reattaching the desktop window. It only downloads image data; it does not download or execute new program code.

## Build on Windows

The build machine needs .NET 10 SDK and Inno Setup 6/7. In PowerShell, run `./build.ps1`. The single setup file appears in `artifacts/installer/`. Alternatively, run the repository's `Build Midnight Desktop installer` workflow and download the `MidnightDesktop-Setup-x64` artifact. GitHub's Windows runner does not represent the managed office desktop, so the installer must still be tested on the target Windows 11 PC.

## Install and test

1. Right-click the existing Midnight tray icon and choose **Thoát** before upgrading. If an old `.cmd` prototype still has a Startup shortcut, remove that old shortcut.
2. Double-click `MidnightDesktop-Setup-x64.exe` and finish the wizard. This unsigned prototype may be blocked by a company policy; in that case stop and ask IT, rather than disabling protection.
3. The included blue image should appear beneath desktop icons. Open another application, press **Win+D**, and verify that the blue image remains. Smooth remains a separate taskbar application.
4. Right-click the Midnight tray icon to choose **Đổi ảnh từ máy...**, **Ảnh từ GitHub (tự cập nhật)**, or **Đồng bộ GitHub ngay**. The first option keeps a local choice until the GitHub option is selected again. The tray also offers retry, log, hide, and quit. `Midnight Desktop` appears in Windows Installed apps for uninstall.
5. Start at sign-in is selected by default in the installer. You can uncheck it during the first test and enable it later using a shortcut in your Startup folder.

The log is written before the app attempts to draw a desktop image: `%LOCALAPPDATA%\MidnightDesktop\midnight.log`. A failure to attach keeps the tray running and shows an error. The app does not edit the Windows wallpaper registry or system setting. If the network is unavailable, it keeps the previous downloaded image or falls back to the image embedded in the EXE. Version 1.0's selected `%LOCALAPPDATA%\MidnightDesktop\wallpaper.png` is preserved as the local choice during an upgrade.

## Publish a new synchronized image

Replace `wallpaper/current.png` with the edited PNG (up to 20 MB, up to 8192 pixels per side and 33 megapixels). Set the SHA-256 digest in `wallpaper/current.json` to the new file's hash. Commit both files together. The app checks the manifest every 5 minutes and verifies the image before displaying it. Its cached copy is `%LOCALAPPDATA%\MidnightDesktop\github-wallpaper.png`. This public repository makes every uploaded picture publicly visible; do not put confidential office material in it. Updating the built-in offline fallback inside the EXE still requires a new installer, but changing the synchronized picture does not.

## Important technical limit

The shell window composition used for a desktop image is **not a documented Windows wallpaper API**. This code finds Explorer's icon view, attaches a layered child window below it, and checks the layer every two seconds. Modern Windows 11 and older Explorer arrangements are handled separately. It may still fail after an update, with HDR/slideshow configurations, or under a company restriction. The build workflow verifies that the EXE and setup package compile, but only a real Win+D test on the managed machine can establish the intended behavior. An organization-enforced wallpaper can prevent a normal wallpaper change; this program does not change that policy.

The setup is per-user and does not need administrator privileges by design. Company application control or SmartScreen may still block an unsigned custom EXE. This repository does not contain a signed or prebuilt installer.
