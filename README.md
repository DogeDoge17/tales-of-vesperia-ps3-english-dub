# Tales of Vesperia PS3 - English Dub Patcher

Replaces the Japanese voices of *Tales of Vesperia* for PS3 (BLJS10053) with the English voices from the Definitive Edition: scenes, battles, skits and movies.

Text is not changed, so it works with the original Japanese game, the English fan patch and the Spanish patch.

This repository only has the patcher's code. The patch data (`dub_patch.dat`) contains game audio and is not included; the patcher needs it in the same folder.

## Usage

You need the game in folder format (not ISO) and about 4.3 GB free.

- **Windows:** open `Patch (Windows).exe`, choose the folder that contains `PS3_GAME` and click **Install dub**.
- **Linux (64-bit):** the same with `Patch (Linux)`. If it does not open, run `chmod +x "Patch (Linux)"` first. The Linux window has not been tested yet.
- **Without a window (Python 3.6+):**

  ```sh
  python3 patch.py "/path/to/the/game"
  python3 patch.py --restore "/path/to/the/game"
  ```

The original files are kept in `_DUB_BACKUP`, next to `PS3_GAME`. **Remove dub** puts them back.

With the Spanish patch, install them in any order and remove the last one installed first.

## Build

With the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```sh
cd src
dotnet publish -c Release -r win-x64 -o bin/win-x64
dotnet publish -c Release -r linux-x64 -o bin/linux-x64
```

This creates `Patch.exe` and `Patch`. Put `dub_patch.dat` next to them.

## Files

- `src/Engine.cs`: checks, patches and restores the game files.
- `src/MainWindow.axaml`, `src/Program.cs`: the window, made with [Avalonia](https://avaloniaui.net/).
- `patch.py`: the same patcher for the terminal.

Unofficial fan project. *Tales of Vesperia*, its logo and its audio belong to Bandai Namco.
