# Tidelock service protocol

Base URL defaults to `http://127.0.0.1:8741`. Requests and responses are UTF-8 JSON and field names are case-sensitive. Errors have a non-2xx status and `{"Error":"human-readable detail"}`. All routes below start with `/v1`.

## Sessions and rooms

| Method and path | Request | Response |
| --- | --- | --- |
| GET /health | | `{Ok:true}` |
| POST /session | `{Name,Token?}` | `{Name,Token,Rating}` |
| GET /rooms | | `{Rooms:[RoomSummary]}` |
| POST /rooms | `{Token,Name,Setup}` | RoomStatus |
| POST /rooms/join | `{Token,Room,Observe}` | RoomStatus |
| POST /queue | `{Token,Mode}` | `{Waiting,Queued,Need,Status?}` |
| POST /queue/leave | `{Token}` | `{Ok:true}` |
| GET /rooms/{Room}?token={Token} | | RoomStatus |
| POST /rooms/{Room}/start | `{Token}` | RoomStatus |
| POST /rooms/{Room}/leave | `{Token}` | `{Ok:true}` |
| POST /rooms/{Room}/frame | `{Token,Tick,Commands}` | `{Ok:true}` |
| GET /rooms/{Room}/frames?token={Token}&from={Tick}&observe={true} | | `{Frames:[Frame],Next,State}` |
| POST /rooms/{Room}/result | `{Token,Winner}` | RoomStatus |
| GET /rankings | | `{Players:[{Name,Rating,Matches}]}` |

Optional session Token resumes the provided name after reconnect. Store it as a bearer credential. Callsigns are unique across the server and case-insensitive. A registered callsign requires its original token. A match binds its Setup and seats at start. URL-encode query values. Tokens and room IDs are opaque ASCII.

`RoomSummary = {Room,Name,State,Mode,Players,Capacity,Observers}`. State is `"lobby"`, `"running"`, or `"finished"`. Mode is `"custom"`, `"duel"`, or `"team"`.

`RoomStatus` includes all RoomSummary fields and `{Local,Host,Active,Setup,Members,Next,Winner,Rating}`. Local is the caller's zero-based Setup seat or -1 for an observer. Host indicates that the caller can start the match. Active indicates that the caller holds a seat that can send frames. Members is `[{Name,Seat,Rating}]`. Next is the first unsealed tick. Winner is a team number, -2 for draw or -1 until decided. Setup is the nested Unity Setup object, including Seats. Custom lobbies assign seats in the order of `Setup.Seats` where `AI=false`. Set intended human seats before POST /rooms. The host occupies the first human seat and may start with one active human. Unfilled seats become AI at start. Anyone can observe without filling a seat.

Custom rooms carry up to 16 seats. The match setup preserves faction restrictions in `BannedFactions` and individual unit restrictions in `Banned`. Both are arrays of strings with an empty default. Ranked matches supply both lists from the standard ranked setup. Campaign hosts send the configured mission and seats. Custom mission hosts send the scenario and optional authored map and simulation bundle with the setup.

Call POST /queue repeatedly to join or poll the queue. Mode is `"duel"` (2 players) or `"team"` (4 players in 2v2). Matched callers receive `Waiting=false` and Status for their automatically started room. Until then Waiting is true, Queued is the number of nearby waiting players, and Need is the match size. Ranked matches use standard setups without mods. Matchmaking starts with a 150-point Elo band and widens it over time. The relay balances 2v2 teams by rating. Ranked results update ratings when both teams report the same result, or when every remaining player reports a win for their team and the relay has sealed a resignation for every opposing seat. If the reports disagree, the room finishes with Winner -1 and ratings stay at their previous values.

POST /queue/leave releases an assigned seat if pairing occurred before cancellation and the caller has yet to send commands. The other players receive a synchronized resignation. A player already sending frames leaves through POST /rooms/{Room}/leave.

### Lockstep

Each human client submits one packet for its next simulation tick, even when Commands is empty. Commands and returned Frames use the exact Unity fields. The service assigns Command.Player from the authenticated seat, freezes the first packet for each seat/tick, and seals a frame once all active humans who still owe a packet have submitted. In ranked matches, seats that have reported a result can stop submitting packets while the relay waits for other players. The relay concatenates packets sorted by simulation seat and preserves command order within each packet. Clients may retry the same packet and may submit up to 8 ticks ahead of Next. A frame response includes up to 64 sealed frames at or after `from`, including earlier frames for observers who join in progress. `Next` always means the first globally unsealed tick. Clients apply each contiguous frame once, starting at Tick 0. Hash is 0 because the service does not simulate the match.

Commands may contain up to `Setup.Cap + 256` unit IDs. Send the whole selection as one command so every unit keeps its position in the formation. The normalized command array is limited to 128 KiB for a batch or 576 KiB for a packet with a single command. The full request body is limited to 640 KiB.

A player who leaves or sends no new packet for 30 seconds receives a synchronized Resign command. Remaining humans can keep advancing the match. Observers and departed players can poll sealed frames. Lobby, queue, and observer membership expires after 60 seconds without a request. Observers can pass the optional `observe=true` parameter to renew expired membership in the same request, starting at their next unread `from` tick. Completed matches retain frames for 24 hours while the server is running. Send the engine's winning team in Winner or -2 for a draw.

## Community vault

The endpoints below are public to clients on the host. Kind is `"mods"` or `"replays"`.

| Method and path | Request | Response |
| --- | --- | --- |
| GET /vault/{kind}?q={text}&offset={number} | | `{Items:[Item],Total,Next}` |
| POST /vault/{kind} | `{Name,Author,Description,Version,FileName,Data}` | Item |
| GET /vault/{kind}/{Id} | | Item plus `{Data}` |

`Item = {Id,Name,Author,Description,Version,FileName,Size,Created}`. Size is decoded byte count. Created is a Unix timestamp in seconds. Data is standard base64 with padding, without whitespace. Send the original `.json` bytes for a mod and gzipped `.tide` bytes for a replay. Search matches Name, Author, Description, or Version case-insensitively. For replay uploads with an empty Version field, the service uses the recording's format version. The server accepts mods up to 4 MiB and replays up to 16 MiB compressed or 64 MB expanded. Lists return up to 40 newest matching items. Next is the next offset or -1 when the list ends. Id is the lowercase SHA-256 digest of the file. Uploading identical bytes again returns the original Item.
