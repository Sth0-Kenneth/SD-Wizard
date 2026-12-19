# SD wizard

A top-down pixel-art duel for two players on one keyboard. Choose **VS CPU** to practice alone. The first wizard to win two rounds wins. Each round lasts 60 seconds. Knock out your rival or lead on health when time runs out. A tie awards no point.

![SD wizard combat](Preview.png)

## Play on Windows

Open **Build/Unity/SD wizard.exe** in the original workspace. Keep the Unity player together with its data folder and libraries. To move the game to another PC, extract the complete Windows ZIP before launching. The Git repository excludes generated builds.

Choose a mode with the up and down arrows, then press Enter. Press 1 for a local duel or 2 for CPU practice. Multiplayer is local only.

| Action | Azure • P1 | Ember • P2 |
| --- | --- | --- |
| Move | W A S D | Arrow keys |
| Bolt | F | J or Numpad 1 |
| Strike | G | K or Numpad 2 |
| Ward | H | L or Numpad 3 |

All spells aim automatically. Hold a key to repeat a spell as its cooldown expires. Try the numpad bindings if your keyboard misses simultaneous presses.

- **Bolt** deals 14 damage. It flies straight at the opponent's position at cast time. Dodge sideways or take cover behind a pillar.
- **Strike** marks the ground under the opponent. After 0.58 seconds it deals 32 damage inside the ring, even behind cover.
- **Ward** blocks all damage for 0.87 seconds and recovers in 4.4 seconds.

Press Esc for the pause screen and controls. Enter resumes or starts a rematch. M returns to the title from pause or results. F11 toggles fullscreen. Esc quits at the title.

## Unity

Use Unity 6000.7.0f1 with Windows build support and an active Editor license. Open this repository as a project, open **Assets/Arena.unity** and press Play. The camera and 768 × 432 point-filtered surface are created at runtime. The keyboard code supports both Unity input backends.

Select **SD wizard → Build Windows demo** in Unity or close the Editor and run the following from the repository root in PowerShell.

```powershell
.\Tools\BuildUnity.ps1
```

The Unity player goes into **Build/Unity/**. Keep the executable with its data directory and DLLs. The batch log goes to **Logs/Windows.log**.

## Optional .NET demo and tests

**Build/SD wizard.exe** is a separate Windows test build. It embeds the artwork and shares the Unity game's C# simulation and pixel renderer.

On 64-bit Windows with .NET Framework 4.x, run the following in PowerShell.

```powershell
.\Tools\Desktop.ps1 -Check
```

The checks compile the desktop host, drive both players, verify damage, cooldown behavior, cover, dodging, wards, draws, pause, victory, rematch and CPU play, and write screen captures under **Logs/**.

## Project files

- **Assets/Scripts/Duel.cs** holds the 60 Hz match rules, collisions and CPU controls.
- **Assets/Scripts/ArenaView.cs** and **Canvas.cs** draw the same game in both hosts.
- **Assets/Scripts/SunspireGame.cs** handles the Unity camera, input, texture and display.
- **Assets/Editor/BuildDemo.cs** configures pixel imports and the Unity build.
- **Tools/Desktop.cs** hosts the independent Windows demo. **Tools/Rules.cs** contains gameplay checks.

## Artwork

The game uses static frames from the local SD Wizard blue and red variants and Starfall pixel spells. The courtyard combines tiles, plants, props and masonry from Pixel Art Top Down – Basic v1.2.3 with a new compass, banners and color palette. No animation clips or sprite sequences are played. Projectile travel, warning rings and damage text are gameplay effects.

All required game images are in **Assets/Resources**. The optional **Tools/Art.py** rebuilds them with Python and Pillow using the original sibling folders **Wizard/Pixel-Art** and **Pixel Art Top Down - Basic v1.2.3**, plus the Windows Georgia Bold font. The original packs stay outside this repository.
