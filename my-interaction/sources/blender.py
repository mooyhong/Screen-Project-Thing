import bpy as b, math, json
from pathlib import Path
from collections import defaultdict
root=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
models=json.loads((root/'voxels.json').read_text())
meshes={};mats={}
def material(code):
 if code not in mats:
  m=b.data.materials.new(code);m.diffuse_color=tuple((n/255)**2.2 for n in bytes.fromhex(code))+(1,)
  m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color;p.inputs['Roughness'].default_value=.9
  if code in ('ffbd39','ffdd55','48e8c6'):
   p.inputs['Emission Color'].default_value=m.diffuse_color;p.inputs['Emission Strength'].default_value=1.8
  mats[code]=m
 return mats[code]
def mesh(name):
 if name in meshes:return meshes[name]
 cells={(x,y,z):m for x,y,z,m in models[name]}
 sides=defaultdict(set)
 for pt,mat in cells.items():
  for ax in range(3):
   for d in [-1,1]:
    q=list(pt);q[ax]+=d
    if tuple(q) not in cells:sides[ax,d,pt[ax]+d*.5,mat].add((pt[(ax+1)%3],pt[(ax+2)%3]))
 verts=[];faces=[];ids=[];colors=list(dict.fromkeys(cells.values()))
 for (ax,d,level,mat),pixels in sides.items():
  for x,y in sorted(pixels):
   if (x,y) not in pixels:continue
   w=h=1
   while (x+w,y) in pixels:w+=1
   while all((x+i,y+h) in pixels for i in range(w)):h+=1
   for i in range(w):
    for j in range(h):pixels.remove((x+i,y+j))
   idx=len(verts)
   for u,v in [(0,0),(w,0),(w,h),(0,h)]:
    p=[level,x+u-.5,y+v-.5];verts.append(p[-ax:]+p[:-ax])
   f=list(range(idx,idx+4));faces.append(f if d>0 else f[::-1]);ids.append(colors.index(mat))
 me=b.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
 for c in colors:me.materials.append(material(c))
 for p,i in zip(me.polygons,ids):p.material_index=i
 meshes[name]=me;return me
def group(n):
 global coll
 coll=b.data.collections.new(n);s.collection.children.link(coll)
def obj(n,data,loc,k=1,parent=None):
 o=b.data.objects.new(n,data);coll.objects.link(o);o.parent=parent;o.location=loc;o.scale=(k,)*3;return o
def add(n,x,z,k,y=0,parent=None):
 return obj(n,mesh(n),(x,y,z),k,parent)
def keys(o,prop,axis,vals):
 for frame,v in vals:
  getattr(o,prop)[axis]=v;o.keyframe_insert(prop,index=axis,frame=frame)
def bob(o,p):
 keys(o,'location',2,[(1+24*i,o.location.z+.16*math.sin(i*math.pi/6+p)) for i in range(13)])
def spin(o):keys(o,'rotation_euler',2,[(1,0),(289,math.tau*2)])
s.frame_start=1;s.frame_end=288;s.render.fps=24
group('Snow islands')
for i,(n,x,z,k) in enumerate([('tree',-7,-2,.107),('town',8,1.4,.068),('town',-10.5,1.3,.031),('town',4.7,-1,.035)]):
 o=add(n,x,z,k,1);o.rotation_euler.z=-.29;bob(o,i*1.8)
group('Santa • wave')
a=add('santa',0,-.36,.088);bob(a,0)
o=add('arm0',-7,1,1,-1,a);keys(o,'rotation_euler',1,[(1+i*12,-1+.46*(-1)**i) for i in range(25)])
o=add('arm1',7,1,1,-1,a);o.rotation_euler.y=1.9
models['Staff']=[[0,0,z,'9168e6'] for z in range(-15,15)]+[[x,0,z+14,'ffdd55'] for x in range(-4,5) for z in range(-4,5) if abs(x)+abs(z)<=4]
o=add('Staff',16,-2,1,-2,a);o.rotation_euler.y=.2
group('Friends')
for i,x in enumerate([-2.9,2.6]):
 a=add('bear',x,.36-i*1.6,.056);bob(a,i)
 for d in [1,-1]:
  for z in [-9,-1]:
   o=add('paw',d*(4 if z==-9 else 6),z,1,-1,a)
   keys(o,'rotation_euler',1,[(1+12*j,d*(2.78 if z==-9 else 1.25)+.33*(-1)**(i+j)) for j in range(25)])
for i,x in enumerate([-4.9,4]):
 o=add('ghost'+str(i),x,1.18-i*4,.054);bob(o,i)
group('Orbiting treasures')
for i,(n,x,z) in enumerate([('gift',7,-3.1),('parcel',-10,-.3),('cane',10,-1.2),('sock',6,.2),('planet',10,3.1),('gem',-2.7,-3.2),('gem',-11,-2.5)]):
 o=add(n+'0',x,z,.066);spin(o);bob(o,i)
o=add('sleigh',-4,2.82,.07);keys(o,'location',0,[(1,-15),(289,15)])
group('Camera and lighting')
cam=obj('Stage',b.data.cameras.new('Stage'),(0,-35,0));cam.rotation_euler.x=math.pi/2;cam.data.type='ORTHO';cam.data.ortho_scale=25;s.camera=cam
sun=obj('Key',b.data.lights.new('Key','SUN'),(1,-4,7));sun.rotation_euler=(.98,-.4,-.28);sun.data.energy=3
s.world=b.data.worlds.new('Midnight');s.world.color=(.025,.025,.1)
s.render.resolution_x=2560;s.render.resolution_y=1000;s.render.resolution_percentage=100
s.frame_set(78)
for ar in b.context.screen.areas:
 if ar.type=='VIEW_3D':
  ar.spaces.active.region_3d.view_perspective='CAMERA';ar.spaces.active.overlay.show_overlays=False;ar.spaces.active.shading.color_type='MATERIAL'
print('Mesh triangles:',sum(2*len(o.data.polygons) for o in s.objects if o.type=='MESH'))
b.ops.wm.save_as_mainfile(filepath=str(root/'StarlightRun.blend'))
