"""Windows venue host. Keep every WebView on the same local origin and profile."""
import sys, os, threading, json
from pathlib import Path
from display import assign,load,enumerate_windows,CONFIG,validate
from serve import start

def run():
    if sys.platform!='win32':raise SystemExit('For browser preview run python serve.py')
    displays=enumerate_windows()
    import webview
    cfg=load()
    roles=assign(displays,cfg)
    print('Displays',displays,'Assignments',roles,flush=True)
    state={'screens':displays,'roles':roles,'settings':cfg}
    http=start(state)
    windows={}
    closing=threading.Event()
    class Operator:
        def save_settings(self,settings):
            data=validate(settings)
            plan=assign(displays,data)
            if 'admin' not in plan:
                return 'Select an unused admin display before saving.'
            CONFIG.write_text(json.dumps(data,indent=2))
            return 'Saved. Restart Start.bat to apply.'
        def quit_show(self):
            threading.Timer(.15,close_all).start()
            return True
    def close_all():
        if closing.is_set():return
        closing.set()
        for role,window in list(windows.items()):
            if role=='admin':continue
            try:window.destroy()
            except Exception:pass
        if 'admin' in windows:
            try:windows['admin'].destroy()
            except Exception:pass
    for role in ('admin','floor','wall'):
        if role not in roles:continue
        num=roles[role]
        x,y,w,h=displays[num-1]
        url=f'http://127.0.0.1:8765/{role}.html?display={num}'
        windows[role]=webview.create_window('Starlight • '+role,url,x=x,y=y,width=w,height=h,
            js_api=Operator() if role=='admin' else None,
            background_color='#000000',on_top=role!='admin' and cfg['top'],
            frameless=True,easy_drag=False,resizable=False,focus=role=='admin')
    primary=windows.get('admin') or next(iter(windows.values()))
    def on_closed():
        windows.pop('admin',None)
        close_all()
    primary.events.closed+=on_closed
    profile=Path(os.environ['LOCALAPPDATA'])/'StarlightVenue'/'WebView'
    profile.mkdir(parents=True,exist_ok=True)
    webview.start(gui='edgechromium',private_mode=False,storage_path=str(profile))
    http.shutdown()
if __name__=='__main__':run()
