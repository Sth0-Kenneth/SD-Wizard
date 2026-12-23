# SD wizard

**Updated desktop build** — Run **Build/SD wizard.exe** or extract **Build/SD-Wizard-Emberwing-Desktop.zip** for the mouse menus, movement and spell remapping, Japanese text and collision fixes.

**Campaign V2** — [Campaign and LAN setup](OUTER-GATE.md). Run `Build/SD wizard.exe` and choose **Campaign**. For two PCs, extract `Build/SD-Wizard-Emberwing-Desktop.zip` on both machines.

A top-down pixel-art duel for two players. Win two rounds to take the match. Knock out your rival or lead on health after 60 seconds. A tie awards no point.

![Fire spray in a network match](Preview.png)

## Play

Open **Build/SD wizard.exe** in the project workspace or **SD wizard.exe** in the extracted Windows ZIP. Keep the data folder and libraries together. Hover and click a mode, use the arrows and Enter, or press a menu shortcut.

| Menu | Mode | Players |
| --- | --- | --- |
| 1 | VS CPU | Practice alone |
| 2 | LAN / Online | Two devices connected to the same PHP server |
| 3 | Campaign | The Outer Gate and Ignis, solo or over LAN |

Click Language on the title screen, in Settings or in the Esc menu to switch between English and Japanese. The large key on each spell selects or charges it. The small key casts with auto-aim. In multiplayer duels only your own status panel is visible.

## Controls

| Action | Controls |
| --- | --- |
| Move | Right-click a destination, use WASD or use the arrow keys |
| Select | 1, 2, 3 |
| Aim and cast | Aim with the pointer and left-click to cast |
| Charge Fireball | Hold its number key and release to fire |
| Spray | Hold the left button |

F, G and H are optional auto-aim shortcuts. The gold frame marks your selected spell. Esc opens Resume, movement bindings and Exit to Main Menu. Click any movement, spell slot or auto-aim binding and press a letter or digit (except M). Duplicate bindings swap. Arrow keys stay available. Online matches continue while the menu is open. F11 toggles fullscreen on Windows.

## Sound effects

Click the SFX label in Settings or the Esc menu to mute. Click the bar or use Left and Right to set the volume. Enter toggles mute. The default is 70%.

The game includes a prepared sound bank. To rebuild it from the original packs, install numpy and miniaudio and run `python Tools/MakeSfx.py` with both pack folders beside the project. Spell samples come from 8 RPG Battle Magic SFX Free Samples. Ignis uses Monsters SFX Vol.1 by Riria/Ririsaurus.

## Spells and portals

Burn and bleed can run together. Repeated hits refresh the same effect without stacking it. Ward blocks new effects and damage ticks while active.

Each wizard starts with three distinct random spells from the pool below. The hand carries over between rounds. A new match deals new hands. Click the HUD slot you want to replace or press its key, then walk into a purple portal. The portal disappears and gives you a different spell you did not already have. A maximum of three portals can be active. The first appears after 3–6 seconds. Further spawns are 4.5–8 seconds apart while space is available.

| Spell | How it works |
| --- | --- |
| Fireball | Left-click for an immediate 14 damage shot. Tap its number to select, or hold the number for at least 0.2 seconds and release toward the cursor. Full charge takes 1.2 seconds and deals 42 damage. Only goblins are knocked back, with more force at higher charge. |
| Flame | Hold left-click to spray up to 110 pixels. Each hit deals 4 damage and applies burn for 1 damage every half second for three ticks. |
| Frost | Hold left-click to spray ice up to 124 pixels. Each hit deals 3 damage and slows movement for one second. |
| Shard | Click for a fast projectile that deals 11 damage and causes bleeding for 2 damage every half second for three ticks. |
| Strike | Click to mark the cursor position. A lightning strike deals 32 damage inside the ring after 0.58 seconds. |
| Ward | Click for 0.87 seconds of protection. |

Opposing projectiles cancel on contact. A detonating strike clears opposing shots inside its ring. Simultaneous overlapping strikes cancel each other. Pillars block projectiles. The wizards and spells use frame-by-frame pixel animation.

## Host a match

For accounts and shared sessions, run **Server/Start Pixel Relay.cmd** with Docker Desktop. Get a one-time player pass at [the local account page](http://127.0.0.1:8080/wizard.html) and enter it in the third lobby field. Each connection needs a fresh pass. Only share the room code.

For private LAN guests without accounts, run **Server/Start LAN.cmd** on the host PC. Leave Player Pass blank. Open LAN / Online on both PCs. The host presses Enter with an empty room code. The guest types the host's private LAN address from the PHP window, presses Tab, enters the six-character code and presses Enter. Delete clears a field. Both players can use a mouse.

For internet play use the **Pixel Relay wizard profile** with the included Caddy configuration. Both players enter the same WSS address. The [server guide](Server/README.md) includes setup, connection details and the protocol.

## Build and package

Use Unity 6000.7.0f1 with Windows and Web build support. Open **Assets/Arena.unity** and press Play to run in the Editor. Close the Editor before running these from the project root in PowerShell.

```powershell
.\Tools\BuildUnity.ps1
.\Tools\BuildUnity.ps1 -Web
.\Tools\InstallRuntime.ps1
python Tools/Package.py
```

- **Build/SD wizard-Windows.zip** contains the Unity desktop client and PHP server source. The Windows PHP CLI is bundled.
- **Build/SD wizard-PHP.zip** contains the PHP server, its dependencies and the matching php-multiplayer project without credentials.
- **Build/SD wizard-itch.zip** is the browser upload. Choose HTML game on itch.io, enable browser play and use a 960 × 540 embed. The client needs an external WSS server for online play. See [itch.io's HTML5 instructions](https://itch.io/docs/creators/html5).

## Tests

- `.\Tools\Desktop.ps1 -Check` runs the offline C# simulation and rendering checks through the auxiliary Windows .NET host.
- `php Tools/test-arena.php` checks server rules without starting a listener.
- `node Tools/run-tests.mjs` uses Node 22+ and PHP to run an isolated two-client match on loopback.
- `node Tools/run-tests.mjs --web` additionally requires Chrome, playwright-core and the built Web player. It drives the browser through movement, slot selection, casting and portal pickup.

- `node Tools/test-relay.mjs` exercises the disposable MySQL test stack on ports 18680 and 18687. Add `--tls` for a localhost reverse proxy on port 19443.

## Project files

- **Assets/Scripts/Duel.cs** and **Spells.cs** hold the 60 Hz match rules, collisions and CPU controls.
- **Assets/Scripts/ArenaView.cs** and **Canvas.cs** draw the same game in both hosts.
- **Assets/Scripts/SunspireGame.cs** handles the Unity camera, input, texture and display.
- **Assets/Editor/BuildDemo.cs** configures pixel imports and the Unity build.
- **Tools/Desktop.cs** hosts the independent Windows demo. **Tools/Rules.cs** contains gameplay checks.

## Artwork

The game plays eight-direction idle, run, cast, hurt and defeat sequences from the local SD Wizard blue and red variants and Starfall pixel spells. The courtyard combines tiles, plants, props and masonry from Pixel Art Top Down – Basic v1.2.3 with a new compass, banners and color palette. Projectile travel, warning rings and damage text are gameplay effects.

All required game images are in **Assets/Resources**. The optional **Tools/Art.py** rebuilds them with Python and Pillow using the original sibling folders **Wizard/Pixel-Art** and **Pixel Art Top Down - Basic v1.2.3**, plus the Windows Georgia Bold font. The original packs stay outside this repository.
