# Tidelock

Command one of four factions in a real-time strategy game fought on land, at sea and in the air. Queue your first factory, send engineers to reclaim the wreckage and zoom from a single gun turret to the entire front.

**[Download for Windows x64](https://github.com/dlin2028/tidelock/releases/latest/download/Tidelock-Windows-x64.zip)** · **[Download for macOS](https://github.com/dlin2028/tidelock/releases/latest/download/Tidelock-macOS-Universal.zip)** · [Release notes](https://github.com/dlin2028/tidelock/releases/latest)

<a href="https://github.com/dlin2028/tidelock/releases/download/v2026.12.21.1/Tidelock-Broadside-Crossfire-1280x560.mp4">
  <picture>
    <source media="(prefers-reduced-motion: no-preference)" srcset="docs/media/broadside-crossfire.webp">
    <img src="docs/media/broadside-crossfire.jpg" width="960" alt="Download the two-minute Broadside trailer (MP4). The preview cycles through a walker duel, aircraft, bases and the sinking of the Hinterland battleship.">
  </picture>
</a>

**Broadside** · 2 minutes · [Download trailer](https://github.com/dlin2028/tidelock/releases/download/v2026.12.21.1/Tidelock-Broadside-Crossfire-1280x560.mp4) · [Full resolution](https://github.com/dlin2028/tidelock/releases/download/v2026.12.21.1/Tidelock-Broadside-Crossfire-2560x1120.mp4) · [Match replay](https://github.com/dlin2028/tidelock/releases/download/v2026.12.21.1/Tidelock-Broadside-Crossfire.tide)

## Play

Extract the whole ZIP and keep the files together.

- **Windows x64** — Run `Tidelock.exe` from the extracted folder.
- **macOS** — Open `Tidelock.app` on Apple silicon or Intel. The app is ad hoc signed. Apple has not notarized it, so macOS may block the first launch.

For multiplayer, use the same release as the other players. The ZIP includes an [optional Python relay](Services/tidelock_service.py) for hosting your own games.


## Build from source

Open the repository in Unity 6000.7.0f1 with the build support module for your platform. Choose **Tidelock → Verify** to run the simulation checks, then **Tidelock → Build Mac** or **Tidelock → Build Windows**. The game goes into `Build/`.

## License

Tidelock is licensed under the [GNU General Public License v3.0](LICENSE) (GPL-3.0-only).
