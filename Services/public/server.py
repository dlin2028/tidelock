"""Single-process entry point for the shared Tidelock lobby and frame relay."""
import logging
import sqlite3
import threading
import time
import zlib
from http import HTTPStatus
from pathlib import Path
from urllib.parse import parse_qs

from tidelock_service import (FRAME_REQUEST_LIMIT, MIB, Problem, Service, json_bytes,
                              parse_json, require)


VERSION = "73"  # Must match Tape.CurrentVersion in the distributed players.
ROOMS = 8
HISTORY_BYTES = 24 * MIB


class History:
    """Retain old inputs in compressed blocks for late observers. Live reads use the tail."""
    def __init__(self):
        self.blocks = []
        self.tail = []
        self.size = 0

    def __len__(self):
        return len(self.blocks) * 64 + len(self.tail)

    def append(self, frame):
        if len(self.tail) == 64:
            block = zlib.compress(b"\n".join(self.tail), 1)
            self.blocks.append(block)
            self.size += len(block) - sum(map(len, self.tail))
            self.tail.clear()
        self.tail.append(frame)
        self.size += len(frame)

    def __getitem__(self, page):
        first, stop, _ = page.indices(len(self))
        frames = []
        while first < stop:
            index, offset = divmod(first, 64)
            block = (self.tail if index == len(self.blocks)
                     else zlib.decompress(self.blocks[index]).split(b"\n"))
            frames.extend(block[offset:offset + stop - first])
            first += len(block) - offset
        return frames


class PublicService(Service):
    def make_room(self, name, mode, setup, host):
        if len(self.rooms) >= ROOMS:
            finished = [room for room in self.rooms.values() if room.state == "finished"]
            require(finished, "All public rooms are in use. Try again later.", 503)
            del self.rooms[min(finished, key=lambda room: room.finished).key]
        room = super().make_room(name, mode, setup, host)
        room.frames = History()
        return room

    def update_room(self, room, now):
        super().update_room(room, now)
        if room.state == "running" and room.frames.size >= HISTORY_BYTES:
            room.state = "finished"
            room.finished = now
            room.pending.clear()


class PublicRelay:
    def __init__(self, directory):
        self.service = PublicService(directory)
        self.lock = threading.Lock()
        self.window = -1
        self.sessions = {}

    def register_attempt(self, env):
        # This container only accepts traffic from a local proxy. Do not trust
        # visitor-supplied forwarding headers for account creation limits.
        address = env["REMOTE_ADDR"]
        with self.lock:
            minute = int(time.monotonic() // 60)
            if minute != self.window:
                self.sessions.clear()
                self.window = minute
            count = self.sessions.get(address, 0)
            require(count < 40 and (count or len(self.sessions) < 1024),
                    "Too many sign-ins. Please wait a minute.", 429)
            self.sessions[address] = count + 1

    def dispatch(self, env):
        method, path = env["REQUEST_METHOD"], env["PATH_INFO"]
        if method == "GET" and path == "/v1/health":
            return {"Ok": True, "Version": VERSION}
        require(method in ("GET", "POST"), "Unsupported method.", 405)
        require(env.get("HTTP_X_TIDELOCK_VERSION") == VERSION,
                f"Update Tidelock to the matching multiplayer build (v{VERSION}).", 409)
        if path.startswith("/v1/vault/"):
            require(method == "GET", "Community uploads are disabled on this relay.", 403)
        try:
            query = {k: v[0] for k, v in parse_qs(env["QUERY_STRING"], max_num_fields=10).items()}
        except ValueError as error:
            raise Problem(400, "Invalid query.") from error
        require("token" not in query, "Send the session in the Authorization header.", 400)
        if method == "GET" and env.get("HTTP_AUTHORIZATION", "").startswith("Bearer "):
            query["token"] = env["HTTP_AUTHORIZATION"][7:]
        body = {}
        if method == "POST":
            limit = MIB if path == "/v1/rooms" else FRAME_REQUEST_LIMIT if path.endswith("/frame") else 4096
            size = int(env.get("CONTENT_LENGTH") or 0)
            require(0 < size <= limit, "Request size exceeds the public relay limit.", 413)
            if path == "/v1/session":
                self.register_attempt(env)
            body = parse_json(env["wsgi.input"].read(size))
        return self.service.route(method, path, query, body)

    def __call__(self, env, start_response):
        try:
            result = self.dispatch(env)
            status = 200
        except Problem as error:
            result, status = {"Error": str(error)}, error.status
        except (ValueError, RecursionError):
            result, status = {"Error": "Invalid request data."}, 400
        except sqlite3.Error:
            result, status = {"Error": "Relay storage is unavailable."}, 503
        payload = result if isinstance(result, bytes) else json_bytes(result)
        start_response(f"{status} {HTTPStatus(status).phrase}", [
            ("Content-Type", "application/json; charset=utf-8"), ("Content-Length", str(len(payload))),
            ("Cache-Control", "no-store"), ("X-Content-Type-Options", "nosniff")])
        return [payload]


if __name__ == "__main__":
    from waitress import serve

    logging.getLogger("waitress.queue").setLevel(logging.ERROR)
    serve(PublicRelay(Path("/data")), host="0.0.0.0", port=8741,
          connection_limit=256, channel_timeout=30, max_request_body_size=MIB, max_request_header_size=16384)
