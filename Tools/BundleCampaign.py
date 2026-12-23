"""Bundle the V2 Unity game, installer and short guide after BuildInstaller.ps1."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED, ZIP_STORED

build = Path(__file__).resolve().parents[1] / "Build"
setup = build / "SD-Wizard-Emberwing-Setup.exe"
game = build / "SD-Wizard-Emberwing-Windows.zip"
target = build / "SD-Wizard-Emberwing-Complete.zip"
guide = """SD Wizard - The Shattered Courtyard
Windows x64 | Campaign V2

Extract the full archive, then choose one way to play.

Install
Run SD-Wizard-Emberwing-Setup.exe. It includes the game and LAN server.

Play directly
Run Game/SD wizard.exe. Leave all the files together.

Choose Campaign (3) from the main menu. Go east in The Outer Gate.
After recovering the shard, follow the causeway south to Ignis.
Press 2 on the campaign screen to replay the Sanctum once unlocked.

LAN
Use this version on both PCs. The host runs Game/Server/Start LAN.cmd
or the installed Start LAN Server shortcut. Select Campaign and LAN Co-op.
See Game/How to play.txt for controls and connection instructions.
"""
if setup.stat().st_mtime < game.stat().st_mtime:
    raise RuntimeError("Rebuild the installer from the current Unity package first")
with ZipFile(game) as src:
    with ZipFile(target, "w", ZIP_DEFLATED, compresslevel=5) as archive:
        archive.writestr("Start here.txt", guide)
        archive.write(setup, setup.name, compress_type=ZIP_STORED)
        for name in src.namelist():
            archive.writestr("Game/" + name, src.read(name))
    with ZipFile(target) as archive:
        assert archive.testzip() is None
        assert archive.read(setup.name) == setup.read_bytes()
        assert all(archive.read("Game/" + name) == src.read(name) for name in src.namelist())
        print(target, target.stat().st_size, "bytes,", len(src.namelist()), "files and installer verified")

