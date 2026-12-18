# Tidelock blueprint IDs

Blueprint IDs start with `0.` for Galactic Earth Union GEU, `1.` for Brigade, `2.` for Iskur, and `3.` for Xebyll. Neutral scenery uses the unprefixed IDs `rock`, `tree`, and `wreck`.

Version 26 keeps the v24 production IDs for mods, queues, bans and recordings. Read `Spec.ClassName` and `Spec.Description` for the current class and job. The ID suffix identifies a production slot. Multiple tiers of engineers can share a class. Older recordings use the earlier catalog and combat rules.

Brigade has a separate T1 satellite factory, `1.cell`, built by engineers. Its production options are `1.scout1` and `1.tank1`. It operates without a relay.

| Slot | GEU | Brigade | Iskur | Xebyll |
| --- | --- | --- | --- | --- |
| `tank1` | 8×8 patrol gun | Pack runner | Laser skater | Pack biter |
| `fighter2` | Electronic escort | Sky trap | Radar deception drone | Carrion moth |
| `battleship3` | Offshore siege barge | Tidal cordon | Fleet shield projector | Reef guardian |

| Retained ID | Current role |
| --- | --- |
| `0.mobileshield2` | Quartermaster field repair truck |
| `0.carrier3` | Fleet Tender repair ship |
| `0.bomber4` | Kingspan heavy airlift |
| `1.missile4` | Cross Current colony screen |
| `2.arty1` | Prism optical observer |
| `2.silo4` | Skyline Relay observation network |
| `3.arty1` | Spore Seeder acid sower |
| `3.mobileshield2` | Lantern Carapace nurse |
| `3.mobilejammer2` | Bleached Eye carrion grazer |

- Early infrastructure uses `mex1`, `gen1`, `hydro1`, `radar1`, `turret1`, and `staging1`.
- Factories use `land1`, `air1`, or `naval1`. Append the level and type for advanced factories, as in `land2hq` and `land3support`.
- The engineer tracks use `engineer1`–`engineer3`, `airengineer1`–`airengineer3`, and `navalengineer1`–`navalengineer3`.
- Early forces use `commander`, `tank1`, `arty1`, `scout1`, `airscout1`, `fighter1`, `bomber1`, `frigate1`, and `submarine1`.
- Air factories produce scouts at T1 (`airscout1`). The T3 slot (`airscout3`) includes the GEU maritime patrol aircraft. The T2 radar plane uses `airradar2`.
- `shield2` identifies the stationary area shield. `mobileshield2` identifies the land-factory support slot.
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

## Range profiles in v32

[RangeProfiles.cs](RangeProfiles.cs) sets minimum and maximum weapon radii and intel radii after the class profiles and before mod overrides. The reference is [FAF 3841](https://github.com/FAForever/fa/tree/3841/units), checked against the [unit database](https://unitdb.faforever.com/). A [5 km map spans 256 FAF units](https://wiki.faforever.com/en/Development/Mapping/Further-changes-to-the-scenario-file) and 500 Tidelock units. Multiply by 500/256 once to convert a radius. The HUD converts Tidelock units to metres.

GEU uses UEF as its starting point, Brigade uses Cybran, Iskur uses Aeon, and Xebyll uses Seraphim. Match by mission and tech tier. A ship carrying several weapons uses a separate radius for each mount. An ability unique to Tidelock uses a comparable system, such as cruiser radar for an airborne early warning plane or a submarine hunter’s torpedo for a secondary launcher. The Brigade experimental array combines the radar and omni of an omni station with the sonar of a T3 sonar platform. The two experimental siege guns have the same coverage and different firing cycles.

The maximum radius includes any optical extension. Commander gun and overcharge upgrades change 22 to 30 FAF units. Missile and torpedo attachments have their own fixed limits. Bombers still time drops against their flight path. A surface unit needs live intel and a clear path for direct fire. Water vision identifies submerged targets, including those hidden from sonar. Previous recording versions retain their own range profiles.
