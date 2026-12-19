"""Package only game runtime files, the PHP server source and its licensed dependencies."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

root=Path(__file__).resolve().parents[1]
build=root/'Build'

def files(src,prefix):
    for p in sorted(src.rglob('*')):
        if p.is_file() and p.suffix.lower() not in {'.log','.pid','.key','.pem','.pdb','.status'}:
            yield p,prefix+p.relative_to(src).as_posix()

def package(name,entries,required):
    target=build/name
    with ZipFile(target,'w',compression=ZIP_DEFLATED,compresslevel=5) as archive:
        for src,filename in entries:
            archive.write(src,filename)
    with ZipFile(target) as archive:
        assert archive.testzip() is None
        assert set(required).issubset(archive.namelist())
        print(name,len(archive.filelist),'files',target.stat().st_size,'bytes verified')

server=list(files(root/'Server','Server/'))
assert all(f.startswith('Server/vendor/') or p.parent==root/'Server' for p,f in server)
serverRequired=['Server/RunPHP.cmd','Server/Start LAN.cmd','Server/server.php','Server/Arena.php',
                'Server/Navigation.php','Server/vendor/workerman/src/Worker.php','Server/vendor/coroutine/LICENSE']
package('SD wizard-PHP.zip',server,serverRequired)
web=list(files(build/'Web',''))
assert not any(p.suffix.lower() in ('.php','.cmd','.exe') for p,_ in web)
package('SD wizard-itch.zip',web,['index.html','Build/Web.data','Build/Web.wasm','Build/Web.loader.js','Build/Web.framework.js'])
runtime=list(files(build/'Multiplayer','SD wizard/'))
runtime += [(p,'SD wizard/'+f) for p,f in server]
runtime += [(root/'README.md','SD wizard/README.md'),(root/'Preview.png','SD wizard/Preview.png')]
package('SD wizard-Windows.zip',runtime,['SD wizard/SD wizard.exe','SD wizard/SD wizard_Data/Managed/Assembly-CSharp.dll',
    'SD wizard/UnityPlayer.dll','SD wizard/Server/Start LAN.cmd'])
