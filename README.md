# KirbyRainbow

A colorful, interactive terminal animation written in C# with [Terminal.Gui](https://github.com/tui-cs/Terminal.Gui).

A Kirby-inspired pink character rides a golden star through a waving rainbow and a twinkling starfield. Everything is drawn with colored terminal cells: no image assets, game engine, menus, or setup screens.

## Features

- **Animated pixel art:** a bobbing star rider with blinking eyes, a waving arm, and a seven-color rainbow trail.
- **Continuous scenery:** dragging reveals more stars, while the rainbow extends behind the character instead of ending at the original canvas edge.
- **Momentum panning:** drag in any direction and release while moving to coast. A faster flick travels farther; pause before releasing to stop in place.
- **Speed-sensitive rainbow:** slow drags make small ripples, while a quick flick sends a tall crest down the trail. Even a brief flick leaves a visible wave before the rainbow settles.
- **Automatic resizing:** the scene adapts to the terminal size without resetting your zoom, pan, or animation progress.
- **Crisp rendering:** nearest-neighbor sampling keeps the pixel-art style when zooming.
- **Lightweight animation:** targets 30 FPS, with movement based on elapsed time rather than frame count.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
- An interactive terminal with ANSI color, Unicode block-character, and mouse-reporting support.
- A monospace font that displays Unicode block characters correctly.

[Windows Terminal](https://github.com/microsoft/terminal) is recommended on Windows. Use a true-color-capable terminal for the intended palette.

## Quick start

From the directory containing `KirbyRainbow.csproj`, run:

```powershell
dotnet run
```

The first run restores dependencies from your configured NuGet sources. The project uses **Terminal.Gui 2.6.0**.

To build and run in Release mode:

```powershell
dotnet build --configuration Release
dotnet run --configuration Release --no-build
```

## Controls

| Input | Action |
| --- | --- |
| Mouse wheel up | Zoom in around the pointer |
| Mouse wheel down | Zoom out around the pointer |
| Hold left mouse button and drag | Pan in any direction; faster motion makes taller rainbow waves |
| Release left mouse button | Coast in the drag direction, gradually slowing to a stop |
| Press the left mouse button or scroll while coasting | Stop the glide; scrolling also zooms around the pointer |
| `Esc`, `Q`, or `Ctrl+C` | Exit |

Zoom ranges from **0.5x to 4x**. The animation keeps running while you interact with it.

The rainbow trails behind the character; panning ahead of it or vertically reveals more sky. The character is not tiled or duplicated.

## How it works

Each terminal cell uses an upper-half block character (`\u2580`). Its foreground and background colors represent two independently colored vertical pixels.

The renderer combines a small, transparent character sprite with a procedurally generated world. Stars are positioned consistently in world coordinates, and the rainbow is sampled beyond the original viewport. This keeps the scene populated when dragging or zooming out, without allocating an enormous image.

A separate camera transforms screen coordinates into world coordinates. Mouse-wheel zoom keeps the world point under the pointer stationary, while dragging changes the camera offset. Terminal.Gui handles input, redraws, and terminal output.

The rainbow maps drag speed to extra wave height on a logarithmic curve, ignoring tiny movements. A peak is held for 0.4 seconds, then its strength halves every 0.2 seconds unless new motion sustains it. The disturbance travels faster than the underlying ripple, so even a short flick reaches a crest instead of disappearing at a zero crossing.

## Project layout

| File | Purpose |
| --- | --- |
| [`Program.cs`](Program.cs) | Starts the app, checks for an interactive terminal, and restores output encoding on exit |
| [`RainbowView.cs`](RainbowView.cs) | Runs the animation timer, handles mouse and keyboard input, and draws terminal cells |
| [`RainbowScene.cs`](RainbowScene.cs) | Draws the character and samples the continuous sky and rainbow |
| [`RainbowWake.cs`](RainbowWake.cs) | Maps motion to wave strength and stores its history along the trail |
| [`SceneCamera.cs`](SceneCamera.cs) | Implements pointer-centered zoom and panning |
| [`KirbyRainbow.csproj`](KirbyRainbow.csproj) | Defines the .NET target and Terminal.Gui dependency |

## Terminal notes

- Run the app directly in a terminal, not through redirected input/output or an IDE's non-interactive output panel.
- Mouse movement is reported in terminal-cell increments, not desktop-pixel increments.
- Color fidelity and mouse behavior depend on your terminal emulator and its settings.

## About the artwork

All artwork is generated procedurally in C#; no game sprites or image assets are bundled. This is an unofficial fan-made demo, not affiliated with or endorsed by Nintendo or HAL Laboratory.
