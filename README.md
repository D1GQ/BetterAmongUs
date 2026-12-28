# ♻ BetterBetterAmongUs ♻

A client-sided mod that enhances the experience for the popular game Among Us!

<p align="center">
  <img width="800" alt="Better Better Among Us logo" src="/assets/BetterBetterAmongUs-Banner.png" />
</p>

> BetterBetterAmongUs (BBAU) is a fork of [BetterAmongUs](https://github.com/D1GQ/BetterAmongUs) by [D1GQ](https://github.com/D1GQ), modified since December 2026 and updated for newer versions of Among Us.

## What's Different From BetterAmongUs

* **Updated for Among Us v19.1.0**
* **Safer after game updates** - One broken patch no longer stops the whole mod from loading. The main menu tells you if something failed.
* **No more startup freeze** while the mod checks for internet.
* **Fixed updater** - A failed update no longer leaves you without a main menu, and your old version is kept.
* **Lobby timer warning** - Hosts get a notification before the server closes the lobby.
* **Clock** - Optional clock under your ping.
* **Steadier FPS counter** that you can actually read.
* **`/code`** - Copies the lobby code to your clipboard.

## Installation
### For First-Time Installation:

1. **Install BepInEx**:
   - Download **BepInEx 6 (IL2CPP, build 735 or newer)** from [builds.bepinex.dev](https://builds.bepinex.dev/projects/bepinex_be)
     - Steam, Epic Games and Microsoft Store users: `win-x64`
     - itch.io users: `win-x86`
   - Extract everything into your Among Us folder, next to `Among Us.exe`

2. **Download the Mod**:
   - Go to the [Releases](https://github.com/jamalisontop69/BetterBetterAmongUs/releases) page
   - Download `BetterBetterAmongUs.dll`

3. **Install the Mod**:
   - Put `BetterBetterAmongUs.dll` in `BepInEx/plugins/` (make the `plugins` folder if it isn't there)
   - If you used the original mod, delete `BetterAmongUs.dll` from that folder. Your settings carry over.

4. **Verify Installation**:
   - Launch Among Us. The first launch can take a few minutes.
   - If installed correctly, you should see the "Better Better Among Us" logo in the main menu

---
### For Updating an Existing Installation:

1. Download the newest `BetterBetterAmongUs.dll` from the [Releases](https://github.com/jamalisontop69/BetterBetterAmongUs/releases) page
2. Replace the old one in `BepInEx/plugins/`
3. Launch Among Us and check the version in the main menu

---
### Linux Setup (Steam Only)

Use Proton (9.0+) with these launch options:
```
WINEDLLOVERRIDES="winhttp=n,b" PROTON_NO_ESYNC=1 %command%
```

**Setup Steps:**
1. Enable Proton in Steam → Properties → Compatibility → Force Proton 9.0+
2. Copy all mod files into your Among Us directory
3. Add the launch options above
4. Install Protontricks and set `winhttp` as a library override in winecfg

## Supported Platforms
- ✅ Steam
- ✅ Linux + Steam
- ✅ Epic Games
- ✅ Microsoft Store
- ✅ itch.io
- ❔ Android (untested, Starlight installs the original BetterAmongUs)
- ❌ iOS
- ❌ Xbox/Playstation/Switch

## Supported Game Versions
- ✅ AU **v19.1.0** / **v2026.12.1** - **v2026.12.2**: (BBAU v1.4.0) >
- ✅ AU **v19.0.0** / **v2026.9.29**: (BBAU v1.4.0, BAU v1.3.4) >
- ✅ AU **v18.0.0** / **v2026.8.18**: (BAU v1.3.3 Hotfix 1) >
- ✅ AU **v17.2.0** / **v2026.3.17**: (BAU v1.3.3) >
- ✅ AU **v17.1.0** / **v2025.11.18**: (BAU v1.3.1) >
- ✅ AU **v17.0.1** / **v2025.10.14**: (BAU v1.3.0) >
- ✅ AU **v16.1.0** / **v2025.6.10**: (BAU v1.2.0 Beta 1) >
- ✅ AU **v16.0.0** / **v2025.3.25**: (BAU v1.1.6 Beta 1) >
- ✅ AU **v2024.11.26**: >
- ✅ AU **v2024.10.29**: >
- ✅ AU **v2024.9.4**: >
- ✅ AU **v2024.8.13**: >
- ✅ AU **v2024.6.18**: (BAU v1.0.0) >
- ❌ AU **v2024.3.5**: or Below <

## Features

BetterBetterAmongUs adds a variety of improvements and tools to Among Us:

* **Anti-Cheat** - Detect and block invalid actions, RPCs, and known cheats.
* **Host Tools** - Additional options and controls for hosts.
* **Better Options** - More ways to customize your game.
* **Commands** - Commands for managing and interacting with the game.
* **Client Improvements** - Various client-side improvements and quality-of-life changes.
* **And More** - Additional features and improvements.

<img width="800" alt="freeplay-promo" src="/assets/freeplay-promo.png" />

## Anti-Cheat

BetterBetterAmongUs includes a client-side anti-cheat that works for both hosts and non-hosts.

### Features

* Detect invalid actions and RPCs.
* Cancel invalid actions and RPCs.
* Detect known cheat clients.
* Store information about detected players.
* Additional checks to help prevent cheating.

## Commands

* `/help` - Show command help.
* `/commands` - List all available commands.
* `/dump` - Save the log to the desktop.
* `/player {id}` - Show information about a player.
* `/players` - Show information about all players.
* `/code` - Copy the lobby code to your clipboard.
* `/setprefix {prefix}` - Change the command prefix.
* `/kick {id} {ban}` - Kick a player, or ban them with `true`. **Host Only**
* `/forceskip {count votes}` - Force ends a meeting. **Host Only**
* `/endgame` - Force end the game. **Host Only**
* `/removeplayer {identifier}` - Remove a player from local Anti-Cheat data by Friend Code or HashPuid.
* `/removeall` - Remove all players from local Anti-Cheat data.

## Credits

A huge thank you to everyone who contributed to making BetterAmongUs, the mod this is built on!

- **BetterBetterAmongUs**: [jamalisontop69](https://github.com/jamalisontop69)
- **Original Developer**: [D1GQ](https://github.com/D1GQ)
- **Contributor**: [Nyx](https://github.com/DeveloperNyx)
- **Contributor**: [At0mBomba](https://github.com/At0mBomba)

## Contacts
Please don't send BetterBetterAmongUs problems to the original BetterAmongUs developers. Use [this repository](https://github.com/jamalisontop69/BetterBetterAmongUs) instead.

## License
[GPL-3.0](LICENSE), same as the original BetterAmongUs.

## Disclaimer

**BetterBetterAmongUs** is an unofficial, fan-made mod for **Among Us**. It is not affiliated with, endorsed by, or associated with **InnerSloth LLC** or the official **Among Us** game. All trademarks and copyrights related to **Among Us** are the property of **InnerSloth LLC**. This mod is created purely for entertainment purposes and to enhance the gaming experience!
