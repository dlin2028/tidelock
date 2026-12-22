"""Summarize complete pairs from the headless Elite tournament."""
import csv
from pathlib import Path
from statistics import mean, median
import sys


def duration(ticks):
    minutes, remainder = divmod(round(ticks), 600)
    return f"{minutes}m {remainder / 10:04.1f}s"


def summarize(path):
    with path.open(newline="") as source:
        rows = list(csv.DictReader(source))
    matches = {}
    for row in rows:
        key = row["map"], row["seed"], int(row["faction"]), int(row["eliteSeat"])
        matches.setdefault(key, []).append(row)

    pairs = {}
    wins, losses, draws, timeouts = [], 0, 0, 0
    if not matches:
        raise ValueError("No matches")
    settings = {(r.get("opponent", "-1"), r.get("km", "10"), r["limitTicks"], r.get("difficulty", "3"))
                for r in rows}
    if len(settings) != 1:
        raise ValueError("Mixed opponents, map sizes, time limits or difficulty levels")
    opponent_id, km, _, difficulty = settings.pop()
    skill = ("Recruit", "Standard", "Veteran", "Elite")[int(difficulty)]
    opponent = {"-1": "Legacy", "0": "Recruit", "1": "Standard", "2": "Veteran",
                "3": "Fixed reserve", "fixed": "Fixed reserve"}[opponent_id]
    candidate = {"3": "Defense first", "fixed": "Percentage reserve"}.get(opponent_id, "Elite")
    limit = int(rows[0]["limitTicks"])
    for (name, seed, faction, elite), samples in matches.items():
        final = samples[-1]
        tick, winner = int(final["ticks"]), int(final["winner"])
        if int(final["limitTicks"]) != limit or winner == -1 and tick != limit:
            raise ValueError(f"Incomplete or mismatched run for {name}")
        for a, b in zip(samples[::2], samples[1::2]):
            if (a["side"], b["side"]) != ("0", "1") or a["checksum"] != b["checksum"]:
                raise ValueError(f"Invalid snapshot for {name}")
        if len(samples) % 2:
            raise ValueError(f"Missing seat for {name}")
        if winner == elite:
            wins.append(tick)
            result = "Win"
        elif winner == 1 - elite:
            losses += 1
            result = "Loss"
        elif winner == -2:
            draws += 1
            result = "Draw"
        else:
            timeouts += 1
            result = "Timeout"
        pairs.setdefault((name, seed, faction), {})[elite] = f"{result} · {duration(tick)}"

    print(f"# {skill} match results\n")
    print(f"{candidate} won **{len(wins)} of {len(matches)}** games against {opponent}. "
          f"{opponent} won {losses}.")
    if draws:
        print(f"{draws} ended in a draw.")
    if timeouts:
        print(f"{timeouts} reached the time limit without a winner.")
    if wins:
        print(f"The median win took **{duration(median(wins))}**.")
    print("\n## Paired games\n")
    print(f"Both sides played the same faction on a {km} km map with fog, standard income, "
          "default starting resources and a commander-only start. "
          f"Each Assassination game ran until elimination or {duration(limit)}. "
          f"The two columns show results for {candidate} from each starting position.\n")
    print("| Map | Seed | Faction | Start 0 | Start 1 |")
    print("|---|---:|---|---|---|")
    for (name, seed, faction), results in pairs.items():
        if results.keys() != {0, 1}:
            raise ValueError(f"Missing paired game for {name}, seed {seed}")
        label = ("GEU", "Brigade", "Iskur", "Xebyll")[faction]
        print(f"| {name} | {seed} | {label} | {results[0]} | {results[1]} |")

    if opponent_id == "fixed":
        print("\n## Reserve assignments\n")
        print("Each second the tournament samples the most recent formation assignments. "
              "The share pools reserved units and ground combat units across all games. "
              "The peak is the largest reserve observed at one time.\n")
        print("| Policy | Assigned share | Peak units |")
        print("|---|---:|---:|")
        for new, label in ((False, opponent), (True, candidate)):
            side = [r for samples in matches.values() for r in samples[-2:]
                    if (r["side"] == r["eliteSeat"]) == new]
            total = sum(int(r["lineSamples"]) for r in side)
            reserved = sum(int(r["reserveSamples"]) for r in side)
            share = f"{reserved / total:.1%}" if total else "—"
            peak = max(int(r["peakReserve"]) for r in side)
            print(f"| {label} | {share} | {peak} |")

    if limit >= 1800:
        print("\n## Opening milestones\n")
        print("Each cell gives the number of games that reached the milestone by minute 3. "
              "The median uses the whole run and appears only when every game reached the milestone. "
              "Ground combat units must have a weapon that can hit ground targets.\n")
        print(f"| Milestone | {opponent} | {candidate} |")
        print("|---|---:|---:|")
        milestones = [("scoutTick", "First scout"), ("combatTick", "First ground combat unit")]
        if "awayTick" in rows[0]:
            milestones.append(("awayTick", "First ground combat unit beyond 100 units from home"))
        for field, label in milestones:
            values = []
            for new in (False, True):
                times = [int(r[field]) for samples in matches.values() for r in samples[-2:]
                         if (r["side"] == r["eliteSeat"]) == new]
                early = [t for t in times if 0 <= t <= 1800]
                timing = f" · {duration(median(times))}" if min(times) >= 0 else ""
                values.append(f"{len(early)}/{len(times)}{timing}")
            print(f"| {label} | {values[0]} | {values[1]} |")

    for tick in (1800, 4200, 9000):
        sample = [r for r in rows if int(r["ticks"]) == tick and r["winner"] == "-1"]
        if not sample:
            continue
        print(f"\n## Averages at minute {tick // 600}\n")
        print(f"The averages cover the {len(sample) // 2} games still running at this point.\n")
        print(f"| Per side | {opponent} | {candidate} |")
        print("|---|---:|---:|")
        for field, label in (("massRate", "Mass income per second"), ("overflow", "Mass lost to full storage"),
                             ("reclaimed", "Mass reclaimed"), ("army", "Surviving armed mobile units in mass"),
                             ("damage", "Damage dealt"), ("lost", "Units lost")):
            values = [mean(float(r[field]) for r in sample if (r["side"] == r["eliteSeat"]) == new)
                      for new in (False, True)]
            print(f"| {label} | {values[0]:,.1f} | {values[1]:,.1f} |")
        if "homeSamples" in rows[0]:
            totals = []
            for new in (False, True):
                side = [r for r in sample if (r["side"] == r["eliteSeat"]) == new]
                ground = sum(int(r["groundSamples"]) for r in side)
                home = sum(int(r["homeSamples"]) for r in side)
                totals.append(f"{home / ground:.1%}" if ground else "—")
            print(f"| Ground unit time near home so far | {totals[0]} | {totals[1]} |")
    print("\n## What the results measure\n")
    print("Army value sums the blueprint cost of ready armed mobile units, excluding builders. "
          "It does not discount damage or distinguish targets a weapon can hit. "
          "Overflow is accumulated each tick. First-unit timings in the CSV are sampled each second. "
          "A timing of −1 means the event had not been observed.\n")
    if "homeSamples" in rows[0]:
        print("Ground unit time is the share of sampled ground combat units within 100 map units "
              "of their starting point, pooled across games still running. It excludes scouts and builders. "
              "Moving beyond this radius can also mean defending an expansion.\n")
    if opponent_id == "fixed":
        print(f"Both sides use {skill} difficulty and the same simulation. Only the reserve allocation "
              "differs. The fixed baseline uses the version 71 cap. The percentage player occupies eliteSeat.")
    elif opponent_id == "3":
        print("Both sides use the same Elite planner and balance. Fixed reserve uses the version 67 "
              "orders with up to five reserves and a fallback advance toward the enemy start. "
              "Defense first requires an attack opportunity and can call on the whole army to defend.")
    elif opponent == "Legacy":
        print("The baseline uses the older tactics at Elite difficulty in the same simulation.")
    else:
        print("Both sides use the same planner with different difficulty settings.")
    print("Only the tournament copy of the game selects opponents per seat. "
          "Each map and seed combination uses just one faction, which limits comparisons between maps.\n")
    print(f"[Raw observations and checksums]({path.name})")


if __name__ == "__main__":
    summarize(Path(sys.argv[1]))
