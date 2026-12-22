# Tidelock balance

Simulation version 73 builds on the balance profiles introduced in version 64. The reference is [FAF 3841](https://github.com/FAForever/fa/releases/tag/3841), with numeric profiles from the [FAF unit database](https://fafunits.com/). The game has no runtime dependency on either source.

| Tidelock | Reference | Basic tank mass | Energy | Factory time |
| --- | --- | ---: | ---: | ---: |
| GEU | UEF | 56 | 266 | 15 s |
| Brigade | Cybran | 56 | 273 | 14.25 s |
| Iskur | Aeon | 54 | 270 | 14.5 s |
| Xebyll | Seraphim | 54 | 270 | 14.5 s |

Times assume full funding, one basic land factory, no assistance and a clear exit. Simulation ticks last 0.1 seconds. Distances and speeds use the same conversion of 500 world units per 256 reference units.

## Opening economy

A standard commander starts with 650 mass and 3,900 energy, produces 1 mass and 20 energy per second, and has 10 build power. Custom starting resources and income settings still apply.

From version 73, generated maps with normal resources and automatic opening sites give each commander four mass deposits and one hydro site within build range. Richer settings and explicit five- or six-site starts keep their extra deposits. Imported maps keep their authored positions. Replays through version 72 use the original layouts.

| Project | Mass | Energy | Work | Time with one commander |
| --- | ---: | ---: | ---: | ---: |
| Basic mass extractor | 36 | 360 | 60 | 6 s |
| Basic generator | 75 | 750 | 125 | 12.5 s |
| Land factory | 240 | 2,100 | 300 | 30 s |
| Air factory | 210 | 2,400 | 300 | 30 s |
| Naval factory | 300 | 1,500 | 300 | 30 s |
| Hydro plant | 160 | 800 | 400 | 40 s |

Build a land factory first and queue three engineers. At 30 seconds, the factory is ready and you have **440 mass and 2,400 energy** left. [Opening checks](Checks/Openings.cs) run the following orders on the 5 km and 10 km versions of Kingfisher Run for all four factions at normal income without reclaim.

- **[Triple land](https://fafunits.com/build-orders)** uses two generators, two extractors, a generator, two extractors and two more generators. Follow with a second land factory, one generator and a third land factory. The third factory finishes at 3:09.
- **[Hydro rush](https://forum.faforever.com/topic/4765/how-to-play-faf-get-better-cliff-notes)** works best with the first factory beside the hydro site. Move the first engineer clear of the ramp to start the plant. The commander builds four extractors, then joins the engineer. Send the second engineer to help from a separate spot and queue the next land factory on the commander. The plant finishes at 1:13.3 in the test, with about 20 energy left.

Run `Tools/accept Openings Terrain Recordings` to check the build orders, deposit placement on both sides of every preset and replay compatibility.

Extractor production rises from 2 to 6 to 18 mass per second. Upkeep rises from 2 to 9 to 54 energy per second. Extractors pay their full upgrade price. Factories credit the existing structure's mass and energy, and the new design sets the work required. A spare headquarters converted to a support factory receives the equivalent support factory credit.

A first energy storage building adds 10,000 capacity. A basic tank reaches its first veteran rank after destroying twice its mass in enemies. Damage contributors share credit, and each kill can earn at most one rank.

## Version 67

Commander engineering progresses from T1 to T2 to T3. The second enhancement replaces the first. A T2 builder can place a T2 extractor directly. Higher headquarters require upgrades. A matching allied headquarters unlocks support factories.

| Commander upgrade | Mass | Energy | Time without assistance | Resulting build power |
| --- | ---: | ---: | ---: | ---: |
| T2 Engineering | 800 | 21,000 | 100 s | 42 |
| T3 Engineering | 2,400 | 50,000 | 200 s | 100 |

Overcharge chooses its damage and spends energy **at launch** for both manual and automatic fire. It requires at least 7,500 stored energy before the Iskur discount. A missed shot still costs energy.

The [simulation profiles](Assets/Game/Content/SimulationProfiles.cs) set acceleration, turn rates, aircraft attack runs, weapon speeds, dispersion and shield timing. Artillery stores energy between shots. Meridian Driver needs 30,000 energy per shot and takes four seconds to charge at full power. Adjacency distinguishes construction cost, maintenance, weapon energy and reload time. Nuclear weapons have an inner blast and a weaker outer ring.

Regeneration works during combat. A collapsed shield returns at full strength after its restart interval. A power interruption causes a five-second restart delay. The Brigade shield has five stages with 4,000, 7,000, 10,000, 13,000 and 16,500 shield points. T3 builders can place the fourth stage directly.

## Version 69 faction balance

Iskur won 148 of 192 staged battles in version 68. Its largest advantage came at T2, with 42 wins in 48 battles. In a separate diagnostic on seed 144, removing every experimental from the T4 armies and equalizing the remaining budgets still gave Iskur 19 wins in 24 battles.

- **Armor.** The old rule checked for bolts and the original weapon range. It could reduce heavy gun damage while letting light lasers and shells through. All factions' T1 tank weapons now deal 70% hull damage to surface heavies and battleships and 25% to non-air mobile experimentals. Heavier guns penetrate this armor.
- **Mobile armies.** Iskur retains the longest basic tank range at 23 versus 18. Its light skimmers and layered mobile shields cost more to field or absorb less damage. GEU and Brigade bolts travel faster. Brigade's armored escort and T3 missile barrage hit harder, and its mixed air and torpedo escort costs less. The smaller Iskur and Xebyll T3 heavies cost 940 mass each. Xebyll's heavy cannon delivers less damage in its opening shot.
- **Naval combat.** Instant beam volleys gave Iskur ships an advantage over shells in flight. The destroyer and battleship keep their precision with less damage per volley. GEU destroyers engage farther out. GEU submarines and Breakwater Forge stagger torpedoes to get past interceptors.
- **Experimentals.** Sunline used to compress over 16,000 damage into eight pulses. It now delivers 333 per simulation tick while on target. Floating Meridian keeps its continuous beam but needs to close to 75 reference units. Both beams have a two-unit splash radius. Marching Foundry and Night Estuary have stronger hulls. A recent sighting of an armed air experimental calls for fighters and mobile AA based on its observed hull and shields.

The changes are in [the faction profiles](Assets/Game/Content/SimulationProfiles.cs), [armor rules](Assets/Game/Combat/Siege.cs) and [air threat assessment](Assets/Game/Strategy/EliteIntelligence.cs). Replays through version 68 use the earlier rules.

### Paired battle results

Each version ran 384 staged battles across four maps, four tiers, six faction pairings, two spawn orientations and two seeds. Each faction participated in 192 battles. The [matchup test](Tools/CheckHost/Matchups.cs) scores remaining hull weighted by mass at 70% and time holding the center at 30%. A score within four percentage points of 50% counts as a draw. The mean score measures the size of the advantage in each fight.

| Faction | v68 wins / losses / draws | v69 wins / losses / draws | v68 mean score | v69 mean score |
| --- | ---: | ---: | ---: | ---: |
| GEU | 40 / 131 / 21 | 78 / 81 / 33 | 39.61% | 48.05% |
| Brigade | 54 / 120 / 18 | 76 / 88 / 28 | 43.06% | 49.49% |
| Iskur | 148 / 29 / 15 | 68 / 81 / 43 | 63.66% | 49.96% |
| Xebyll | 105 / 67 / 20 | 94 / 66 / 32 | 53.67% | 52.50% |

Iskur's T4 record moved from 43 / 2 / 3 to 19 / 10 / 19. The fixed armies spend spare mass on tanks or ships, even against airborne experimentals. In a diagnostic on Desert and Viridia, using spare mass for fighters against the v68 Sunline changed Iskur's 10 / 0 / 2 to 3 / 6 / 3. The table keeps the original armies and spending rules.

These 65-second engagements isolate combat. They omit base building, production choices and player tactics. Results still vary with terrain and army composition. Xebyll leads at T2, and Iskur struggles at T1 on Pelagos, where its formation brings one submarine against two.

To reproduce the table, run the following from the project root. Each command writes a CSV in `.audit/matchups`.

```sh
for version in 68 69; do
    for seed in 144 157; do
        MATCH_VERSION="$version" MATCH_SEED="$seed" Tools/matchups "balance_${version}_${seed}"
    done
done
```

## Experimentals

Living Hearth supplies **10,000 mass and 1,000,000 energy per second** at standard income. Each active reactor produces the same amount at any level of demand. Storage limits and lobby income multipliers still apply.

[Experimental combat checks](Checks/Experimentals.cs) pit one unit at a time against conventional forces on open terrain with visibility and power. Each land experimental faces twelve T2 heavy units and, separately, eight T3 heavy units. Air experimentals face eight mobile anti-air units. Naval experimentals face eight frigates. The checks also cover dedicated fighter interception, reactor output and artillery starvation. Run them with `Tools/accept Experimentals`.

Run `MATCH_TIER=4 Tools/matchups experimental` for 48 paired army battles on four maps. Viridia uses mobile experimentals because the cost of a strategic gun would require more reinforcements than the deployment area can hold. `Tools/accept Defenses Rosters SiegeChecks` tests both superguns at operational range. The army scenarios use fixed compositions and spend spare mass on conventional ground or naval forces. Their scores apply to those formations and starting positions.

Tidelock keeps its faction rosters, targeting, terrain, aircraft steering and weapon mounts. Similar units use the closest reference profile. Multiple reference weapons can share a Tidelock mount, so volley patterns and splash areas can differ. Kingspan is a shielded 24-slot transport. Sunline serves as an airborne factory and a heavy transport. Its long-range missiles reach 120 reference units and its flak reaches 44. The fixed reactor output and launch-time overcharge are deliberate game rules.

[BalanceProfiles.cs](Assets/Game/Content/BalanceProfiles.cs), [CombatProfiles.cs](Assets/Game/Content/CombatProfiles.cs) and [RangeProfiles.cs](Assets/Game/Content/RangeProfiles.cs) hold the base values. [Records.cs](Assets/Game/Core/Records.cs) selects the recorded simulation version for older replays.

## Computer opponents

From simulation version 66, all four difficulties use the same planner, originally developed for Elite. [StrategySkill.cs](Assets/Game/Strategy/StrategySkill.cs) controls how often it issues orders, how long it remembers sightings and how many tasks it can coordinate. Difficulty grants no income, damage or vision bonuses.

| Difficulty | Decision interval | Mobile contact memory | Minimum attack group | Maximum raiders | Reserve target | Concurrent extractor projects |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Recruit | 1.8 s | 4.5 s | 6 | 0 | 5% | 2 |
| Standard | 1.4 s | 9 s | 4 | 1 | 10% | 3 |
| Veteran | 1.1 s | 13.5 s | 3 | 3 | 15% | 4 |
| Elite | 0.9 s | 18 s | 2 | 5 | 20% | 5 |

In version 72 the planner recalculates its reserve each decision from the number of ready ground combat units that can attack surface targets. It rounds down and keeps groups of fewer than seven together. Scouts, builders, aircraft, ships and inactive units do not count. The planner keeps light raiders and artillery on their specialist duties, so the actual reserve can fall short of its target. With 30 ordinary tanks, Recruit holds one, Standard three, Veteran four and Elite six. With 100 tanks they hold five, ten, fifteen and twenty.

Other nearby troops can also respond to threats. Once the opening delay and group size requirements are met, the main force can advance toward the enemy start even without a sighting. Raiders can split off to attack economic targets. Version 71 replays retain the fixed reserve limits of zero, one, three and five.

Attack group sizes assume default aggression. The first nearby extractors take priority during the opening. Commanders and buildings stay in memory longer than other contacts. Veteran and Elite can route around defended approaches and send a healthy commander on a supported push. Elite can also redirect the army and strike aircraft to finish a vulnerable enemy commander. Scripted tutorial orders and survival wave schedules remain separate. Replays from versions 68–70 retain their original defense-first orders.

All levels use the production and targeting changes introduced in version 65. They budget for factory upgrades, unit upkeep and assistance, switch to cheaper units when necessary, and choose counters using scout and combat reports.

Run `Tools/accept AdaptiveAI Elite Balance Reinforcements Recordings` for production, tactics, prices, ordnance and replay checks. Run `Tools/check Verify` for the core simulation and `Tools/check Duel` for an automated match.

For paired games with starting positions swapped, run `ELITE_OPPONENT=1 ELITE_PAIRS=1 Tools/elite-tournament standard`. Set `ELITE_OPPONENT` to 0 for Recruit, 1 for Standard or 2 for Veteran. Omitting it keeps the comparison against the legacy controller. Setting 3 reproduces the [archived version 68 benchmark](Benchmarks/Defense.md).

For the [percentage versus fixed reserve benchmark](Benchmarks/Reserves.md), set `ELITE_OPPONENT=fixed` and select the same difficulty for both sides with `ELITE_DIFFICULTY` from 0 to 3. Both players use the latest rules. Only the reserve calculation differs.
