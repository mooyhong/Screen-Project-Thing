import json, os, queue, socket, threading, time, webbrowser, sys
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from pathlib import Path

os.chdir(Path(__file__).resolve().parent)
host = '127.0.0.1'
feeds = set()
lock = threading.Lock()

def listen(sock):
    while True:
        packet,_ = sock.recvfrom(1024)
        try:
            x,y = map(int,packet.split(b','))
        except ValueError:
            continue
        if 0 <= x < 92 and 0 <= y < 88:
            with lock:
                for q in feeds:
                    if not q.full():
                        q.put_nowait((time.monotonic(),x,y))

class Handler(SimpleHTTPRequestHandler):
    def translate_path(self, path):
        # Public URLs remain flat across the two source directories.
        base = Path(__file__).resolve().parent
        graphics = base.parent / 'graphics'
        if not (graphics / 'floor.html').is_file():
            graphics = base
        from urllib.parse import urlsplit
        name = urlsplit(path).path.lstrip('/')
        if name in ('Logic/game.js','Logic/play.js'): name = name.split('/')[-1]
        if name in ('game.js','play.js','control.js'):
            return str(base / name)
        if name in ('floor.html','wall.html','admin.html','demo.html','admin.css',
                    'music.js','sleigh_ride_to_the_lake.mp3','scene.css','scene.js','art.js') or (
                    name.startswith('wave/') and name[5:-4].isdigit() and name.endswith('.png')):
            return str(graphics / name)
        return str(base / '.unavailable-resource')

    def end_headers(self):
        self.send_header('Cache-Control','no-store')
        super().end_headers()

    def do_GET(self):
        if self.headers.get('Host') not in ('127.0.0.1:8765','localhost:8765'):
            return self.send_error(403)
        if self.path == '/state':
            data=json.dumps(self.server.state).encode()
            self.send_response(200)
            self.send_header('Content-Type','application/json')
            self.send_header('Cache-Control','no-store')
            self.end_headers()
            return self.wfile.write(data)
        if self.path != '/steps': 
            if self.path == '/':
                self.path='/admin.html'
            return super().do_GET()
        self.send_response(200)
        self.send_header('Content-Type','text/event-stream')
        self.send_header('Cache-Control','no-store')
        self.end_headers()
        q=queue.Queue(2048)
        with lock:
            feeds.add(q)
        try:
            self.wfile.write(b': ready\n\n')
            while True:
                try:
                    stamp,x,y=q.get(timeout=8)
                    if time.monotonic()-stamp > .2:
                        continue
                    data=f'data: [{x},{y}]\n\n'.encode()
                except queue.Empty:
                    data=b': ping\n\n'
                self.wfile.write(data)
        except OSError:
            pass
        finally:
            with lock:
                feeds.discard(q)

def start(state):
    http=ThreadingHTTPServer((host,8765),Handler)
    http.state=state
    sock=socket.socket(socket.AF_INET,socket.SOCK_DGRAM)
    sock.bind((host,47801))
    threading.Thread(target=listen,args=(sock,),daemon=True).start()
    threading.Thread(target=http.serve_forever,daemon=True).start()
    return http

if __name__=='__main__':
    from display import DEFAULT
    server=start(dict(screens=[],roles={},settings=DEFAULT))
    pages=['wall','floor'] if '--pair' in sys.argv else ['admin']
    for page in pages:
        url='http://127.0.0.1:8765/'+page+'.html'
        print(url,flush=True)
        if '--quiet' not in sys.argv:webbrowser.open_new(url)
    try:threading.Event().wait()
    except KeyboardInterrupt:server.shutdown()
