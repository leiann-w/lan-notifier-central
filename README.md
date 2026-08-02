# LAN Notifier

LAN Notifier is a lightweight Windows desktop app for broadcasting short notifications to other computers on the same local network. It works without a central server, database, account, or cloud service.

## Features

- Sends notifications over the local network using UDP broadcast
- Shows the message, Windows username, computer name, and send time
- Runs quietly in the Windows system tray
- Starts automatically when the current user signs in
- Prevents multiple instances from running on the same computer
- Produces self-contained single-file executables for x64, x86, and ARM64 Windows
- Requires no external NuGet packages or hosted services

## Requirements

- Windows 10 or later
- All participating computers on the same subnet or VLAN
- UDP port `45873` allowed on Private networks

Published executables include the .NET runtime and all native libraries. Users do not need to install .NET or any other dependency.

## Getting started

1. Download `LanNotifier.exe` from the latest GitHub Release, or build it from source.
2. Copy the executable to a permanent location on each computer.
3. Run it once on each computer.
4. If Windows Firewall prompts for access, allow it on **Private networks**.
5. Enter a message and select **Send notification**.

Closing the main window keeps the application running in the system tray. Right-click the tray icon and choose **Exit** to stop it completely.

The app registers its current executable path in:

```text
HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run
```

Move the executable to its permanent location before the first run. If it is moved later, launch it again from the new location to update the startup entry.

## Build from source

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), then run:

```powershell
dotnet build .\LanNotifier\LanNotifier.csproj -c Release
```

Create self-contained executables for all supported Windows architectures:

```powershell
.\publish.ps1
```

The distributable files will be available in:

- `artifacts\win-x64\LanNotifier.exe` — most modern Intel/AMD Windows PCs
- `artifacts\win-x86\LanNotifier.exe` — 32-bit Windows PCs
- `artifacts\win-arm64\LanNotifier.exe` — ARM-based Windows PCs

You only need to distribute the executable matching the target computer. No installer or additional files are required.

## How it works

Each running instance listens for UDP datagrams on port `45873`. When a user sends a notification, the app calculates the broadcast address for every active IPv4 network adapter and sends the JSON message to each address. Duplicate message IDs are ignored by receivers.

UDP broadcast normally does not cross routers, so this design is intended for trusted computers on a single local subnet.

## Security considerations

LAN Notifier is designed for trusted private networks. Messages are not encrypted or authenticated, and another device on the network could imitate a sender. Do not use it to transmit confidential data or expose UDP port `45873` to public networks.

## License

Licensed under the [MIT License](LICENSE).
