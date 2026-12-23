# Tales of Vesperia Playstation 3 English Dub Port Patch

Replaces the Japanese voices of *Tales of Vesperia* for PS3 (BLJS10053) with the English voices from the Definitive Edition: scenes, battles, skits and movies.

Texts are not changed, so it works with the original Japanese game and the English fan patch.

## Installation

You need:

- The PS3 game in folder format (not on .ISO).
- Your own copy of *Tales of Vesperia: Definitive Edition* for PC (Steam). The English voices are read from it and converted; this patcher does not include any audio.
- About 4.5 GB of free space.

How to install it:

- **Windows:** open `Patch (Windows).exe`, choose the folder that contains `PS3_GAME`, choose the `Data64` folder of the Definitive Edition and click **Install dub**. It takes a few minutes.
- **Linux (64-bit):** the same with `Patch (Linux)`. If it does not open, run `chmod +x "Patch (Linux)"` first.
- **Without a window:** the last argument is a text file where the messages are written.

  ```sh
  "./Patch (Linux)" /install "/path/to/PS3 game" "/path/to/Data64" log.txt
  "./Patch (Linux)" /restore "/path/to/PS3 game" log.txt
  ```

The original files are kept in `_DUB_BACKUP`, next to `PS3_GAME`. **Remove dub** puts them back.

## Build it yourself

With the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```sh
cd src
dotnet publish -c Release -r win-x64 -o bin/win-x64
dotnet publish -c Release -r linux-x64 -o bin/linux-x64
```

This creates `Patch.exe` and `Patch`.

## Files

- `src/Engine.cs`: checks, patches and restores the game files.
- `src/MainWindow.axaml`, `src/Program.cs`: the window, made with [Avalonia](https://avaloniaui.net/).
- `src/Audio.cs`: converts the voices (NUB, SE3, HCA and ADX) to the PS3 formats (IS14 and Bink Audio).
- `src/data/`: checksums, skit timing and codec tables. No game audio.

## Credits

- [VGAudio](https://github.com/Thealexbarney/VGAudio) (MIT) decodes the skit voices and the [LZMA SDK](https://www.7-zip.org/sdk.html) (public domain) compresses the skits.
- The IS14 codec tables come from [vgmstream](https://github.com/vgmstream/vgmstream), and the Bink Audio format is based on [FFmpeg](https://ffmpeg.org/)'s decoder.

Made by [@gxfito](https://twitter.com/gxfito) on Twitter.

This is an unofficial fan project. *Tales of Vesperia*, its logo and its audio belong to Bandai Namco.
