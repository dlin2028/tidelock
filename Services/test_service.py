import base64
import gzip
import hashlib
import json
import tempfile
import threading
import unittest
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from unittest.mock import patch
from urllib.error import HTTPError
from urllib.parse import urlencode
from urllib.request import Request, urlopen

from tidelock_service import HttpServer, Service


def seats(*flags):
    return [{"Name": f"Pilot {i}", "AI": ai, "Spawn": i, "Team": i % 2, "Faction": i % 4}
            for i, ai in enumerate(flags)]


class ServiceTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.now = 0
        self.start_http()
        self.addCleanup(self.stop_http)

    def start_http(self):
        app = Service(Path(self.temp.name), clock=lambda: self.now)
        self.server = HttpServer(("127.0.0.1", 0), app)
        self.worker = threading.Thread(target=self.server.serve_forever, args=(.01,))
        self.worker.start()
        self.base = f"http://127.0.0.1:{self.server.server_port}/v1"

    def stop_http(self):
        self.server.shutdown()
        self.worker.join(timeout=2)
        self.server.server_close()
        self.server.service.storage.db.close()

    def request(self, path, body=None, expect=200, **query):
        suffix = "?" + urlencode(query) if query else ""
        data = json.dumps(body).encode("utf-8") if body is not None else None
        request = Request(self.base + path + suffix, data=data,
                          headers={"Content-Type": "application/json"})
        try:
            response = urlopen(request, timeout=3)
        except HTTPError as error:
            response = error
        with response:
            self.assertEqual(expect, response.status, response.url.split("?")[0])
            return json.load(response)

    def pilot(self, name):
        return self.request("/session", {"Name": name})["Token"]

    def room(self, host, *flags, **setup):
        room = self.request("/rooms", {
            "Token": host, "Name": "Mouth of the delta", "Setup": {"Seats": seats(*flags), **setup}
        })
        return room, "/rooms/" + room["Room"]

    def join(self, token, room, observing=False, expect=200):
        return self.request("/rooms/join", {"Token": token, "Room": room["Room"], "Observe": observing},
                            expect=expect)

    def packet(self, path, token, tick, commands=(), expect=200):
        return self.request(path + "/frame", {"Token": token, "Tick": tick, "Commands": list(commands)},
                            expect=expect)

    def frames(self, path, token, tick=0):
        return self.request(path + "/frames", token=token, **{"from": tick})

    def test_sixteen_pilots_in_two_eight_player_teams_share_lockstep(self):
        users = [self.pilot(f"Squad {index}") for index in range(16)]
        watcher = self.pilot("Harbor caster")
        teams = [{**seat, "Faction": 2 * (index % 2)}
                 for index, seat in enumerate(seats(*([False] * len(users))))]
        options = {"Seats": teams, "Km": 81, "Cap": 50_000, "Map": 10, "Fog": False,
                   "Share": False, "Inherit": 1, "MaxTier": 2, "StartMass": 876,
                   "StartEnergy": 1876, "Income": 1.25, "Banned": ["0.tank1", "2.arty1"],
                   "BannedFactions": ["Cybraig", "Xebyll"]}
        room, path = self.room(users[0], **options)
        for seat, token in enumerate(users[1:], 1):
            self.assertEqual(seat, self.join(token, room)["Local"])
        listing, = self.request("/rooms")["Rooms"]
        self.assertEqual((16, 16, "lobby"),
                         (listing["Players"], listing["Capacity"], listing["State"]))
        self.join(watcher, room, expect=409)
        started = self.request(path + "/start", {"Token": users[0]})
        self.assertEqual("running", started["State"])
        self.assertEqual((8, 8), tuple(sum(s["Team"] == team and not s["AI"]
                                          for s in started["Setup"]["Seats"]) for team in (0, 1)))
        self.assertEqual(list(range(16)), [seat["Spawn"] for seat in started["Setup"]["Seats"]])
        self.assertEqual({0, 2}, {seat["Faction"] for seat in started["Setup"]["Seats"]})
        self.assertEqual({key: value for key, value in options.items() if key != "Seats"},
                         {key: started["Setup"][key] for key in options if key != "Seats"})

        with ThreadPoolExecutor(16) as pool:
            pending = [pool.submit(self.packet, path, users[seat], 0, [{"Kind": 0, "Ids": [seat + 1]}])
                       for seat in reversed(range(1, len(users)))]
            for reply in pending:
                self.assertTrue(reply.result()["Ok"])
            self.assertEqual(0, self.frames(path, users[0])["Next"])
            self.packet(path, users[0], 0, [{"Kind": 0, "Ids": [1]}])
            observed = self.join(watcher, room, observing=True)
            self.assertEqual(started["Setup"], observed["Setup"])
            self.assertEqual((-1, 1), (observed["Local"], observed["Observers"]))

            pending = [pool.submit(self.packet, path, token, 1) for token in users]
            for reply in pending:
                self.assertTrue(reply.result()["Ok"])
            streams = [pool.submit(self.frames, path, token) for token in [*users, watcher]]
            first = streams[0].result()
            self.assertEqual((2, [0, 1]), (first["Next"], [frame["Tick"] for frame in first["Frames"]]))
            self.assertEqual([(i, [i + 1]) for i in range(16)],
                             [(order["Player"], order["Ids"]) for order in first["Frames"][0]["Commands"]])
            self.assertEqual([], first["Frames"][1]["Commands"])
            for stream in streams[1:]:
                self.assertEqual(first, stream.result())

    def test_naval_and_procedural_charts_survive_host_join_and_start(self):
        options = {"Terrain": 2, "Biome": 6, "WaterPercent": 78, "Mountains": 3, "Reclaim": 4,
                   "Resources": 2, "MassSites": 3, "Symmetry": 2, "Chokes": 1, "Scenery": 3, "Seabed": 2}
        for chart in (13, 21, 22, 23, 24):
            host, guest = self.pilot(f"Host {chart}"), self.pilot(f"Guest {chart}")
            room, path = self.room(host, False, False, Map=chart, Formation=4, Seed=-378, Generation=options)
            joined = self.join(guest, room)["Setup"]
            started = self.request(path + "/start", {"Token": host})["Setup"]
            self.assertEqual((chart, 4, -378, options),
                             tuple(started[key] for key in ("Map", "Formation", "Seed", "Generation")))
            self.assertEqual(joined["Generation"], started["Generation"])
            self.assertEqual(started, self.request(path, token=guest)["Setup"])

    def test_invalid_generator_choices_cannot_start_a_room(self):
        host = self.pilot("Atlas")
        for change in ({"Map": 25}, {"Formation": 5}, {"Generation": {"WaterPercent": 96}},
                       {"Generation": {"Terrain": True}}, {"Generation": {"Biome": 7}},
                       {"Generation": {"Symmetry": -1}}, {"Generation": []}):
            self.request("/rooms", {"Token": host, "Name": "Invalid",
                         "Setup": {"Map": 13, "Seats": seats(False, True), **change}}, expect=400)
        room, _ = self.room(host, False, True, Map=13)
        self.assertEqual(-1, room["Setup"]["Generation"]["WaterPercent"])

    def test_room_preserves_two_human_allies_and_an_ai_opponent(self):
        host, ally, observer = [self.pilot(name) for name in ("Spear", "Linetender", "Camera")]
        roster = [
            {"Name": "Commander", "Team": 0, "Faction": 2, "Spawn": 0, "AI": False},
            {"Name": "Ally", "Team": 0, "Faction": 3, "Spawn": 2, "AI": False},
            {"Name": "Harbor watch", "Team": 1, "Faction": 0, "Spawn": 1, "AI": True},
        ]
        room, path = self.room(host, Seats=roster, Mode=0, Seed=416, Map=2, Army=1)
        self.assertEqual(2, room["Capacity"])
        self.assertEqual(1, self.join(ally, room)["Local"])
        started = self.request(path + "/start", {"Token": host})
        remote = self.request(path, token=ally)
        observer_setup = self.join(observer, room, observing=True)["Setup"]
        configured = started["Setup"]
        self.assertEqual(configured, observer_setup)
        self.assertEqual(configured, remote["Setup"])
        self.assertEqual((0, 416, 2, 1), tuple(configured[key] for key in ("Mode", "Seed", "Map", "Army")))
        self.assertEqual([("Spear", 0, 0, False), ("Linetender", 0, 2, False), ("Harbor watch", 1, 1, True)],
                         [(row["Name"], row["Team"], row["Spawn"], row["AI"]) for row in configured["Seats"]])
        self.packet(path, ally, 0, [{"Kind": 9, "Ids": [45], "Target": 87}])
        self.assertEqual([], self.frames(path, observer)["Frames"])
        self.packet(path, host, 0, [{"Kind": 10, "Ids": [60], "Pos": {"x": 190, "y": 280}}])
        self.assertEqual([10, 9], [entry["Kind"] for entry in self.frames(path, observer)["Frames"][0]["Commands"]])

    def test_custom_rules_keep_free_for_all_teams_sandbox_and_survival_ai(self):
        for mode, label in enumerate(("Assassination", "Supremacy", "Annihilation", "Sandbox", "Survival")):
            with self.subTest(rule=label):
                host, opponent = [self.pilot(name) for name in (label + " host", label + " rival")]
                if label == "Annihilation":
                    roster = [{**row, "Team": index} for index, row in enumerate(seats(False, False, True))]
                elif label == "Sandbox":
                    roster = seats(False)
                else:
                    roster = seats(False, True)
                room, path = self.room(host, Seats=roster, Mode=mode)
                if label == "Annihilation":
                    self.assertEqual(1, self.join(opponent, room)["Local"])
                started = self.request(path + "/start", {"Token": host})
                self.assertEqual(mode, started["Setup"]["Mode"])
                self.assertEqual([(row["Team"], row["AI"]) for row in roster],
                                 [(row["Team"], row["AI"]) for row in started["Setup"]["Seats"]])
                if label == "Annihilation":
                    self.packet(path, opponent, 0)
                self.packet(path, host, 0)
                self.assertEqual(1, self.frames(path, host)["Next"])

    def test_custom_coop_mission_shares_authored_map_objective_and_mod_bundle(self):
        host, ally, observer = [self.pilot(name) for name in ("Alder", "Warden", "Scanner")]
        terrain = json.dumps({"Size": 200, "Resolution": 2, "Heights": [3, 4, -1, 2],
                              "Starts": [{"x": 20, "y": 22}, {"x": 150, "y": 155}, {"x": 58, "y": 32}]})
        goal = json.dumps({"Title": "Hold the crossing", "Goal": 1, "Team": 0, "TargetSeat": 0,
                           "Seconds": 180, "Waves": [{"Second": 30, "Units": [
                               {"Seat": 1, "Count": 4, "Spec": "1.tank1", "Position": {"x": 147, "y": 96}}
                           ]}]})
        bundle = json.dumps({"Packs": [{"Id": "coastal-force", "Name": "Coastal Force", "Version": "1.0.0",
                                       "Factions": [{"Id": "coast", "Name": "Coast", "CopyFrom": 0}]}]})
        room, path = self.room(host, False, True, False, Mode=6, Map=14, Km=2,
                               Scenario=goal, Custom=terrain, Mods=bundle, Inherit=2)
        self.assertEqual(2, self.join(ally, room)["Local"])
        started = self.request(path + "/start", {"Token": host})
        configured = started["Setup"]
        self.assertEqual(configured, self.request(path, token=ally)["Setup"])
        self.assertEqual(configured, self.join(observer, room, observing=True)["Setup"])
        self.assertEqual((6, 14, 2, 2), tuple(configured[key] for key in ("Mode", "Map", "Km", "Inherit")))
        self.assertEqual([False, True, False], [seat["AI"] for seat in configured["Seats"]])
        self.assertEqual((terrain, goal, bundle),
                         (configured["Custom"], configured["Scenario"], configured["Mods"]))
        self.packet(path, host, 0)
        self.packet(path, ally, 0)
        self.assertEqual("running", self.request(path + "/result", {"Token": ally, "Winner": 0})["State"])
        result = self.request(path + "/result", {"Token": host, "Winner": 0})
        self.assertEqual(("finished", 0), (result["State"], result["Winner"]))
        self.assertEqual({"Players": []}, self.request("/rankings"))

    def test_allied_orders_keep_resource_gift_and_communication_fields(self):
        host, opponent, ally, observer = [self.pilot(name) for name in ("Breaker", "Windward", "Ferry", "Sounding")]
        room, path = self.room(host, False, False, False, Share=True, Inherit=0)
        self.join(opponent, room)
        self.assertEqual(2, self.join(ally, room)["Local"])
        self.request(path + "/start", {"Token": host})
        self.join(observer, room, observing=True)
        issued = [
            {"Kind": 35, "Value": 2, "Ids": [19, 20, 21]},
            {"Kind": 36, "Value": 2, "Target": 137},
            {"Kind": 37, "Value": 2, "Target": 975},
            {"Kind": 38, "Text": "Marking the north ford"},
            {"Kind": 34, "Pos": {"x": 12, "y": 65}, "Value": 1},
            {"Kind": 44, "Ids": [22, 23, 24], "Target": 176, "Append": True},
        ]
        self.packet(path, ally, 0)
        self.packet(path, opponent, 0)
        self.packet(path, host, 0, issued)
        stream = self.frames(path, observer)
        remote = stream["Frames"][0]["Commands"]
        self.assertEqual([0] * len(issued), [command["Player"] for command in remote])
        self.assertEqual(len(issued), len(remote))
        self.assertEqual(issued, [{key: received[key] for key in original} for original, received in zip(issued, remote)])
        self.assertEqual(stream, self.frames(path, ally))

    def test_custom_room_orders_by_seat_and_observer_replays(self):
        host, wing, observer, outsider = [self.pilot(name) for name in ("Zeno", "Cato", "Reed", "Flint")]
        room, path = self.room(host, False, True, False, False)
        self.assertTrue(room["Host"])
        self.assertEqual((0, 1, 3), (room["Local"], room["Players"], room["Capacity"]))
        self.assertEqual(room["Room"], self.request("/rooms")["Rooms"][0]["Room"])
        self.assertEqual(2, self.join(wing, room)["Local"])
        self.assertEqual(-1, self.join(observer, room, observing=True)["Local"])
        self.request(path + "/start", {"Token": wing}, expect=403)
        self.request(path + "/frames", token=outsider, expect=403)
        started = self.request(path + "/start", {"Token": host})
        self.assertEqual("running", started["State"])
        self.assertEqual(5, started["Setup"]["Km"])
        self.assertEqual([False, True, False, True], [seat["AI"] for seat in started["Setup"]["Seats"]])
        self.assertEqual(["Zeno", "Pilot 1", "Cato", "Pilot 3"],
                         [seat["Name"] for seat in started["Setup"]["Seats"]])
        self.join(outsider, room, expect=409)
        self.packet(path, observer, 0, expect=403)
        self.packet(path, host, 9, expect=409)
        self.packet(path, wing, 0, [{"Player": 0, "Kind": 1, "Target": 77}])
        self.packet(path, wing, 0, [{"Kind": 2, "Target": 99}])
        self.packet(path, wing, 1)
        self.assertEqual({"Frames": [], "Next": 0, "State": "running"}, self.frames(path, observer))
        self.packet(path, host, 0, [{"Player": 12, "Kind": 0, "Ids": [9, 1], "Pos": {"x": 1.25, "y": 250}}])
        self.packet(path, host, 1)
        stream = self.frames(path, host)
        self.assertEqual([0, 1], [frame["Tick"] for frame in stream["Frames"]])
        first = stream["Frames"][0]["Commands"]
        self.assertEqual([(0, 0, 0), (2, 1, 77)],
                         [(entry["Player"], entry["Kind"], entry["Target"]) for entry in first])
        self.assertEqual([9, 1], first[0]["Ids"])
        self.assertEqual({"x": 1.25, "y": 250}, first[0]["Pos"])
        self.assertEqual([], stream["Frames"][1]["Commands"])
        self.join(outsider, room, observing=True)
        self.assertEqual(stream, self.frames(path, outsider))
        self.assertEqual([stream["Frames"][1]], self.frames(path, observer, tick=1)["Frames"])

    def test_late_observer_fetches_contiguous_frame_pages(self):
        host, observer = [self.pilot(name) for name in ("Trestle", "Plover")]
        room, path = self.room(host, False)
        self.request(path + "/start", {"Token": host})
        for tick in range(70):
            self.packet(path, host, tick)
        self.join(observer, room, observing=True)
        opening = self.frames(path, observer)
        closing = self.frames(path, observer, tick=len(opening["Frames"]))
        self.assertEqual(64, len(opening["Frames"]))
        self.assertEqual(70, closing["Next"])
        self.assertEqual(list(range(70)), [frame["Tick"] for frame in opening["Frames"] + closing["Frames"]])

    def test_paused_observer_resumes_from_its_next_unread_frame(self):
        host, observer = [self.pilot(name) for name in ("Lark", "Teal")]
        room, path = self.room(host, False)
        self.request(path + "/start", {"Token": host})
        self.join(observer, room, observing=True)
        for tick in range(96):
            self.packet(path, host, tick)
        first = self.frames(path, observer)["Frames"]
        second = self.frames(path, observer, tick=len(first))["Frames"]
        resume_tick = len(first) + len(second)
        for tick, now in enumerate((20, 40, 61), start=resume_tick):
            self.now = now
            self.packet(path, host, tick)
        query = {"token": observer, "from": resume_tick}
        self.request(path + "/frames", expect=403, **query)
        resumed = self.request(path + "/frames", observe="true", **query)
        self.assertEqual([96, 97, 98], [frame["Tick"] for frame in resumed["Frames"]])
        self.assertEqual(99, resumed["Next"])
        self.assertEqual(1, self.request(path, token=host)["Observers"])
        self.assertEqual(-1, self.request(path, token=observer)["Local"])

    def test_maximum_formation_crosses_the_relay_as_one_command(self):
        host = self.pilot("Formation leader")
        _, path = self.room(host, False, Cap=50_000)
        self.request(path + "/start", {"Token": host})
        ids = list(range(2**31 - 1, 2**31 - 1 - 50_256, -1))
        order = {"Kind": 43, "Ids": ids, "Pos": {"x": 840, "y": 1200}, "Append": True}
        self.packet(path, host, 0, [order])
        frame, = self.frames(path, host)["Frames"]
        self.assertEqual(0, frame["Tick"])
        command, = frame["Commands"]
        self.assertEqual(order, {key: command[key] for key in order})
        self.packet(path, host, 1, [{**order, "Ids": ids + [1]}], expect=400)
        self.packet(path, host, 1, [order, {"Kind": 0}], expect=413)
        self.assertEqual([], self.frames(path, host, tick=1)["Frames"])

    def test_online_guide_is_disabled(self):
        host = self.pilot("Instructor")
        room, path = self.room(host, False, Guided=True)
        self.assertFalse(room["Setup"]["Guided"])
        self.assertFalse(self.request(path + "/start", {"Token": host})["Setup"]["Guided"])

    def test_leave_and_timeout_submit_one_synchronized_resignation(self):
        host, guest, watcher = [self.pilot(name) for name in ("Aster", "Birch", "Cedar")]
        room, path = self.room(host, False, False)
        self.join(guest, room)
        self.request(path + "/start", {"Token": host})
        self.join(watcher, room, observing=True)
        self.now = 20
        self.packet(path, host, 0, [{"Kind": 0}])
        self.packet(path, guest, 1, [{"Kind": 34, "Target": 100}])
        self.now = 44
        self.packet(path, host, 1)
        self.assertEqual(0, self.frames(path, watcher)["Next"])
        self.now = 51
        frames = self.frames(path, watcher)["Frames"]
        self.assertEqual([0, 1], [frame["Tick"] for frame in frames])
        self.assertEqual([(0, 0), (1, 39)], [(c["Player"], c["Kind"]) for c in frames[0]["Commands"]])
        self.assertEqual([], frames[1]["Commands"])
        self.assertFalse(self.request(path, token=guest)["Active"])
        self.packet(path, guest, 2, expect=409)
        self.assertEqual(-1, self.join(guest, room, observing=True)["Local"])
        self.assertEqual(2, len(self.request(path, token=guest)["Members"]))
        self.request(path + "/leave", {"Token": host})
        final = self.frames(path, watcher)
        self.assertEqual("finished", final["State"])
        self.assertEqual([(0, 39)], [(c["Player"], c["Kind"]) for c in final["Frames"][-1]["Commands"]])

    def test_lobby_owner_can_leave_and_open_seats_transfer(self):
        owner, guest, new_guest = [self.pilot(name) for name in ("Dot", "Delta", "Dash")]
        room, path = self.room(owner, False, False)
        self.join(guest, room)
        self.request(path + "/leave", {"Token": owner})
        updated = self.request(path, token=guest)
        self.assertTrue(updated["Host"])
        self.assertEqual(1, updated["Local"])
        self.assertEqual(0, self.join(new_guest, room)["Local"])
        self.assertEqual("running", self.request(path + "/start", {"Token": guest})["State"])

    def test_ranked_procedural_choice_is_shared_by_all_players(self):
        for mode, count in (("duel", 2), ("team", 4)):
            players = [self.pilot(f"Pilot {mode} {i}") for i in range(count)]
            def queue(token):
                return self.request("/queue", {"Token": token, "Mode": mode})

            with patch("tidelock_service.secrets.choice", side_effect=lambda pool: pool[-1]) as choose:
                for player in players:
                    queue(player)
                setups = [queue(player)["Status"]["Setup"] for player in players]
                choose.assert_called_once()
            self.assertTrue(all(setup == setups[0] for setup in setups))
            self.assertEqual((13, 10, True), tuple(setups[0][k] for k in ("Map", "Km", "Ranked")))
            self.assertEqual((650, 3900, 1), tuple(setups[0][k] for k in ("StartMass", "StartEnergy", "Income")))
            self.assertEqual(-1, setups[0]["Generation"]["WaterPercent"])

    def test_ranked_duel_consensus_changes_rating_once_and_survives_restart(self):
        name_a, name_b = "Aviator", "Bosun"
        alpha, bravo = self.pilot(name_a), self.pilot(name_b)
        ranked = lambda token: self.request("/queue", {"Token": token, "Mode": "duel"})
        self.assertEqual({"Waiting": True, "Queued": 1, "Need": 2}, ranked(alpha))
        second = ranked(bravo)["Status"]
        first = ranked(alpha)["Status"]
        self.assertEqual(second["Room"], first["Room"])
        self.assertEqual("running", first["State"])
        self.assertTrue(first["Setup"]["Ranked"])
        self.assertFalse(first["Setup"]["Guided"])
        self.assertEqual("", first["Setup"]["Mods"])
        self.assertEqual([], first["Setup"]["BannedFactions"])
        winning_team = first["Setup"]["Seats"][first["Local"]]["Team"]
        path = "/rooms/" + first["Room"]
        with ThreadPoolExecutor(2) as pool:
            packets = [pool.submit(self.packet, path, token, 0) for token in (alpha, bravo)]
            for completed in packets:
                self.assertTrue(completed.result()["Ok"])
        self.assertEqual(1, self.frames(path, bravo)["Next"])
        result = {"Token": alpha, "Winner": winning_team}
        self.assertEqual("running", self.request(path + "/result", result)["State"])
        self.assertEqual([], self.request("/rankings")["Players"])
        self.assertEqual("finished", self.request(path + "/result",
                         {"Token": bravo, "Winner": winning_team})["State"])
        self.assertEqual(1216, self.request(path + "/result", result)["Rating"])
        leaders = self.request("/rankings")["Players"]
        self.assertEqual([(name_a, 1216, 1), (name_b, 1184, 1)],
                         [(row["Name"], row["Rating"], row["Matches"]) for row in leaders])
        self.stop_http()
        self.start_http()
        account = self.request("/session", {"Name": name_a, "Token": alpha})
        self.assertEqual(1216, account["Rating"])
        self.assertEqual(leaders, self.request("/rankings")["Players"])
        self.assertEqual([], self.request("/rooms")["Rooms"])

    def test_ranked_cancel_releases_a_seat_matched_before_cancellation(self):
        departing, survivor = [self.pilot(name) for name in ("Drift", "Shoal")]
        self.assertTrue(self.request("/queue", {"Token": departing, "Mode": "duel"})["Waiting"])
        matched = self.request("/queue", {"Token": survivor, "Mode": "duel"})["Status"]
        path = "/rooms/" + matched["Room"]
        self.request("/queue/leave", {"Token": departing})
        self.assertFalse(self.request(path, token=departing)["Active"])
        lobby, _ = self.room(departing, False, True)
        self.assertEqual("lobby", lobby["State"])
        self.packet(path, survivor, 0)
        stream = self.frames(path, survivor)
        resignation, = stream["Frames"][0]["Commands"]
        self.assertEqual((1 - matched["Local"], 39), (resignation["Player"], resignation["Kind"]))
        self.request("/queue/leave", {"Token": survivor})
        self.assertTrue(self.request(path, token=survivor)["Active"])
        self.packet(path, survivor, 1)
        self.assertEqual(2, self.frames(path, survivor)["Next"])

    def test_ranked_team_balances_four_players_with_different_elo(self):
        users = {name: self.pilot(name) for name in ("Aegis", "Harrier", "Mast", "Pilothouse")}
        for name, opponent in [("Aegis", "Mast"), ("Aegis", "Pilothouse"), ("Harrier", "Pilothouse")]:
            winning, losing = users[name], users[opponent]
            self.assertTrue(self.request("/queue", {"Token": losing, "Mode": "duel"})["Waiting"])
            duel = self.request("/queue", {"Token": winning, "Mode": "duel"})["Status"]
            path = "/rooms/" + duel["Room"]
            team = duel["Setup"]["Seats"][duel["Local"]]["Team"]
            for token in (winning, losing):
                self.packet(path, token, 0)
            for token in (winning, losing):
                result = self.request(path + "/result", {"Token": token, "Winner": team})
            self.assertEqual("finished", result["State"])
        standings = self.request("/rankings")["Players"]
        self.assertEqual([("Aegis", 1231), ("Harrier", 1215), ("Mast", 1184), ("Pilothouse", 1170)],
                         [(row["Name"], row["Rating"]) for row in standings])
        for token in users.values():
            matched = self.request("/queue", {"Token": token, "Mode": "team"})
        room = matched["Status"]
        rosters = [{row["Name"] for row in room["Setup"]["Seats"] if row["Team"] == team} for team in (0, 1)]
        self.assertIn({"Aegis", "Pilothouse"}, rosters)
        self.assertIn({"Harrier", "Mast"}, rosters)
        self.assertTrue(all(self.request("/queue", {"Token": token, "Mode": "team"})["Status"]["Room"] ==
                            room["Room"] for token in users.values()))

    def test_ranked_duel_quit_or_timeout_scores_a_reported_forfeit_once(self):
        for departure in ("quit", "timeout", "timeout after report"):
            with self.subTest(departure=departure):
                winner_name, loser_name = f"Winner {departure}", f"Loser {departure}"
                winner, loser = self.pilot(winner_name), self.pilot(loser_name)
                self.request("/queue", {"Token": loser, "Mode": "duel"})
                room = self.request("/queue", {"Token": winner, "Mode": "duel"})["Status"]
                path = "/rooms/" + room["Room"]
                loser_seat = 1 - room["Local"]
                self.packet(path, winner, 0)
                self.packet(path, loser, 0)
                result = {"Token": winner, "Winner": room["Setup"]["Seats"][room["Local"]]["Team"]}
                if departure == "quit":
                    self.request(path + "/result", result)
                    self.request(path + "/leave", {"Token": loser})
                elif departure == "timeout after report":
                    self.request(path + "/result", result)
                    self.now += 61
                else:
                    self.now += 20
                    self.packet(path, winner, 1)
                    self.now += 11
                stream = self.frames(path, winner)
                self.assertEqual([0, 1], [frame["Tick"] for frame in stream["Frames"]])
                resign, = stream["Frames"][1]["Commands"]
                self.assertEqual((loser_seat, 39), (resign["Player"], resign["Kind"]))
                for _ in range(2):
                    status = self.request(path + "/result", result)
                    self.assertEqual(("finished", result["Winner"], 1216),
                                     (status["State"], status["Winner"], status["Rating"]))
                leaders = {row["Name"]: (row["Rating"], row["Matches"])
                           for row in self.request("/rankings")["Players"]}
                self.assertEqual((1216, 1), leaders[winner_name])
                self.assertEqual((1184, 1), leaders[loser_name])

    def test_team_queue_and_conflicting_results(self):
        pilots = [self.pilot(f"Teammate {index}") for index in range(4)]

        def queued(token):
            return self.request("/queue", {"Token": token, "Mode": "team"})

        for index, pilot in enumerate(pilots[:3]):
            waiting = queued(pilot)
            self.assertEqual((True, index + 1, 4), (waiting["Waiting"], waiting["Queued"], waiting["Need"]))
        self.assertFalse(queued(pilots[-1])["Waiting"])
        joined = [queued(pilot)["Status"] for pilot in pilots]
        self.assertEqual(1, len({status["Room"] for status in joined}))
        self.assertEqual({0, 1, 2, 3}, {status["Local"] for status in joined})
        self.assertEqual([0, 1, 0, 1], [row["Team"] for row in joined[0]["Setup"]["Seats"]])
        path = "/rooms/" + joined[0]["Room"]
        for pilot in pilots:
            self.packet(path, pilot, 0)
        for index, pilot in enumerate(pilots):
            self.request(path + "/result", {"Token": pilot, "Winner": index % 2})
        self.assertEqual("finished", self.request(path, token=pilots[0])["State"])
        self.assertEqual([], self.request("/rankings")["Players"])

    def test_ranked_team_forfeit_requires_every_opposing_seat_to_leave(self):
        names = [f"Squad {index}" for index in range(4)]
        pilots = {name: self.pilot(name) for name in names}
        for token in pilots.values():
            waiting = self.request("/queue", {"Token": token, "Mode": "team"})
        room = waiting["Status"]
        path = "/rooms/" + room["Room"]
        squads = [[pilots[seat["Name"]] for seat in room["Setup"]["Seats"] if seat["Team"] == team]
                  for team in range(2)]
        for token in pilots.values():
            self.packet(path, token, 0)
        self.request(path + "/leave", {"Token": squads[1][0]})
        for winner in squads[0]:
            result = self.request(path + "/result", {"Token": winner, "Winner": 0})
            self.assertEqual("running", result["State"])
        self.assertEqual([], self.request("/rankings")["Players"])
        self.request(path + "/leave", {"Token": squads[1][1]})
        result = self.request(path, token=squads[0][0])
        self.assertEqual(("finished", 0), (result["State"], result["Winner"]))
        stream = self.frames(path, squads[0][0])
        self.assertEqual([0, 1], [frame["Tick"] for frame in stream["Frames"]])
        resignations = stream["Frames"][1]["Commands"]
        self.assertEqual([(1, 39), (3, 39)], [(command["Player"], command["Kind"]) for command in resignations])
        leaders = {row["Name"]: (row["Rating"], row["Matches"])
                   for row in self.request("/rankings")["Players"]}
        self.assertEqual({seat["Name"]: (1184 if seat["Team"] else 1216, 1)
                          for seat in room["Setup"]["Seats"]}, leaders)

    def test_vault_upload_search_pagination_deduplication_and_restart(self):
        mod = {"Id": "coast", "Name": "Test Coast"}
        upload = {"Name": "Coastal map", "Author": "Béatrix", "Version": "1.0",
                  "Description": "Estuary blueprint", "FileName": "coast.json",
                  "Data": base64.b64encode(json.dumps(mod).encode()).decode()}
        item = self.request("/vault/mods", upload)
        self.assertEqual(item, self.request("/vault/mods", {**upload, "Name": "Renamed"}))
        self.assertEqual([item], self.request("/vault/mods", q="BÉATRIX")["Items"])
        self.assertEqual([item], self.request("/vault/mods", q="blueprint")["Items"])
        self.assertEqual(upload["Data"], self.request("/vault/mods/" + item["Id"])["Data"])
        for index in range(40):
            data = base64.b64encode(json.dumps({"Id": f"coast-{index}", "Name": f"Test Coast {index}"}).encode()).decode()
            self.request("/vault/mods", {**upload, "Data": data})
        page = self.request("/vault/mods", q="coastal")
        self.assertEqual((41, 40, 40), (page["Total"], len(page["Items"]), page["Next"]))
        self.assertEqual({"Items": [item], "Total": 41, "Next": -1},
                         self.request("/vault/mods", q="coastal", offset=page["Next"]))
        tape = {"Version": 1, "Duration": 1, "Setup": {"Seats": seats(False, True)},
                "Inputs": [{"Tick": 0, "Commands": []}]}
        replay_data = base64.b64encode(gzip.compress(json.dumps(tape).encode())).decode()
        replay = self.request("/vault/replays", {"Name": "Harbor defense", "FileName": "defense.tide",
                                                "Data": replay_data})
        self.assertEqual(1, self.request("/vault/replays")["Total"])
        self.stop_http()
        self.start_http()
        restored = self.request("/vault/replays/" + replay["Id"])
        self.assertEqual(replay_data, restored.pop("Data"))
        self.assertEqual(replay, restored)

    def test_observer_can_publish_sealed_inputs_and_find_replay_by_format(self):
        host, wing, observer = [self.pilot(name) for name in ("Corvid", "Rook", "Leva")]
        room, path = self.room(host, False, False, Seed=2005, Mode=2)
        self.join(wing, room)
        self.request(path + "/start", {"Token": host})
        self.packet(path, host, 0, [{"Kind": 0, "Ids": [91], "Pos": {"x": 18, "y": 81}}])
        self.packet(path, wing, 0)
        view = self.join(observer, room, observing=True)
        self.packet(path, host, 1)
        self.packet(path, wing, 1, [{"Kind": 39}])
        self.request(path + "/result", {"Token": observer, "Winner": 0}, expect=403)
        for token in (host, wing):
            self.request(path + "/result", {"Token": token, "Winner": 0})
        match = self.request(path, token=observer)
        frame_page = self.frames(path, observer)
        tape = {"Version": 2, "Title": "Fording at dusk", "Setup": view["Setup"],
                "Winner": match["Winner"], "Duration": frame_page["Next"],
                "Inputs": [frame for frame in frame_page["Frames"] if frame["Commands"]]}
        encoded = gzip.compress(json.dumps(tape).encode())
        upload = {"Name": tape["Title"], "Author": "Léva", "Description": "Crossing replay",
                  "FileName": "dusk.tide", "Data": base64.b64encode(encoded).decode(), "Version": ""}
        item = self.request("/vault/replays", upload)
        self.assertEqual(("2", len(encoded), hashlib.sha256(encoded).hexdigest()),
                         (item["Version"], item["Size"], item["Id"]))
        for query in ("DUSK", "LÉVA", "crossing", "2"):
            self.assertEqual([item], self.request("/vault/replays", q=query)["Items"])
        self.assertEqual([], self.request("/vault/replays", q="estuary")["Items"])
        shared = self.request("/vault/replays/" + item["Id"])["Data"]
        recovered = base64.b64decode(shared)
        self.assertEqual(encoded, recovered)
        self.assertEqual(tape, json.loads(gzip.decompress(recovered)))
        self.assertEqual(0, self.request("/vault/mods", q="DUSK")["Total"])

    def test_invalid_requests_leave_existing_state_intact(self):
        self.assertTrue(self.request("/health")["Ok"])
        host = self.pilot("Owner")
        self.request("/session", {"Name": "owner", "Token": "a" * 43}, expect=409)
        self.assertEqual(host, self.request("/session", {"Name": "OWNER", "Token": host})["Token"])
        self.request("/rooms", {"Token": "a" * 43, "Name": "Invalid"}, expect=401)
        self.request("/rooms", {"Token": host, "Name": "Invalid",
                               "Setup": {"Seats": seats(True, True)}}, expect=400)
        self.request("/rooms", {"Token": host, "Name": "Invalid restrictions",
                               "Setup": {"Seats": seats(False, True), "BannedFactions": "Vigil"}}, expect=400)
        self.request("/rooms", {"Token": host, "Name": "Invalid seats",
                               "Setup": {"Seats": seats(*([False] * 17))}}, expect=400)
        self.request("/rooms", {"Token": host, "Name": "Broken custom mission",
                               "Setup": {"Seats": seats(False, True), "Mode": 6, "Scenario": "[]"}}, expect=400)
        self.assertEqual([], self.request("/rooms")["Rooms"])
        self.request("/vault/mods", {"Name": "Bad", "FileName": "../bad.json", "Data": "e30="}, expect=400)
        self.request("/vault/mods", {"Name": "Bad", "FileName": "bad.json", "Data": "?"}, expect=400)
        self.request("/vault/replays", {"Name": "Bad", "FileName": "bad.tide", "Data": "e30="}, expect=400)
        self.assertEqual(0, self.request("/vault/mods")["Total"])
        room, path = self.room(host, False)
        self.assertEqual([], room["Setup"]["BannedFactions"])
        self.request(path + "/start", {"Token": host})
        self.packet(path, host, 0, [{"Kind": 45, "Pos": {"x": 0, "y": "high"}}], expect=400)
        self.assertEqual(0, self.frames(path, host)["Next"])
        self.packet(path, host, 0, [{"Kind": 45, "Pos": {"x": 0, "y": 5}}])
        self.assertEqual(1, self.frames(path, host)["Next"])


if __name__ == "__main__":
    unittest.main()
