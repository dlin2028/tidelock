# Tidelock blueprint IDs

Blueprint IDs start with `0.` for Galactic Earth Union GEU, `1.` for Brigade, `2.` for Iskur, and `3.` for Xebyll. Neutral scenery uses the unprefixed IDs `rock`, `tree`, and `wreck`.

- Early infrastructure uses `mex1`, `gen1`, `hydro1`, `radar1`, `turret1`, and `staging1`.
- Factories use `land1`, `air1`, or `naval1`. Append the level and type for advanced factories, as in `land2hq` and `land3support`.
- The engineer tracks use `engineer1`–`engineer3`, `airengineer1`–`airengineer3`, and `navalengineer1`–`navalengineer3`.
- Early forces use `commander`, `tank1`, `arty1`, `scout1`, `airscout1`, `fighter1`, `bomber1`, `frigate1`, and `submarine1`.
- Every faction's air factories produce scout planes at T1 (`airscout1`) and T3 (`airscout3`). The T2 radar plane uses `airradar2`.
- `shield2` identifies the stationary area shield. `mobileshield2` identifies the land-factory version.
- `tidal2` is the submerged generator and energy store. `navalbomber2` is the coastal bomber.

| Faction | Experimental suffixes |
| --- | --- |
| Galactic Earth Union GEU | `bastion4`, `breakwater4`, `bomber4`, `supergun4` |
| Brigade | `walker4`, `carrier4`, `missile4`, `omni4` |
| Iskur | `ark4`, `flyingcarrier4`, `supergun4`, `silo4` |
| Xebyll | `walker4`, `behemoth4`, `gunship4`, `reactor4` |

## Combat profiles in v41

[CombatProfiles.cs](CombatProfiles.cs) sets base health, shield strength and weapon cycles after the turrets have been placed. It uses the [FAF 3841 blueprints](https://github.com/FAForever/fa/tree/3841/units) and the [FAF weapon cycle calculation](https://github.com/FAForever/fa/blob/3841/lua/ui/game/unitviewDetail.lua#L596-L700). The [FAF Unit Database](https://fafunits.com/changelog) supplied the numerical snapshot. The game needs no network connection for these values. Mods apply afterward. Older recordings keep their original stats.

GEU follows UEF, Brigade follows Cybran, Iskur follows Aeon and Xebyll follows Seraphim. The roster keeps its own weapons, target restrictions, area effects, armor and faction abilities. These choices affect damage in combat.

| Slot | Reference |
| --- | --- |
| `tank1` | UEL0201, URL0107, UAL0201, XSL0201 |
| `heavy3` | XEL0305, XRL0305, UAL0303, XSL0303 |
| `arty2` | T2 mobile missile launchers |
| `battlecruiser3` | XES0307 across all factions |
| `battleship3` | UES0302, URS0302, UAS0302, XSS0302 |
| `bastion4`, `breakwater4`, `bomber4` | UEL0401 mobile factory, UES0401 carrier hull, XEA0306 heavy transport |
| `walker4`, `behemoth4` | URL0402 for Brigade, XSL0401 for Xebyll, UAL0401 for the larger crawler |
| `flyingcarrier4`, `gunship4` | UAA0310, URA0401 |
| `supergun4` | XAB2307 rapid artillery for GEU, UEB2401 long-range artillery for Iskur |

Each weapon pair gives the total damage of a volley and the seconds between the starts of two volleys. For example, each of three GEU battleship turrets gets 3,000 of the 9,000 damage every 20 seconds. Linked barrels divide that damage at launch. Staggered mounts subtract the time between rounds from the reload. Heavy cannons group rapid shots into stronger volleys and sustained beams divide their damage among timed pulses. Both preserve the reference damage per second when their cadence differs.

Units with no exact counterpart borrow a comparable system. All three engineer tracks share one health value per faction and tier. Field medics use engineer health, the coastal bomber uses the torpedo bomber's payload, and capital ship secondary guns use frigate volleys. The commander's fixed energy charge buys the minimum overcharge yield with separate limits against commanders and structures.
