#!/usr/bin/env python3

import argparse
import base64
import binascii
import gzip
import hashlib
import io
import json
import re
import secrets
import sqlite3
import sys
import threading
import time
import zlib
from dataclasses import dataclass, field
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, urlsplit


MIB = 1024 * 1024
VAULT_LIMITS = {"mods": (4 * MIB, ".json"), "replays": (16 * MIB, ".tide")}
EXPANDED_REPLAY_LIMIT = 64_000_000
BODY_LIMIT = 24 * MIB
FRAME_LIMIT = 128 * 1024
LARGE_FRAME_LIMIT = 576 * 1024
FRAME_REQUEST_LIMIT = 640 * 1024
FRAME_PAGE_LIMIT = 4 * MIB
FRAME_TIMEOUT = 30
MEMBER_TIMEOUT = 60
FINISHED_TTL = 24 * 3600
RANKED_SIZES = {"duel": 2, "team": 4}
RANKED_RADIUS = 150
ROOM_LIMIT = 128
UNIT_CAP_LIMIT = 50_000
MATCH_TICK_LIMIT = 24 * 3600 * 10
RESIGN = 39
SCENARIO = 6
OK = {"Ok": True}
GENERATION_LIMITS = {
    "Terrain": (0, 6), "Biome": (0, 6), "WaterPercent": (-1, 95),
    "Mountains": (0, 3), "Resources": (0, 3), "MassSites": (0, 3), "Reclaim": (0, 4),
    "Symmetry": (0, 3), "Chokes": (0, 2), "Scenery": (0, 4), "Seabed": (0, 2),
}
# MapKind values and widths in km. Keep the original 5 km matchups in each pool.
PROCEDURAL = 13
RANKED_MAPS = {
    "duel": ((0, 5), (PROCEDURAL, 5), (PROCEDURAL, 10)),
    "team": ((10, 5), (PROCEDURAL, 5), (PROCEDURAL, 10)),
}
SETUP_DEFAULTS = {
    "Seed": 144, "Km": 5, "Cap": 1000, "MaxTier": 4,
    "Difficulty": 1, "Army": 0,
    "Fog": True, "Share": True, "Ranked": False, "Guided": False,
    "StartMass": 650, "StartEnergy": 3900, "Income": 1,
    "Map": 0, "Formation": 0, "Mode": 0, "Inherit": 0, "Custom": "", "Mods": "", "Scenario": "",
}


class Problem(Exception):
    def __init__(self, status, detail):
        super().__init__(detail)
        self.status = status


def require(condition, detail, status=400):
    if not condition:
        raise Problem(status, detail)


def string(value, label, limit, optional=False):
    require(isinstance(value, str) and len(value) <= limit, f"{label} is invalid.")
    value = value.strip()
    require(optional or value, f"{label} is required.")
    require(not any(0xD800 <= ord(char) <= 0xDFFF for char in value), f"{label} is invalid.")
    return value


def integer(value, label, low, high):
    require(type(value) is int and low <= value <= high, f"{label} is invalid.")
    return value


def coordinate(value):
    return (type(value) in (int, float) and -1e7 <= value <= 1e7)


def invalid_constant(_):
    raise ValueError("Non-finite JSON number")


def parse_json(data):
    try:
        parsed = json.loads(data, parse_constant=invalid_constant)
    except (ValueError, RecursionError) as error:
        raise Problem(400, "Invalid JSON.") from error
    require(isinstance(parsed, dict), "A JSON object is required.")
    return parsed


def json_bytes(value):
    return json.dumps(value, separators=(",", ":"), allow_nan=False).encode("ascii")


def setup_for_room(setup):
    require(isinstance(setup, dict), "Setup is required.")
    setup = {**SETUP_DEFAULTS, "Banned": [], "BannedFactions": [], **setup,
             "Ranked": False, "Guided": False}
    seats = setup.get("Seats")
    require(isinstance(seats, list) and 1 <= len(seats) <= 16, "Setup needs 1 to 16 seats.")
    spawns = set()
    for index, seat in enumerate(seats):
        require(isinstance(seat, dict), "Each seat must be an object.")
        seat["AI"] = seat.get("AI", False)
        require(type(seat["AI"]) is bool, "Seat AI must be a boolean.")
        seat["Team"] = integer(seat.get("Team", index), "Team", 0, 15)
        seat["Faction"] = integer(seat.get("Faction", 0), "Faction", 0, 1023)
        spawn = integer(seat.get("Spawn", index), "Spawn", 0, 15)
        require(spawn not in spawns, "Each seat needs a different spawn.")
        seat["Spawn"] = spawn
        spawns.add(spawn)
        seat["Name"] = string(seat.get("Name") or f"Seat {index + 1}", "Seat name", 48)
    require(any(not seat["AI"] for seat in seats), "Setup needs at least one human seat.")
    for label, limits in {
        "Seed": (-2**31, 2**31 - 1),
        "Km": (1, 81),
        "Cap": (1, UNIT_CAP_LIMIT),
        "MaxTier": (1, 4),
        "Difficulty": (0, 12),
        "Army": (0, 3),
        "Map": (0, 24),
        "Formation": (0, 4),
        "Mode": (0, SCENARIO),
        "Inherit": (0, 2),
    }.items():
        integer(setup[label], label, *limits)
    generation = setup.get("Generation", {})
    require(isinstance(generation, dict) and generation.keys() <= GENERATION_LIMITS.keys(),
            "Invalid map generator options.")
    setup["Generation"] = {
        key: integer(generation.get(key, low), key, low, high)
        for key, (low, high) in GENERATION_LIMITS.items()
    }
    for label, ceiling in (("StartMass", 1e9), ("StartEnergy", 1e9), ("Income", 100)):
        value = setup[label]
        require(type(value) in (int, float) and 0 <= value <= ceiling, f"{label} is invalid.")
    for label in ("Fog", "Share"):
        require(type(setup[label]) is bool, f"{label} must be a boolean.")
    for label in ("Custom", "Mods", "Scenario"):
        string(setup[label], label, 8 * MIB, optional=True)
    require(setup["Mode"] != 5, "Unsupported match mode.")
    if setup["Mode"] == SCENARIO:
        try:
            parse_json(setup["Scenario"])
        except Problem as error:
            raise Problem(400, "A custom mission needs a JSON scenario object.") from error
    for label, description in (("Banned", "blueprint IDs"), ("BannedFactions", "faction names")):
        values = setup[label]
        require(isinstance(values, list) and len(values) <= 4096,
                f"{label} must be a list of {description}.")
        for value in values:
            string(value, label, 160)
    try:
        serialized = json_bytes(setup)
    except (ValueError, RecursionError) as error:
        raise Problem(400, "Invalid Setup.") from error
    require(len(serialized) <= 16 * MIB, "Setup exceeds 16 MiB.", 413)
    return setup


def command_for_seat(command, seat, unit_cap):
    require(isinstance(command, dict), "Each command must be an object.")
    kind = integer(command.get("Kind"), "Command kind", 0, 45)
    pos = command.get("Pos", {"x": 0, "y": 0})
    require(isinstance(pos, dict) and all(coordinate(pos.get(axis)) for axis in ("x", "y")),
            "Command position is invalid.")
    ids = command.get("Ids", [])
    require(isinstance(ids, list) and len(ids) <= unit_cap + 256, "Command unit IDs are invalid.")
    for unit_id in ids:
        integer(unit_id, "Unit ID", 0, 2**31 - 1)
    append = command.get("Append", False)
    require(type(append) is bool, "Command Append must be a boolean.")
    caption = command.get("Text", "") or ""
    string(caption, "Command text", 512, optional=True)
    return {
        "Player": seat,
        "Kind": kind,
        "Ids": ids,
        "Pos": {"x": pos["x"], "y": pos["y"]},
        "Target": integer(command.get("Target", 0), "Target", -2**31, 2**31 - 1),
        "Value": integer(command.get("Value", 0), "Value", -2**31, 2**31 - 1),
        "Append": append,
        "Text": caption,
    }


def token_digest(token):
    require(isinstance(token, str) and re.fullmatch("[a-zA-Z0-9_-]{32,96}", token),
            "A valid session token is required.", 401)
    return hashlib.sha256(token.encode("ascii")).hexdigest()


@dataclass
class Profile:
    name: str
    digest: str
    rating: int = 1200
    matches: int = 0


@dataclass
class Member:
    profile: Profile
    seat: int
    seen: float
    submitted: float = 0
    active: bool = True


@dataclass
class Room:
    key: str
    name: str
    mode: str
    setup: dict
    host: str
    members: dict = field(default_factory=dict)
    observers: dict = field(default_factory=dict)
    state: str = "lobby"
    winner: int = -1
    frames: list = field(default_factory=list)
    pending: dict = field(default_factory=dict)
    resigns: set = field(default_factory=set)
    reports: dict = field(default_factory=dict)
    finished: float = 0

    def open_seats(self):
        occupied = {member.seat for member in self.members.values()}
        return [i for i, seat in enumerate(self.setup["Seats"])
                if not seat["AI"] and i not in occupied]

    def roster(self):
        return sorted(self.members.values(), key=lambda member: member.seat)

    def start(self, now):
        for index in self.open_seats():
            self.setup["Seats"][index]["AI"] = True
        for member in self.roster():
            self.setup["Seats"][member.seat]["Name"] = member.profile.name
            member.submitted = now
        self.state = "running"

    def summary(self):
        return {
            "Room": self.key, "Name": self.name, "Mode": self.mode, "State": self.state,
            "Players": sum(member.active for member in self.roster()),
            "Capacity": sum(not seat["AI"] for seat in self.setup["Seats"]),
            "Observers": len(self.observers),
        }

    def status(self, member):
        return {
            **self.summary(),
            "Local": member.seat,
            "Host": member.seat >= 0 and member.profile.digest == self.host,
            "Active": member.active and member.seat >= 0,
            "Setup": self.setup,
            "Members": [{"Name": row.profile.name, "Seat": row.seat,
                         "Rating": row.profile.rating} for row in self.roster()],
            "Next": len(self.frames),
            "Winner": self.winner,
            "Rating": member.profile.rating,
        }

    def drop(self, member):
        member.active = False
        self.resigns.add(member.seat)
        for packets in self.pending.values():
            packets.pop(member.seat, None)

    def requires_packet(self, member):
        return member.active and (self.mode not in RANKED_SIZES or member.seat not in self.reports)

    def seal(self):
        waiting_for = {member.seat for member in self.members.values() if self.requires_packet(member)}
        while len(self.frames) < MATCH_TICK_LIMIT:
            tick = len(self.frames)
            packets = self.pending.get(tick, {})
            if not waiting_for.issubset(packets) or not (packets or self.resigns):
                break
            for seat in self.resigns:
                packets[seat] = [command_for_seat({"Kind": RESIGN}, seat, self.setup["Cap"])]
            self.resigns.clear()
            self.frames.append(json_bytes({
                "Tick": tick,
                "Commands": [command for seat in sorted(packets) for command in packets[seat]],
                "Hash": 0,
            }))
            self.pending.pop(tick, None)

    def frame_page(self, start):
        page = []
        size = 0
        for frame in self.frames[start:start + 64]:
            if size + len(frame) > FRAME_PAGE_LIMIT and page:
                break
            page.append(frame)
            size += len(frame)
        tail = json_bytes({"Next": len(self.frames), "State": self.state})
        return b'{"Frames":[' + b",".join(page) + b"]," + tail[1:]

    def trim_members(self, now, frame_timeout):
        for digest, member in list(self.observers.items()):
            if now - member.seen > MEMBER_TIMEOUT:
                del self.observers[digest]
        for digest, member in list(self.members.items()):
            if now - member.seen > MEMBER_TIMEOUT and self.state == "lobby":
                del self.members[digest]
            elif (self.state == "running" and self.requires_packet(member)
                  and now - member.submitted > frame_timeout):
                self.drop(member)
        if self.state == "lobby" and self.host not in self.members:
            self.host = next((member.profile.digest for member in self.roster()), "")


class Storage:
    def __init__(self, directory):
        directory.mkdir(mode=0o700, parents=True, exist_ok=True)
        self.lock = threading.Lock()
        self.db = sqlite3.connect(directory / "tidelock.sqlite3", check_same_thread=False)
        self.db.row_factory = sqlite3.Row
        self.db.execute("PRAGMA journal_mode=WAL")
        self.db.executescript("""
            CREATE TABLE IF NOT EXISTS profiles (
                key TEXT PRIMARY KEY, name TEXT NOT NULL, digest TEXT UNIQUE NOT NULL,
                rating INTEGER NOT NULL DEFAULT 1200, matches INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS vault (
                kind TEXT NOT NULL, id TEXT NOT NULL, name TEXT NOT NULL, author TEXT NOT NULL,
                description TEXT NOT NULL, version TEXT NOT NULL, filename TEXT NOT NULL,
                search TEXT NOT NULL, size INTEGER NOT NULL, created INTEGER NOT NULL,
                data BLOB NOT NULL, PRIMARY KEY (kind, id)
            );
            CREATE INDEX IF NOT EXISTS vault_newest ON vault(kind, created DESC);
        """)

    def profiles(self):
        with self.lock:
            return [Profile(*row) for row in self.db.execute(
                "SELECT name, digest, rating, matches FROM profiles")]

    def add_profile(self, profile):
        with self.lock, self.db:
            self.db.execute("INSERT INTO profiles(key, name, digest) VALUES (?, ?, ?)",
                            (profile.name.casefold(), profile.name, profile.digest))

    def rate(self, scores):
        with self.lock, self.db:
            self.db.executemany("UPDATE profiles SET rating=?, matches=matches+1 WHERE digest=?",
                                [(rating, profile.digest) for profile, rating in scores])
        for profile, rating in scores:
            profile.rating = rating
            profile.matches += 1

    @staticmethod
    def item(row):
        return {public: row[column] for public, column in (
            ("Id", "id"), ("Name", "name"), ("Author", "author"),
            ("Description", "description"), ("Version", "version"),
            ("FileName", "filename"), ("Size", "size"), ("Created", "created"),
        )}

    def browse(self, kind, query, offset):
        condition = "kind = ? AND instr(search, ?) > 0"
        filters = (kind, query.casefold())
        with self.lock:
            total = self.db.execute(f"SELECT COUNT(*) FROM vault WHERE {condition}", filters).fetchone()[0]
            rows = self.db.execute(
                f"SELECT id,name,author,description,version,filename,size,created FROM vault "
                f"WHERE {condition} ORDER BY created DESC, rowid DESC LIMIT 40 OFFSET ?",
                (*filters, offset))
            items = [self.item(row) for row in rows]
        end = offset + len(items)
        return {"Items": items, "Total": total, "Next": end if end < total else -1}

    def download(self, kind, key):
        with self.lock:
            row = self.db.execute("SELECT * FROM vault WHERE kind=? AND id=?", (kind, key)).fetchone()
        require(row is not None, "Vault item not found.", 404)
        return {**self.item(row), "Data": base64.b64encode(row["data"]).decode("ascii")}

    def upload(self, kind, body):
        limit, extension = VAULT_LIMITS[kind]
        title = string(body.get("Name"), "Name", 96)
        author = string(body.get("Author", ""), "Author", 64, optional=True)
        description = string(body.get("Description", ""), "Description", 1024, optional=True)
        version = string(body.get("Version", ""), "Version", 32, optional=True)
        filename = string(body.get("FileName"), "Filename", 160)
        require(filename.isprintable() and filename.lower().endswith(extension) and not
                any(char in filename for char in '/\\:*?"<>|'),
            f"Use a portable {extension} filename.")
        encoded = body.get("Data")
        require(isinstance(encoded, str), "Data must be a base64 string.")
        require(len(encoded) <= 4 * ((limit + 2) // 3), "Vault file is too large.", 413)
        try:
            payload = base64.b64decode(encoded, validate=True)
        except (ValueError, binascii.Error) as error:
            raise Problem(400, "Data must be valid base64.") from error
        require(0 < len(payload) <= limit, "Vault file has an invalid size.", 413)
        if kind == "replays":
            try:
                with gzip.GzipFile(fileobj=io.BytesIO(payload)) as replay:
                    expanded = replay.read(EXPANDED_REPLAY_LIMIT + 1)
            except (OSError, EOFError, ValueError, zlib.error) as error:
                raise Problem(400, "Replay must be a gzipped JSON object.") from error
            require(len(expanded) <= EXPANDED_REPLAY_LIMIT, "Expanded replay exceeds 64 MB.", 413)
            tape = parse_json(expanded)
            format_version = integer(tape.get("Version"), "Replay version", 1, 2**31 - 1)
            version = version or str(format_version)
            integer(tape.get("Duration"), "Replay duration", 1, 8_640_000)
            require(isinstance(tape.get("Setup"), dict) and isinstance(tape.get("Inputs"), list),
                    "Replay needs match settings and recorded inputs.")
        else:
            pack = parse_json(payload)
            require(isinstance(pack.get("Id"), str) and re.fullmatch("[a-z0-9_-][a-z0-9._-]{0,47}", pack["Id"]),
                    "Mod pack needs a lowercase pack ID.")
            string(pack.get("Name"), "Mod pack name", 128)
        key = hashlib.sha256(payload).hexdigest()
        created = int(time.time())
        search = "\n".join((title, author, description, version)).casefold()
        with self.lock, self.db:
            self.db.execute(
                "INSERT OR IGNORE INTO vault VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
                (kind, key, title, author, description, version, filename, search,
                 len(payload), created, payload))
            row = self.db.execute(
                "SELECT id,name,author,description,version,filename,size,created FROM vault "
                "WHERE kind=? AND id=?", (kind, key)).fetchone()
        return self.item(row)


class Service:
    def __init__(self, directory, clock=time.monotonic, frame_timeout=FRAME_TIMEOUT):
        self.storage = Storage(directory)
        self.profiles = {profile.digest: profile for profile in self.storage.profiles()}
        self.names = {profile.name.casefold(): profile for profile in self.profiles.values()}
        self.rooms = {}
        self.queue = {}
        self.clock = clock
        self.frame_timeout = frame_timeout
        self.lock = threading.Lock()

    def session(self, body):
        name = string(body.get("Name"), "Name", 48)
        require(name.isprintable(), "Name must contain printable characters.")
        token = body.get("Token") or ""
        profile = self.names.get(name.casefold())
        if profile is not None:
            require(token and token_digest(token) == profile.digest,
                    "This name belongs to another session. Try another callsign.", 409)
        else:
            require(not token, "Session not found. Register again on this server.", 401)
            token = secrets.token_urlsafe(32)
            profile = Profile(name, token_digest(token))
            self.storage.add_profile(profile)
            self.profiles[profile.digest] = profile
            self.names[name.casefold()] = profile
        return {"Name": profile.name, "Token": token, "Rating": profile.rating}

    def profile(self, token):
        profile = self.profiles.get(token_digest(token))
        require(profile is not None, "Session not found.", 401)
        return profile

    def live_room(self, profile):
        for room in self.rooms.values():
            member = room.members.get(profile.digest)
            if room.state != "finished" and member is not None and member.seat >= 0 and member.active:
                return room
        return None

    def add_member(self, room, profile, seat, now):
        member = Member(profile, seat, now)
        if seat < 0:
            room.observers[profile.digest] = member
        else:
            room.members[profile.digest] = member
            room.observers.pop(profile.digest, None)
        self.queue.pop(profile.digest, None)
        return member

    def make_room(self, name, mode, setup, host):
        require(len(self.rooms) < ROOM_LIMIT, "This server has reached its room limit.", 503)
        key = secrets.token_hex(4)
        while key in self.rooms:
            key = secrets.token_hex(4)
        room = Room(key, name, mode, setup, host)
        self.rooms[key] = room
        return room

    def host(self, profile, body, now):
        name = string(body.get("Name"), "Room name", 64)
        live = self.live_room(profile)
        if live is not None:
            require(live.state == "lobby" and live.host == profile.digest and live.name == name,
                    "Leave your current room first.", 409)
            member = live.members[profile.digest]
            member.seen = now
            return live.status(member)
        setup = setup_for_room(body.get("Setup"))
        room = self.make_room(name, "custom", setup, profile.digest)
        member = self.add_member(room, profile, room.open_seats()[0], now)
        return room.status(member)

    def join(self, profile, body, now):
        room = self.find_room(body.get("Room"))
        observing = body.get("Observe", False)
        require(type(observing) is bool, "Observe must be a boolean.")
        member = room.members.get(profile.digest)
        if member is not None and member.active and not (observing and room.state == "finished"):
            member.seen = now
            return room.status(member)
        if observing:
            return room.status(self.observe(room, profile, now))
        require(room.state == "lobby" and room.mode == "custom",
                "This match has started. Join as an observer.", 409)
        require(self.live_room(profile) is None, "Leave your current room first.", 409)
        seats = room.open_seats()
        require(seats, "All human seats are occupied.", 409)
        return room.status(self.add_member(room, profile, seats[0], now))

    def observe(self, room, profile, now):
        require(profile.digest in room.observers or len(room.observers) < 32,
                "This room has reached its observer limit.", 409)
        return self.add_member(room, profile, -1, now)

    def find_room(self, key):
        require(isinstance(key, str) and key in self.rooms, "Room not found.", 404)
        return self.rooms[key]

    def rankings(self):
        leaders = sorted((profile for profile in self.profiles.values() if profile.matches),
                         key=lambda profile: (-profile.rating, profile.name.casefold()))
        return {"Players": [{"Name": row.name, "Rating": row.rating, "Matches": row.matches}
                            for row in leaders[:100]]}

    def matchmaking(self, profile, mode, now):
        require(isinstance(mode, str) and mode in RANKED_SIZES, "Mode must be duel or team.")
        live = self.live_room(profile)
        size = RANKED_SIZES[mode]
        if live is not None:
            require(live.mode == mode, "Leave your current room first.", 409)
            return {"Waiting": False, "Queued": size, "Need": size,
                    "Status": live.status(live.members[profile.digest])}

        previous_mode, entered, _ = self.queue.get(profile.digest, (mode, now, now))
        if previous_mode != mode:
            entered = now
        self.queue[profile.digest] = (mode, entered, now)
        candidates = []
        for digest, (other_mode, other_entered, _) in self.queue.items():
            if other_mode == mode and digest != profile.digest:
                other = self.profiles[digest]
                wait = now - min(entered, other_entered)
                gap = abs(other.rating - profile.rating)
                if gap <= RANKED_RADIUS + wait * 5 or wait >= 120:
                    candidates.append((gap, other_entered, other.digest, other))
        queued = len(candidates) + 1
        if queued < size:
            return {"Waiting": True, "Queued": queued, "Need": size}

        party = [profile] + [entry[3] for entry in sorted(candidates)[:size - 1]]
        party.sort(key=lambda row: (row.rating, row.digest))
        if size == 4:
            party = [party[0], party[1], party[3], party[2]]
        if secrets.randbelow(2):
            party = [member for pair in zip(party[1::2], party[::2]) for member in pair]

        chart, km = secrets.choice(RANKED_MAPS[mode])
        setup = {
            **SETUP_DEFAULTS, "Seed": secrets.randbelow(2**31), "Ranked": True,
            "Map": chart, "Km": km, "Banned": [], "BannedFactions": [],
            "Generation": {key: low for key, (low, _) in GENERATION_LIMITS.items()},
            "Seats": [{"Team": index % 2, "Spawn": index, "Faction": 0,
                       "Name": row.name, "AI": False} for index, row in enumerate(party)],
        }
        room = self.make_room("Ranked duel" if mode == "duel" else "Ranked 2v2", mode, setup, "")
        for index, row in enumerate(party):
            self.add_member(room, row, index, now)
        room.start(now)
        return {"Waiting": False, "Queued": size, "Need": size,
                "Status": room.status(room.members[profile.digest])}

    def update_room(self, room, now):
        if room.state != "running":
            return
        room.seal()
        roster = room.roster()
        active_seats = {member.seat for member in roster if member.active}
        reported = room.reports.keys()
        if reported and active_seats.issubset(reported):
            votes = set(room.reports.values())
            if len(votes) == 1:
                room.winner = votes.pop()
                reporting_teams = {room.setup["Seats"][seat]["Team"] for seat in reported}
                active_teams = {room.setup["Seats"][seat]["Team"] for seat in active_seats}
                sealed_forfeit = not room.resigns and active_teams == {room.winner}
                if room.mode in RANKED_SIZES and (len(reporting_teams) >= 2 or sealed_forfeit):
                    self.apply_elo(room, roster)
            room.state = "finished"
        elif not active_seats or len(room.frames) >= MATCH_TICK_LIMIT:
            room.state = "finished"
        if room.state == "finished":
            room.finished = now
            room.pending.clear()

    def apply_elo(self, room, roster):
        squads = {0: [], 1: []}
        for member in roster:
            squads[room.setup["Seats"][member.seat]["Team"]].append(member.profile)
        averages = {team: sum(row.rating for row in players) / len(players)
                    for team, players in squads.items()}
        expected = 1 / (1 + 10 ** max(-10, min(10, (averages[1] - averages[0]) / 400)))
        actual = .5 if room.winner == -2 else float(room.winner == 0)
        change = round(32 * (actual - expected))
        scores = [(profile, max(100, profile.rating + (change if team == 0 else -change)))
                  for team, players in squads.items() for profile in players]
        self.storage.rate(scores)

    def collect(self, now):
        for digest, (_, _, seen) in list(self.queue.items()):
            if now - seen > MEMBER_TIMEOUT:
                del self.queue[digest]
        for key, room in list(self.rooms.items()):
            room.trim_members(now, self.frame_timeout)
            self.update_room(room, now)
            if (room.state == "lobby" and not room.host
                    or room.state == "finished" and now - room.finished > FINISHED_TTL):
                del self.rooms[key]

    def room_action(self, method, key, operation, query, body, profile, now):
        room = self.find_room(key)
        member = room.observers.get(profile.digest) or room.members.get(profile.digest)
        if method == "POST" and operation == "leave":
            if member is not None:
                if member.seat < 0:
                    del room.observers[profile.digest]
                elif room.state == "running":
                    if member.active:
                        room.drop(member)
                        self.update_room(room, now)
                elif room.state == "lobby":
                    del room.members[profile.digest]
                    room.trim_members(now, self.frame_timeout)
            return OK
        if method == "GET" and operation == "frames":
            start = query_index(query.get("from", "0"), "from", MATCH_TICK_LIMIT)
            if member is None and query.get("observe") == "true":
                member = self.observe(room, profile, now)
            require(member is not None, "Join the room before accessing it.", 403)
            member.seen = now
            return room.frame_page(start)
        require(member is not None, "Join the room before accessing it.", 403)
        member.seen = now
        if method == "GET" and not operation:
            return room.status(member)
        if method == "POST" and operation == "start":
            require(profile.digest == room.host, "Only the host can start this room.", 403)
            if room.state == "lobby":
                room.start(now)
            return room.status(member)
        if method == "POST" and operation == "frame":
            require(member.seat >= 0, "Observers cannot submit commands.", 403)
            require(room.state != "lobby", "The match has not started.", 409)
            tick = integer(body.get("Tick"), "Tick", 0, MATCH_TICK_LIMIT)
            next_tick = len(room.frames)
            if tick < next_tick:
                return OK
            require(member.active and room.state == "running", "This seat cannot submit new frames.", 409)
            require(tick <= next_tick + 8, "Tick is too far ahead.", 409)
            packets = room.pending.get(tick)
            if packets is not None and member.seat in packets:
                return OK
            commands = body.get("Commands", [])
            require(isinstance(commands, list) and len(commands) <= 256, "Commands must be a list.")
            packet = [command_for_seat(command, member.seat, room.setup["Cap"]) for command in commands]
            byte_limit = LARGE_FRAME_LIMIT if len(packet) == 1 else FRAME_LIMIT
            require(len(json_bytes(packet)) <= byte_limit, "Command packet is too large.", 413)
            room.pending.setdefault(tick, {})[member.seat] = packet
            member.submitted = now
            self.update_room(room, now)
            return OK
        if method == "POST" and operation == "result":
            require(member.seat >= 0, "Observers cannot report results.", 403)
            if room.state == "finished":
                return room.status(member)
            require(room.state == "running" and member.active and room.frames,
                    "Only an active player can send a match result.", 409)
            winner = integer(body.get("Winner"), "Winner", -2, 15)
            require(winner == -2 or winner in {seat["Team"] for seat in room.setup["Seats"]},
                    "Winner must be a participating team or -2 for a draw.")
            room.reports.setdefault(member.seat, winner)
            self.update_room(room, now)
            return room.status(member)
        raise Problem(404, "Route not found.")

    def route(self, method, path, query, body):
        if (method, path) == ("GET", "/v1/health"):
            return OK
        if path.startswith("/v1/vault/"):
            return self.vault_route(method, path.split("/"), query, body)
        with self.lock:
            now = self.clock()
            self.collect(now)
            if (method, path) == ("POST", "/v1/session"):
                response = self.session(body)
            elif (method, path) == ("GET", "/v1/rooms"):
                response = {"Rooms": [room.summary() for room in reversed(list(self.rooms.values()))]}
            elif (method, path) == ("GET", "/v1/rankings"):
                response = self.rankings()
            else:
                token = query.get("token") if method == "GET" else body.get("Token")
                profile = self.profile(token)
                response = self.authenticated_route(method, path, query, body, profile, now)
            return response if isinstance(response, bytes) else json_bytes(response)

    def authenticated_route(self, method, path, query, body, profile, now):
        if (method, path) == ("POST", "/v1/rooms"):
            return self.host(profile, body, now)
        if (method, path) == ("POST", "/v1/rooms/join"):
            return self.join(profile, body, now)
        if (method, path) == ("POST", "/v1/queue"):
            return self.matchmaking(profile, body.get("Mode"), now)
        if (method, path) == ("POST", "/v1/queue/leave"):
            self.queue.pop(profile.digest, None)
            room = self.live_room(profile)
            if room is not None and room.mode in RANKED_SIZES and not room.frames:
                member = room.members[profile.digest]
                if not any(member.seat in packets for packets in room.pending.values()):
                    room.drop(member)
                    self.update_room(room, now)
            return OK
        parts = path.split("/")
        if len(parts) in (4, 5) and parts[1:3] == ["v1", "rooms"]:
            operation = parts[4] if len(parts) == 5 else ""
            return self.room_action(method, parts[3], operation, query, body, profile, now)
        raise Problem(404, "Route not found.")

    def vault_route(self, method, parts, query, body):
        kind = parts[3]
        require(kind in VAULT_LIMITS, "Vault not found.", 404)
        if len(parts) == 4 and method == "GET":
            text = string(query.get("q", ""), "Search", 160, optional=True)
            offset = query_index(query.get("offset", "0"), "offset", 2**31 - 1)
            return self.storage.browse(kind, text, offset)
        if len(parts) == 4 and method == "POST":
            return self.storage.upload(kind, body)
        if len(parts) == 5 and method == "GET":
            return self.storage.download(kind, parts[4])
        raise Problem(404, "Route not found.")


def query_index(raw, label, maximum):
    require(re.fullmatch("[0-9]{1,10}", raw), f"{label} is invalid.")
    return integer(int(raw), label, 0, maximum)


class HttpHandler(BaseHTTPRequestHandler):
    server_version = "Tidelock/1"
    sys_version = ""

    def setup(self):
        self.request.settimeout(30)
        super().setup()

    def do_GET(self):
        self.respond()

    def do_POST(self):
        self.respond()

    def log_request(self, code="-", size="-"):
        pass

    def read_request(self):
        try:
            path = urlsplit(self.path)
            query = {key: values[0] for key, values in
                     parse_qs(path.query, keep_blank_values=True, max_num_fields=10).items()}
        except ValueError as error:
            raise Problem(400, "Invalid URL.") from error
        if self.command == "GET" and self.headers.get("Authorization", "").startswith("Bearer "):
            query["token"] = self.headers["Authorization"][7:]
        body = {}
        if self.command == "POST":
            length = self.headers.get("Content-Length", "")
            require(re.fullmatch("[0-9]{1,12}", length), "Content-Length is required.", 411)
            length = int(length)
            limit = FRAME_REQUEST_LIMIT if path.path.endswith("/frame") else BODY_LIMIT
            require(0 < length <= limit, "Request body has an invalid size.", 413)
            body = parse_json(self.rfile.read(length))
        return self.server.service.route(self.command, path.path, query, body)

    def respond(self):
        try:
            result = self.read_request()
            status = 200
        except Problem as error:
            result = {"Error": str(error)}
            status = error.status
        except (BrokenPipeError, ConnectionResetError, TimeoutError):
            return
        except (ValueError, RecursionError):
            result = {"Error": "Invalid request data."}
            status = 400
        except sqlite3.Error as error:
            self.log_error("Database error: %s", type(error).__name__)
            result = {"Error": "Service storage is unavailable."}
            status = 503
        payload = result if isinstance(result, bytes) else json_bytes(result)
        try:
            self.send_response(status)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.send_header("Content-Length", str(len(payload)))
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            self.wfile.write(payload)
        except (BrokenPipeError, ConnectionResetError, TimeoutError):
            return


class HttpServer(ThreadingHTTPServer):
    request_queue_size = 64

    def __init__(self, address, service):
        super().__init__(address, HttpHandler)
        self.service = service


def default_directory():
    if sys.platform == "darwin":
        return Path.home() / "Library" / "Application Support" / "Tidelock" / "service"
    return Path.home() / ".local" / "share" / "tidelock"


def main():
    parser = argparse.ArgumentParser(description="Self-hosted multiplayer and community vault for Tidelock.")
    parser.add_argument("--bind", default="127.0.0.1", help="IPv4 listening address (default 127.0.0.1)")
    parser.add_argument("--port", type=int, default=8741, help="HTTP port (default 8741)")
    parser.add_argument("--data-dir", type=Path, default=default_directory(),
                        help="Directory for rankings, sessions, and vault uploads")
    args = parser.parse_args()
    if not 0 <= args.port <= 65535:
        parser.error("port must be between 0 and 65535")
    try:
        with HttpServer((args.bind, args.port), Service(args.data_dir)) as server:
            bind, port = server.server_address
            print(f"Tidelock listening on http://{bind}:{port}", flush=True)
            print(f"Data directory: {args.data_dir.resolve()}", flush=True)
            server.serve_forever()
    except KeyboardInterrupt:
        return
    except (OSError, sqlite3.Error) as error:
        parser.exit(1, f"Tidelock could not start: {error}\n")


if __name__ == "__main__":
    main()
