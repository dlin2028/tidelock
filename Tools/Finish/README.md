# Fleet surface maps

Run `Tools/bake-finishes` at the project root after editing the drawing code here. It uses a C++17 compiler and zlib. Unity loads the resulting PNGs from `Assets/Game/Models/Resources/TideFleet`. Opening the game or building the player does not require the baker.

Each map is 2048 × 2048. Keep the Unity imports linear, mipmapped, repeating and free of transparency processing. The alpha channel contains material data. The standalone import uses BC7.

| Sheet | Span | R | G | B | A |
|---|---|---|---|---|---|
| Field, Carapace, Ceramic, Grown | 32 m | Value | Height | Recess to accent | Exposed substrate |
| Machinery | 24 m | Value | Height | Recess to accent | Exposed substrate |
| Abrasion | 12 m | Grain | Scratches | Grime | Tool marks |

In the plate maps, 128 is neutral for value, height and accent. Sheet coordinates wrap at the edges. Keep the span in sync with `PlateFinish.hlsl` to preserve the physical size of fittings. That shader projects the plates in local space, choosing different regions at adjacent lattice points. The finish seed comes from the blueprint, unit and articulated part. Wear is sampled independently at several scales.

## Checking changes

Build a new player with `Tools/art-build Player`, then run the following command from the project root.

```sh
ART_APP="$PWD/Library/TideArt/Build/Tidelock.app" Tools/art-check finishes
```

Inspect the nine fixed-pose images and five flat panels in `.audit/art/finishes`. Each panel shows a 128 m field. The check compares local brightness differences horizontally and vertically at 8, 12, 24 and 32 m offsets. A peak correlation of 0.45 or higher fails the check. Look for doubled hatches or broken seams at patch boundaries as well. Those are distinct from regular repetition.
