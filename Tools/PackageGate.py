"""Pack the Windows Outer Gate playtest with only the private LAN server files."""
from argparse import ArgumentParser
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
build = root / "Build"
server = root / "Server"
parser = ArgumentParser(description=__doc__)
parser.add_argument("--unity", action="store_true", help="Package the Unity Windows player")
parser.add_argument("--desktop-dir",type=Path,default=build)
args = parser.parse_args()
unity = args.unity
player = build / "Multiplayer" if unity else args.desktop_dir
target = build / ("SD-Wizard-Emberwing-Windows.zip" if unity else "SD-Wizard-Emberwing-Desktop.zip")
required = {"SD wizard.exe", "Server/Start LAN.cmd", "Server/runtime/php.exe",
            "How to play.txt"}
guide = (root / "OUTER-GATE.md").read_text(encoding="utf-8").split("## Project checks")[0].strip()
english, japanese = (part.strip() for part in guide.split("## Japanese guide", 1))
def windows_text(text):
    return (text + "\n").replace("\n", "\r\n").encode("utf-8-sig")

combined = windows_text("日本語 / English\n\n" + japanese + "\n\n----- English -----\n\n" + english)
staged = target.with_suffix(".tmp.zip")
if unity:
    required.update({"UnityPlayer.dll", "SD wizard_Data/Managed/Assembly-CSharp.dll",
                     "SD wizard_Data/resources.assets", "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"})
with ZipFile(staged, "w", compression=ZIP_DEFLATED, compresslevel=6) as archive:
    if unity:
        for path in sorted(player.rglob("*")):
            if not path.is_file() or path.suffix.lower() in {".log", ".pdb", ".key", ".pem"}:
                continue
            if "DoNotShip" not in str(path):
                archive.write(path, path.relative_to(player))
    else:
        archive.write(player / "SD wizard.exe", "SD wizard.exe")
    archive.writestr("How to play.txt", combined)
    for name in ("Start LAN.cmd", "RunPHP.cmd", "server.php", "Arena.php", "Navigation.php", "Access.php",
                 "runtime/php.exe", "runtime/php8ts.dll", "runtime/libcrypto-3-x64.dll",
                 "runtime/libssl-3-x64.dll", "runtime/license.txt", "runtime/readme-redist-bins.txt"):
        archive.write(server / name, "Server/" + name)
    for path in sorted((server / "vendor").rglob("*")):
        if path.is_file() and (path.suffix == ".php" or "license" in path.name.lower()):
            archive.write(path, path.relative_to(root))

with ZipFile(staged) as archive:
    assert archive.testzip() is None
    assert "Server/vendor/workerman/src/Worker.php" in archive.namelist()
    assert "Server/vendor/coroutine/LICENSE" in archive.namelist()
    assert required.issubset(archive.namelist()), required.difference(archive.namelist())
    assert archive.read("SD wizard.exe") == (player / "SD wizard.exe").read_bytes()
    assert archive.read("How to play.txt") == combined
staged.replace(target)
print(target, target.stat().st_size, "bytes verified")
