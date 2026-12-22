# Percentage reserves versus fixed reserves

**Fixed reserves won seven games and percentage reserves won two.** The other 23 games reached the 30-minute limit. Six of the nine decided games were on Desert, where fixed reserves won five. The result favors the fixed limits in this sample. The high timeout rate and concentration of wins on one map limit how far it generalizes.

Both players used the same version 72 simulation, faction, difficulty and AI planner. The percentage player used the new reserve targets and the fixed player used the version 71 limits. The benchmark changed only the reserve calculation.

## Match results

| Difficulty | Percentage wins | Fixed wins | Draws | Timeouts |
| --- | ---: | ---: | ---: | ---: |
| Recruit | 0 | 1 | 0 | 7 |
| Standard | 1 | 1 | 0 | 6 |
| Veteran | 1 | 2 | 0 | 5 |
| Elite | 0 | 3 | 0 | 5 |
| All 32 games | 2 | 7 | 0 | 23 |

Each difficulty played four map and faction combinations twice, swapping starting positions. All games used 5 km maps, fog of war, normal income, default resources, a commander-only start and Assassination rules. A game without a winner after 30 minutes counted as a timeout. The sample covers one seed and faction per map.

## Reserve assignments

The percentage target uses the number of ready ground combat units with surface weapons, excluding scouts, radar units and builders. The fixed policy takes one in six up to its difficulty cap. Both policies round down, keep groups of fewer than seven together and leave specialists such as light raiders and artillery available for their own roles. A shortage of eligible troops can leave reserve slots open.

| Difficulty | Target | Fixed cap | Percentage share | Fixed share | Percentage peak | Fixed peak |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Recruit | 5% | 0 | 2.1% | 0.0% | 2 | 0 |
| Standard | 10% | 1 | 6.5% | 4.8% | 4 | 1 |
| Veteran | 15% | 3 | 12.1% | 8.9% | 14 | 3 |
| Elite | 20% | 5 | 16.4% | 12.5% | 14 | 5 |

The tournament sampled the most recent assignments once per second and at elimination. Each share divides the total reserve samples by the total ground formation samples for that difficulty and policy. Larger armies and longer games contribute more samples. Peak counts are the most units assigned to reserve at the same time. A reserve unit can be responding to an attack away from home.

The [controlled checks](../Checks/AdaptiveAI.cs) also exercised growing and shrinking armies. With 30 ordinary tanks the percentage policy held 1, 3, 4 and 6 from Recruit through Elite. With 100 tanks it held 5, 10, 15 and 20. The fixed limits were 0, 1, 3 and 5 for both army sizes.

## Combat and economy

At minute 15, the percentage player had slightly higher average army value and mass income. Each checkpoint includes only games still running at that minute. Damage and losses are cumulative per player across all unit types. Army value is the total mass cost of surviving, ready, armed mobile units excluding builders. The table averages these figures across games.

| Minute | Games | Policy | Damage dealt | Units lost | Army value | Mass income per second |
| ---: | ---: | --- | ---: | ---: | ---: | ---: |
| 7 | 32 | Percentage | 4,084 | 19.5 | 539 | 43.0 |
| 7 | 32 | Fixed | 4,180 | 19.0 | 554 | 44.7 |
| 15 | 30 | Percentage | 43,060 | 146.7 | 4,055 | 70.7 |
| 15 | 30 | Fixed | 42,408 | 148.8 | 3,947 | 65.6 |

## Individual games

Outcomes are from the percentage player's perspective. Each cell lists start 0 followed by start 1. The time is the elapsed game clock in minutes and seconds. An asterisk marks games in which neither player had a reserve assignment at any sample.

Three Recruit games had no observed reserve assignments, including the only Recruit game that produced a winner. That win alone tells us little about the effect of changing the reserve.

| Map | Seed | Faction | Recruit | Standard | Veteran | Elite |
| --- | ---: | --- | --- | --- | --- | --- |
| Highlands | 144 | GEU | Timeout / Timeout | Timeout / Win 22:29.3 | Timeout / Timeout | Timeout / Timeout |
| Islands | 265 | Brigade | Timeout&#42; / Timeout&#42; | Timeout / Timeout | Timeout / Timeout | Timeout / Timeout |
| Estuary | 144 | Iskur | Timeout / Timeout | Timeout / Timeout | Timeout / Loss 29:19.3 | Loss 27:23.5 / Timeout |
| Desert | 506 | Xebyll | Timeout / Loss 14:25.0&#42; | Timeout / Loss 18:59.2 | Loss 13:14.0 / Win 22:16.2 | Loss 23:46.7 / Loss 19:49.1 |

## Reproduce the comparison

```sh
for level in 0 1 2 3; do
  ELITE_OPPONENT=fixed ELITE_DIFFICULTY=$level ELITE_KM=5 ELITE_PAIRS=4 ELITE_SECONDS=1800 \
    Tools/elite-tournament "reserves-$level"
done
```

The CSV files include both players at each checkpoint. The percentage player has `side == eliteSeat`. A winner of `-1` means the game was still running at the time of the sample. There are ten ticks per second.

[Recruit observations](Reserves-Recruit.csv) · [Standard observations](Reserves-Standard.csv) · [Veteran observations](Reserves-Veteran.csv) · [Elite observations](Reserves-Elite.csv)
