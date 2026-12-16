# Host a Tidelock service

Use Python 3.9 or later. The service uses the Python standard library.

## Play on one computer

Open **Multiplayer** in Tidelock and select **Start local relay**. The relay listens at `http://127.0.0.1:8741`.

To start it in a terminal instead, run this command from the folder containing `Services`.

```sh
python3 Services/tidelock_service.py
```

Use a different callsign for each player. Custom rooms can start with one human and AI opponents. Ranked queues need two players for a duel or four players for a 2v2 match.

## Play over a LAN or private VPN

1. On the computer hosting the relay, run the following command.

   ```sh
   python3 Services/tidelock_service.py --bind 0.0.0.0 --port 8741
   ```

2. Find the host's private IPv4 address in its network settings. If the host firewall prompts you, allow Python to accept connections on that network.
3. On each copy of Tidelock, open **Multiplayer** and set **Server Address** to the host's address and port. For example, enter `http://192.168.1.25:8741`.
4. Enter a unique callsign. To play custom multiplayer, the host configures the match in **Match Setup** and selects **Host with Match Setup**. Other players join using the room list or room code. The host selects **Launch operation** when ready.
5. For ranked play, select **Duel 1v1** or **Team 2v2**. The relay starts the match once it finds enough players. Select **Observe** on a room to watch from the opening frame.

The relay uses plain HTTP. Use a trusted network or connect the players through a private VPN. Keep the same server, callsign, and client profile to retain your rating.

## Share a mod or replay

Open **Community**, then select **Mod vault** or **Replay vault**. Search by title, author, description, or version. Choose a local file to publish. The server accepts JSON mod packs up to 4 MiB and gzipped `.tide` replays up to 16 MiB.

Downloaded mods appear in **Installed mods**. Replays appear in **Match history**. Clients must have compatible Tidelock versions to play the same frame stream.

## Store data and verify the host

For a standalone relay on macOS, the default data directory is `~/Library/Application Support/Tidelock/service`. On other systems it is `~/.local/share/tidelock`. The game's **Start local relay** button uses its own application-data directory. Pass `--data-dir /path/to/tidelock-service-data` to choose the standalone directory. Use one relay process per data directory.

Sessions, ratings, and the community vault use `tidelock.sqlite3`. Stop the server before copying its data directory for backup. Rooms and their live frame streams are held in memory. Finished rooms remain available for up to 24 hours while the process stays running. Download or save replays for longer retention.

Check the service in a browser at `http://127.0.0.1:8741/v1/health`. It should display `{"Ok":true}`. Run the automated HTTP tests from the project root.

```sh
python3 -m unittest discover -s Services -v
```

See [the protocol reference](protocol.md) for API details.
