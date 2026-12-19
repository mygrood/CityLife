# CityLife [IN DEVELOPMENT]

A mod for **Cities: Skylines (2015)** that tracks population, infrastructure and city milestones. The event log and recent population data persist in the save file.

The in-game UI is currently in Russian.

![CityLife event log grouped by month](docs/images/history.png)

## Features

- Population graph and weekly changes in population, happiness, health and unemployment
- Age distribution, education and employment breakdowns
- Power, water and sewage usage, capacity and counts of buildings reporting problems
- Event history with month and category filters, plus in-game notifications

## Build on Windows

Requires the .NET SDK, .NET Framework 3.5 and a local copy of the game.

```powershell
dotnet build CityLife.sln -c Release -p:InstallCityLife=false
```

Output: `CityLife/bin/Release/CityLife.dll`. Omit `-p:InstallCityLife=false` to install the DLL in the local game mods folder.

For a custom Steam library, pass `-p:GameManaged="D:\SteamLibrary\steamapps\common\Cities_Skylines\Cities_Data\Managed"`.

Diagnostics are enabled. The build embeds the absolute path to the repository’s `Logs` directory in the DLL.
