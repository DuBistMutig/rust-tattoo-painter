<p align="center">
  <img src="assets/icon.png" alt="Rust Tattoo Painter logo" width="160">
</p>

<h1 align="center">Rust Tattoo Painter</h1>

<p align="center">
  <strong>Image to Rust tattoo generator and painter for the tattoo chair.</strong>
</p>

Load a PNG or JPG, match it to Rust's 32-colour tattoo palette, place it on the
body, and let the app paint it in the tattoo editor by replaying ordinary mouse
input. No memory editing, no injection, no game files, no network.

> **Download the EXE:** get the latest `rust-tattoo-painter-*.exe` from
> [Releases](https://github.com/DuBistMutig/rust-tattoo-painter/releases) and run it directly.

> **Brush setup matters:** in the tattoo editor set SIZE `0.10`, SPACING `0.01`,
> OPACITY `1.00` before painting. A larger SIZE smears detail. A larger SPACING
> turns strokes into dots.

| What it does | Details |
| --- | --- |
| Match the palette | Every pixel snaps to the nearest of Rust's 32 tattoo colours. The preview shows the result before painting. |
| Place on the body | Transparent overlay: drag to move, wheel to resize, right-drag to rotate. |
| Paint the tattoo | Replays mouse strokes in the tattoo editor. Light colours go down first and the dark outline lands last. |
| Live estimate | Shows how long the tattoo will take from the real input count and pacing. |
| Safety checks | Input only, foreground and palette checks, pause and resume. It never clicks Save Changes. |

## Quick Start

1. Download the latest `rust-tattoo-painter-*.exe` from [Releases](https://github.com/DuBistMutig/rust-tattoo-painter/releases)
   and put it in a normal folder, for example `Desktop/Rust Tattoo Painter`.
2. Start Rust and open the tattoo editor with the colour panel and the BRUSH
   panel visible. Borderless, windowed and fullscreen all worked in testing. If
   the overlay does not appear, switch to borderless or windowed.
3. In the editor set the brush: SIZE `0.10`, SPACING `0.01`, OPACITY `1.00`.
4. In the app click `Load image...` and pick a PNG or JPG. White and transparent
   areas stay bare skin.
5. Press **F6**, then click the top-left colour swatch and the bottom-right
   swatch in the editor.
6. Press **F7**, drag the design onto the body, resize with the wheel and
   right-drag to rotate. Press **Enter**.
7. Press **F9** for a dry run, then **F8** to paint. Do not touch the mouse or
   keyboard. **F10** pauses, **F5** resumes.

## Preview

<table>
  <tr>
    <td align="center" width="50%">
      <img src="assets/app-window.png" alt="Rust Tattoo Painter window"><br>
      <strong>App window with the image loaded</strong>
    </td>
    <td align="center" width="50%">
      <img src="assets/placement-overlay.png" alt="Placement overlay on the body"><br>
      <strong>Placement overlay on the body</strong>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="assets/placement.gif" alt="Painting in progress"><br>
      <strong>Painting in progress</strong>
    </td>
    <td align="center" width="50%">
      <img src="assets/result-on-skin.png" alt="Finished tattoo on the skin"><br>
      <strong>Finished tattoo on the skin</strong>
    </td>
  </tr>
</table>

## Hotkeys

| Key | Action |
| --- | --- |
| F5 | Resume painting |
| F6 | Calibrate the palette |
| F7 | Place the design |
| F8 | Paint, or restart |
| F9 | Dry run, paints nothing |
| F10 | Pause, or abort while paused |

## Detail, Speed and Drag Step

| Setting | Range | What it does |
| --- | --- | --- |
| Detail | 1 to 4 px | Row spacing. `1` gives the finest grid and the most detail. `4` is the coarsest and fastest. |
| Input speed | 1 to 50 ms | Delay between mouse events. `1 ms` is the fastest and works at high frame rates. Raise it if strokes break apart or join: `8 ms` at 144+ FPS, `16 ms` at 60+, `32 ms` as a safe fallback. |
| Drag step | 3, 6 or 12 px | Pointer pixels per mouse event while a stroke is drawn. `3 px` follows curves closely, `6 px` is balanced, `12 px` is fastest but cuts corners and can break lines on curves. |

The estimate in the action bar updates with all three.

## Brush Setup

In the tattoo editor select the normal brush and open **BRUSH**:

- **SIZE** `0.10`
- **SPACING** `0.01`
- **OPACITY** `1.00`

Larger SIZE smears detail. Larger SPACING turns strokes into dots.

## Important Rules

- Rust can run in borderless, windowed or fullscreen mode. The overlay worked
  in fullscreen in testing. If it does not appear, switch to borderless or
  windowed.
- Keep the colour panel and the BRUSH panel visible while painting.
- Do not move the mouse or press keyboard keys while painting. Any input pauses
  the run.
- Keep the camera, the model pose and the placement unchanged during a run.
- White and transparent pixels are left as bare skin.
- The app never clicks Save Changes. Check the result and save it yourself.
- Press F10 again while paused to abort. F8 starts over from the first stroke.

## Safety

The app does not read or write game memory, inject code, hook the game, open
game files, or make network requests. The only interaction is `SendInput`
mouse events aimed at the tattoo editor UI, paced like a person's mouse.

Input runs only while `RustClient.exe` is the foreground window with unchanged
client bounds. It pauses instantly when Rust loses focus or the window moves,
when the physical mouse moves, when a keyboard key is pressed, or when the
tattoo palette is no longer visible.

## Disclaimer

Use this tool at your own risk. I am not responsible for anything
that happens from using it, including account bans, penalties, lost items, or
any other damage or loss. You are responsible for following Rust's terms of
service and the anti-cheat policy. This project is not affiliated with or
endorsed by Facepunch Studios or Easy Anti-Cheat.

## Runtime Files

Rust Tattoo Painter keeps its data in `%AppData%\Rust Tattoo Painter\`:

- `settings.json` - palette calibration, options and last image.
- `rust-tattoo-painter.log` - run log.
- `calibration.png` - last palette calibration screenshot.

Delete the folder while the app is closed to reset local data.

## Troubleshooting

- **Palette not recognised:** open the colour panel and click the exact centres
  of the first and last swatch. The panel must be fully visible.
- **Painting pauses immediately:** the mouse moved or Rust lost focus. That is
  the safety guard. Press F5 to resume.
- **Nothing happens in game:** some anti-cheat setups block synthetic input.
  The app stops instead of retrying.
- **Dotted or gapped strokes:** raise the brush SIZE slightly, lower the input
  speed, or use a finer drag step.
- **The app shows a different palette:** click F6 again in the tattoo editor and
  click the first and last swatch.

## Build from Source

Needed only to modify or build the app.

### Prerequisites

- **Windows 10/11 x64**.
- **.NET 10 SDK** - https://dotnet.microsoft.com/download

### Clone and build

```powershell
git clone https://github.com/DuBistMutig/rust-tattoo-painter.git
cd rust-tattoo-painter

dotnet test tests/RustTattooPainter.Core.Tests/RustTattooPainter.Core.Tests.csproj

dotnet publish src/RustTattooPainter.App/RustTattooPainter.App.csproj -c Release -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none `
  -o dist/win-x64
```

Output: `dist/win-x64/Rust Tattoo Painter.exe`

### Project layout

- `src/RustTattooPainter.Core` - platform-neutral image pipeline, palette math and stroke
  planner, unit-tested on any platform.
- `src/RustTattooPainter.App` - WPF UI, placement overlay, Win32 interop and painter.
- `tests/RustTattooPainter.Core.Tests` - xUnit tests.
- `assets/` - app icon and screenshots.
