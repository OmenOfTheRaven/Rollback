<p align="center">
  <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/rollback/icon.png" height="512" style="image-rendering: pixelated; vertical-align: middle;" alt="Rollback Icon">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 9">
  <img src="https://img.shields.io/badge/TShock-6.2.1-blue" alt="TShock 6.2.1">
  <img src="https://img.shields.io/badge/version-1.0.0-green" alt="Version 1.0.0">
  <img src="https://img.shields.io/badge/license-GPLv3-red" alt="GPLv3">
</p>

<p align="center">
  <a href="README.md"><img src="https://img.shields.io/badge/Language-English-blue?style=for-the-badge&logo=googletranslate&logoColor=white" alt="English"></a> <a href="README.es.md"><img src="https://img.shields.io/badge/Idioma-Espa%C3%B1ol-red?style=for-the-badge&logo=googletranslate&logoColor=white" alt="Español"></a>
</p>

A [TShock](https://github.com/Pryaxis/TShock) plugin for Terraria that logs world edit history and allows modifications to be reverted by radius, time, and player.

## What It Does

You type `/rollback`, say how big the area is and how many minutes to go back, and the plugin restores what was there. It's handy when a griefer shows up, when dynamite goes somewhere it shouldn't, or when you break your own chest without meaning to.

```
/rollback <radius> <minutes> [player]
```

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/PartyGirl.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Features

Rollback recovers the builds and objects in your world, and helps you quickly repair damage caused by accidents or other players.

* Blocks and walls
* Chests and their contents
* Furniture
* Signs and tombstones
* Wiring and teleporters
* Item frames and display racks

You can also limit it to one player, so everyone else's work stays as it is. Old history gets cleared out on its own.

## ⚠️ Notes

> The plugin is in active development, so expect changes and occasional bugs.

It works best for accidents and griefing. On very large, detailed builds you might notice a few minor visual seams.

## 📸 See It In Action

| Before | After Damage | After Rollback |
| :---: | :---: | :---: |
| <br><img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/rollback/01_initial.png" width="100%" style="image-rendering: pixelated;" alt="Test 1 Before"> | <br><img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/rollback/02_modification.png" width="100%" style="image-rendering: pixelated;" alt="Test 1 Damage"> | <br><img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/rollback/03_rollback.png" width="100%" style="image-rendering: pixelated;" alt="Test 1 Result">

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/Question.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> How It Works

While you play, the plugin keeps track of how things looked before they were changed. When you run `/rollback`, it looks for changes near you within the time you gave and puts those spots back.

Note that this isn't a simple "undo" of the last action. If someone placed a block, broke it and then placed another one, all of that goes away.

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/GoblinTinkerer.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Installation

1. Download TShock from its [official repository](https://github.com/Pryaxis/TShock) or [Releases](https://github.com/Pryaxis/TShock/releases).
2. Extract the downloaded zip file.
3. Open the folder and navigate to `~/TShock/ServerPlugins/`.
4. Download `Rollback.dll` from [Releases](../../releases).
5. Copy it into the `~/TShock/ServerPlugins` folder.
6. Restart the server.

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/Mechanic.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Configuration

The first run creates `tshock/rollback/config.json`:

```json
{
  "Enabled": true,
  "PersistToDisk": false,
  "RetentionMinutes": 120
}
```

| Setting | Default | What It Does |
| --- | --- | --- |
| `Enabled` | `true` | Turns the plugin on or off |
| `PersistToDisk` | `false` | Saves the history to `log.jsonl`, so a restart doesn't erase it |
| `RetentionMinutes` | `120` | How many minutes the history is kept |

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/Guide.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Usage

To restore 20 blocks around you, going back 5 minutes:
```
/rollback 20 5
```

To undo only what `dummy` did within 50 blocks in the last half hour:
```
/rollback 50 30 dummy
```

You need the `rollback.use` permission. To give it to a group:
```
/group addperm <groupname> rollback.use
```

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/Cyborg.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Build from Source

```bash
git clone https://github.com/OmenOfTheRaven/Rollback
cd Rollback
dotnet build -c Release
```

The DLL ends up in `bin/Release/net9.0/`.

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/1923.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Requirements

TShock 6.2.1 (.NET 9).

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/149.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> License

GPL v3. See [LICENSE](LICENSE).