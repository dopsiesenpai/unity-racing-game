"""Run with Blender 5.3 on the workshop BCNR33.blend. Writes a separate study."""
import bpy as b, math
from mathutils import Vector
from pathlib import Path
D=Path(__file__).resolve().parent
sc=b.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=12
sc.cycles.use_denoising=True
sc.render.resolution_x=1000
sc.render.resolution_y=500
sc.render.resolution_percentage=100
sc.world=b.data.worlds.new('Soft sky')
sc.world.color=(.22,.26,.36)
for p,energy,w,h in [((1,-4,4),280,4,.45),((-3,-3,1.3),120,2,.14),((3,0,2),350,3,1),((0,-4,.28),42,1.6,.09)]:
 b.ops.object.light_add(type='AREA',location=p)
 li=b.context.object
 li.data.energy=energy
 li.data.shape='RECTANGLE'
 li.data.size=w
 li.data.size_y=h
 li.rotation_euler=(Vector((.5,-2,.7))-li.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(.91,-3.24,.856))
cam=sc.camera=b.context.object
cam.data.lens=68
cam.rotation_euler=(Vector((.582,-2.285,.695))-cam.location).to_track_quat('-Z','Y').to_euler()
def render(n):
 sc.render.filepath=str(D/(n+'.png'))
 b.ops.render.render(write_still=True)
if not (D/'OpticsBefore.png').exists():render('OpticsBefore')
def mat(name,color,metal,rough,glass=False):
 m=b.data.materials.new(name)
 m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF')
 p.inputs['Base Color'].default_value=(*color,1)
 p.inputs['Metallic'].default_value=metal
 p.inputs['Roughness'].default_value=rough
 if glass:
  p.inputs['Transmission Weight'].default_value=1
  p.inputs['IOR'].default_value=1.49
 return m
glass=mat('Clear cover',(.96,.982,1),0,.035,True)
lens=mat('Projector glass',(.76,.91,1),0,.04,True)
ring=mat('Polished reflector',(.8,.84,.91),.97,.105)
rim=mat('Smoked bezel',(.045,.055,.073),.76,.25)
seal=mat('EPDM',(.006,.007,.01),0,.58)
def surface(name,rows,m,closed=False,thick=0):
 n=len(rows[0])
 f=[]
 for i in range(len(rows)-1):
  for j in range(n if closed else n-1):
   a=i*n+j
   q=i*n+(j+1)%n
   f.append((a,q,q+n,a+n))
 me=b.data.meshes.new(name)
 me.from_pydata(sum(rows,[]),[],f)
 me.update()
 for face in me.polygons:face.use_smooth=True
 o=b.data.objects.new(name,me)
 sc.collection.objects.link(o)
 o.parent=unit
 o.matrix_parent_inverse=unit.matrix_world.inverted()
 o.data.materials.append(m)
 if thick:
  mod=o.modifiers.new('Moulded wall','SOLIDIFY')
  mod.thickness=thick
  mod.offset=0
 return o
for unit in [o for o in sc.objects if o.name.startswith('LampUnit')]:
 s=1 if unit.matrix_world.translation.x>0 else -1
 for o in list(unit.children):
  if o.name.startswith(('Optic','Bulb','SweptHeadlamp','CornerLens')):b.data.objects.remove(o,do_unlink=True)
 def sheet(u,t):
  return (s*(.578+(u-.5)*.484+.044*(.5-t)), -2.344+.021*u+.083*u**5+.016*t-.009*math.sin(math.pi*t),.675+.05*u+(t-.5)*(.122+.026*math.sin(math.pi*u)))
 def cover(k,d):
  return [[(x,y+d,z) for x,y,z in [sheet(.5+k*(j/40-.5),.5+k*(i/10-.5)) for j in range(41)]] for i in range(11)]
 surface('ClearCover',cover(.97,0),glass,False,.0026)
 surface('HousingBack',cover(1,.065),rim)
 def edge(k,d):
  a=cover(k,d)
  return a[0]+[r[-1] for r in a[1:-1]]+a[-1][::-1]+[r[0] for r in a[-2:0:-1]]
 surface('WeatherSeal',[edge(k,d) for k,d in [(1,.061),(1.01,.005),(1,0),(.965,-.001),(.935,.004),(.935,.046)]],seal,True)
 surface('Trim',[edge(.933,.005),edge(.905,.007),edge(.90,.038)],ring,True)
 for x,y,z,r in [(.425,-2.321,.688,.045),(.566,-2.312,.7,.054),(.686,-2.289,.709,.041)]:
  def turn(name,profile,m,thick=0):
   surface(name,[[(s*(x+r*k*math.cos(a)),y+d+.14*r*k*math.cos(a),z+r*k*math.sin(a)) for a in [i*math.pi/32 for i in range(64)]] for d,k in profile],m,True,thick)
  turn('Bezel',[(.04,1.08),(.001,1.08),(-.002,1.03),(-.002,.85),(.002,.83)],rim)
  turn('Reflector',[(0,1.018),(-.003,1),(-.003,.94),(0,.91),(.004,.9),(.012,.72),(.023,.38),(.024,.01)],ring)
  turn('Retainer',[(0,.73),(-.002,.69),(0,.62),(.014,.62)],rim)
  turn('ProjectorLens',[(.004,.62),(.001,.58),(-.003,.48),(-.006,.32),(-.007,.16),(-.0075,.001)],lens,.002)
  turn('Emitter',[(.017,.24),(.017,.001)],b.data.materials['Projector'])
 # A separate prismatic marker sits under the shared outer cover.
 amber=b.data.materials['Amber']
 def marker(u,t,d):
  x,y,z=sheet(u,t)
  return (x,y+d,z)
 surface('Marker bed',[[marker(.857+.096*i/20,t,.021) for i in range(21)] for t in [.09,.91]],rim)
 for i in range(12):
  u=.86+i*.0074
  surface('Amber prism',[[marker(u+a,t,d) for a,d in [(0,.018),(.0035,.011),(.007,.018)]] for t in [.105,.895]],amber)
for obj in sc.objects:
 if obj.name.startswith('FrontWing'):
  for v in obj.data.vertices:
   w=obj.matrix_world@v.co
   if w.y< -2.15:
    w.y+=(-2.15-w.y)*.55
    v.co=obj.matrix_world.inverted()@w
 if obj.name.startswith('HoodLip'):
  obj.location.y+=.046
  obj.location.z+=.016
 if obj.name.startswith('FenderTip'):
  obj.location.y+=.035
for name in ['FrontApron','RearApron','Splitter']:
 o=b.data.objects[name]
 sub=o.modifiers.new('Corner refinement','SUBSURF')
 sub.levels=sub.render_levels=1
b.ops.wm.save_as_mainfile(filepath=str(D/'R33_OpticsStudy.blend'))
render('OpticsAfter')
