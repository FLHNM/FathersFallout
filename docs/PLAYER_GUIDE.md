# FathersFallout - Player Guide

Everything you need to install, host and join. The same guide ships in the download as
`README - START HERE.txt`.

> **Alpha.** Back up your saves first: copy `Documents\My Games\Fallout4\Saves` somewhere safe.

## 1. What you need

- **Fallout 4 version 1.11.240** (the current Steam version) with **all 6 DLC**.
  - **Steam:** everything works, including joining friends through Steam (no IP needed).
  - **GOG:** should work if your game is the same version, but GOG hasn't been tested yet in this
    alpha. GOG players host and join **by IP**.
  - **Game Pass / Microsoft Store:** not supported (no script extender).
- Three free tools from their own authors - the launcher checks for them and links to each:
  [F4SE](https://f4se.silverlock.org/),
  [Address Library for F4SE Plugins](https://www.nexusmods.com/fallout4/mods/47327),
  [F4SE Menu Framework](https://www.nexusmods.com/fallout4/mods/105090).
- **Best: the same plugins for everyone** - the base game + DLC (+ the same Creation Club items).
  Different mods no longer break sync (Update 20), but things from a mod only one player has won't
  show for the others. See `LOAD ORDER.txt` in the download.
- **Everyone on the same update.** Older versions are refused when they connect.

## 2. Install (about 2 minutes)

1. Download the zip from [Releases](https://github.com/FLHNM/FathersFallout/releases) and **extract** it anywhere (Desktop is fine):
   right-click → **Extract All**. Don't run the launcher from inside the zip, and keep `FathersFallout.exe`
   next to its `mod` and `server` folders.
2. Open **`FathersFallout.exe`**. If Windows says *"Windows protected your PC"*, click
   **More info → Run anyway** (see the [FAQ](FAQ.md#windows-says-windows-protected-your-pc) for why).
3. **SYSTEM CHECK** shows what's installed. Anything marked `[!!]` has a download link:
   - **F4SE** (Nexus or f4se.silverlock.org, same files): `f4se_loader.exe` + `f4se_1_11_240.dll` next to `Fallout4.exe`, and its
     `Data\Scripts` folder into your Fallout 4 `Data` folder.
   - **Address Library:** the `.bin` file into `Data\F4SE\Plugins`.
   - **Menu Framework:** its `F4SE`, `Interface` and `Scripts` folders into `Data`.
   - Game not found? Press **[ GAME FOLDER ]** and pick the folder with `Fallout4.exe`.
4. Press **[ INSTALL / UPDATE FATHERSFALLOUT ]** (PLAY also does this every time).
   *Access denied?* Right-click `FathersFallout.exe` → **Run as administrator**, once.
   *A file is missing?* The launcher's message line says why - see the [FAQ](FAQ.md#install-says-f4mpclientdll-or-another-file-is-missing).
5. You need a save of your own. No save yet? Start Fallout 4 normally, choose New, walk out of
   Vault 111, save, quit, and come back to the launcher.

## 3. Hosting (the player whose world everyone joins)

1. Choose **[ HOST ]**, type your name, pick your save, press **PLAY**.
   - Optional: **PASSWORD FOR YOUR GAME** - friends then need the same password to join. Don't use
     your Steam or email password.
   - **[X] FRIENDS ONLY** (on by default): only people on your Steam friends list can join through
     Steam. Turn it off only if you want someone who isn't your Steam friend - then set a password.
2. The game starts, loads your save and starts the co-op server by itself.
   If Windows Firewall asks about `FathersFalloutServer`, click **Allow** (only needed for IP joins).
   It asks once more after Update 23 because the server file was renamed.
3. **Steam friends can join you now.** Your Steam **friend code** is shown under HOST - give it
   to friends if Steam can't find you automatically.
4. **Friends without Steam (GOG)** join by IP: press **[ MY IP FOR FRIENDS ]** (copies your
   internet IP) and forward **UDP port 7779** on your router to your PC. Players in the same house
   use the "SAME HOUSE" address instead - no forwarding needed.

Only **one** player hosts. Start the host's game first.

### Dedicated server (Update 28) - the world stays up
Runs only the server, with no game open, on any Windows PC that stays on.

1. **[ HOST ]** → **[X] DEDICATED SERVER (NO GAME)**. Pick **CAMPAIGN CO-OP** or **WASTELAND WARS** at the top.
2. Set the **PORT** (campaign `7779`, Wars `7790`), a **SERVER PASSWORD** if you want one and, for the campaign,
   an optional **WORLD OWNER**.
3. **START SERVER**. The server opens in its own window - keep it open, close it to stop. Allow it in Windows Firewall.
4. Friends join **BY IP** with your internet IP (**[ MY IP ]**) and the port; forward that UDP port to the server PC.
   To play on the same PC, join `127.0.0.1`. Steam join doesn't work with a dedicated server.

- **Campaign co-op:** someone's game still runs the shared world (NPCs, quests, builds); the server picks who. With a
  **WORLD OWNER** set, only that player hosts, so the world carries on in their save between sessions. Empty = the
  first player in hosts. If the host leaves, the others play on and the next player to connect hosts.
- **Wasteland Wars:** the war lives on the server (NPC world, crews, claims) and carries on whoever is online.

## 4. Joining a friend

### Through Steam (recommended)
1. **[ JOIN A FRIEND ]** → **[ THROUGH STEAM ]**.
2. **Friend code or name:** leave it **empty** to join whichever Steam friend is hosting, or type
   the host's friend code (shown in their launcher, or in Steam under *Friends → Add a Friend*)
   or part of their Steam name.
3. Your name, the **host's password** if they set one, **your** save, **PLAY**.

No IPs, no port forwarding. You must be on the host's Steam friends list (unless the host turned
**FRIENDS ONLY** off). If it says *"no Steam friend is hosting"*: make sure the host is
already in game, that you're Steam friends, or type the host's friend code. It keeps looking for
about a minute.

### By IP (GOG, or if Steam join doesn't work)
1. **[ JOIN A FRIEND ]** → **[ BY IP (GOG) ]**.
2. The host's IP (from their **[ MY IP FOR FRIENDS ]**) and port `7779`.
3. Your name (and the host's password, if any), your save, **PLAY**. The host must have UDP 7779 forwarded.

## 5. In game

- **Co-op menu:** **F1 → FathersFallout → Menu** - connect/disconnect, host or join, pick which
  character others see, and **Teleport to host** (campaign co-op only).
- When you join, you're moved next to the host (or told how far away they are).
- **Guests:** while connected, the **host's world and story are the story**. Your quests are moved
  up to the host's progress and NPCs go where the host has them. **This changes your save** - use
  a separate save (a copy of your character) for co-op if you want your own playthrough untouched.
- **Shared:** movement and animations, weapons and armor (with mods), power armor, furniture (sitting,
  lying, cooking - players and NPCs), NPC idles, shooting and melee, damage
  (other players' hits only hurt you if you switch **Friendly fire** on in the menu - off by default since Update 28),
  enemies and NPCs, deaths, explosions, doors and switches (gates a quest opened for one player
  open for everyone), items you drop for each other, containers (including the ones you build at
  settlements), building / moving / scrapping in workshops, power wires, settlers' jobs, quest progress,
  time of day and weather, and unlocked doors and containers (the server remembers them for players who join later).
- **Down, not dead (Update 29):** while playing together, the hit that would kill you puts you **down**
  instead. A friend revives you by **crouching beside you for 3 seconds**. A window gives you the choices:
  **RESPAWN AT HOST** (guests get up next to the host), **LOAD LAST SAVE** (the game's own death) or wait
  for a friend. If nobody comes in 90 seconds, guests respawn at the host and the host's last save loads.
  Switch it off in **F1 → Sync** ("Down, not dead").
- **Voice chat:** hold **N** to talk to the players around you (push to talk). Voices fade with distance
  (silent by about 45 m), come from the side the speaker is on, and only carry where you are (the same
  building, or outdoors together). **F1 → Voice chat:** change the talk key (any key or mouse button),
  mic and voice volume, switch it off, or tick **hear myself** to test your mic (with a level meter).
  It uses your Windows default microphone.

## Wasteland Wars (experimental)

A separate game mode: Rust, in Fallout 4's Commonwealth, with no story. It never touches your campaign: it has its own characters, saves, server and port (UDP 7790).

- In the launcher click **WASTELAND WARS (EXPERIMENTAL)** at the top, pick **+ START A NEW WAR**, then **PLAY**. Press NEW in the game and make your character at the mirror.
- You start at a random settlement. Read the note and press OK.
- It's played in the game's **Survival** mode: eat, drink and sleep. **Sleeping in a bed saves your game**, and so does quitting from the menu. There's no fast travel.
- Press **F1** to start a crew or pick a side. Clear a settlement and hold its workbench for 30 seconds to take it.
- If you die, your gear stays in a bag where you fell. The HUD tells you how far away it is and in which direction until you empty it. Your crew (or your faction) can revive you first: you're down, not dead, for 60 seconds.
- You get up at the **last bed you slept in**, even far away.
- **F1 → Camp → SET UP CAMP HERE** puts down a camp kit where you stand: a sleeping bag (your respawn point), a cooking fire, a weapons workbench and a stash. **MOVE CAMP HERE** / **PACK UP CAMP** take it with you.

## 6. Something went wrong?

See [Known issues](KNOWN_ISSUES.md) and the [FAQ](FAQ.md). Found a new bug? Press
**[ SHARE LOG ]** in the launcher right after playing and attach the file to a
[bug report](https://github.com/FLHNM/FathersFallout/issues/new?template=bug_report.yml) - details in the
[FAQ](FAQ.md#how-do-i-report-a-bug).

## 7. Uninstall

Delete `F4MPClient.dll` and `FathersFallout.ini` (`F4MP.ini` in versions before Update 23) from `Fallout 4\Data\F4SE\Plugins`. Your saves stay as they are.
