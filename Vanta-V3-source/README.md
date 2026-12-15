# Vanta V3

Tools for Roblox BedWars in one small Windows app.

| Part | What it does |
|---|---|
| **Home** | Shows whether Roblox is installed and running, and opens BedWars with one press. |
| **Auto Clicker** | Sends normal mouse clicks, 1–20 per second, either while you hold the mouse button or after you press a start/stop key. The **click duty cycle (CDC)** sets how long each click is held down (10–90%). It only clicks while Roblox is the active window unless you turn that off. |
| **Crosshair** | Draws a crosshair (cross, dot, cross + dot, T-shape or circle) over the centre of the Roblox window, with colour, size, thickness, gap, opacity and outline. It's a separate see-through window, not part of the game. |
| **FastFlags** | Edit Roblox FastFlags as JSON, set a frame rate limit, and write them into every Roblox install on the PC. |
| **Performance Mode** | Switches to the High performance power plan, raises Roblox's priority and lowers browsers and other background apps. Turning it off or closing Vanta V3 puts everything back. |

## Limits worth knowing

- **FastFlags:** since 29 September 2025 Roblox only reads flags on its official allowlist and quietly ignores the rest.
- **Bloxstrap / Fishstrap users:** those launchers keep their own copy of Roblox and their own flag settings, so Vanta V3's FastFlags page won't reach that copy.
- **Nothing is injected into Roblox and no game memory is read.** The clicker uses ordinary Windows mouse input and the crosshair is a separate window.

## Building

Every push to `main` builds `VantaV3.exe` on GitHub (see `.github/workflows/build.yml`).
Open the **Actions** tab, choose the latest run, and download the **Vanta-V3** file at the bottom.

To build it yourself on Windows with the .NET 8 SDK:

```
dotnet publish src/Vanta/Vanta.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o out
```

Windows SmartScreen will warn the first time you run it ("Windows protected your PC" → **More info** → **Run anyway**) because the file isn't code-signed.

## Settings

Saved to `%AppData%\Vanta V3\settings.json`.
