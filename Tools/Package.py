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

server=[]
for src,name in files(root/'Server','Server/'):
    if name.startswith('Server/vendor/') or (src.parent==root/'Server' and
            (src.suffix in {'.cmd','.php','.md'} or src.name=='Caddyfile')):
        server.append((src,name))
for name in ('php.exe','php8ts.dll','libcrypto-3-x64.dll','libssl-3-x64.dll','license.txt','readme-redist-bins.txt'):
    server.append((root/'Server/runtime'/name,'Server/runtime/'+name))

# Copy only the integration's source files. Never ship a live .env or a database.
relay=root.parent/'php-multiplayer'
if not (relay/'compose.yaml').exists():
    relay=root/'Integration/php-multiplayer'
for name in ('.dockerignore','.env.example','compose.yaml','Dockerfile','composer.json','composer.lock',
             'docker/nginx/default.conf','public/index.php','public/wizard.html','public/wizard.js',
             'public/index.html','public/arcade.js','public/style.css','public/lines.svg',
             'public/summit.svg','public/ring.svg','public/relay.svg','bin/game-server.php','bin/migrate.php'):
    server.append((relay/name,'php-multiplayer/'+name))
if not (relay/'public/wizard.html').is_file():
    raise RuntimeError('Expected the integrated Pixel Relay account portal')
for folder,pattern in [('src','*.php'),('database/migrations','*.sql')]:
    for p in sorted((relay/folder).rglob(pattern)):
        server.append((p,'php-multiplayer/'+p.relative_to(relay).as_posix()))
assert not any(p.is_symlink() or p.name=='.env' for p,_ in server)
serverRequired=['Server/RunPHP.cmd','Server/Start LAN.cmd','Server/server.php','Server/Arena.php',
                'Server/Access.php','Server/runtime/php.exe','php-multiplayer/src/Auth/Sessions.php',
                'php-multiplayer/public/wizard.html','php-multiplayer/public/wizard.js',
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
