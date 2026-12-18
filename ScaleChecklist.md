# Making large units feel massive

Start with the 179 m Marching Foundry and the 23 m Hearth. Keep both models at their current size. A useful first milestone is recognizing the Foundry as a mobile factory with its labels hidden, even when the Hearth is out of frame.

The values below are starting points for comparison. In Tidelock, one world unit represents 10 m.

## First pass · Make a still frame convincing

- [ ] **1. Save a repeatable comparison.** Use the four-unit lineup in [ArtCheck.cs](Assets/Game/Core/ArtCheck.cs). Capture the existing 35° view, a 60° gameplay view, and a close side view at 26°. Keep zoom, lighting and unit positions identical across revisions of each shot. Save one view with the Foundry alone.

- [ ] **2. Give the Foundry a recognizable working deck.** In [FleetGeu.cs](Assets/Game/Models/FleetGeu.cs) and [FleetFactories.cs](Assets/Game/Models/FleetFactories.cs), make the existing production opening easy to find. Connect it to the bridge with a continuous walkway, stairs and a row of service doors. Test by watching a Hearth roll out. The route should be legible before the doors move.

- [ ] **3. Keep familiar objects the same size across tiers.** Try 2.1 m doors and 1.1 m railings on both the stationary factory and the Foundry. Convert metres to local model dimensions after accounting for hull scale. Use [GeuCabHeight](Assets/Game/Models/FleetGeuColumn.cs) as a reference. At gameplay zoom, preserve the line of the walkway even when individual posts disappear.

- [ ] **4. Separate large plates from fine wear.** In [Armor.shader](Assets/Game/Models/Resources/TideFleet/Armor.shader), keep large hull divisions but give seams, fasteners and chipped paint a consistent physical size. Anchor the pattern to the moving part. Compare the Hearth and Foundry at the same zoom. Check that marks stay attached during turns and fade smoothly at a distance.

- [ ] **5. Make the ground a useful size reference.** Compare the current scene with common trees at 12–18 m and short grass at 0.2–0.5 m. Keep a few taller trees for variety. Adjust the rendered vegetation in [FleetAttachments.cs](Assets/Game/Models/FleetAttachments.cs), [FleetScenery.cs](Assets/Game/Models/FleetScenery.cs) and [Understory.cs](Assets/Game/WorldArt/Understory.cs). Leave reclaim values and collision radii alone. Check that the commander rises clearly above a typical grove.

## Second pass · Show weight in motion

- [ ] **6. Make the tracks carry the body.** In [FleetStriders.cs](Assets/Game/Models/FleetStriders.cs) and [FleetTrails.cs](Assets/Game/Models/FleetTrails.cs), line up contact shadows, tread marks and dust with the actual belts. Test a start, turn and stop on a slope. Prints should stay on the ground and dust should settle after the hull stops.

- [ ] **7. Give the walker its own scale cues.** On Night Estuary, break up the large legs with nested joint housings and narrower service lines. In [FleetBrigadeMobiles.cs](Assets/Game/Models/FleetBrigadeMobiles.cs) and [FleetBrigadeGait.cs](Assets/Game/Models/FleetBrigadeGait.cs), show the body shifting over planted feet before the next lift. Check a slow pivot for sliding feet.

- [ ] **8. Make size comparable in the unit guide.** Add a shared-scale view in [FleetPortraits.cs](Assets/Game/Models/FleetPortraits.cs) with a Hearth beside the selected unit and a 10 m ground grid. Keep the existing auto-fit view for inspection. Switching units in comparison mode should leave the reference vehicle the same pixel size.

- [ ] **9. Keep the changes readable in a battle.** Recheck the lineup with the camera moving from close view to strategic icons. Simplify small parts at distance. Compare frame time on the same machine, resolution and crowded scene before rolling the treatment out to other factions.

## Separate playtests · Changes that affect balance

- [ ] **10. Try slower heavy-unit acceleration and turning.** Use a Foundry-only test in [Catalog.cs](Assets/Game/Content/Catalog.cs). Compare the current roughly 0.6 s acceleration and 1.3 s half-turn with a 3 s acceleration and 5 s half-turn. Keep cruise speed fixed. Check formation travel, narrow turns, stopping and responsiveness to new orders.

- [ ] **11. Test reach independently from map size.** Compare the same matchup on 5 km and 10 km Estuary with seed 144 and current ranges first. Then hold the 10 km map fixed and change one late-game class at a time. Start with the GEU battleship in [GeuClasses.cs](Assets/Game/Content/GeuClasses.cs), comparing 1.1 km with 1.6 km. Check whether scouting enables offshore support and whether the opponent has room to respond. Test [fixed artillery](Assets/Game/Content/Infrastructure.cs) separately.

## Weapons and gameplay · Give each gun a job

Start with the Marching Foundry. During one bombardment, the player should see its main guns firing over the front line, small turrets tracking raiders and an escort guarding the approach. The opposing player should have time to move, flank or take out the spotter.

| Weapon | Current Foundry | First playtest |
| --- | --- | --- |
| Twin siege guns | 200 m–1.26 km, 3.5 s reload, about 4 s in flight at maximum range | Keep the 200 m minimum. On 10 km Estuary, test 2 km reach, a 10 s reload and about 6.3 s in flight. |
| Surface defense | One three-shot burst gun with 460 m reach and 74 m splash radius | Try two independent Hearth-sized turrets with 300 m reach, short alternating bursts and no splash. |
| Anti-air | Rockets with 430 m reach | Keep this mount unchanged for the first test. Check whether escorted air attacks can still break through. |

- [ ] **12. Let the crew defend the hull during bombardment.** In [Weapons.cs](Assets/Game/Combat/Weapons.cs), direct an attack-ground order to the siege battery while the other mounts follow the player's fire stance. Keep hold fire and explicit target orders predictable. Test a distant ground marker, a nearby raider and an incoming aircraft at once.

- [ ] **13. Put a familiar gun on the deck.** Reuse the Hearth's turret shape and physical dimensions in [FleetGeuColumn.cs](Assets/Game/Models/FleetGeuColumn.cs). Fit one on each side with a clear line of fire. Give them separate targets and stagger bursts. Check the barrels clear the hull throughout each sweep. Keep a weak rear sector so escorts matter.

- [ ] **14. Separate the jobs of the guns.** In [GeuClasses.cs](Assets/Game/Content/GeuClasses.cs) and [Catalog.cs](Assets/Game/Content/Catalog.cs), let the small turrets track fast threats and let the siege guns favor fortifications and stationary heavies. Preserve player overrides. Tune the two small guns together against one raider, a pack and a heavy tank. A lone scout should be vulnerable and a coordinated flank should be dangerous.

- [ ] **15. Let each salvo land before the next one fires.** Test reload and range separately. Keep the current projectile speed first and let distance determine flight time in [Projectiles.cs](Assets/Game/Combat/Projectiles.cs). Keep the shells unguided after launch. Measure time to break a shield and destroy a factory. A 10 s reload at unchanged damage cuts sustained main-gun damage by 65%, so tune the final damage after checking those fights.

- [ ] **16. Give both players useful cues.** Show the selected gun's minimum range, reload progress and estimated flight time. Use a distinct launch sound, recoil, a visible arc and a descending whistle. Give defenders a directional warning when their sensors detect incoming heavy shells. Avoid revealing an unseen firing position or an exact landing point through fog. Check [SignalFlight.cs](Assets/Game/Signals/SignalFlight.cs) and [RangeInk.cs](Assets/Game/Signals/RangeInk.cs).

- [ ] **17. Give very long flights a tactical purpose.** Reserve 12–20 s flights for strategic artillery at long range. The [Meridian Driver](Assets/Game/Content/Experimentals.cs) already takes about 13.3 s at 6.65 km. Test a scout calling fire onto a factory, a convoy changing course and a defender attacking the spotter. Losing contact should affect future aimed shots while shells already in flight continue. Keep manual bombardment of a chosen area available.

### What the baseline tests showed

In a 34 s flat-map test with fog off, the Foundry engaged a stationary target at 1.26 km with a second target about 140 m away. The close gun fired 99 rounds during an attack on the distant unit and zero during an attack on the same ground position. Both orders produced ten main volleys. Fix that behavior before adding more mounts.

In a separate temporary test, a stationary Hearth facing across the line of fire began moving 3 s after launch. It died to the first volley at 1.26 km and escaped at 2 km. A stationary Hearth died at both distances. The longer-range trial used a 10 s reload and unchanged shell speed and damage. Repeat with different headings, terrain and formations before choosing final values.

For rule changes that ship, preserve earlier replay behavior and run the [recording](Checks/Recordings.cs), [unit behavior](Checks/Individuals.cs), [projectile](Checks/Impact.cs), [siege](Checks/Defenses.cs) and [strategy](Checks/Strategies.cs) checks. For visual changes, compare the same captures and check [camera behavior](Checks/CameraChecks.cs) and [moving parts](Checks/Articulation.cs).
