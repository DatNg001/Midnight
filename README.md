# Midnight Desktop 1.0 — Windows installer project

This is a fresh application and an Inno Setup installer, not the earlier `.cmd` prototype. The **user-facing deliverable** after a Windows build is one file: `MidnightDesktop-Setup-x64.exe`. The installer includes the .NET runtime and the 1920 × 1080 blue Midnight picture. It installs for the current user, creates an uninstall entry, selects a sign-in shortcut by default (which can be unchecked), and can launch the application at the end. No compiler is needed on the user's PC.

## Build on Windows

The build machine needs .NET 10 SDK and Inno Setup 6/7. In PowerShell, run `./build.ps1`. The single setup file appears in `artifacts/installer/`. Alternatively, run the repository's `Build Midnight Desktop installer` workflow and download the `MidnightDesktop-Setup-x64` artifact. GitHub's Windows runner does not represent the managed office desktop, so the installer must still be tested on the target Windows 11 PC.

## Install and test

1. Close the old Midnight prototype if it is still running. If an old Startup shortcut exists, remove it so only the new application starts after sign-in.
2. Double-click `MidnightDesktop-Setup-x64.exe` and finish the wizard. This unsigned prototype may be blocked by a company policy; in that case stop and ask IT, rather than disabling protection.
3. The included blue image should appear beneath desktop icons. Open another application, press **Win+D**, and verify that the blue image remains. Smooth remains a separate taskbar application.
4. Right-click the Midnight tray icon to change the picture, retry after Explorer restarts, read the log, hide the image, or quit. `Midnight Desktop` appears in Windows Installed apps for uninstall.
5. Start at sign-in is selected by default in the installer. You can uncheck it during the first test and enable it later using a shortcut in your Startup folder.

The log is written before the app attempts to draw a desktop image: `%LOCALAPPDATA%\MidnightDesktop\midnight.log`. A failure to attach keeps the tray running and shows an error; it does not claim that installation succeeded visually. The app does not edit the Windows wallpaper registry or system setting.

## Important technical limit

The shell window composition used for a desktop image is **not a documented Windows wallpaper API**. This code finds Explorer's icon view, attaches a layered child window below it, and checks the layer every two seconds. Modern Windows 11 and older Explorer arrangements are handled separately. It may still fail after an update, with HDR/slideshow configurations, or under a company restriction. The build workflow verifies that the EXE and setup package compile, but only a real Win+D test on the managed machine can establish the intended behavior. An organization-enforced wallpaper can prevent a normal wallpaper change; this program does not change that policy.

The setup is per-user and does not need administrator privileges by design. Company application control or SmartScreen may still block an unsigned custom EXE. This repository does not contain a signed or prebuilt installer.
