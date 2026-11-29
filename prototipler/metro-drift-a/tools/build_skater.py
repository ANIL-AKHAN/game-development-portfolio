"""Metro Drift: özgün stilize kaykaycı ve tahta. Blender 4.5 LTS, dış varlık yok.
Koşum: blender --background --factory-startup --python tools/build_skater.py
"""
import bpy, math, json, struct, zlib
print('METRO_BUILD_START', flush=True)
from mathutils import Vector
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / 'assets'
OUT.mkdir(exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)

def linear(v): return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
def mat(name, rgb, metal=0, rough=.55, emit=0):
 m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*(linear(c) for c in rgb),1)
 bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
 if emit:
  bs.inputs['Emission Color'].default_value=(*rgb,1);bs.inputs['Emission Strength'].default_value=emit
 return m
def cloth(material,rgb):
 # Deterministic native asset texture; no photograph or generated concept is baked in.
 folder=OUT/'textures';folder.mkdir(exist_ok=True);path=folder/(material.name+'.png');N=256;data=bytearray()
 for y in range(N):
  data.append(0)
  for x in range(N):
   grain=((x*73+y*151+x*y*19)%97)/96-.5
   weave=(.014 if (x+y)%2==0 else -.014)+(.012 if x%8==0 else 0)
   light=1+grain*.035+weave
   data.extend(max(0,min(255,round(c*255*light))) for c in rgb)
 def chunk(kind,payload):return struct.pack('>I',len(payload))+kind+payload+struct.pack('>I',zlib.crc32(kind+payload)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',N,N,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(bytes(data),9))+chunk(b'IEND',b''))
 nodes=material.node_tree.nodes;tex=nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(path));tex.image.colorspace_settings.name='sRGB'
 material.node_tree.links.new(tex.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color']);nodes.get('Principled BSDF').inputs['Roughness'].default_value=.82
M={
 'cream':mat('Jacket_Cream',(.82,.72,.57)), 'teal':mat('Jacket_Teal',(.025,.39,.40)),
 'purple':mat('Jacket_Violet',(.31,.12,.43)), 'pants':mat('Cargo_Indigo',(.055,.065,.14)),
 'skin':mat('Skin_Warm',(.63,.40,.26),rough=.72), 'hair':mat('Hair_Chestnut',(.065,.022,.012)),
 'coral':mat('Shoes_Coral',(.86,.17,.10)), 'sole':mat('Sole_Cream',(.85,.82,.69)),
 'grip':mat('Board_Grip',(.055,.04,.10)), 'wood':mat('Board_Laminate',(.48,.23,.10)),
 'cyan':mat('Accent_Cyan',(.01,.73,.78),.25,.25,.35), 'metal':mat('Truck_Metal',(.23,.27,.32),.7,.3),
 'pad':mat('Knee_Pads',(.075,.06,.085)), 'cap':mat('Cap_Sand',(.73,.60,.42))}
M['thread']=mat('Stitch_Thread',(.62,.55,.44),rough=.9)
for key,rgb in [('cream',(.82,.72,.57)),('teal',(.025,.39,.40)),('purple',(.31,.12,.43)),('pants',(.075,.08,.15)),('cap',(.73,.60,.42))]:cloth(M[key],rgb)
parts=[]
def finish(obj,name,material,bone=None):
 obj.name=name;obj.data.materials.append(M[material])
 for f in obj.data.polygons:f.use_smooth=True
 if bone:
  g=obj.vertex_groups.new(name=bone);g.add(list(range(len(obj.data.vertices))),1,'REPLACE');parts.append(obj)
 return obj
def ell(name,pos,scale,material,bone=None):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12,location=pos)
 o=bpy.context.object;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return finish(o,name,material,bone)
def capsule(name,a,b,r,material,bone,flatten=1):
 # Continuous tapered sleeve/limb instead of a chain of inflated ellipsoids.
 a,b=Vector(a),Vector(b);length=(b-a).length
 profile=[(-r*.25,.12),(0,.82),(length*.20,1.0),(length*.50,.94),(length*.80,.83),(length,.72),(length+r*.20,.12)]
 verts=[];faces=[];N=16
 for z,rad in profile:
  for j in range(N):
   t=j*math.tau/N
   fold=1+(.035*math.sin(t*3+z/max(length,.01)*17)*math.sin(math.pi*max(0,min(1,z/max(length,.01)))) if any(k in name for k in ['sleeve','Cargo_']) else 0)
   verts.append((math.cos(t)*r*rad*fold,math.sin(t)*r*rad*flatten*fold,z))
 for i in range(len(profile)-1):
  for j in range(N):
   k=i*N+j;n=i*N+(j+1)%N;faces.append((k,n,n+N,k+N))
 faces += [tuple(reversed(range(N))),tuple((len(profile)-1)*N+j for j in range(N))]
 mesh=bpy.data.meshes.new(name+'_mesh');mesh.from_pydata(verts,[],faces);mesh.update()
 o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.location=a
 o.rotation_mode='QUATERNION';o.rotation_quaternion=(b-a).to_track_quat('Z','Y')
 return finish(o,name,material,bone)
def box(name,pos,scale,material,bone=None,bevel=.035):
 bpy.ops.mesh.primitive_cube_add(size=1,location=pos);o=bpy.context.object;o.scale=scale
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bevel:
  m=o.modifiers.new('Soft tailoring edges','BEVEL');m.width=bevel;m.segments=3
  bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,name,material,bone)
def torso():
 rings=[(.98,.20,.145,.07),(1.08,.235,.155,.02),(1.28,.25,.17,-.055),(1.48,.29,.17,-.13),(1.55,.19,.14,-.14)]
 verts=[];faces=[];N=24
 for z,rx,ry,y in rings:
  for j in range(N):
   t=j*2*math.pi/N;verts.append((rx*math.cos(t),y+ry*math.sin(t),z))
 for i in range(len(rings)-1):
  for j in range(N):a=i*N+j;b=i*N+(j+1)%N;faces.append((a,b,b+N,a+N))
 faces.extend([tuple(reversed(range(N))),tuple((len(rings)-1)*N+j for j in range(N))])
 mesh=bpy.data.meshes.new('Tailored_jacket_mesh');mesh.from_pydata(verts,[],faces);mesh.update()
 o=bpy.data.objects.new('Jacket_tailored',mesh);bpy.context.collection.objects.link(o);finish(o,o.name,'cream','Spine')
 bpy.context.view_layer.objects.active=o;o.select_set(True);m=o.modifiers.new('Tailored smoothing','SUBSURF');m.levels=1;bpy.ops.object.modifier_apply(modifier=m.name);o.select_set(False)
torso()
ell('Jacket_hem',(0,.04,1.005),(.235,.16,.055),'teal','Hips')
def back_panel():
 verts=[];faces=[]
 for row in range(3):
  for j in range(13):
   x=-.21+j*.035;z=1.34+row*.048+x*.20
   cy=-.055-(z-1.28)*.36;ry=.17;rx=.265
   y=cy+ry*math.sqrt(max(.05,1-(x/rx)**2))+.009
   verts.append((x,y,z))
 for row in range(2):
  for j in range(12):a=row*13+j;faces.append((a,a+1,a+14,a+13))
 mesh=bpy.data.meshes.new('Diagonal_color_block');mesh.from_pydata(verts,[],faces);mesh.update();o=bpy.data.objects.new('Violet_diagonal_panel',mesh);bpy.context.collection.objects.link(o);finish(o,o.name,'purple','Spine')
back_panel()
ell('Hood_fold',(0,.085,1.52),(.215,.155,.105),'teal','Spine')
ell('Hood_inner',(0,.035,1.57),(.15,.09,.045),'purple','Spine')
capsule('Neck',(0,-.14,1.51),(0,-.18,1.62),.079,'skin','Head')
ell('Head_sculpt',(0,-.205,1.75),(.164,.147,.202),'skin','Head')
ell('Jaw',(0,-.243,1.635),(.116,.104,.085),'skin','Head')
ell('Nose_bridge',(0,-.337,1.745),(.029,.045,.056),'skin','Head')
ell('Nose_tip',(0,-.366,1.717),(.036,.033,.027),'skin','Head')
ell('Chin',(0,-.285,1.604),(.064,.051,.035),'skin','Head')
for side in [-1,1]:
 ell('Cheek',(side*.094,-.316,1.704),(.038,.018,.046),'skin','Head')
 ell('Eye_white',(side*.065,-.338,1.776),(.037,.017,.022),'sole','Head')
 ell('Iris',(side*.065,-.353,1.775),(.015,.007,.017),'hair','Head')
 capsule('Eyebrow',(side*.035,-.338,1.814),(side*.097,-.328,1.818),.012,'hair','Head')
capsule('Mouth_line',(-.044,-.340,1.658),(.044,-.340,1.658),.005,'hair','Head')
ell('Hair_back',(0,-.088,1.796),(.150,.069,.123),'hair','Head')
for side in [-1,1]:
 ell('Ear',(side*.159,-.18,1.75),(.026,.032,.047),'skin','Head')
 # Curled hair visible below the backwards cap.
 for i in range(5):
  angle=math.pi*(i/4-.5)
  ell('Hair_curl',(side*.115*math.cos(angle),-.12+.07*math.sin(angle),1.77+(i%2)*.018),(.047,.045,.06),'hair','Head')
ell('Cap_crown',(0,-.185,1.895),(.169,.153,.107),'cap','Head')
box('Cap_adjuster',(0,-.337,1.85),(.10,.012,.025),'teal','Head',.008)
ell('Cap_back_brim',(0,.018,1.885),(.162,.15,.018),'cap','Head')
for sx in [-1,1]:
 for z in [1.26,1.29,1.32]: box('Jacket_back_mark',(sx*.03,.134,z),(.018,.012,.021),'cyan','Spine',.003)

# Tailored seams, waist ribbing, zipper and fabric pull tabs.
for side in [-1,1]:
 capsule('Side_stitch',(side*.19,.11,1.05),(side*.23,.08,1.31),.0024,'thread','Spine')
 box('Jacket_pocket_zip',(side*.13,-.18,1.13),(.075,.016,.012),'teal','Spine',.004)
 box('Hanging_pull_tab',(side*.21,.12,1.015),(.018,.018,.09),'purple','Hips',.004)
for x in [-.18,-.12,-.06,0,.06,.12,.18]:capsule('Hem_knit',(x,.192,.985),(x,.196,1.025),.0025,'thread','Hips')
capsule('Front_zipper',(0,-.135,1.055),(0,-.282,1.47),.005,'metal','Spine')

joints={}
for tag,side in [('L',-1),('R',1)]:
 shoulder=(side*.265,-.12,1.49);elbow=(side*.44,-.025 if side<0 else -.25,1.22);wrist=(side*.60,-.11 if side<0 else -.35,1.10)
 joints['UpperArm'+tag]=(shoulder,elbow);joints['Forearm'+tag]=(elbow,wrist)
 ell('Shoulder_'+tag,shoulder,(.105,.103,.10),'teal','UpperArm'+tag)
 capsule('Jacket_upper_sleeve_'+tag,shoulder,elbow,.099,'teal','UpperArm'+tag)
 capsule('Cream_lower_sleeve_'+tag,elbow,Vector(elbow).lerp(Vector(wrist),.68),.084,'cream','Forearm'+tag)
 capsule('Cuff_'+tag,Vector(elbow).lerp(Vector(wrist),.58),Vector(elbow).lerp(Vector(wrist),.74),.087,'teal','Forearm'+tag)
 capsule('Wrist_'+tag,Vector(elbow).lerp(Vector(wrist),.70),wrist,.049,'skin','Forearm'+tag)
 ell('Palm_'+tag,(wrist[0]+side*.02,wrist[1],wrist[2]-.045),(.055,.035,.073),'skin','Forearm'+tag)
 for k in range(4):
  x=wrist[0]+side*(-.025+k*.018);y=wrist[1]-.006
  capsule('Finger_'+tag+str(k),(x,y,wrist[2]-.065),(x+side*.013,y-.005,wrist[2]-.13+(abs(k-1.5)*.008)),.012,'skin','Forearm'+tag)
 capsule('Thumb_'+tag,(wrist[0]-side*.036,wrist[1]-.01,wrist[2]-.03),(wrist[0]-side*.06,wrist[1]-.025,wrist[2]-.075),.017,'skin','Forearm'+tag)

ell('Cargo_hip',(0,.04,.965),(.23,.165,.14),'pants','Hips')
for tag,side,foot_y in [('L',-1,-.36),('R',1,.35)]:
 hip=(side*.13,.045,.97);knee=(side*.26,-.20 if side<0 else .05,.61);ankle=(side*.08,foot_y,.29)
 joints['Thigh'+tag]=(hip,knee);joints['Shin'+tag]=(knee,ankle)
 capsule('Cargo_thigh_'+tag,hip,knee,.117,'pants','Thigh'+tag)
 capsule('Cargo_shin_'+tag,knee,ankle,.088,'pants','Shin'+tag)
 box('Cargo_pocket_'+tag,(side*.315,-.03 if side<0 else .11,.79),(.065,.18,.17),'pants','Thigh'+tag,.018)
 box('Pocket_flap_'+tag,(side*.352,-.03 if side<0 else .11,.86),(.014,.19,.045),'pants','Thigh'+tag,.009)
 ell('Pocket_fastener_'+tag,(side*.363,-.03 if side<0 else .11,.845),(.009,.012,.009),'metal','Thigh'+tag)
 ell('Knee_pad_'+tag,(knee[0],knee[1]-.078,knee[2]),(.099,.05,.11),'pad','Shin'+tag)
 box('Pad_stud_'+tag,(knee[0],knee[1]-.127,knee[2]),(.035,.012,.04),'metal','Shin'+tag,.008)
 joints['Foot'+tag]=(ankle,(ankle[0]-.20,foot_y,ankle[2]-.04))
 shoe=box('Sneaker_'+tag,(ankle[0]-.035,foot_y,.245),(.29,.17,.14),'coral','Foot'+tag,.045)
 box('Sneaker_sole_'+tag,(ankle[0]-.035,foot_y,.185),(.31,.18,.035),'sole','Foot'+tag,.014)
 box('Sneaker_toe_'+tag,(ankle[0]-.14,foot_y,.235),(.09,.175,.055),'sole','Foot'+tag,.025)
 box('Sneaker_side_panel_'+tag,(ankle[0]-.035,foot_y+.085,.255),(.16,.012,.055),'sole','Foot'+tag,.012)
 for k in range(3):
  box('Lace_'+tag,(ankle[0]-.07+k*.033,foot_y,.313),(.012,.10,.012),'sole','Foot'+tag,.004)
  capsule('Ankle_cuff_'+tag,Vector(knee).lerp(Vector(ankle),.86+k*.025),Vector(knee).lerp(Vector(ankle),.87+k*.025),.079,'pants','Shin'+tag)

# Armature: model pieces share one skinned mesh; real named bones allow runtime pose.
bpy.ops.object.armature_add(enter_editmode=True,location=(0,0,0));rig=bpy.context.object;rig.name='MetroSkaterRig'
eb=rig.data.edit_bones;eb.remove(eb[0]);bones={}
def bone(name,head,tail,parent=None):
 b=eb.new(name);b.head=head;b.tail=tail
 if parent:b.parent=bones[parent]
 bones[name]=b
bone('Hips',(0,.04,.95),(0,.01,1.10))
bone('Spine',(0,.01,1.10),(0,-.14,1.53),'Hips')
bone('Head',(0,-.14,1.53),(0,-.20,1.94),'Spine')
for name,(a,b) in joints.items():
 parent='Spine' if name.startswith('Upper') else 'UpperArm'+name[-1] if name.startswith('Fore') else 'Hips' if name.startswith('Thigh') else 'Shin'+name[-1] if name.startswith('Foot') else 'Thigh'+name[-1]
 bone(name,a,b,parent)
bpy.ops.object.mode_set(mode='OBJECT');bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();rider=bpy.context.object;rider.name='Skater_Skinned'
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.012);bpy.ops.object.mode_set(mode='OBJECT')
rider.parent=rig;mod=rider.modifiers.new('MetroSkaterSkin','ARMATURE');mod.object=rig

# Concave capsule-shaped deck, wood laminate, metal trucks and four wheels.
def deck(name,z,material):
 pts=[]
 for i in range(16):
  t=i*2*math.pi/16;pts.append((.225*math.cos(t),.67*math.sin(t),z+.045*abs(math.sin(t))**6))
 verts=pts+[(x,y,z-.035) for x,y,z in pts]
 faces=[tuple(range(16)),tuple(reversed(range(16,32)))]+[(i,(i+1)%16,(i+1)%16+16,i+16) for i in range(16)]
 me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);finish(o,name,material);return o
deck('Board_wood',.145,'wood');deck('Board_griptape',.152,'grip')
for side in [-1,1]:
 capsule('Deck_edge', (side*.218,-.48,.15),(side*.218,.48,.15),.008,'cyan',None)
for y in [-.43,.43]:
 box('Truck',(0,y,.095),(.33,.075,.06),'metal',None,.015)
 for x in [-.19,.19]:
  bpy.ops.mesh.primitive_cylinder_add(vertices=20,radius=.071,depth=.055,location=(x,y,.071),rotation=(0,math.pi/2,0));finish(bpy.context.object,'Wheel','cyan')
  bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.032,depth=.058,location=(x,y,.071),rotation=(0,math.pi/2,0));finish(bpy.context.object,'Wheel_hub','metal')

# Named board objects remain independent for airborne board-only tricks.
bpy.context.scene.unit_settings.system='METRIC'
bpy.ops.object.select_all(action='SELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'metro_skater.blend'))
bpy.ops.export_scene.gltf(filepath=str(OUT/'metro_skater.glb'),export_format='GLB',export_animations=False,export_skins=True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'metro_skater.fbx'),use_selection=False,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
summary={'objects':len(bpy.context.scene.objects),'bones':len(rig.data.bones),'rider_vertices':len(rider.data.vertices),'gltf':str(OUT/'metro_skater.glb'),'source':str(OUT/'metro_skater.blend'),'note':'Original scripted stylized first-pass model, not image reconstruction.'}
(OUT/'model_report.json').write_text(json.dumps(summary,indent=2),encoding='utf-8');print('METRO_MODEL_REPORT',json.dumps(summary))
