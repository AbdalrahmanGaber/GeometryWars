# GEOMETRY WARS

Neon geometric survival shooter written in C# (.NET 8, Windows Forms) as a Computer Graphics project. Everything on screen (lines, circles, polygons, fills, text, UI) is drawn by the project's own algorithms into a pixel buffer. WinForms only displays that buffer.

Developed by 0xΛBDØ_

![Menu](docs/screenshots/01_menu_credit.png)
![Gameplay](docs/screenshots/03_play_mid.png)
![Graphics Lab](docs/screenshots/14_lab.png)

(Screenshots are headless renders of the same engine, made on Linux.)

## Download and run

1. Open the **Releases** page of this repository.
2. Download `GEOMETRY_WARS.exe` from the latest release (Windows 10/11 x64, self-contained, no .NET install needed, about 66 MB).
3. Double-click it.

**Windows SmartScreen warning:** the EXE is not code-signed, so Windows may show "Windows protected your PC". Click **More info**, then **Run anyway**. Or right-click the file, choose Properties, tick **Unblock** in General, press OK. Only do this for the file you downloaded from this repository's Releases page.

## Controls

| Input | Action |
|---|---|
| W A S D | Move |
| Mouse | Aim |
| Left mouse (hold) | Shoot |
| Space | Special attack (when the bar is full) |
| Esc or P | Pause / resume |
| R | Restart (from pause or game over) |
| F11 | Fullscreen |

## What is inside

- **Game:** 6 enemy types (Chaser, Runner, Tank, Hunter, Elite, Boss every 5th wave), waves, 5 power-ups, special attack, combo scoring, difficulty levels, high scores, 8 achievements, JSON save in `%APPDATA%\GeometryWars`.
- **Graphics algorithms:** DDA, Bresenham and Midpoint lines; midpoint and Bresenham circles; midpoint ellipse; scanline, boundary and flood fill; Cohen-Sutherland clipping; 3x3 homogeneous transformation matrices.
- **Motion:** fixed time step, steering behaviours (pursuit, interception, orbit), particles, screen shake, trails, object pools.
- **Collision:** circle, rectangle, polygon and SAT, with a spatial grid.
- **Graphics Lab:** in-game screen to run each algorithm step by step, compare lines, and read the theory. Measured timings depend on your machine.

See `docs/GEOMETRY_WARS_Documentation_Guide.pdf` and `docs/CG_Technical_Document.txt`.

## Build from source

Requires the .NET 8 SDK.

```
dotnet test Source_Code/Tests
dotnet publish Source_Code/GeometryWars -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

Or open `Source_Code/GeometryWars.sln` in Visual Studio 2022 and run the `GeometryWars` project.

## Testing status (please read)

The project has 103 automated tests (algorithms, transformations, collision, motion, gameplay, save/load, UI flow). All passed in the last run. They run headless, on Linux. The Windows window, audio, fullscreen, DPI scaling and real mouse input were checked by the author's own runs only, not by an automated suite. A crash on Pause > Main Menu was found on a real Windows run and fixed; a regression test covers it. If you hit an error, the dialog shows the error type, and details are in `%APPDATA%\GeometryWars\crash.log`. Please open an issue and attach it.

## License

No license has been chosen yet. Until one is added, all rights are reserved by the author.
