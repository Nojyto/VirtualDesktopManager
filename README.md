# Virtual Desktop Manager

A lightweight, configurable, low-resource background utility for Windows to extend the built-in virtual desktop capabilities with custom hotkeys.

This application runs silently in the background and allows you to define your own keyboard shortcuts to switch between desktops, create new desktops, and delete the current one.

## Configuration

All hotkeys are configured in the `appsettings.json` file. You can customize the keyboard shortcuts by editing this file directly.

### Example Configuration

```text
{
  "Hotkeys": [
    {
      "Key": "D1",
      "Modifiers": [ "win", "ctrl" ],
      "Action": "SwitchToDesktop",
      "ActionParam": 0
    },
    {
      "Key": "F4",
      "Modifiers": [ "hypr" ],
      "Action": "DeleteCurrentDesktop"
    }
  ]
}
```

- **Key:** The main key for the shortcut (e.g., `"D1"`, `"S"`, `"Enter"`, `"NumPad1"`).

- **Modifiers**: An array of modifier keys. Options are `"win"`, `"ctrl"`, `"shift"`, `"alt"`, and `"hypr"` (which is all four).

- **Action**: The command to execute. Options are `SwitchToDesktop`, `CreateDesktop`, `DeleteCurrentDesktop`.

- **ActionParam**: Required for `SwitchToDesktop`. Specifies the zero-based index of the desktop (0 is the first desktop, 1 is the second, etc.).

## Development

**Prerequisites**
.NET 8 SDK

### Useful Commands

Run the application locally for development:

```shell
dotnet run
```

Clean the project directory:

```shell
dotnet clean
```

Build the project in Release mode:

```shell
dotnet build -c Release
```

Publish a single, self-contained .exe for production:
This command creates a single executable file that can be run on any 64-bit Windows machine, even without the .NET SDK installed.

```shell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
