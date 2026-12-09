# MicWidget

MicWidget is a small Windows widget that shows whether your default microphone is muted. Click the widget or double-click its system tray icon to mute or unmute the microphone.

## Download and run

Download the Windows x64 ZIP from the [latest release](https://github.com/saym00n/MicWidget/releases/latest), extract it, and run `MicWidget.exe`. The release includes the .NET runtime.

The tray icon shows the current microphone status. Right-click it to show or hide the widget, change whether MicWidget starts with Windows, or exit the app. Autostart is enabled by default.

## Build from source

You need Windows 10 or 11 and the .NET 10 SDK or a later SDK that supports targeting .NET 10. Use the `dotnet` CLI, or open `MicWidget.slnx` in a version of Visual Studio that supports the SDK.

```sh
dotnet build MicWidget.csproj
dotnet run --project MicWidget.csproj
```

MicWidget uses WPF for the widget, Windows Forms for the system tray icon, and [NAudio](https://github.com/naudio/NAudio) to access the default recording device. It uses `System.Drawing` to convert PNG images into icons for `NotifyIcon`.

## Microphone icons

The project embeds `res/on.png` (unmuted) and `res/off.png` (muted) as WPF resources. To customize them, replace the PNGs and rebuild.

MicWidget loads the embedded images using WPF pack URIs. For example, `pack://application:,,,/res/on.png` identifies the unmuted icon. If an embedded image cannot be loaded, the app looks for the corresponding file in the `res` directory next to the executable. To include a fallback file in your build, set **Copy to Output Directory** to **Copy if newer** for that file in Visual Studio.

## Contributing

Issues and pull requests are welcome. Describe the bug or proposed improvement, and include a minimal example or screenshot when it helps.

## License

MIT. You are free to use and modify the project.
