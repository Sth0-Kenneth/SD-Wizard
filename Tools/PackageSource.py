"""Package the Unity campaign project without local caches, builds or runtime binaries."""
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

root = Path(__file__).resolve().parents[1]
target = root / "Build/SD-Wizard-Emberwing-Source.zip"
target.parent.mkdir(exist_ok=True)
files = [root / name for name in ("SOURCE-SUBMISSION.md", "OUTER-GATE.md",
         "Packages/manifest.json", "Packages/packages-lock.json")]
for folder in ("Assets", "ProjectSettings"):
    files.extend(p for p in sorted((root / folder).rglob("*")) if p.is_file()
                 and p.suffix in {".cs", ".png", ".bytes", ".meta", ".jslib", ".unity",
                                  ".asset", ".txt", ".policy"})
for name in ("server.php", "Arena.php", "Access.php", "Navigation.php",
             "RunPHP.cmd", "Start LAN.cmd", "Start local.cmd"):
    files.append(root / "Server" / name)
files.extend(p for p in sorted((root / "Server/vendor").rglob("*")) if p.is_file()
             and (p.suffix == ".php" or "license" in p.name.lower()))
for name in ("BuildUnity.ps1", "CheckGate.ps1", "Desktop.cs", "Desktop.ps1",
             "Rules.cs", "Japanese.py", "Frost.py", "MakeSfx.py", "Wizard.ico", "InstallRuntime.ps1", "PackageGate.py",
             "PackageSource.py", "BuildInstaller.ps1", "OuterGate.iss", "BundleCampaign.py"):
    files.append(root / "Tools" / name)

with ZipFile(target, "w", ZIP_DEFLATED, compresslevel=6) as archive:
    for path in files:
        archive.write(path, path.relative_to(root))

with ZipFile(target) as archive:
    assert archive.testzip() is None
    for path in files:
        assert archive.read(path.relative_to(root).as_posix()) == path.read_bytes(), path
    names = set(archive.namelist())
    for name in ("Assets/Arena.unity", "Assets/Scripts/DragonView.cs",
                 "Assets/Resources/Ignis.png", "Assets/Resources/EmberMagic.png"):
        assert name in names and name + ".meta" in names
    assert "ProjectSettings/ProjectVersion.txt" in names
    assert "Server/vendor/workerman/src/Worker.php" in names
print(target, len(files), "files verified")
