import json, os, subprocess, sys, threading, webbrowser
from pathlib import Path
from urllib.request import urlopen
from urllib.error import URLError
from socket import create_connection

base = 'http://127.0.0.1:8765/'
def read(path):
    with urlopen(base + path, timeout=4) as response:
        return response.read()
def main():
    try:
        with create_connection(('127.0.0.1',8765),timeout=1):
            pass
        running=True
    except OSError:
        running=False
    if running:
        print('Checking the existing server...')
        if not {'screens','settings','roles'} <= json.loads(read('state')).keys():
            raise RuntimeError('Port 8765 is occupied by another app.')
    else:
        from serve import start
        from display import DEFAULT
        server=start(dict(screens=[], roles={}, settings=DEFAULT))
    for path in ('floor.html','wall.html','play.js','game.js','scene.js','art.js'):
        if not read(path):
            raise RuntimeError('Empty file: '+path)
    urls=[base+'wall.html',base+'floor.html'+('?mirror=1' if running else '')]
    for url in urls:print(url,flush=True)
    if '--check' in sys.argv:return
    edge=next((Path(os.environ[k])/'Microsoft/Edge/Application/msedge.exe'
               for k in ('ProgramFiles(x86)','ProgramFiles','LOCALAPPDATA') if k in os.environ
               and (Path(os.environ[k])/'Microsoft/Edge/Application/msedge.exe').is_file()),None)
    for url in urls:
        if edge and not running:subprocess.Popen([str(edge),'--new-window',url])
        else:webbrowser.open_new(url)
    if running:
        print('Keep the original server open.')
    else:
        print('Keep this window open. Press Ctrl+C to stop.')
        threading.Event().wait()
if __name__=='__main__':
    try:main()
    except KeyboardInterrupt:pass
    except Exception as exc:
        print('Cannot launch displays:',exc)
        print('Check the Logic and graphics folders and port 8765.')
        sys.exit(1)
