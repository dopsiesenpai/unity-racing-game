import bpy as b
from mathutils import Vector
from pathlib import Path
d=Path(__file__).parent
s=b.context.scene
s.render.engine='CYCLES'
s.cycles.samples=6
s.cycles.use_denoising=True
s.render.resolution_percentage=100
s.render.resolution_x=1152
s.render.resolution_y=600
s.world=b.data.worlds.new('Soft sky')
s.world.color=(.33,.37,.45)
b.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.004))
m=b.data.materials.new('Ground')
m.diffuse_color=(.14,.16,.18,1)
b.context.object.data.materials.append(m)
for p,e,w,h in [((3,-3,4),500,5,.32),((-4,1,3),500,5,.24),((2,4,4),450,5,.36),((4,.3,1),120,4,.14),((0,0,5),450,4,1.5)]:
 b.ops.object.light_add(type='AREA',location=p)
 l=b.context.object
 l.data.energy=e
 l.data.shape='RECTANGLE'
 l.data.size=w
 l.data.size_y=h
 l.rotation_euler=(Vector((0,0,.6))-l.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add()
c=s.camera=b.context.object
for name,pos,aim,f in [('Quarter',(4,6.7,2.45),(0,.2,.56),49),('Nose',(4.4,-6.7,2.2),(0,-.2,.57),50),('Profile',(11,0,1.3),(0,0,.68),70)]:
 c.location=pos
 c.data.lens=f
 c.rotation_euler=(Vector(aim)-c.location).to_track_quat('-Z','Y').to_euler()
 s.render.filepath=str(d/('Audit'+name+'.jpg'))
 s.render.image_settings.file_format='JPEG'
 s.render.image_settings.quality=94
 b.ops.render.render(write_still=True)

