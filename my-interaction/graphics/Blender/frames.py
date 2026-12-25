import bpy as b, os
s=b.context.scene
s.render.use_border=True;s.render.use_crop_to_border=True
s.render.border_min_x=4384/8192;s.render.border_max_x=4864/8192
s.render.border_min_y=400/2160;s.render.border_max_y=920/2160
s.render.use_persistent_data=True
for i in [1,2,3,4,5,6,7,8,9,10,40,43,46,50]:
 s.frame_set(i);s.render.filepath=os.path.abspath('wave/%02d.png'%i);b.ops.render.render(write_still=True)
