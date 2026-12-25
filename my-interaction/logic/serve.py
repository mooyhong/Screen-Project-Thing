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
    url='http://127.0.0.1:8765/admin.html'
    print(url,flush=True)
    if '--quiet' not in sys.argv:webbrowser.open(url)
    try:threading.Event().wait()
    except KeyboardInterrupt:server.shutdown()
