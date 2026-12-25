"""Display assignment, independent of Windows so it can be tested offline."""
import ctypes
from ctypes import wintypes
from pathlib import Path
import json

DEFAULT=dict(auto=True,admin=1,floor=2,wall=3,top=True,
             floorSize=[2944,1408],wallSize=[8192,2160])
CONFIG=Path(__file__).with_name('screens.json')

def validate(data):
    result={**DEFAULT,**{k:v for k,v in data.items() if k in DEFAULT}}
    for k in ('admin','floor','wall'):
        if type(result[k]) is not int or not 1<=result[k]<=64: raise ValueError(k)
    for k in ('floorSize','wallSize'):
        v=result[k]
        if not isinstance(v,list) or len(v)!=2 or not all(type(n) is int and 100<=n<=65536 for n in v):raise ValueError(k)
    for k in ('auto','top'):
        if type(result[k]) is not bool:raise ValueError(k)
    return result

def load():
    return validate(json.loads(CONFIG.read_text())) if CONFIG.exists() else DEFAULT.copy()

def assign(screens,cfg):
    # IDs are one-based and the Windows primary comes first.
    if len(screens)==1:return {'admin':1}
    free=set(range(1,len(screens)+1))
    out={}
    def size(i):return screens[i-1][2:4]
    def take(role,i):
        if i in free:
            out[role]=i
            free.remove(i)
    if cfg['auto']:
        for exact in [True,False]:
            for role in ['floor','wall']:
                if role in out:continue
                w,h=cfg[role+'Size']
                def error(i):
                    x,y=size(i)
                    return abs((x/y)/(w/h)-1)
                possible=[i for i in free if (list(size(i))==[w,h] if exact else error(i)<=.08)]
                if possible:take(role,min(possible,key=lambda i:(error(i),i)))
    if not out:
        for role in ['floor','wall','admin']:take(role,cfg[role])
    else:
        if free:
            def priority(i):
                w,h=size(i)
                return ((w,h)!=(1920,1080),abs(w/h-16/9),i)
            take('admin',min(free,key=priority))
        for role in ['floor','wall']:
            if role not in out:take(role,cfg[role])
    return out

def enumerate_windows():
    user=ctypes.windll.user32
    try:user.SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))
    except AttributeError:user.SetProcessDPIAware()
    found=[]
    callback=ctypes.WINFUNCTYPE(wintypes.BOOL,wintypes.HANDLE,wintypes.HDC,ctypes.POINTER(wintypes.RECT),wintypes.LPARAM)
    @callback
    def collect(monitor,dc,rect,data):
        r=rect.contents
        found.append([r.left,r.top,r.right-r.left,r.bottom-r.top])
        return True
    if not user.EnumDisplayMonitors(None,None,collect,0):raise OSError('Unable to enumerate monitors')
    return sorted(found,key=lambda r:(r[:2]!=[0,0],r[0],r[1]))
