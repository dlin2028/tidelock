# Tidelock verification

[Search the report](FeatureReport.html) · [Download the results](Checks/Results.tsv) · [Read the original](Checks/Original.md) · [Play](Build/Tidelock.app)

I checked the [Apple silicon build](Tidelock-macOS.zip) on December 15, 2026 using Unity 6000.7.0f1. The report follows the original order. It indexes 635 bullets and 45 table rows, including repeated priorities. This yields **645 items in the 30 numbered sections** and **35 S and A priorities**. Each priority points to the underlying checks. The explanatory paragraphs inform the scenarios and do not add to the count.

Every numbered item has at least one passing check in the report. The unit of the count is an item in the brief. One test can check several items, and one item can have several results. Some results come from isolated tests of an individual rule, others from complete matches. The exact observation is the limit of each claim. For example, one funded project took the full output of 96 engineers. Assistants can join without a separate crew limit, subject to space, resources and the match's unit cap.

## Projectile designs and T2 construction

[Watch 12 projectile comparisons](Tidelock-Projectile-Compare.mp4) · [Browse the projectile inventory](.audit/ordnance/inventory/Projectile%20inventory.csv) · [See the Build grid](Tidelock-T2-Engineer.png) · [Open the T2 catalog](Tidelock-T2-Catalog.png)

**Projectile designs.** The [renderer check](.audit/ordnance/inventory/report.py) compared geometry, dimensions, orientation and colors for projectiles and effects. At a common scale and speed, 236 stock mounts went from [8 distinct combinations](.audit/ordnance/inventory/baseline/summary.tsv) to [234](.audit/ordnance/inventory/final/summary.tsv). With 11 optional commander mounts, the count reaches 245 of 247. All **170 armed blueprints** have distinct full loadouts. Small differences can be hard to see in play.

Two pairs deliberately share designs. Floating Meridian and Sunline share a glider rocket. Below the Wake and Flickerwake share a bubble wake. At stock size with speed held constant, both pairs still match. At stock speeds the wakes differ, bringing the stock count to 235. In the [video checks](.audit/ordnance/film/comparison.log), all 1,080 paired frames matched on simulation checksum, tick, shot sequence and type, muzzle position, hull and shields.

**T2 construction.** Select a T2 or T3 engineer. In **Build**, press **Q** for a T2 mass extractor or **A**, **S** or **F** for an air, naval or land HQ. Hold **Option** with those keys in Classic. **B** opens **All buildings**. The [T2 catalog](Play.md#building-with-t2-engineers) now includes all 21 structures from the start. Support factories need a matching allied T2 or T3 HQ to train T2 units.

In the version 5 build, the [interface check](Checks/Interface.cs#L246) placed all 21 orders with each of three engineer branches across four factions. That build unlocked support factories after HQ construction. The [construction check](Checks/Commanders.cs#L325) completed 16 projects at full cost. All 12 HQs trained T2 engineers, all four extractors earned their rated income and all 16 buildings retained their upgrades.

Recordings from version 8 onward allow engineers to build T2 support factories before an HQ. The [version 5 player check](.audit/ordnance/release/engineer-final/1600x900/player.log) verified the four Build shortcuts. Playback of two archived version 4 recordings, a movement and production test and a duel, reproduced both final checksums.

## Combat tiers and firing effects

[Watch one Marching Foundry fight 300 Hearth tanks](Tidelock-300.mp4) · [Compare the previous player on the left with the update on the right](Tidelock-Titans-Compare.mp4) · [Watch the new visuals](Tidelock-Titans.mp4) · [See all 72 matchups](Tidelock-Balance.csv)

The **1 / 5 / 20 / 300** targets describe battlefield strength. Hull, shields, damage, reload times, splash and production costs vary by role. The [matchup tests](.audit/titans/targets/.audit/accept/FactionTrials.tsv) used four factions, with one advanced unit surrounded by opponents on flat ground or open water. Each opponent received an attack order. The test used standard unit stats, promotions and collision rules. Units with an energy drain had a remote generator. Cloaking, fog and AI were off.

| Lone unit | Tech 1 attackers | Wins | Losses |
| --- | ---: | ---: | --- |
| Tech 2 heavy | 5 tanks | 15 of 16 | Truss Lancer against Cindermaw |
| Tech 3 heavy | 20 tanks | 15 of 16 | Raker against Cindermaw |
| Ground experimental | 300 tanks | 22 of 24 | Night Estuary and Floating Meridian against Vane |
| Air experimental | 300 mobile anti-air units | 12 of 12 | None |
| Submersible carrier | 300 frigates | 4 of 4 | None |

Each row in the [battle log](.audit/titans/targets/.audit/accept/FactionTrials.tsv) marked FAIL means the lone unit lost. The four losses count in the table. The trial covers a dense formation. In a match, spacing, range, terrain and the mix of units can change the outcome. The [Marching Foundry recording](.audit/titans/show/run.log) reached zero opponents at tick 352 with 300 credited kills. Its checksum of −1228829550 matches the headless test. Of the 300 tanks, 289 fired at least once.

In a [separate test at the previous group sizes](.audit/titans/limit/.audit/accept/PastScale.tsv), all four Tech 3 heavies lost to 50 Hearth tanks. Eight of ten mobile experimentals lost against 1,000 opponents. Marching Foundry and Night Estuary beat 1,000 tightly packed Hearth tanks, finishing with 7.38% and 33.69% of their promoted hull strength. Their opponents fired from a crowded formation. The results describe those battles, and 300 is an approximate target.

The comparison shows heavier mounts, localized recoil, short charge cues and square selection corners. Close camera recoil reached four pixels at 900p. The projection stays steady while giving orders or viewing the strategic map. During two straight walks, the [mean horizontal motion of the steadier foot](.audit/titans/gait.log) fell from 0.0486 to 0.0003 world units per frame for Walking Caldera and from 0.0772 to 0.0007 for Night Estuary.

At 27 seconds, the [visual test](.audit/titans/scenes) starts a slow torpedo pointing away from the target to force a turn. Its wake stays on the water after contact at 29.4 seconds. The [wake check](.audit/accept/Impact.tsv) verifies that turning preserves the first leg, two views share a single emission and old segments fade to zero vertices.

Version 4 introduced this combat balance. Earlier recordings retain their original balance. All four [archived version 3 campaigns](.audit/titans/targets/.audit/accept/LegacyClips.tsv) reproduced their end ticks and checksums. Use the same build for all multiplayer participants.

## Impact locations

[Compare the old aim on the left with the new aim on the right](Tidelock-Impacts-Compare.mp4) · [Watch the updated player](Tidelock-Impacts.mp4) · [Inspect the hit locations](.audit/spots/stats-final)

Each shot at a unit now picks a point within its collision volume. The point varies with the firing unit, mount, target and simulation tick. Guided rounds keep that point relative to the turning target. The existing spread and movement rules still apply, so units can dodge and intervening objects can take hits. Ground orders and strategic nuclear strikes keep their requested coordinates.

In the [combat checks](.audit/accept/Impact.tsv), eight successive bolts hit eight distinct spots. Eight beam shots did the same. Both sequences repeated exactly. The [video fixture](.audit/spots/scenes) shortens reloads, disables ordinary spread, increases target health and uses a test bolt at sea. Across those three scenes the 40 direct hits dealt the same damage as before, and all ten beam endpoints matched their contact flashes.

The [standard tank checks](.audit/spots/stock/.audit/accept/StockSpots.tsv) used all four factions with normal weapon settings against a heavy tank at four different angles. Bolts hit 10 distinct spots in 11 shots, rockets 14 in 18, beams 10 in 12 and shells 8 in 9. The check groups contacts by position rounded to 0.05 game units.

Version 3 introduced varied impact locations. The player uses the earlier aiming rules for versions 1 and 2. All four [campaign recordings from the previous build](.audit/spots/finaltest/.audit/accept/LegacyClips.tsv) reproduced their end ticks and checksums. A version 1 test built from the first campaign also reproduced all 963 ticks and both checksums.

## Wakes, tracks and footprints

[Watch the seven turns](Tidelock-Trails.mp4) · [Compare the previous build on the left with the update on the right](Tidelock-Trails-Compare.mp4) · [Check the routes](.audit/wakes/compared)

Watch the destroyer turn north in the first scene. Its earlier wake keeps spreading across the water while fresh foam follows the bow and stern. Each tank tread follows its own curve. Walkers plant alternating footprints and wheeled scouts and engineers leave tire tracks. The last three scenes show hover dust, submarine bubbles and smoke from a damaged fighter. Both runs matched on simulation tick, checksum and flash count for all 1,110 frames.

Ground marks fade over 7.4 seconds. The renderer records them in close views and fades them out as you zoom out. It keeps the newest 8,192 marks across all units, so crowded fights can erase older marks sooner. The [camera checks](.audit/accept/CameraChecks.tsv) cover turns, jumps, stops, fading and split-screen duplication. The [visibility and capacity checks](.audit/wakes/densecheck/.audit/accept/CameraChecks.tsv) cover fog, cloaking, switching sides and a second pass over 5,000 moving units.

I repeated the [5,000-tank benchmark](.audit/wakes/summary.csv) with the new effects at 1440 × 900 on an Apple M5 Pro using Metal, URP and 4× MSAA. Five four-second runs per view gave medians of **74.30 FPS close up**, **71.81 FPS in combat** and **74.72 FPS wide**. The views started with 214, 777 and 5,000 tanks on screen respectively. All runs used normal health, ended with 3,744 tanks and ran without window focus. Median 95th-percentile frame times ranged from 28.05 to 28.71 ms. [Repeat these three views](.audit/wakes/rerun)

The [frame checks](.audit/wakes/geometry.log) measured the turn at frame 117, tested both belts for continuity at frame 308 and detected two rows of prints at frame 522. The outside belt failed the continuity test in the first draft. Both belts passed in the final capture. These checks cover specific views. Foot placement on uneven ground still relies on visual inspection.

I ran [one additional pass](.audit/wakes/retake.log) while video encoding was using several CPU cores. That pass measured 56.75 FPS close up, 49.25 FPS in combat and 67.49 FPS wide. The game window was also in the background. The 15-run medians above exclude this separate pass.

## 5,000-unit battle

[View timings and individual frames](Battle5000.html) · [All measurements](.audit/sixty/summary.csv) · [Optimization log](.audit/sixty/decision.tsv) · [Repeat the comparison](.audit/sixty/rerun)

The Apple M5 Pro ran Tidelock at 1440 × 900 using Metal, URP and 4× MSAA. The following results are medians of five alternating pairs of four-second runs per view. All 20 samples retained window focus. The primary benchmark starts with 5,000 heavy tanks and two commanders. Two scripted forces move and fight on the 20 km Desert map with fog of war, damage, wrecks and the HUD enabled. AI and network play were outside the timing test.

| View | Original FPS | Updated FPS | Updated range | 95th-percentile frame | Simulation rate |
| --- | ---: | ---: | ---: | ---: | ---: |
| Combat, 777 tanks visible at the start of the updated runs | 10.46 | 75.55 | 75.06–75.80 | 27.1 ms | 9.97 ticks/s |
| Wide, all 5,000 tanks visible at the start | 8.68 | 74.23 | 73.72–74.48 | 29.5 ms | 10.00 ticks/s |

The updated player finished every full one-second interval with at least 70 frames. Simulation updates still produce individual frames longer than 16.7 ms. The render cap changed from 60 to 90 FPS. Simulation speed, unit stats and orders stayed the same. The [original replay](.audit/sixty/baseprobe/.audit/accept/ScaleReplay.tsv) and [optimized replay](.audit/sixty/alphaprobe/.audit/accept/ScaleReplay.tsv) matched through 100 ticks. The [visibility test](.audit/accept/Contacts.tsv) compares 130 scouts against two smaller groups across terrain and after moving.

The regular battle ended each updated timing sample with 3,744 tanks alive. A separate [20-second endurance test](.audit/sixty/steady/live/runs.csv) used 50× health and longer moves to keep all 5,000 alive. It measured 71.06 FPS in combat and 70.67 FPS wide with 200 ticks in each run. These changes apply only to the stress fixture. [Selecting all 2,600 friendly tanks](.audit/sixty/steady/mass/runs.csv) in another stress test measured 68.58 FPS at intermediate zoom, 71.71 FPS in combat and 75.37 FPS wide.

## Unit deaths and wreck recovery

[Watch the new animations](Tidelock-Wrecks.mp4) · [Compare the previous build on the left with the new build on the right](Tidelock-Wrecks-Compare.mp4) · [Check the capture](.audit/falling/endcheck.log)

The five scripted scenes follow a fighter, walker, battleship, heavy tank and bomber. Each [capture](.audit/falling/scenes) uses the same starting positions, orders and destruction frame. The cameras follow the hulls, so the view changes as their paths diverge. The first 30 frames of each scene matched simulation checksums before the hit.

| Check | Result |
| --- | --- |
| [Airborne impacts](.audit/accept/Impact.tsv) | A fighter moving at 14 units per second retained its forward velocity for 1.37 seconds. Hull at the landing site dropped from 100 to 20 on tick 14. The unit beneath the original hit kept all 100. Separate flights hit a ridge and continued along the edge of the map. |
| [Parked fighter](.audit/accept/Transport.tsv) | The plane stayed at its parking spot with zero free fall. |
| [Recovery orders](.audit/accept/Reclaim.tsv) | Engineers recovered all 33 mass from a fighter 20.3 units beyond the original hit and all 79.75 mass from a frigate that coasted 4 units and sank to the seabed. The airborne wreck could not be harvested. |
| [Walker pose samples](.audit/falling/rig/.audit/accept/Fallen.tsv) | In a separate Unity check, both walkers and all four commanders tilted 81° from vertical on contact, bounced back to 76.8° and settled at 81°. The check sampled the torso matrices on level ground. |
| [Animation checks](.audit/falling/film/run.log) | The battleship coasted 3.88 units and settled at a depth of 20 units after 5.75 seconds. The [final-tick test](.audit/falling/terminal.log) kept the match state fixed while a commander finished falling in fog. |

Moving wrecks follow deterministic paths with a brief transition from the last visible pose at close range. The terrain and water set the landing point. Units and buildings do not deflect the falling hull. Aircraft deal crash damage on the first simulation tick at or after contact. A completed match allows the remaining animation to play without applying more damage. Use the [previous build](.audit/falling/previous/Tidelock-macOS.zip) for recordings made before this change.

## Battlefield scale and travel time

[Compare unit sizes](Tidelock-Scale.html) · [Watch in motion](Tidelock-Scale.mp4) · [Travel tests](.audit/scaleup/transit.csv) · [Decision log](.audit/scaleup.tsv)

I reduced the radius of all 194 stock mobile units by 28%. This affects rendered size, movement clearance, collision and aiming. The 218 buildings and three neutral scenery definitions keep their dimensions. The [blueprint check](.audit/scaleup/sizes.csv) confirmed movement speed, capacity cost, hull, altitude, vision, mass and work stayed the same. The controls retain their minimum click target.

I checked [236 stock profiles](.audit/scaleup/speeds.csv). Bolts and shells travel 65% faster, rockets and torpedoes 50% faster, tactical missiles 35% faster and strategic missiles 20% faster. Bombs fall under stronger game gravity. Beams remain instantaneous. The game also updates interceptor speeds and turning animations. Damage, range, reload, salvo size and splash settings stayed the same. Smaller targets and shorter flight times can change combat outcomes.

The [controlled comparison](.audit/scaleup/verify-scale.py) used four factions and seven designs per faction. Each pair of tests used the same unarmed target and starting separation. All 25 traveling shots hit sooner and all three beam attacks remained instant. The median inclusive count from launch through first damage fell from five simulation ticks to three. Each tick lasts 0.1 seconds. The [stock tank check](Checks/Impact.cs) also verifies first-tick displacement and the exact tick of first damage. I reran 96 [fighter encounters](.audit/scaleup/scale.log) with and without fog. Each survivor landed.

The [initial run](.audit/scaleup/first.log) exposed an escort failure and two obsolete timing assumptions. The escort now keeps pace and the [yard survives](.audit/accept/Domains.tsv). The tactical check uses a recorded launch so it sees shots that resolve within a single tick. The [long-distance test](Checks/Scale.cs) checks actual travel against distance and speed within two ticks. The crossing took 668 in-flight ticks. All four campaign recordings reproduced their results in this build. Use matching builds for multiplayer and replay. [Previous Mac build](.audit/scaleup/backups/Tidelock-macOS.zip)

The [capture check](.audit/scaleup/endcheck.log) matched 960 frames by scene and tick using identical camera scripts. Camera tracking follows the simulated units, so movement and impact times can differ. Ten [background battle samples](.audit/scaleup/summary.csv) ran on an Apple M5 Pro at 1440 × 900 with 4× MSAA, five three-second runs per size. Median frame rates were 54.3 FPS at 500 units and 40.0 FPS at 2,000. The larger scene missed the 50 ms target on every run with a median 95th-percentile frame time of 55.1 ms.

## Industrial art direction

[Compare seven scenes](Tidelock-Comparison.html) · [Watch the 32-second capture](Tidelock-Foundry.mp4) · [Browse all units](Roster.html) · [Review the decisions](.audit/iron.tsv)

The [commander](Commander.png) and [armored column](Power.png) show the changes at close range. Raised covers, fasteners, cooling fins and chipped paint break up the armor. Small lights show activity and the team markings become more prominent as you pull back. The [coast](Flotilla.png), [highlands](.audit/art/iron/Highlands.png) and [desert](.audit/art/iron/Desert.png) share a lower sun angle. Buildings and wrecks have patches of disturbed soil or soot that follow their visible footprints.

The two Unity captures use the same [scripted camera and orders](.audit/iron/film.cs). The [comparison](.audit/iron/comparison.log) matched scene, simulation tick, world checksum and flash count on 960 frames across ten scenes. The [viewer check](.audit/iron/page.log) exercised all seven pairs and the slider controls in two window sizes. The [Metal player](.audit/art/iron/run.log) checked 236 articulation connections, 384 poses and 48 rays. All 412 [portrait masks](.audit/iron/pictures.log) were unique, animated and in frame. All four campaign recordings matched the prior build. I [compared the packaged files](.audit/iron/endcheck.log) to the installed app and [verified the archive](.audit/iron/package-proof.log).

I recorded five three-second runs per scene on an Apple M5 Pro at 1440 × 900 with 4× MSAA. Values below are medians. The [new runs](.audit/iron/summary.csv) and the [previous runs](.audit/wing/summary.csv) used the same mixed battles. All ten new runs kept window focus. The 2,000-unit scene exceeded the 50 ms frame target on every run.

| Scene | Previous FPS | Current FPS | Current 95th-percentile frame time |
| --- | ---: | ---: | ---: |
| 500 units at zoom 34 | 52.9 | 52.7 | 36.8 ms |
| 2,000 units at zoom 78 | 39.8 | 39.7 | 56.4 ms |

## Fighter flight

[Watch the player capture](Tidelock-Fighters.mp4) · [Fighter orders](Play.md#fighter-orders) · [Test results](.audit/accept/Transport.tsv) · [Decision log](.audit/wing.tsv)

The [first set](.audit/wing/WingTrials.cs) ran 48 scripted duels with full vision. The [second set](.audit/wing/FogWing.cs) enabled fog and started the directed attacks closer so both fighters could see their targets. In each set, the 12 fighter designs faced an identical opponent head-on, facing away, flying parallel and under explicit attack orders. Each pair had up to 900 simulation ticks on a flat test map. The [comparison](.audit/wing/compare.py) checks the exported measurements and matches two runs of the new code, including the recorded checksums.

| Observed behavior | Previous build | New build |
| --- | ---: | ---: |
| [Pairs making at least two close passes](.audit/wing/duels.csv) | 55 of 96 | 96 of 96 |
| Parallel starts with a close pass | 0 of 24 | 24 of 24 |
| Survivors stationary at ground level within 175 more ticks | 0 of 96 | 96 of 96 |
| [Move orders ending in a landing](.audit/wing/idles.csv) | 0 of 24 | 24 of 24 |

A close pass starts below 14 map units. The pair must separate beyond 18 units before the next one counts. All 96 new encounters ended with damage to both planes and one survivor. After landing on clear ground, all 24 move tests showed zero drift and fuel use over ten seconds and took off on the next order. [Group checks](.audit/wing/groups.csv) covered 24 fighters around one factory and three on one carrier. A separate check measured zero slip on a moving carrier. A fighter without a safe landing spot stays aloft and searches again.

The [27-second video](.audit/wing/film/frames.tsv) shows a duel, a ground landing and takeoff, then a carrier landing. The Unity player used scripted starting positions, camera moves and captions. Its flight code matches the shipped build. The [mixed battle benchmark](.audit/wing/summary.csv) recorded five three-second runs per scene on Apple M5 Pro at 1440 × 900 with 4× MSAA. At 500 units and zoom 34, median throughput was 52.9 FPS and the median 95th-percentile frame took 36.8 ms. At 2,000 and zoom 78, those values were 39.8 FPS and 56.5 ms. All five larger runs missed the 50 ms frame target.

For the [elevation test](Checks/Individuals.cs), the target now patrols so it stays airborne for the whole measurement. The [original idle target](.audit/wing/idle-target.tsv) descended during the check. Both thresholds and the model alignment check remain in place. To test continuous flight, the [flight check](Checks/Transport.cs) also uses a patrol order.

The [old allied orders](.audit/wing/initial-campaign.tsv) lost The Orison Cut at tick 2,462. In the [automated playthrough](Checks/CampaignRun.cs), the fighters now guard the lead bomber. The mission, opponents and victory conditions are unchanged. Use matching builds for multiplayer and replays. Earlier recordings with fighters may diverge because flight decisions and checksums changed.

## Projectile rendering

[Watch the comparison](Tidelock-Flight.mp4) · [Matched shots](.audit/tracer/comparison.log) · [Wide camera](.audit/tracer/wide/sheet.jpg) · [Battle timings](.audit/tracer/summary.csv) · [Decision log](.audit/tracer.tsv)

I recorded eight controlled scenes in the Unity player with the original and revised effects. The [comparison script](.audit/tracer/compare.py) matched world checksums, firing times, mount slots and shot sequences on 960 frame pairs across 160 distinct scene ticks. The 24-second video shows 90 frames per scene at half speed. Both views use the same camera and the lower view shows the update.

Three follow-up shots occurred after the tracking camera panned away from the firing unit. A separate pass at zoom 27 kept all 13 discharges in view and reproduced the same simulation checksums. I also inspected a tractor beam, a bomb and an air-dropped torpedo. The [45 impact checks](.audit/accept/Impact.tsv) passed. The visual review covers representative shots. It does not test every unit, map or camera angle.

I ran five three-second battles per size at 1440 × 900 with the player in the background. The table gives the medians of the five runs. The 2,000-unit case exceeded the 50 ms frame-time target in all five runs. The captures and timings isolate the projectile changes and precede concurrent map edits in the packaged workspace.

| Units | Zoom | FPS | 95th percentile frame time |
| ---: | ---: | ---: | ---: |
| 500 | 34 | 54.0 | 36.5 ms |
| 2,000 | 78 | 39.5 | 57.9 ms |

## Traffic and pathfinding

[Before and after at 3× speed](Tidelock-Traffic.mp4) · [Results by layout](.audit/traffic/movement.csv) · [Unity order checks](.audit/accept/Orders.tsv) · [Decision log](.audit/traffic.tsv)

**112 of 112 move orders finished within 500 simulation ticks**, up from 72 of 112 on the earlier build. All movers finished in 20 of 20 scenarios, up from 6 of 20. These are scripted flat-map cases with stock Tier 1 tanks and fixed obstacles. Finishing means the move order cleared. Shared rally orders may settle in nearby free spaces, and a click inside a structure may finish at the perimeter. The test also [checks ending distance, movement per tick and overlap](.audit/traffic/compare.py). It does not establish that every possible map or crowd is navigable.

| [Movement fixture](.audit/traffic/Traffic.cs) | [Earlier build](.audit/traffic/prior/Traffic.tsv) | [Updated build](.audit/traffic/finaltest/Traffic.tsv) |
| --- | --- | --- |
| Gate with an idle blocker | 0 of 1 | 1 of 1 in 15.2 s |
| U-shaped dead end | 0 of 1 | 1 of 1 in 25.2 s |
| Wall built during travel | 0 of 1 | 1 of 1 in 19.1 s |
| Opposing groups through one gate | 12 of 24 | 24 of 24 in 47.1 s |
| Crossing groups | 21 of 24 | 24 of 24 in 23.7 s |
| Eight arrivals at one rally point | 1 of 8 | 8 of 8 in 18.9 s |

The [recording](.audit/traffic/after.cs) uses three separate scenes with allied and enemy players. The tank passed an allied blocker and completed its queued turn in 133 ticks. An engineer backed out of a five-factory courtyard and finished in 170 ticks. Two groups of twelve exchanged positions in 185 ticks. The [comparison log](.audit/traffic/compare.log) lists the corresponding results on the original build. The silent video shows both runs in sync at three times game speed.

[Right of way](Assets/Game/Motion/RightOfWay.cs) moves idle allies in small checked steps. A nearby unit can return when the path opens. A long shove down a narrow corridor can leave it farther away. [Local detours](Assets/Game/Motion/LocalRoute.cs) use a bounded search around an obstruction. The simulation starts at most four detour searches per tick. The existing terrain planner still handles long routes. Opposing units use the same passing convention, and progress is measured toward the next waypoint.

**Release checks.** All 13 [core checks](.audit/traffic/build-final.log) and 21 [feature suites](.audit/traffic/accept-final.log) passed. The [order tests](Checks/Orders.cs) cover clearance between ticks, the allied gate, new orders during a yield, Stop and Pause. [Local network clients](.audit/traffic/online.log) agreed on the result with 16 players and one observer. The final Stop correction followed the video and performance capture. Its [regression test](.audit/traffic/finaltest/Orders.tsv) measured zero movement after Stop, down from [2.60 map units](.audit/traffic/stop-before.tsv). All 20 layout summaries and final checksums remained identical.

**Performance.** The [foreground benchmark](.audit/traffic/performance.log) ran five three-second passes per case on an Apple M5 Pro at 1440 × 900 with a 60 FPS cap. The 500-unit case at zoom 34 reached median 52.3 FPS with a 36.4 ms 95th-percentile frame time. The 2,000-unit case at zoom 78 reached 39.3 FPS and 57.7 ms. Both maintained real-time simulation speed. The larger battle missed the 50 ms frame-time target. [Per-run timings](.audit/traffic/summary.csv) include all ten runs.

**Compatibility.** Use the same build for each multiplayer participant and for replaying a recorded match. New campaign recordings passed playback checks. The Crossing reached tick 595 with the same winner on both builds. Its recorded checksum [matched on the earlier build](.audit/traffic/play-base/.audit/accept/ReplaySample.tsv) and [differed after the movement changes](.audit/traffic/play-candidate/.audit/accept/ReplaySample.tsv). The [original player package](.audit/traffic/backups/Tidelock-macOS.zip) remains available for that replay.

## Weapon animations

[Seven firing sequences with audio](Tidelock-Reactions.mp4) · [Fixed-camera ship comparison](Tidelock-Broadside.mp4) · [Decision log](.audit/pulse.tsv)

The earlier recordings below show a charge cue that could start 1.25 seconds before firing. In the [current player](Tidelock-Titans.mp4), the cue begins only when the remaining wait falls below a threshold of 0.16 to 0.25 seconds, depending on the weapon. An immediate shot has a short ignition. The animation adds no delay. [Beam duration](Assets/Game/Models/FiringPose.cs) follows the firing interval, capped at 0.82 seconds for lasers, 0.86 seconds for tractor beams and 0.96 seconds for disruptors. The beam fades at the original impact location and applies damage once.

| Check | Observed result |
| --- | --- |
| [Unity tests](Checks/Impact.cs) · [Results](.audit/accept/Impact.tsv) | All 236 stock firing slots reached their expected active and idle states. These include 213 projectile mounts and 23 rays. A separate test found no extra shot when a target disappeared during charging. A second laser shot started at the prior heat level. |
| [Fixed-camera player](.audit/pulse/sea.cs) · [Measurements](.audit/pulse/sea/player.log) | Stonewake and Hinterland fired seven shots over 480 frames. The test compared each active gun pose with the same pose at rest and checked hull position and orientation. Neither ship received an impulse. Each barrel moved along its own axis up to 9.6% of its modeled span. The two barrels on Hinterland recovered independently. This isolated run preceded final energy-effect tuning. The main recording includes Stonewake after tuning. |
| [Original](.audit/pulse/basefilm/frames.tsv) · [Final](.audit/pulse/film/frames.tsv) · [Comparison](.audit/pulse/check.log) | All 1,560 sampled frames matched the original gameplay checksum, shot count and firing tick across seven scripted scenes. The comparison rejected deliberate changes to each of those three values. Red Caldera's horizontal muzzle displacement five frames after release went from 0.160 to 0.518 world units. |
| [Scene setup](.audit/pulse/film.cs) · [Stereo capture](.audit/pulse/sound.cs) | The first shot starts 0.7 seconds into each scene so the startup is visible. Unity's offline mix gave no samples at 60 Hz. A separate 30 Hz capture of the same scenes supplied 48 kHz stereo audio. All 780 game-state checksums from the audio run matched the corresponding video frames. The four-second ship comparison is silent. |

**Performance.** The [live test](.audit/pulse/live/runs.csv) used the Metal player on an Apple M5 Pro at 1440 × 900 with 4× MSAA and a 60 FPS cap. Each case ran five times for three seconds per run. Eight runs lost focus for at least one frame. A [second batch](.audit/pulse/repeat/live/player.log) stopped when the camera changed during the third run. Its results are excluded. These figures describe the [first batch](.audit/pulse/performance.log) under mixed focus.

| Units | Zoom | Median FPS | Median 95th-percentile frame time | Runs meeting the target |
| ---: | ---: | ---: | ---: | ---: |
| 500 | 34 | 55.0 | 32.6 ms | 5 of 5 |
| 2,000 | 78 | 39.9 | 54.5 ms | 0 of 5 |

The target combines at least 30 FPS, a 95th-percentile frame time at most 50 ms and simulation speed at least 95% of real time. The larger battle ran at real time and missed the frame-time target. See the [individual runs](.audit/pulse/summary.csv) and [raw frame timings](.audit/pulse/frames.csv).

**Release checks.** The [combined simulation](.audit/pulse/build-final.log) sustained 256 factories and at least 2,565 projectiles in flight across 600 ticks. The [local network run](.audit/pulse/online.log) confirmed the same final state on 16 players and one observer. The [unpacked app](.audit/pulse/archive-final.log) passed its player checks. The [report validator](.audit/pulse/final.log) rejected five deliberately incomplete evidence sets and accepted the restored results.

## Battle damage and salvage

[Battle preview](Tidelock-Aftermath.mp4) · [Sound player](Tidelock-Sounds.html) · [Decisions and evidence](.audit/epic.tsv)

[Eleven sandbox scenes](.audit/epic/film.cs) cover Tier 1 skirmishing, scouts and industry, Tier 2 and 3 armor, experimental salvos, a reactor chain reaction, a falling aircraft, a listing ship, a strategic hit and a reclaim crew. The capture uses the game renderer and stereo mixer with captions replacing the regular HUD. Some targets start damaged. The individual aircraft, reactor, ship and salvage demonstrations trigger destruction directly. The other engagements use game combat. The [edited preview](.audit/epic/movie.log) decodes to 1,044 frames at 1440 × 810 and 48 kHz stereo over 34.8 seconds.

| What was checked | Result |
| --- | --- |
| [Design and salvage tests](Checks/Reclaim.cs) · [Observed values](.audit/accept/Reclaim.tsv) | All 412 stock designs left a neutral wreck linked to the source model and its death event. All 55 aircraft passed the descent check and 236 firing profiles had an effect intensity. These are data checks. The captured scenes provide visual samples. |
| [Double salvo before](.audit/epic/before-film/0032.jpg) · [After](.audit/epic/film/0032.jpg) · [Contact](.audit/epic/film/0037.jpg) | A sharp bend in the initial long-barrel trail led to a longer transition from the moving outlet to the simulated shell. Firing and hit rules stayed the same. |
| [Wreck card](.audit/epic/film/0788.jpg) · [During salvage](.audit/epic/film/0815.jpg) · [Player log](.audit/epic/film/player.log) | A scripted pointer projected onto the wreck passed through the real picker and context-order handler. The card showed the Mire Ox and both remaining resources. Two engineers depleted the hull. A separate one-engineer test observed 112.75 mass and 87 energy credited once. Click areas approximate a hull’s shape. |
| [Original run](.audit/epic/baseline/frames.tsv) · [Current run](.audit/epic/film/frames.tsv) · [Comparison](.audit/epic/scenes.log) | The first seven scenes matched all 870 earlier simulation checksums. The [comparison](.audit/epic/check.py) rejected five planted discrepancies. The additional four scenes have no comparison baseline. |
| [Stereo assets](.audit/epic/sonic/levels.tsv) · [Sound player](.audit/epic/board-results.log) · [Mix tests](.audit/epic/battle/result.tsv) | All six new sounds played during the capture. Each has three takes. Headless Chrome exercised 87 takes across 29 sounds at widths of 500 and 1,220 pixels. The separate 256-unit mix played all 12 scheduled order responses. Peak amplitude was 0.8054 of full scale with no clipped samples. Aircraft crash audio is timed for normal game speed. |
| [Wreck geometry](Assets/Game/Models/FleetRuin.cs) · [Effect routing](Assets/Game/Signals/SignalEffects.cs) | Wrecks share the original design geometry. Close-up effects have per-camera limits and recede at strategic zoom. [Unit deaths and wreck recovery](#unit-deaths-and-wreck-recovery) covers current crash timing and poses. |

The [release checks](.audit/epic/build-final.log) passed 13 Unity regression suites. All 21 [feature suites](.audit/epic/accept-final.log) passed. The [unpacked Mac app](.audit/epic/archive-final.log), [two-display test](.audit/epic/screens.log), [412 portrait checks](.audit/epic/roster.log) and [local multiplayer matches](.audit/epic/online.log) also passed. One display was virtual. The [report test](.audit/epic/final.log) rejected five deliberate evidence failures and passed after restoration.

For implementation review, **Model the Domain** led to sharing a single [snapshot](Assets/Game/Core/Ruin.cs) between the initial blast and the lasting wreck. **Experience First** led to ordinary units getting compact effects and to preserving right-click reclaim. **Build the Lever** and **Prove It Works** led to repeating the same scenes in Unity, comparing simulation results, then checking the [packaged build](.audit/epic/checks.log).

### Battle performance with destruction effects

A release [benchmark player](.audit/epic/live/player.log) ran the existing moving-army scenarios in five alternating pairs on an Apple M5 Pro with Metal at 1440 × 900, VSync off, 60 FPS cap. Each measured window lasted about three seconds. All ten windows stayed focused. [Run data](.audit/epic/summary.csv) · [Summary](.audit/epic/performance.log)

| Units at start | Zoom | Median FPS | FPS range | Median 95th percentile frame time | Median simulation tick |
| ---: | ---: | ---: | --- | ---: | ---: |
| 500 | 34 | 54.3 | 54.0 to 54.4 | 34.7 ms | 10.6 ms |
| 2,000 | 78 | 40.0 | 40.0 to 40.0 | 54.0 ms | 30.4 ms |

The 500-unit scenario passed its timing targets in all five runs. The 2,000-unit scenario missed the 50 ms frame-time target in all five. The earlier build also missed that target. The simulation ran at about real time in both scenarios. These windows cannot predict a whole match or isolate the cost of a particular effect.

The following art and audio sections preserve the results of earlier builds. The interactive sound player now includes the six additional effects.

## Futuristic units

[In-game preview](Tidelock-Future.mp4) · [Portraits and voices](Roster.html) · [Combat sounds](Tidelock-Sounds.html) · [Decisions and evidence](.audit/future.tsv)

The [26-second preview](.audit/future/film-check.log) shows a commander, engineer, fighter, battlecruiser, four heavy units and a mixed fight. A [separate Unity player](.audit/future/film.cs) ran scripted orders with captions in place of the HUD. It recorded 780 frames at 1440 × 810 with 48 kHz stereo mixer audio. Playback speed in this clip does not measure real-time performance.

| Check | What it established |
| --- | --- |
| [Earlier designs](.audit/future/images/depth.png) · [Revised designs](.audit/future/images/future5.png) · [Release portraits](.audit/art/future/manifest.tsv) | The [first full comparison](.audit/future/future3.log) found 95.25% overlap between two Iskur artillery tiers. We widened the second tier’s cooling assembly and deepened the skirts on heavy vehicles. The [release check](.audit/future/roster.log) compared 84,666 pairs. All 412 masks differed at the guide angle. The closest pair, two Xebyll vehicles, overlapped 94.53%. No blank, clipped or low-motion portraits were flagged. These checks measure silhouettes and motion, not player recognition. |
| [Articulation](.audit/future/roster.log) · [Mesh and audio mapping](.audit/future/probe/models.tsv) | The release check reported 236 connections, 384 poses and 48 rays with zero errors, plus 506 openings in 108 groups. A [test player with readable meshes](.audit/future/probe.cs) found powered surfaces and three sound assignments on all 412 designs. |
| [Sound bank](.audit/future/voice/verification.tsv) · [Playback](.audit/future/probe/playback.tsv) · [Combat takes](.audit/future/charge/levels.tsv) | One representative of each of 12 roles played all three signals through selection, an order and inspection. The 36 new stereo clips are shared by role. Faction and mass change the base pitch. Fourteen combat profiles received three revised takes apiece. |
| [Mixer comparison](.audit/future/battle/result.tsv) · [Frame log](.audit/future/battle/frames.tsv) · [Comparison script](.audit/future/mixcheck.py) | Across four single-unit scenes and two fights, simulation checksums matched the earlier baseline in 600 of 600 sampled frames. In the six-second 256-unit capture, all 12 scheduled order responses played. The peak reached 0.8054 of full scale with zero clipped samples. This tests playback, not intelligibility in every mix. |
| [Roster check](.audit/future/roster-results.log) · [Sound player check](.audit/future/board-results.log) | At widths of 500 and 1,220 pixels, headless Chrome checked all 412 mappings, switched between 36 role sounds, verified pitch and exercised playback and Escape. The combat player passed 69 button checks at both widths. |
| [Acceptance](.audit/future/accept-final.log) · [Unity build](.audit/future/build-final.log) · [Unpacked app](.audit/future/archive-final.log) · [Multiplayer](.audit/future/online.log) · [Displays](.audit/future/screens.log) | The Mac build, extracted player, local multiplayer runs and second-display check passed. One display was virtual. The [report test](.audit/future/final.log) deliberately damaged five evidence samples, rejected each and passed after restoration. |

### Battle performance with the updated units

The [benchmark player](.audit/future/live/player.log) used Unity 6000.7.0f1, Metal on an Apple M5 Pro, 1440 × 900, a 60 FPS cap and VSync off. Five focused runs per workload sampled roughly three seconds each. [Per-run measurements](.audit/future/summary.csv) · [Summary](.audit/future/performance.log)

| Starting units | Zoom | Median FPS | FPS range | Median 95th percentile frame time | Median simulation tick |
| ---: | ---: | ---: | --- | ---: | ---: |
| 500 | 34 | 55.0 | 54.0 to 55.0 | 32.3 ms | 9.8 ms |
| 2,000 | 78 | 39.9 | 39.8 to 40.1 | 53.6 ms | 30.3 ms |

All five 2,000-unit runs exceeded the 50 ms frame-time target, as in the earlier camera tests. Both workloads ran at about 99% of real time. These short runs do not predict an entire match. The camera and audio results below document earlier builds.

## What changed during the audit

| Original sections | Implementation and checks |
| --- | --- |
| 1–2 | Fixed zoom anchoring during a pan, expanded terrain clearance and checked strategic orders. A full-map pointer test identified all 412 playable variants individually by name, role, description and tier. Related units can share icons. No human recognition study was run. [Camera checks](Checks/CameraChecks.cs) |
| 3–7 | Aligned placement and adjacency around deposits and showed build shortfalls. Tested interrupted work, simultaneous projects and 96 assistants contributing 960 build power. In a paired scenario, switching who reclaimed the same 336 mass changed the winner. [Industry](Checks/Reclaim.cs) |
| 8–14 | Corrected movement prediction, interception, mount animation and commander transport rules. Added coastal bombers and submerged generators. Tested separate land, air, surface and submerged encounters in the same world. [Domains](Checks/Domains.cs) · [Transport](Checks/Transport.cs) |
| 15–20 | Kept enemy refits hidden until reacquired. Fixed coordination and strategic reach, added Breakwater Forge, and separated factory progression across factions. Tested all 16 experimental designs and the 48 foreign construction denials. [Intel](Checks/Contacts.cs) · [Rosters](Checks/Rosters.cs) |
| 21–24 | Protected edited queues against stale waypoint references. Added group controls, paged selection, targeting choices, and progress and veterancy indicators. [Orders](Checks/Orders.cs) · [Interface](Checks/Interface.cs) |
| 25–27 | Improved team spawns, resource symmetry and team coordination. Checked roles, inheritance, terrain and combinations of mechanics in scripted scenarios. These demonstrate viable actions, without making claims about competitive balance. [Team checks](Checks/Allies.cs) · [Strategies](Checks/Strategies.cs) |
| 28–30 | Added faction restrictions and campaign setup validation, improved observer controls, and extended pack rules for income, objectives, effects and UI. Tested matchmaking, history and sharing through a temporary local relay. Pack authors can maintain JSON rules and edit the included source. New executable behavior requires rebuilding. No external community or hosted service was created. [Co-op](Checks/CampaignRun.cs) · [Replay](Checks/Recordings.cs) · [Mods](Checks/Packs.cs) |

## Perspective and lighting

The Mac player uses a perspective lens up close and switches to parallel projection as you reach the strategic map. [Watch the camera move](Tidelock-Depth.mp4) or compare the [old opening](.audit/depth/backups/Preview.png) and [new opening](Preview.png). The [13-second preview](.audit/depth/film.cs) uses scripted troops and orbits in Unity. It hides the HUD and advances the simulation at 10 ticks per second. The 30 FPS recording rate is independent of real-time performance.

The [camera test](.audit/accept/CameraChecks.tsv) measured two equal-width objects 18 world units apart on level ground. The nearer one appeared 1.23 times as wide at the opening and 1.57 times as wide at minimum zoom. At full map zoom both appeared the same width and all four corners fit. The [first split test](.audit/depth/verify-camera.log) found that zooming during a pan pulled the secondary camera back toward the old cursor position. Resampling the anchor during travel [fixed the issue](.audit/depth/verify-camera2.log).

The [updated roster check](.audit/depth/art.log) found 412 animated, distinct silhouettes with no clipped or blank portraits. I checked the [commander](Commander.png), [terrain](.audit/art/depth/Highlands.png), [fleet](Flotilla.png), [unit inspector](Inspect.png), and [range circles](.audit/unpacked/layers.png) in the Mac player. The renderer uses depth-based ambient occlusion and three shadow cascades. The small unit icons keep a fixed projection.

### Earlier performance sample with the perspective camera

These two scenarios use the [previous battle setup](.audit/battle/Rerun.md) in a separate release player. The [full benchmark table](BattleBenchmarks.html) predates these graphics changes. Each [new sample](.audit/depth/summary.csv) lasted three seconds after at least 16 warm-up ticks. Both armies moved and fired with fog of war and the HUD enabled. I alternated five repeats at each setting, with 1,422 total frames on the M5 Pro at 1440 × 900, Metal, 4× MSAA and a 60 FPS limit.

| Units at start | View | Median FPS | FPS range | Median 95th percentile frame | Median time per simulation tick |
| ---: | --- | ---: | ---: | ---: | ---: |
| 500 | Close, zoom 34 | 54.4 | 54.0 to 54.7 | 36.6 ms | 11.7 ms |
| 2,000 | Tactical, zoom 78 | 40.1 | 39.9 to 40.1 | 53.6 ms | 30.0 ms |

The 2,000-unit runs still missed the 50 ms frame-time goal. The new lens changes the number of visible units. Other applications also ran during the measurements. The samples do not isolate the cost of individual rendering changes. [Frame times](.audit/depth/frames.csv) · [Run counters](.audit/depth/live/runs.csv) · [Decisions](.audit/depth.tsv)

## Universal Render Pipeline

The [build log](.audit/Player.log) confirmed that all six quality levels use the [Tidelock pipeline](Assets/Settings/Tidelock.asset). The [unpacked game](.audit/unpacked.log) reported URP on Metal, 4× MSAA and support for all eight custom shaders. The [package lock](Packages/packages-lock.json) pins URP 17.7.0. The [renderer](Assets/Settings/Tidelock_Renderer.asset) uses Forward rendering. The project kept its existing gamma color space, 335-unit shadow distance and directional light.

The [first URP run](.audit/urp/first/opening.png) had blank command icons. Calling the portrait camera during the HUD repaint [interrupted rendering](.audit/urp/first/player.log). The HUD now requests uncached portraits for the next frame. The game renders them and updates the animated inspector in `LateUpdate` before the field cameras run. Compare the [original opening](.audit/urp/base/captures/opening.png) with the [packaged opening](Preview.png) or [split view](.audit/unpacked/split.png).

Before the perspective update, the [art check](.audit/flight/art.log) found no error-shader colors and rotating the inspector changed 3.22% of the screen. The check measures pixels whose luminance changes by at least 24 out of 255. It requires at least 1% of the frame to change. The [negative fixtures](.audit/urp/faults.log) confirmed it rejects two identical views and a magenta test image.

The open editor showed the Tidelock asset under **Project Settings → Graphics**. Unity reported [one Metal warning](.audit/urp/editor-warning.log) in its bundled path tracing shader during editor import. The warning did not appear in the player build or packaged run. [Migration decisions](.audit/urp.tsv)

## Playing and watching

**Direct controls.** Compare the [previous factory grid](.audit/keys/before/production.png) with [production](.audit/unpacked/production.png) and [combat](.audit/unpacked/formation.png) in the updated player. The [F1 reference](.audit/unpacked/shortcuts.png) shows both profiles. In the [Mac walkthrough](.audit/keys/native.md), I placed an extractor, queued five tanks, removed one, set a rally target and switched to nine combat units with attack-move armed. The [test and release assemblies](.audit/keys/clean-comparison.log) matched. I also checked the [smaller window](.audit/keys/first/production.png) during development.

**Repeated inputs.** The [Unity interface suite](.audit/accept/Interface.tsv) ran 100 consecutive reinforcement cycles with two land factories, an air factory, a naval factory and an army. Each cycle sent the key sequence through the game’s command handler and supplied an attack-move destination. The check read the tank’s orders and factory queues before and after stop and batch removal. It bypassed OS key timing. No human APM was measured. The same suite checked ten production slots across four factions, three branches and three tiers. Of 360 choices, 276 ordered the displayed unit and 84 locked choices issued no orders.

**Bindings.** A [repeat run](.audit/keys/repro.tsv) found that a test had left Q and W swapped in the isolated Unity test project. The fixture now saves the existing Direct bindings, runs on defaults and restores the original values even on failure. The [isolated](.audit/keys/retest.tsv) and [full](.audit/keys/retest-full.tsv) runs matched before adding the reinforcement loop. The [decision log](.audit/keys.tsv) records the checks, changes and limits. The [earlier controls walkthrough](.audit/apm/native.md) documents the prior layout.

**Input regressions.** The [initial fast-click fixture](.audit/apm/repro-camera.tsv) dropped a press and release within a single frame. The [updated test](.audit/accept/CameraChecks.tsv) placed one generator with that input. In the [pre-migration Mac retest](.audit/apm/native.md#final-build-retest), a single click on the deposit started construction and advanced the lesson. The [initial binding test](.audit/apm/repro-interface.tsv) also caught a conflict between Shift-modified production and saved templates. The [updated binding test](.audit/accept/Interface.tsv) checks both directions and preserves the default camera bookmarks. The [work log](.audit/apm.tsv) records the checks and decisions.

**Earlier HUD.** The [native Mac window](.audit/clicks/opening.jpg) was 1280 × 800. I toggled [split view](.audit/clicks/split.jpg), selected a [tank and read its role](.audit/clicks/unit-role.jpg), then clicked **Select… → Same type**. The list showed [five matching tanks](.audit/clicks/same-type.jpg) with 1,150 combined health. I picked the last of the [six priority options](.audit/clicks/choices.jpg) and saw [the applied group setting](.audit/clicks/applied.jpg). These clicks preceded the final scoreboard wording and network test changes. The [earlier walkthrough](.audit/playtest.md) covers the complete tutorial.

The [final archive check](.audit/unpacked.log) extracted the ZIP, verified its signature, compared the guide and relay files, ran the opening orders and tested guide navigation. [21 native captures](.audit/unpacked) include [the guide](.audit/unpacked/search.png), [selection](.audit/unpacked/selection.png), [priority](.audit/unpacked/priorities.png), [map layers](.audit/unpacked/layers.png), [salvage](.audit/unpacked/salvage.png) and [broadcast](.audit/unpacked/broadcast.png). The package is locally signed for Apple silicon. It has no public notarization.

The [second-view test](.audit/displays/player.log) used one built-in panel and a temporary [extended virtual display](.audit/displays/extended-layout.txt). Both cameras rendered 20 frames. The [second map](.audit/displays/second.png) was read back at 1280 × 800 with a separate camera center. The virtual display was removed afterward. This verifies routing and rendering. Physical monitor input was unavailable.

## Combat audio

The clip and mix recordings in this section predate the unit update. The interactive player uses the current sound bank.

[In-game preview](Tidelock-Sound.mp4) · [Isolated effects](Tidelock-Sounds.html) · [Original mix](.audit/audio/before/mix.wav) · [New mix](.audit/audio/wide/mix.wav) · [Decisions](.audit/audio.tsv)

The [preview](.audit/audio/film.cs) uses a separate Unity player with scripted sandbox positions, captions and a hidden HUD. The first four scenes feature one heavy unit each. A 16-unit skirmish starts at eight seconds. Unity captured frames and its stereo mixer together. The [video check](.audit/audio/film-check.log) decoded 420 frames at 1440 × 810 with 48 kHz audio. The clip plays at normal simulation speed. Offline capture does not measure frame rate.

| Check | Result |
| --- | --- |
| [Playback in Unity](.audit/audio/proof.cs) · [Results](.audit/audio/proof/routes.tsv) | All 69 original stereo clips loaded at 48 kHz and produced output. The test invoked firing and interception directly, injected effects for impacts and muted music to isolate the sounds. Each of the 13 shot types has a distinct report. Heavy variants, overcharge and impacts bring the total to 23 profiles. |
| [Camera and visibility](.audit/audio/proof/pan.tsv) | The channel on the firing side was louder in each pan test. The center bolt’s filter cutoff fell from 19.1 kHz to 2.1 kHz at strategic zoom. Muted, hidden and off-screen test events produced zero output. |
| [Original scenes](.audit/audio/before/result.tsv) · [Updated scenes](.audit/audio/wide/result.tsv) · [Frame log](.audit/audio/wide/frames.tsv) | The two mix recordings follow the same four firing tests, a 16-unit fight at 8 seconds and a 256-unit fight at 14 seconds. All 600 sampled frames had matching simulation checksums. In the six-second 256-unit test, all 12 scheduled order cues played. The highest absolute sample across the revised scenes was 0.695 at full in-game volume. No samples clipped in that run. |
| [Listening page](.audit/audio/board-results.log) | Headless Chrome selected all 69 takes at widths of 500 and 1,220 pixels and checked pause, playback and duration. The page embeds the audio and runs offline. |

The clips use original synthesis and stereo reflections rendered in advance. Hear the unprocessed assets on the listening page. The game gives each event a position, changes its pitch slightly and limits simultaneous sounds. The primary camera determines the mix in split view. I auditioned downmixes and measured the stereo channels separately. Speaker systems and listening preferences vary.

## Projectile effects

[Watch the 19-second clip](Tidelock-Projectiles.mp4) · [Inspect the first shot](Salvo.png) · [Read the test log](.audit/flight.tsv)

The [capture script](.audit/flight/testscene.cs) issues orders in seven sandbox scenes with the interface hidden. The first four scenes and the close-range hit run at quarter speed. The group fight at 10.4 seconds and the moving tank at 16 seconds run at regular speed. The [video check](.audit/flight/video-check.log) decoded all 570 frames at 1440 × 810 and 30 fps. The clip has no audio and uses offline frame capture. Its playback rate does not measure player performance.

| Check | Observation |
| --- | --- |
| Alternating barrels | The first two rounds previously used [one side of the turret](.audit/flight/before/0018.png). In the [first shot](.audit/flight/finalfilm/0018.png) and [second shot](.audit/flight/finalfilm/0040.png), the active barrel recoils independently. The [recorded openings](.audit/flight/film-compare.log) are 0.89 world units apart. |
| Continuing the trail | The [initial rocket pass](.audit/flight/pass1/0106.png) had little visible smoke. [The revised pass](.audit/flight/finalfilm/0131.png) leaves exhaust in the world after the shot has passed. |
| A hit within one tick | A [hidden impact](.audit/flight/film/0457.png) now appears on the [outside of the armor](.audit/flight/finalfilm/0457.png). The [impact suite](.audit/accept/Impact.tsv) checks the start, direction, movement, outer-hull contact and unchanged damage in controlled examples. |
| Moving fire | The [scripted tank](.audit/flight/finalfilm/player.log) fired four rounds while moving. The first five scenes matched the baseline for the selected unit’s shot count, ticks with recorded hit or blast events from any unit, and remaining target health. |
| Roster | The [native art check](.audit/art/flight/run.log) found 108 groups with 506 openings. It checked that the points are distinct, the sequence wraps and each articulated group selects a single active part. The beam checks use the primary opening. |
| Match results | All four campaign replays matched their previous duration, command count and checksum. Compare the [prior run](.audit/flight/prior-campaign.tsv) and [current run](.audit/flight/new-campaign.tsv). |

**Model the Domain** led to a list of local openings for each moving part. **Fix Root Causes** led to keeping the final segment of a projectile after the simulation resolves a hit. **Prove It Works** led to the native capture, roster checks and replay comparison.

The [renderer](Assets/Game/Signals/SignalFlight.cs) starts each visible shot on the model and blends into the simulated path. In the final tick, it presents the last segment over 83 simulated milliseconds before showing the impact. Collision tests and damage timing use the existing simulation. The contact effect uses [approximate vehicle dimensions](Assets/Game/Models/GroundFrame.cs). Distant shots use simpler effects. Each camera can light nearby surfaces from up to six flashes at once. These checks cover representative scenes and stock assets. They do not validate every orientation, mod or graphics workload.

## Unit movement and articulation

[Watch the movement check](Tidelock-Motion.mp4) · [Read the test log](.audit/movement.tsv) · [Inspect the scene script](.audit/movement/action.cs)

| Check | Before | After |
| --- | --- | --- |
| Commander pointing to its left | [The right arm crossed the chest](.audit/movement/old/joint.png). Its tip reached −0.221 along the torso’s local X axis. | [The waist turns with the arm](.audit/movement/new/joint.png). The tip stays on the right at +0.398. |
| Eight tanks starting in one spot | [All 28 pairs overlapped](.audit/movement/old/pile.png) after 24 ticks. | [All eight separated](.audit/movement/new/pile.png). The closest centers were 1.18 times the sum of their two blueprint radii. |
| Ten commander and carrier beam launches | The [first recording](.audit/movement/movie1/player.log) measured a maximum direction error of 17.69° after the new joints were added. | The [final recording](.audit/movement/movie3/player.log) had a [maximum error of 0.02°](.audit/movement/angles.log) across ten launches. The carrier fires from beneath the hull. See the factory roof [before](.audit/movement/movie2/0286.png) and [after](.audit/movement/movie3/0286.png) correcting the impact effect. |

**Fix Root Causes** led to changes in both movement and rendering. Steering and contact correction use the same footprints. Long ships take more room end to end. Idle units can move aside, while structures stay fixed. [Contact checks](.audit/accept/Orders.tsv) cover a factory exit, two-way travel, ship orientation and aircraft flying over a tank. The [reproduction](.audit/movement/repro.inc) checks all 28 pairs after 2.4 simulated seconds in the [original player](.audit/movement/old/player.log) and [revised player](.audit/movement/new/player.log). It counts distances below 99.5% of the combined blueprint radii. Corrections are limited per tick, so tightly packed groups can take time to separate.

The renderer uses each model’s current pose for tool effects, beams and launches. Visible projectiles start at the attachment and transition to the simulated path. Impact flashes use approximate hull dimensions. The damage trace, shield interactions and area calculations retain their original coordinates. The [12-second clip](Tidelock-Motion.mp4) shows three staged sandbox sequences with a scripted camera and hidden interface. It runs at 30 fps from 360 recorded frames. It does not measure real-time frame rate.

**Prove It Works** led to an [in-player check](.audit/art/motion/run.log) of 236 stock firing slots, 384 sampled arm, tool and aircraft endpoint positions and 48 beam directions. The pose checks test the side of the torso or underside of the aircraft. The beam test requires less than 0.1° error in its sample poses. These tests do not check every triangle, terrain slope or crowd configuration.

## Artwork and animation

[Compare all factions](Roster.html) · [See four tiers at the same scale](Power.png) · [See the guide model](Inspect.png) · [View the fleet](Flotilla.png) · [Watch the movement check](Tidelock-Motion.mp4)

Compare the same view [before the redesign](.audit/art/urp/command.png), [after the first material changes](.audit/art/real-material/command.png) and [after reshaping the models](.audit/art/realism/command.png). The [commander close-up](Commander.png) uses a scripted camera closer than the mouse wheel limit. The [tier lineup](Power.png) uses a [clearing in the art test](.audit/art/motion/run.log) because a tree obscured part of the largest unit in the [original test scene](.audit/art/realism/line.png). The guide scales each model to fit. Use the battlefield for size comparisons.

The [mesh generator](Assets/Game/Models/FleetGeometry.cs) joins rounded cross-sections into curved shells with smooth normals. The [URP shader](Assets/Game/Models/Resources/TideFleet/Armor.shader) gives metal, rubber, glass and paint different reflectivity and roughness. Team markings become more pronounced on small portraits and at tactical zoom. The later movement update expanded contact footprints and kept the existing costs and damage rules. [Design and testing notes](.audit/realism.tsv)

**Experience First** guided the side-by-side review. The [original roster](.audit/art/baseline.log) had 249 distinct outlines. A first pass with 412 unique outlines still left two service aprons sharing [99.68% of their silhouette](.audit/art/near-before.log). The higher tier now has a control tower and two runways. Heavy units gained different shoulder shapes for each faction.

**Prove It Works** led to [the render check](Tools/art-check). In the [native player](Assets/Game/Core/ArtCheck.cs), it renders all 412 stock unit and structure variants at 208 × 208. The [comparison](Tools/CheckHost/Models.py) treats alpha above 127 as solid. It rejects empty or edge-touching portraits and flags pairs whose intersection covers over 95% of their union. That cutoff is a review aid. It cannot establish human recognition at any zoom level. The [URP run](.audit/flight/art.log) checked all 84,666 pairs at the guide angle. The largest overlap was 94.64% between two air factories.

The [animation results](.audit/art/flight/manifest.tsv) compare two poses at 0.04 and 0.89 seconds with a fixed camera and light. A pixel counts when its red, green and blue differences sum to more than 40. Each model needs a moving part and at least eight changed pixels. The test caught a nearly hidden moving part on [Depthline](.audit/art/three/manifest.tsv). The latest Depthline changed 86 pixels. The minimum across the roster was 27 pixels. This test detects motion in the sample poses. Some structures move only a fan, a beacon or an indicator. It does not exercise every animation state during play.

Before the movement update, a [Unity diagnostic](.audit/realism/states/source/Assets/Game/Core/ArtCheck.cs) created each of the 412 units and structures with the world’s normal creation code. It set inputs for movement, work, production and aiming over 24 samples and tested the field animation code with a live unit reference. [All 1,171 articulated parts](.audit/realism/states/poses.tsv) moved at least once and returned to their resting transforms with power off. The diagnostic sets those inputs directly. It checks transform changes. A match may never enter some of those states.

The [earlier 18-second preview](Tidelock-Units.mp4) predates the movement update. A [separate recording build](.audit/realism/film/Assets/Game/Core/Film.cs) moved formations and cameras through [six shots](.audit/realism/scenes/player.log) with the HUD hidden. The [walker retake](.audit/realism/uncloaked/player.log) used the cloak command to make its joints visible. The silent video runs at 30 fps. [All 540 frames decoded](.audit/realism/video-check.log). Playback speed reflects offline capture.

The earlier [21-second film](Tidelock-in-motion.mp4) predates the URP migration. It uses scripted formations, timed camera moves and a hidden HUD. It has no audio. The [shot log](.audit/art/scenes/player.log) and [recording script](.audit/art/film/Assets/Game/Core/Film.cs) describe the separate recording build. The 30 fps video is an offline capture. Its playback speed does not measure game performance. [Map materials and credits](Assets/Game/WorldArt/TerrainCredits.md) · [Graphics decisions](.audit/graphics.tsv)

The desert initially showed a grid at gameplay zoom. [Before](.audit/art/v2/Desert.png) and [after](.audit/art/urp/Desert.png) use identical camera positions. The field shader now combines fine surface texture with larger patches of windblown sand and exposed earth. The first six shots use Estuary, Highlands and Islands and predate this desert-only change. The [last shot](.audit/art/desert-shots/player.log) shows the revised Desert map in a [separate sandbox recording](.audit/art/desert-film/Assets/Game/Core/Film.cs). All [630 frames](.audit/art/combined-video.log) decoded and [each shot showed movement](.audit/art/combined-content.log).

### Frame times before the movement update

Two [diagnostic runs](.audit/realism/study/source/Assets/Game/Core/ArtCheck.cs) measured the new models on an Apple M5 Pro with the normal HUD at 1440 × 900 and a 60 fps cap. Each view warmed up for 100 frames before sampling 180 frames. The counts include all units in the camera frustum. Most were stationary. The strategic view uses icons. These short runs cannot predict frame rates during a large battle or on different hardware.

| View and unit count | [Run A](.audit/realism/study/a/player.log) | [Run B](.audit/realism/study/b/player.log) | 95th percentile frame time, A / B |
| --- | ---: | ---: | ---: |
| [Opening, 21](.audit/realism/study/a/view35.png) | 59.63 fps | 59.92 fps | 17.06 / 17.07 ms |
| [Tactical, 621](.audit/realism/study/a/view72.png) | 59.88 fps | 59.67 fps | 22.44 / 22.40 ms |
| [Strategic, 642](.audit/realism/study/a/view225.png) | 59.88 fps | 59.92 fps | 22.47 / 22.08 ms |

#### Earlier URP measurements

The same test before the unit redesign produced the following results.

| View and unit count | [URP run A](.audit/urp/study/a/player.log) | [URP run B](.audit/urp/study/b/player.log) | 95th percentile frame time, A / B |
| --- | ---: | ---: | ---: |
| [Opening, 21](.audit/urp/study/a/view35.png) | 59.88 fps | 59.88 fps | 17.10 / 17.10 ms |
| [Tactical, 621](.audit/urp/study/a/view72.png) | 59.66 fps | 59.77 fps | 22.91 / 22.91 ms |
| [Strategic, 642](.audit/urp/study/a/view225.png) | 59.54 fps | 59.61 fps | 22.42 / 22.92 ms |

#### Earlier Built-in Render Pipeline measurements

Before the shortcut redesign, two local 1440 × 900 runs on this Mac with an Apple M5 Pro used the normal 60 fps cap and HUD. A [separate diagnostic script](.audit/art/study/source/Assets/Game/Core/ArtCheck.cs) held the camera still, warmed up the scene and measured 180 frames per view with the simulation running. The counts use a one-unit box around the center of each living unit or structure that intersects the camera view. The HUD can cover parts of that area. The strategic view uses icons.

| Estuary sandbox | [Run A](.audit/art/study/final-a/player.log) | [Run B](.audit/art/study/final-b/player.log) | 95th percentile frame time, A / B |
| --- | ---: | ---: | ---: |
| [Opening view, 21](.audit/art/study/final-a/view35.png) | 59.87 fps | 59.95 fps | 17.20 / 16.92 ms |
| [Tactical view, 621](.audit/art/study/final-a/view72.png) | 59.77 fps | 59.66 fps | 22.78 / 22.25 ms |
| [Strategic view, 642](.audit/art/study/final-a/view225.png) | 59.67 fps | 59.70 fps | 21.46 / 22.33 ms |

These short tests measured mostly stationary units. They establish frame pacing for those scenes only. A live 8v8 battle with combat effects and different hardware could perform differently.

## Match results

Two scripted allied player seats completed each of the four missions at default settings through the usual command stream. The test records every command frame and loads the saved file into a fresh world. All four matched the final tick, winner and checksum. The [first attempt](.audit/pass/first-campaign.tsv) lost the last two scenarios. After the movement change, the [previous strategy](.audit/movement/campaign-v2.tsv) lost The Orison Cut at tick 2,636. I changed the [allied test orders](Checks/CampaignRun.cs) to assist factories with commanders and send aircraft at tick 600 instead of 1,120. The mission, opponent and checks stayed the same. [Final results](.audit/accept/CampaignRun.tsv)

| Recording | Win condition | Simulated time | Final checksum |
| --- | --- | ---: | ---: |
| [The Siltreach Crossing](.audit/accept/Campaign-1.tide) | Opposing commander lost | 96.3 s | 207813808 |
| [Cargo of Glass](.audit/accept/Campaign-2.tide) | Courier delivered | 15.5 s | 1109342468 |
| [Holdfast at Dusk](.audit/accept/Campaign-3.tide) | Allied commander survived the timer | 240.1 s | -2033206908 |
| [The Orison Cut](.audit/accept/Campaign-4.tide) | Objective destroyed | 95.6 s | 1063899596 |

To watch a recording in Tidelock, use **Match history → Open replay folder**. Copy the recording there, then reopen Match history. The version 1 test checks the legacy recording format and its digest. Use matching game builds for playback. Compatibility across arbitrary historical releases is unproven.

| Evidence | Observation |
| --- | --- |
| [Feature suites](.audit/accept/Checklist.log) · [Regression suites](.audit/Verify.log) · [Service tests](.audit/service-current.log) | 21 feature suites, 13 existing Unity suites and 21 Python tests passed. The native player supplied the second-display and live-vault evidence that the headless tests could only partly evaluate. |
| [AI duel](.audit/Duel.log) · [Recording](.audit/duel.tide) | Team 1 won after 3,725 ticks, or 6 minutes 12.5 seconds of simulated time. The test requires victory within 30 simulated minutes. |
| [Combined load](.audit/Combined.log) | In 600 ticks on an 81 km map, 3,200 starting actors plus 256 factories grew to 6,528 actors. All factories showed work on 588 ticks. At least 2,565 projectiles advanced each tick. This used 100× income and replenished synthetic shots. This test runs without rendering. It measures simulation load only. |
| [Ranked duel](.audit/falling/peer-final.log) · [Other rooms](.audit/mp-final.log) | Two duel clients agreed at tick 35 and on the result at tick 63. The ranked 2v2 and custom 8v8 used scripted resignations. All 16 local players and a [late observer](.audit/multiplayer/wide-1.log) agreed on the same 8v8 result. |
| [Campaign host](.audit/multiplayer/campaign0.log) · [Campaign guest](.audit/multiplayer/campaign1.log) | Two independent Mac clients completed the escort objective at tick 221. Both measured zero remaining distance and checksum 1620925505. Another pair completed a custom timed hold at tick 61. |
| [Vault client](.audit/multiplayer/scenario0.log) | The game published, searched for, downloaded and verified a 713-byte replay and a 1,805-byte mod pack using the local HTTP service. The replay reconstructed the match. |

The network tests used separate headless Mac processes with temporary loopback services. They do not establish wide-area latency tolerance, cheating resistance, or an entire human 8v8 session. No public deployment was made. Match balance, long-running performance and every possible interaction between mechanics remain open to further playtesting.

## Reproduction and review

This was a high-rigor check because shared simulation changes affect both multiplayer and replay. The workflow was to freeze the original list, exercise each behavior, isolate failures, fix the cause, replay the scenario and then test the final archive. The decision trail records [the choices and evidence](.audit/features.tsv). **Test Behavior, Not Implementation** guided the real order sequences. **Prove It Works** prompted the independent Mac processes and archive run. **Explain the Number** kept synthetic load, simulated time and wall time separate.

Use the [project setup](README.md) and two extended displays for the native display test. Run the following from the project root. The report will refuse to regenerate if required evidence is missing. The separate Unity test project is generated under `Library/TideAudit`.

```sh
set -e
Tools/check Player
Tools/art-check
Tools/check
Tools/check Duel
Tools/check Combined
Tools/accept
python3 -m unittest discover -s Services -v > .audit/service-current.log 2>&1
Tools/peer-check
Tools/network-check
Tools/display-check
Tools/package
Tools/package-check
Tools/report
Tools/report-check
```

[Tools/requirements](Tools/requirements) extracts IDs directly from the original attachment. [Tools/report](Tools/report) compares the original digest and row index, rejects failed or missing observations, checks timestamps and requires each multiplayer participant's log. [Five negative tests](.audit/keys/final.log) removed the URP confirmation, introduced a failure, removed an item, broke vault verification and altered the observer checkpoint. Each blocked regeneration. Restoring the correct evidence let the report pass.

The first fast test host loaded assemblies dynamically. The [mod pack probe](.audit/pass/Packs.tsv) failed to recognize a faction. The [statically compiled run](.audit/pass/first/Packs.tsv) read that faction and exposed a separate interface failure. The [final suite](.audit/accept/Packs.tsv) passed. The evidence establishes these outcomes. The initial serialization diagnosis is an inference. Only normal Unity compilation is used for acceptance.

The [comparison](.audit/comparison/Comparison.cs) from development measured the cost of adding an Entities copy of the simulation state. Across five measured trials of twelve ticks each, the [median times](.audit/cost.log) were 18.077 ms direct and 18.263 ms with the copy at two seats. At eight seats they were 204.342 and 209.075 ms. The game keeps one C# world and uses Jobs and Burst in steering, visibility and projectile simulation. These measurements apply only to the tested prototype.
