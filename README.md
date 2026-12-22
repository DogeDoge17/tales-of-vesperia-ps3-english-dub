# Tales of Vesperia Playstation 3 English Dub Port Patch

Replaces the Japanese voices of *Tales of Vesperia* for PS3 (BLJS10053) with the English voices from the Definitive Edition: scenes, battles, skits and movies.

Texts are not changed, so it works with the original Japanese game and the English fan patch.

## Installation

You need the game in folder format (not on .ISO) and about 4.3 GB of free space.

- **Windows:** open `Patch (Windows).exe`, choose the folder that contains `PS3_GAME` and click **Install dub**.
- **Linux (64-bit):** the same with `Patch (Linux)`. If it does not open, run `chmod +x "Patch (Linux)"` first.
- **Without a window (Python 3.6+):**

  ```sh
  python3 patch.py "/path/to/the/game"
  python3 patch.py --restore "/path/to/the/game"
  ```

The original files are kept in `_DUB_BACKUP`, next to `PS3_GAME`. **Remove dub** puts them back.

## Build it yourself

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

## Credits

Made by [@gxfito](https://twitter.com/gxfito) on Twitter
This is an unofficial fan project. *Tales of Vesperia*, its logo and its audio belong to Bandai Namco.
