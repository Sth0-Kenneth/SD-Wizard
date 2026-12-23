# SD Wizard · Campaign V2 with Emberwing

This ZIP contains the Unity project and the PHP server for solo and LAN campaign play. Extract the whole project before opening it. The separate Windows download contains the playable build.

## Where to read the code

| File or folder | What it controls |
| --- | --- |
| `Assets/Scripts/SunspireGame.cs` | Unity entry point, input, update loop and display |
| `Assets/Scripts/OuterGate.cs` | Campaign stages, waves, exits, enemies and co-op revives |
| `Assets/Scripts/Ignis.cs` | Dragon movement, attack timing and phase changes |
| `Assets/Scripts/DragonView.cs` | Emberwing animation, breath effects and attack warnings |
| `Assets/Scripts/GateView.cs` | Campaign maps, characters and on-screen information |
| `Assets/Scripts/Duel.cs` and `Spells.cs` | Shared combat, movement and spells |
| `Assets/Scripts/ArenaView.cs` and `Canvas.cs` | Menus, drawing, sprite loading and slicing |
| `Assets/Network/NetworkMatch.cs` and `DuelSocket.cs` | Multiplayer client, input synchronization and transport |
| `Assets/Plugins/WebGL/SDNetwork.jslib` | Browser network bridge |
| `Server/server.php`, `Access.php`, `Arena.php` and `Navigation.php` | PHP server, rooms, access checks and duel simulation |
| `Assets/Editor/BuildDemo.cs` and `GateCheck.cs` | Unity imports, builds and two-client campaign test |
| `Tools/` | Desktop test harness, build scripts and packaging tools |

Keep the scene, resources, Unity metadata, Packages and ProjectSettings together with the code. `Server/vendor/` contains third-party Workerman and coroutine dependencies with their licenses.

## How to run the project

1. Open the extracted folder in Unity Hub with Unity **6000.7.0f1**. Allow time for the first package restore and asset import.
2. Open `Assets/Arena.unity`, press Play and choose Campaign with **3**. Clear the Outer Gate and collect the shard to reach the Shattered Sanctum. See `OUTER-GATE.md` for controls.
3. For LAN, copy `Server/runtime` from the extracted Windows game into this project's `Server` folder, or run `./Tools/InstallRuntime.ps1` on Windows to download the pinned PHP runtime. Launch `Server/Start LAN.cmd` on the host. Solo play needs no server.

## Build and check on Windows x64

Install Windows build support. Use **SD wizard → Build Windows demo** in Unity, or close the editor and run `./Tools/BuildUnity.ps1` from the project root in PowerShell. The result is `Build/Multiplayer/SD wizard.exe`.

- Run `./Tools/Desktop.ps1 -Check` for combat and rendering checks with the .NET Framework desktop harness.
- With PHP restored and Unity closed, run `./Tools/CheckGate.ps1` for the two-client loopback test.
- After the Windows build and PHP setup, run `python Tools/PackageGate.py --unity` for the portable ZIP. The optional installer requires Inno Setup 6. Pass its ISCC.exe path to `./Tools/BuildInstaller.ps1 -Compiler`, then run `python Tools/BundleCampaign.py`.

## Dragon assets

Ignis uses the supplied `Emberwing128.png` and `Magic128.png` sheets, stored unchanged as `Assets/Resources/Ignis.png` and `Assets/Resources/EmberMagic.png`. Frames are 128 × 128 pixels. The first four dragon rows face forward and the next four face away. Each facing has idle, claw, breath and tornado animations. The volley uses the claw animation and the meteor windup uses the tornado animation.
