# VELODUEL

A fast, low-fi movement-based 1v1 arena FPS built in Unity with Quake-style air-strafing, bunny-hopping, surf ramps, grappling, 50 procedural arenas, 8 game modes, and a zero-dependency Python UDP matchmaker/NAT-relay server.

---

## Features

* **Classic Movement Physics:** Air-strafing, auto bunny-hopping, surf ramps, wall-kicks, grappling hook, and directional dash with a live `u/s` speedometer.
* **50 Procedural Arenas:** Cyber Duel, Sky Towers, Surf Canyon, Frost Glacier, Kinetic Rig, Clockwork, Magma Foundry, Portal Nexus, Shatter Palace, Bamboo Dojo, and 40 more arenas across low-gravity, slick ice, moving platforms, teleporters, updraft vents, and hazard pits.
* **8 Game Modes + Sandbox:**
  * Classic Duel (2-weapon carry limit + map pickups + Best-of map rotation)
  * Instagib (Railgun + Katana)
  * Gun Game
  * Loadout Roulette & Hot-Swap Arsenal
  * One in the Chamber
  * Blade Duel (Melee-focused)
  * Time Trial & Solo Movement Sandbox
* **Arsenal, Melee & Gadgets:**
  * **Weapons:** Pistol, Scoped Railgun, Rocket Launcher, Shotgun, SMG, Lightning Gun, Ricochet Disc Launcher, Grenade Launcher
  * **Melee:** Knife, Katana, Hammer, Shield (with guard/parry)
  * **Gadgets & Powerups:** Frag Grenades, Impulse Grenades, Vortex Grenades, Tripmines, Quad Damage, Mega Armor
* **Multiplayer (LAN + Relay):**
  * **Fight Random Player** matchmaking queue
  * **5-Character Room Codes** via UDP NAT-relay (no port forwarding required)
  * **Auto LAN Lobby Browser** & Direct IP fallback
  * In-game **Text Chat** (`/elo`, `/rank`, `/stats`, `/vs`, `/ping`, `/help`), **VOIP** (Push-to-Talk / Voice-Activated), **Killcam Replay**, and **ELO Rank Tiers**.

---

## Project Setup (Unity)

* **Unity Version:** `2022.3.40f1` (tested with Built-in Render Pipeline; procedural meshes, textures, and audio are generated via scripts in `Assets/Scripts/`).
* **Open & Build:**
  1. Clone the repository and open the root folder in **Unity Hub** using **Unity `2022.3.40f1`**.
  2. Open any scene and press **Play** — `ArenaBootstrap` initializes `ArenaMatchManager` automatically.
  3. Build for Windows (`File → Build Settings → PC, Mac & Linux Standalone`).

---

## Self-Hosting the Matchmaker & NAT-Relay Server

The relay server lives in [`Server/`](Server/) and uses **Python 3 standard library only** (`matchmaker_server.py`, UDP port `7778`).

### Option 1: Docker Compose / ZimaOS

1. Copy [`Server/.env.example`](Server/.env.example) to `Server/.env` (excluded from Git):
   ```env
   VELODUEL_ADMIN_UUIDS=your-hardware-uuid-here
   VELODUEL_ADMIN_SECRET=change-this-to-a-long-random-secret
   ```
   *(On ZimaOS, you can also set `VELODUEL_ADMIN_UUIDS` and `VELODUEL_ADMIN_SECRET` directly in your app container's Environment Variables UI.)*
2. Start the container from [`Server/`](Server/):
   ```bash
   docker compose up -d
   ```
3. Forward **UDP port `7778`** on your router/firewall to the server host.

### Option 2: Run Directly with Python 3

```bash
export VELODUEL_ADMIN_UUIDS="your-hardware-uuid-here"
export VELODUEL_ADMIN_SECRET="change-this-to-a-long-random-secret"
python3 -u Server/matchmaker_server.py --host 0.0.0.0 --port 7778
```

---

## Windows SmartScreen Note

Unsigned indie Windows builds downloaded via a browser may trigger a **"Windows protected your PC"** SmartScreen prompt on first run. Click **More info → Run anyway** (or right-click the archive/executable → **Properties → Unblock**).

---

## License

Licensed under the [MIT License](LICENSE).
