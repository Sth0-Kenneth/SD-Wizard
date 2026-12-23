# SD Wizard multiplayer hosting specification

## Scope

Two people must be able to play a Unity arena match while one player's PC runs the PHP server. A dedicated PC or VPS can run the same server without running Unity. The player who creates the room occupies the first seat. The PHP worker owns both players' movement, spell collisions, damage and scores.

| Hosting mode | What the operator runs | What players enter in **LAN / Online** |
|---|---|---|
| Trusted LAN | Windows PC running [Start LAN.cmd](Server/Start%20LAN.cmd) | Host uses `127.0.0.1:8787`. The second Windows client uses the host's private IP and port. Both leave Player Pass empty. |
| Local account testing | Docker Desktop in Linux container mode and [Start Pixel Relay.cmd](Server/Start%20Pixel%20Relay.cmd) | Both clients use `127.0.0.1:8787` on the same PC. Each uses a separate Pixel Relay session and player pass. |
| Internet | Docker Compose with the wizard profile and Caddy on the same host | Windows and itch.io clients use the public address, such as `wss://play.example.com`, and a personal player pass. |

In every mode, the first player leaves Room Code empty and presses Enter to create a room. The second enters the six-character code and presses Enter to join. On LAN, the operator allows TCP 8787 on the private network and keeps the launcher running for the match.

## Internet deployment

1. **Publish the client.** Upload `Build/SD wizard-itch.zip` as an HTML game on itch.io. Record the HTTPS origin of the embedded game's iframe, including a port if present. The PHP backend runs separately and must stay online while players use the build.
2. **Prepare the host.** Install Docker with Compose and Caddy. Extract `Build/SD wizard-PHP.zip` with the `Server` and `php-multiplayer` directories together. Point a DNS name at the host. For a home PC, the network must accept inbound connections and route public TCP 80 and 443 to Caddy.
3. **Configure Pixel Relay.** In `php-multiplayer`, use the existing private `.env`, or initialize one from `.env.example` and supply unique database passwords. Set the deployment values below. Keep database credentials and the proxy key on the server.
4. **Start the backend.** From `php-multiplayer`, run `docker compose --profile wizard build api`, then `docker compose --profile wizard up -d --wait`. The Windows Pixel Relay launcher performs both steps and sets the worker directory automatically.
5. **Start the public endpoint.** Set the Caddy process variables below, then run `caddy run --config Caddyfile` from `Server`. Keep Caddy running. It terminates TLS, routes the player portal and account API to the web service, and forwards WebSocket connections at `/duel` to the wizard worker. Unity appends that path to the address players enter.

| Setting | Used by | Required value or default |
|---|---|---|
| `SD_DOMAIN` | Caddy | Bare public DNS name, e.g. `play.example.com` |
| `SD_PUBLIC_ORIGIN` | Pixel Relay | Public portal origin, e.g. `https://play.example.com` |
| `SD_ORIGINS` | Wizard worker | Exact approved browser origins, comma-separated. Include the itch.io iframe origin. |
| `SD_PROXY_KEY` | Caddy and Pixel Relay | Same private 64-character hex secret in both environments. Generate it once with `openssl rand -hex 32`. |
| `SD_SERVER_DIR` | Compose | Absolute path to the extracted `Server` directory when using the standalone package manually |
| `WEB_PORT`, `SD_HOST_PORT` | Compose and Caddy | Host-loopback ports for the web service and worker. Defaults are 8080 and 8787. Match any overrides in both environments. |

Only Caddy accepts public connections for the game. The Docker host binds the web service and worker to loopback. MySQL stays on the internal Docker network.

## Player identity and room lifetime

- **Sign-in.** Each online player opens `https://<SD_DOMAIN>/wizard.html`, signs in or chooses a guest session, and requests a one-time player pass. For local account testing, use `http://127.0.0.1:8080/wizard.html` and separate browser profiles for the two players.
- **Admission.** Each player enters their own 12-character pass in Unity. A pass expires after 90 seconds and is consumed on authentication, even if joining the room subsequently fails. Get a fresh pass before retrying. Share only the room code.
- **Session limits.** The account session lasts seven days. Each account can occupy one active wizard seat. A game connection lasts up to one hour. Signing out invalidates outstanding passes and disconnects that session's active player on the next session check, normally within two seconds.
- **Room lifetime.** A host can wait ten minutes for an opponent. A disconnect ends an active match. Restarting the worker clears rooms and match state. Accounts are stored in the MySQL volume.
- **Shutdown.** Use Ctrl+C for the LAN launcher. To stop only the authenticated game worker, run `docker compose --profile wizard stop wizard` from `php-multiplayer`.

## Deployment acceptance criteria

| Check | Expected result |
|---|---|
| Create a LAN room and join from a second PC on the same private network | Both players enter without passes and see the same spell hits and scores. |
| Sign in with two independent sessions and join one room through the published itch.io build | Both clients connect over WSS with separate passes and can play a match. |
| Try to connect again with a consumed pass or a pass older than 90 seconds | Authentication fails. A newly issued pass permits a fresh attempt. |
| Sign out of the portal during a match | The corresponding client disconnects after the session check and the match ends. |
| Inspect the public deployment configuration | Caddy handles inbound web traffic, Docker publishes the two backend ports only on loopback, and the database has no published port. |

The [server guide](Server/README.md) documents the worker limits and wire protocol. These criteria apply to each deployment, including the final domain and itch.io build.
