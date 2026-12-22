# Tidelock

Command one of four factions in a real-time strategy game fought on land, at sea and in the air. Queue your first factory, send engineers to reclaim the wreckage and zoom from a single gun turret to the entire front.

**[Download for Windows x64](https://github.com/dlin2028/tidelock/releases/latest/download/Tidelock-Windows-x64.zip)** · **[Download for macOS](https://github.com/dlin2028/tidelock/releases/latest/download/Tidelock-macOS-Universal.zip)** · [Release notes](https://github.com/dlin2028/tidelock/releases/latest)

<a href="https://github.com/dlin2028/tidelock/releases/download/v2026.12.21.1/Tidelock-Broadside-1280x560.mp4">
  <picture>
    <source media="(prefers-reduced-motion: no-preference)" srcset="docs/media/broadside.webp">
    <img src="docs/media/broadside.jpg" width="960" alt="Broadside trailer — the Hinterland fires across Glass Narrows and sinks under artillery fire. Download the two-minute MP4.">
  </picture>
</a>

**Broadside** · 2 minutes · [Download trailer](https://github.com/dlin2028/tidelock/releases/download/v2026.12.21.1/Tidelock-Broadside-1280x560.mp4) · [Full resolution](https://github.com/dlin2028/tidelock/releases/download/v2026.12.21.1/Tidelock-Broadside-2560x1120.mp4) · [Match replay](https://github.com/dlin2028/tidelock/releases/download/v2026.12.21.1/Tidelock-High-Water.tide)

At **0:45**, the Hinterland fires six shells across 1.31 km of open water. At **0:51**, enemy artillery hits the battleship from 1.92 km away. The camera stays with the ship until its forward guns slip beneath the waves.

The trailer follows one scripted 4v4 on Glass Narrows from the first factory to the nuclear exchange. It uses a cinematic replay camera, slow motion and time compression.

## Play

Extract the whole ZIP and keep the files together.

- **Windows x64** — Run `Tidelock.exe` from the extracted folder.
- **macOS** — Open `Tidelock.app` on Apple silicon or Intel. The app is ad hoc signed. Apple has not notarized it, so macOS may block the first launch.

For multiplayer, use the same release as the other players. The ZIP includes an [optional Python relay](Services/tidelock_service.py) for hosting your own games.

## Watch the match in game

Download the [High Water replay](https://github.com/dlin2028/tidelock/releases/download/v2026.12.21.1/Tidelock-High-Water.tide). In the lobby, choose **Replays** → **Open replay folder**. Copy the `.tide` file there, select **Refresh**, then **Watch match**. The match uses a 10 km map and 10× income.

## Build from source

Open the repository in Unity 6000.7.0f1 with the build support module for your platform. Choose **Tidelock → Verify** to run the simulation checks, then **Tidelock → Build Mac** or **Tidelock → Build Windows**. The game goes into `Build/`.
