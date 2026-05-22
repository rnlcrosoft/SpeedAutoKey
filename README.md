# SpeedAutoKey

SpeedAutoKey is a Windows desktop application for sending repeated keyboard input with a configurable activation key.

It supports hold and toggle activation modes, key combinations, rate control, random timing, and press limits.

<img src="hero.png" alt="SpeedAutoKey Windows keyboard automation app" width="100%" />

## Download

Download `SpeedAutoKey-win-x64.exe` from the [latest GitHub Release](https://github.com/rnlcrosoft/SpeedAutoKey/releases/latest) and run it.

## How It Works

- Select an activation key or key combination.
- Select the target key or key combination to send.
- Choose `hold` to send while the activation key is held.
- Choose `toggle` to start and stop sending with each activation key press.
- Set the key rate, key duty cycle, random timing, and optional key limit.
- Save settings locally under `%AppData%\SpeedAutoKey`.

## Controls

| Control                  | Meaning                                                                                                                                        |
| ------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------- |
| `Activation Key`         | Key or key combination that starts and stops sending. The trigger key is suppressed only when the full activation combination is pressed.      |
| `Target Key`             | Key or key combination sent repeatedly.                                                                                                        |
| `hold`                   | Sends keys only while the activation key is physically held.                                                                                   |
| `toggle`                 | Starts sending on one activation press and stops on the next activation press.                                                                 |
| `Keys per second`        | Number of complete key down/up cycles per second. The allowed range is `0.1` to `100000`.                                                      |
| `unlimited`              | Ignores `Keys per second`, `random`, and `Key duty cycle`, then sends key down/up cycles as fast as the app and foreground window can process. |
| `random`                 | Randomizes each cycle length to `65%` to `135%` of the configured rate period. The average stays close to the configured rate.                 |
| `Key duty cycle`         | Percentage of each cycle spent holding the target key down before releasing it. The allowed range is `1%` to `99%`.                            |
| `Key limit`              | Stops after `Maximum` complete key press cycles when enabled. A maximum of `0` sends nothing.                                                  |
| `Autostart with Windows` | Registers the app in the current user's Windows startup entries.                                                                               |

## Build

Requirements:

- .NET 10 SDK
- Windows 10/11 x64 target

The app is a Windows x64 executable. End users should download the self-contained executable from Releases; building from source requires the .NET 10 SDK.

From Windows PowerShell:

```powershell
dotnet build .\SpeedAutoKey.sln -c Release

dotnet publish .\src\SpeedAutoKey\SpeedAutoKey.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:EnableCompressionInSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:PublishReadyToRun=false `
  -p:DebugType=none `
  -p:DebugSymbols=false `
  -o .\.build\publish
```

The published executable is written to `.build/publish/SpeedAutoKey.exe`.

For release checks, run:

```powershell
dotnet build .\SpeedAutoKey.sln -c Release
dotnet format .\SpeedAutoKey.sln --verify-no-changes
```

## Release

GitHub Releases are created from tags.

```powershell
git tag v1.0.0
git push origin v1.0.0
```

The release workflow builds `SpeedAutoKey-win-x64.exe` and uploads it with a SHA256 checksum.

## License

MIT
