# Version 68 benchmark of defense first versus fixed reserves

This report records the version 68 experiment. [Version 71 restored fixed reserves](../BALANCE.md#computer-opponents) for new matches.

Defense first kept troops closer to home early. Through minute seven, ground combat units spent 52.5% of their time near home under defense first and 37.3% under fixed reserves. Defense first dealt more damage on average, but it had lower income and less surviving army value in the 14 games still running at minute 15. Only seven games produced a winner, so the results leave overall strength uncertain.

| Map size | Defense first wins | Fixed reserve wins | Draws | Timeouts |
| --- | ---: | ---: | ---: | ---: |
| 5 km | 1 | 3 | 0 | 4 |
| 10 km | 2 | 1 | 0 | 5 |
| All games | 3 | 4 | 0 | 9 |

Both opponents used the Elite planner in simulation version 68. The control used the version 67 reserve rules, including its advance toward the opposing start when it lacked a target. Each pair used the same map, seed and faction with starting positions reversed.

Games used Assassination, fog of war, standard income, default resources and commanders alone at the start. Each game ran until elimination or 30 minutes. Timeouts were left undecided. One seed and faction per map limit what these results say about other matchups.

## Paired results

Results are from the perspective of the defense-first player. Times are minutes and seconds on the game clock.

| Map | Seed | Faction | 5 km start 0 | 5 km start 1 | 10 km start 0 | 10 km start 1 |
| --- | ---: | --- | --- | --- | --- | --- |
| Highlands | 144 | GEU | Loss 20:24.6 | Timeout | Timeout | Timeout |
| Islands | 265 | Brigade | Timeout | Timeout | Loss 23:26.3 | Win 14:06.4 |
| Estuary | 144 | Iskur | Timeout | Loss 16:05.8 | Timeout | Timeout |
| Desert | 506 | Xebyll | Win 13:46.7 | Loss 21:06.0 | Timeout | Win 22:55.6 |

## Ground positions and combat

Near home means within 100 map units of the starting point. A unit can leave this radius to defend an expansion. The game samples ready ground units with ground weapons once a second, excluding builders and scouts. Each percentage pools the samples up to that minute for games still running.

Damage and losses are cumulative per player, averaged over the same games across all unit types. Army value is the combined mass cost of ready, armed mobile units excluding builders, with no adjustment for damage.

| Minute | Games | Policy | Time near home | Damage dealt | Units lost | Army value | Mass income per second |
| ---: | ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 7 | 16 | Defense first | 52.5% | 3,854 | 18.8 | 731 | 52.2 |
| 7 | 16 | Fixed reserve | 37.3% | 3,427 | 18.1 | 621 | 50.9 |
| 15 | 14 | Defense first | 42.9% | 42,523 | 170.9 | 3,965 | 61.9 |
| 15 | 14 | Fixed reserve | 35.5% | 40,436 | 164.1 | 5,142 | 82.4 |

## Controlled order checks

In the [AI checks](../Checks/AdaptiveAI.cs), 30 tanks were ready to move with no enemy sighting. Fixed reserves sent 30, 29, 27 and 25 forward on Recruit, Standard, Veteran and Elite. Defense first sent zero at every difficulty. In a separate version 68 test with 12 tanks, all 12 attacked a scouted silo, withdrew when enemy armor arrived, and resumed the attack when it cleared. All 12 answered a major attack on an extractor once the scout revealed it.

## Reproduce

```sh
Tools/accept AdaptiveAI Elite
ELITE_OPPONENT=3 ELITE_KM=5 ELITE_PAIRS=4 ELITE_SECONDS=1800 Tools/elite-tournament reserve-5km
ELITE_OPPONENT=3 ELITE_KM=10 ELITE_PAIRS=4 ELITE_SECONDS=1800 Tools/elite-tournament reserve-10km
```

The [5 km observations](Defense-5km.csv) and [10 km observations](Defense-10km.csv) include both seats at each checkpoint. The defense-first player has `side == eliteSeat`. A winner of `-1` means the game is still running at that checkpoint. The simulation runs at 10 ticks per second.
