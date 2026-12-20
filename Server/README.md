# SD Wizard multiplayer

## Local accounts and sessions

Extract the whole package so **Server** and **php-multiplayer** stay together. Start Docker Desktop in Linux container mode. Double-click **Server/Start Pixel Relay.cmd**. The first build needs internet access. In the development workspace the launcher uses the existing sibling php-multiplayer project and its database. Keep its .env private. If absent, the launcher creates random local passwords.

1. Open [Pixel Relay](http://127.0.0.1:8080/wizard.html) on this PC. Register, sign in with your existing arcade account or choose a guest session.
2. Click **Get a one-time player pass**. This gives you 12 characters valid for 90 seconds. Keep the pass private. It is spent on connection even if the room is full.
3. Open the updated Unity client and choose **LAN / Online**. For this local setup use **127.0.0.1:8787**. Press Tab once for the room code, then again for Player Pass. Leave the room code empty to host. Enter your pass and press Enter.
4. Share the six-character room code with your guest. Each player needs a different account or guest session and their own player pass. For two local users use separate browser profiles. Sign out in Pixel Relay to revoke outstanding passes and disconnect live matches on the next check, normally within two seconds.

Session cookies last seven days. A game connection lasts up to one hour. Each account can hold one active wizard seat. The server keeps match state in memory. Restarting the server ends existing rooms.

## LAN without accounts

**Start LAN.cmd** starts the packaged PHP 8.4.29 CLI on TCP 8787. Use only on a trusted private network. Each player chooses LAN / Online and leaves Player Pass blank. On the host enter 127.0.0.1:8787. The guest uses the host's private network IP and room code. Local guests have temporary socket identities. LAN traffic is unencrypted. **Start local.cmd** limits guest play to this computer. Stop either server with Ctrl+C. Use only one launcher on a port at a time.

## Internet play

Use the Docker wizard profile. Place Caddy on the same host. Only Caddy should be reachable from the internet. Keep Docker's API and wizard ports bound to host loopback. Use a DNS name with HTTPS and WebSocket support.

- In the php-multiplayer .env, set SD_PUBLIC_ORIGIN to the exact origin, for example `https://play.example.com`. Set SD_PROXY_KEY to a random 64-character hex secret, for example the output of `openssl rand -hex 32`. Use the same secret in the Caddy process environment and keep it out of the client and repository.
- Set SD_ORIGINS to the exact HTTPS origins of your approved browser builds, separated by commas. For itch.io use the actual iframe origin. All pages on a shared origin have the same browser identity. Every player still needs a pass.
- Run `docker compose --profile wizard build api` and `docker compose --profile wizard up -d --wait` in php-multiplayer. Use SD_SERVER_DIR to specify the absolute Server directory for a different layout. The Windows launcher sets this automatically.
- Set SD_DOMAIN in Caddy's environment to the bare DNS name, for example `play.example.com`. Start Caddy with `caddy run --config Caddyfile` in Server. If using custom WEB_PORT or SD_HOST_PORT, set them in both processes.
- Players sign in at `https://play.example.com/wizard.html` and use `wss://play.example.com` in Unity. The game appends /duel. The itch.io ZIP contains the browser client only.

Use `docker compose --profile wizard stop wizard` to stop the game worker. The other arcade services can remain running.

## Controls against abuse

The worker allows 96 connections, eight per IP, and 32 rooms. It limits handshakes, authentication attempts, room creation and joins per IP. Room attempts also have per-identity limits. It rejects unapproved browser origins. Native clients can omit Origin and still have to authenticate in relay mode. The reverse proxy supplies the verified source address using a shared secret. Logs omit passes, cookies and room codes. Rate counters are in memory and reset with the process. Add upstream traffic protection before large public events.

The Windows package includes Workerman 5.2.4 and workerman/coroutine 1.1.7 under MIT licenses. Run Tools/InstallRuntime.ps1 to restore the checksum-verified Windows PHP files from source.

## Runtime and protocol

- The server advances simulation at 60 Hz and distributes snapshots at 30 Hz. It owns movement, pathfinding, collision checks, spell rolls, charge time, damage, cooldowns, portals and scores.
- First send `guest` for private play or `auth PASS` for relay mode. Wait for `authenticated`. Room commands are `create`, `join CODE`, `c MASK SLOT AX AY MX MY` and `again`. The older `i MASK` input is accepted for keyboard clients. The new client needs the expanded snapshot.
- Mask bits 0–3 are movement, bits 4–6 are auto-aim shortcuts, bit 7 holds the left button and bits 8–9 encode the held charge slot (0–3). Slot is 1–3 or zero for unchanged. Aim and move use the 768 × 432 arena coordinates. A zero move pair means no new path. Inputs expire after 550 ms without an update.
- An empty waiting room is removed on disconnect. A waiting host times out after ten minutes. Losing a player ends a live room. Match reconnection and persistent match state are unavailable.
