<div align="center">

# Vanta V3

**Everything for Roblox BedWars, in one small Windows app.**<br>
Auto clicker with a click duty cycle, a custom crosshair, a FastFlag editor and Performance Mode, all one press away.

![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-1f1f2e?style=for-the-badge)
![Free](https://img.shields.io/badge/price-free-3B63F2?style=for-the-badge)
![No injection](https://img.shields.io/badge/game%20injection-none-14935A?style=for-the-badge)

**[Download](../../releases/latest)** &nbsp;·&nbsp; **[What's inside](#whats-inside)** &nbsp;·&nbsp; **[Install](#install)** &nbsp;·&nbsp; **[Is it safe?](#is-it-safe)** &nbsp;·&nbsp; **[Build it yourself](#build-it-yourself)**

</div>

---

## What's inside

### 🏠 Home
- See at a glance whether Roblox is installed and running.
- **Play BedWars** opens the game straight away and applies your FastFlags first.
- A quick summary of what's switched on.

### 🖱️ Auto Clicker
- **1–20 clicks per second.**
- **Click duty cycle (CDC):** how long each click is held down, from 10% to 90% of each click. At 10 clicks a second and 30%, each click is held for 30 ms and released for 70 ms. Vanta shows the exact timing as you move the slider.
- **Two ways to start:** click while you hold the mouse button, or press a key you choose to start and stop.
- **Left or right click.**
- **Only clicks while Roblox is the active window**, so it never fires into Discord or your browser (you can turn this off).

### 🎯 Crosshair
- Five styles: **cross, dot, cross + dot, T-shape and circle**.
- Pick the colour, size, thickness, gap from the centre and opacity, with an optional dark outline for bright maps.
- Live preview on a grass-coloured background, like a BedWars map.
- Stays centred on the Roblox window and hides itself when you switch to another app.

### ⚙️ FastFlags
- Edit Roblox FastFlags as plain JSON, with **Tidy up** and **Clear all** buttons.
- **Frame rate limit** shortcut.
- Writes your flags into every Roblox install on the PC, and again each time you press Play.

> [!NOTE]
> Since 29 September 2025, Roblox only uses FastFlags on its official allowlist and quietly ignores the rest. Many old "FPS boost" flag lists no longer do anything.

### 🚀 Performance Mode
- Switches Windows to the **High performance** power plan.
- Puts **Roblox first in line** for CPU time.
- **Lowers the priority** of browsers, Spotify, OneDrive and Teams. They keep running, just behind Roblox.
- Can **turn on by itself** when Roblox starts.
- Turning it off, or closing Vanta, puts everything back exactly as it was.

### 🛣️ Planned
- Server locator: see which country and city your game server is in
- Server region picker
- Macro recorder
- Roblox mods (cursor, sounds and more)
- Discord status

---

## Install

1. Download **`VantaV3.exe`** from the **[latest release](../../releases/latest)**.
2. Run it. That's all: there's nothing to unzip and nothing to install.

- Needs **Windows 10 or 11 (64-bit)** and Roblox installed from [roblox.com](https://www.roblox.com).
- No administrator prompt.
- The first time you run it, Windows may show **"Windows protected your PC"**, because the app isn't code-signed. Click **More info → Run anyway**.

---

## Is it safe?

- **Nothing is injected into Roblox and no game memory is read.** The auto clicker sends normal Windows mouse clicks, and the crosshair is a separate see-through window drawn on top of the game.
- **No internet connection.** Vanta doesn't send anything anywhere: no accounts, no tracking, no telemetry.
- **Open source.** Every line of code is in this repository, and every download is built from it by GitHub, not on someone's own PC.
- **Check it yourself.** Upload `VantaV3.exe` to [virustotal.com](https://www.virustotal.com) before you run it if you like.

> [!WARNING]
> Auto clickers and changed game settings can be against a game's rules. Check the rules of the game you play. You use Vanta at your own risk.

---

## Questions

**My FastFlags don't seem to do anything.**
Roblox ignores any flag that isn't on its allowlist. Restart Roblox after saving, too: flags are only read when the game starts.

**I use Bloxstrap or Fishstrap.**
Those launchers keep their own copy of Roblox and their own flag settings, so Vanta's FastFlags page can't reach that copy. Set your flags in that launcher instead. Everything else in Vanta still works.

**My FPS still drops on my laptop.**
Plug it in. On battery, Windows holds the graphics card back whatever any app does.

**Where are my settings saved?**
In `%AppData%\Vanta V3\settings.json`. Delete that file to go back to the defaults.

---

## Build it yourself

Every change pushed to `main` is built automatically on GitHub. Open the **Actions** tab, pick the latest run, and download **Vanta-V3** under *Artifacts*.

To publish a download for everyone, open **Releases → Draft a new release**, give it a tag such as `v3.0.0` and press **Publish**. GitHub builds `VantaV3.exe` and attaches it to the release by itself within a few minutes.

To build on your own Windows PC, install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and run:

```
dotnet publish src/Vanta/Vanta.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o out
```

---

<div align="center">
<sub>Vanta V3 is not affiliated with Roblox Corporation or Easy.gg. Roblox and BedWars are trademarks of their owners.</sub>
</div>
