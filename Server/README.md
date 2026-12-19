# SD wizard multiplayer server

This PHP CLI process runs the game. It serves multiple independent two-player rooms in memory. Use the updated Unity clients with this version of the server. The server includes Workerman 5.2.4 and workerman/coroutine 1.1.7 with their MIT licenses. PHP itself is a separate installation.

## Windows LAN

1. On the hosting PC, install PHP CLI 8.2 or later on PATH, or use XAMPP at C:\xampp. The launcher uses PHP directly. Apache, MySQL and Docker can stay off.
2. Double-click **Start LAN.cmd** on a trusted private network. It listens on all IPv4 interfaces on TCP 8787. Leave the window open. Use the private LAN address shown there for the guest. If there are multiple adapters, choose the address on the same network as the guest.
3. Open **SD wizard.exe** on both PCs and choose **LAN / Online** with the keyboard shortcut **3**. The host can use **127.0.0.1:8787**. Press Enter with the room code blank to create a room.
4. The second player enters the host's LAN address with port 8787. Press Delete to clear a field and Tab to switch fields. Enter the six-character room code and press Enter. The countdown begins automatically when the second player joins.
5. Both players use right-click to move, 1–3 to select a spell and left-click to cast. Hold the Fireball slot number and release to fire a charged shot. Hold left-click to spray at close range. Escape leaves the room. To rematch, both players press Enter after the result. Stop PHP with Ctrl+C.

If the guest cannot connect, check that the PCs can reach one another on the same private network and that the host permits PHP on TCP 8787 there. Guest Wi-Fi may isolate devices. Do not expose the unencrypted LAN port to the internet.

## Online and itch.io

Use **Start local.cmd** on Windows to listen on loopback. For a CLI host, run `php server.php start` from this folder. A Linux CLI install needs pcntl and posix. The default address is 127.0.0.1:8787. SD_BIND and SD_PORT override it. Keep one server process for each endpoint.

For an internet match, use a trusted HTTPS reverse proxy that supports WebSockets. The included Caddyfile routes only /duel. Set SD_DOMAIN to the DNS name that reaches your Caddy host, make sure HTTPS can reach Caddy, and run `caddy run --config Caddyfile` in this folder. Keep the PHP listener on loopback on the same computer. See the [Caddy HTTPS setup](https://caddyserver.com/docs/automatic-https) and [WebSocket proxy documentation](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy).

Both players enter the same address such as **wss://play.example.com**. The client adds /duel. Leave the code empty to host or enter the other player's code to join. A public hostname, DNS and TLS service are not included. A room code alone cannot locate the host PC through a router.

The itch.io ZIP contains the Unity Web player only. It requires a separate WSS server for online play. The server accepts desktop connections, loopback browser tests and HTTPS itch.io or itch.zone browser origins. For another web host, set SD_ORIGINS to the exact comma-separated browser origins before starting PHP.

## Runtime and protocol

- The server advances simulation at 60 Hz and distributes snapshots at 30 Hz. It owns movement, pathfinding, collision checks, spell rolls, charge time, damage, cooldowns, portals and scores.
- Text commands are `create`, `join CODE`, `c MASK SLOT AX AY MX MY` and `again`. The older `i MASK` input is accepted for keyboard clients. The new client needs the expanded snapshot.
- Mask bits 0–3 are movement, bits 4–6 are auto-aim shortcuts, bit 7 holds the left button and bits 8–9 encode the held charge slot (0–3). Slot is 1–3 or zero for unchanged. Aim and move use the 768 × 432 arena coordinates. A zero move pair means no new path. Inputs expire after 550 ms without an update.
- An empty waiting room is removed on disconnect. A waiting host times out after ten minutes. Losing a player ends a live room. No persistent account, reconnect, matchmaking or saved state is provided.
