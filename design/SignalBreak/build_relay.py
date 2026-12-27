"""Build the relay in Blender background mode. Units are meters. UV.x selects the light response."""
import bpy
import bmesh
import math
from pathlib import Path
from math import pi, sin, cos
from mathutils import Vector, Matrix

out = Path(__file__).resolve().parents[2] / 'Assets/SampleGameAssets/Actor/Prop/0001/Meshes/mdl_act_prop_0001_00.fbx'
out.parent.mkdir(parents=True, exist_ok=True)
scene = bpy.context.scene
if not bpy.app.background:
    raise RuntimeError('Use blender --background --factory-startup --python build_relay.py')
bpy.ops.wm.read_factory_settings(use_empty=True)
dark, iron, silver, white, gold, lamp, plasma, amber = range(8)
palette = ['14202b', '394f60', '8497a4', 'e1e7e1', 'f7a32c', '60edff', '37bfff', 'ffb438']
rotation = Matrix.Identity(3)
parts = []

def piece(points, faces, kind, bevel=0):
    # Keep a separate set of vertices per manufactured part.
    bm = bmesh.new()
    vs = [bm.verts.new(rotation @ Vector(v)) for v in points]
    for face in faces:
        bm.faces.new([vs[i] for i in face])
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    if bevel:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=1, affect='EDGES', clamp_overlap=True)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bm.verts.index_update()
    parts.append(([tuple(v.co) for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces], kind))
    bm.free()

def finish(name):
    vertices, faces, kinds = [], [], []
    for points, polys, kind in parts:
        start = len(vertices)
        vertices.extend(points)
        faces.extend(tuple(start + i for i in f) for f in polys)
        kinds.extend([kind] * len(points))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    uv = mesh.uv_layers.new(name='Surface')
    colors = mesh.color_attributes.new(name='Paint', type='BYTE_COLOR', domain='POINT')
    for i, k in enumerate(kinds):
        colors.data[i].color_srgb = [v/255 for v in bytes.fromhex(palette[k])] + [1]
    for loop in mesh.loops:
        kind = kinds[loop.vertex_index]
        uv.data[loop.index].uv = ({lamp:0.25, plasma:0.5, amber:0.75}.get(kind,0),0)
    obj = bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    print(name,len(faces),'triangles')
    parts.clear()

def prism(path, width, color, bevel=0, lateral=0):
    n=len(path)
    pts=[(r, lateral + d*width/2, z) for d in [-1,1] for r,z in path]
    sides=[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    piece(pts,[list(range(n)), list(range(n,2*n))]+sides,color,bevel)

def box(r,z,depth,width,height,color,bevel=0,lateral=0):
    prism([(r+depth*x/2,z+height*y/2) for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]], width,color,bevel,lateral)

def lathe(profile, kind, count=24, start=0, span=2*pi):
    n=len(profile)
    full = span==2*pi
    points=[]
    faces=[]
    for i in range(count+int(not full)):
        a=start+span*i/count
        points.extend((r*cos(a),r*sin(a),z) for r,z in profile)
    for i in range(count):
        m=i*n
        k=((i+1)%(count+int(not full)))*n
        for j in range(n):
            t=(j+1)%n
            faces.append((m+j,m+t,k+t,k+j))
    if not full:
        faces += [list(range(n)),list(range(n*count,n*count+n))]
    piece(points,faces,kind)

def strip(r,z,w,h,kind,*args):
    lathe([(r-w,z),(r,z),(r,z+h),(r-w,z+h)],kind,*args)

# Layered dock, four outrigger feet and armored aerials.
lathe([(.05,.01),(1.33,.01),(1.33,.10),(1.20,.22),(.05,.22)],dark,16)
strip(1.29,.12,.05,.034,gold,16)
lathe([(.1,.21),(1.13,.21),(1.13,.4),(.95,.53),(.1,.53)],iron,16)
strip(1.136,.29,.04,.068,lamp,16)
strip(.91,.51,.27,.07,dark)
strip(.84,.565,.14,.055,silver)
strip(.68,.525,.43,.045,lamp)
strip(.46,.54,.38,.10,dark)
strip(.38,.635,.25,.025,plasma)
for i in range(12):
    a=i*pi/6
    strip(1.21,.22,.15,.22,iron if i%3 else white,2,a-.172,.344)
    strip(.95,.525,.09,.055,gold if i%3 else white,2,a-.205,.41)
for i in range(4):
    rotation=Matrix.Rotation(pi/4+i*pi/2,3,'Z')
    prism([(.92,.02),(1.66,.02),(1.66,.16),(1.28,.52),(.92,.55)],.48,dark,.035)
    prism([(1.10,.21),(1.54,.21),(1.27,.54),(1.02,.54)],.52,white,.025)
    box(1.58,.165,.155,.35,.05,gold)
    # Swept forks, exposed power bus, inner light, upper antenna.
    prism([(.91,.37),(1.30,.37),(1.46,1.49),(1.35,2.59),(1.16,2.43),(1.20,1.47)],.33,dark,.028)
    prism([(1.035,.60),(1.09,.62),(1.245,1.45),(1.19,2.32),(1.145,2.22),(1.17,1.46)],.356,lamp)
    prism([(1.21,.52),(1.37,.49),(1.50,1.33),(1.37,1.58),(1.22,1.39)],.435,white,.026)
    prism([(1.34,1.66),(1.50,1.42),(1.39,2.66),(1.28,2.76)],.365,silver,.018)
    prism([(1.375,1.79),(1.49,1.58),(1.42,2.42),(1.326,2.55)],.39,white,.015)
    prism([(1.325,2.53),(1.422,2.42),(1.393,2.72),(1.302,2.80)],.397,gold,.012)
    box(1.335,2.85,.062,.12,.29,iron)
    box(1.335,3.005,.069,.13,.07,amber)
    prism([(1.307,.72),(1.40,.69),(1.489,1.30),(1.397,1.39)],.227,dark,.013)
    for j in range(5):
        box(1.422+j*.014,.84+.1*j,.026,.185,.038,lamp if j==4 else iron)
    for sign in [-1,1]:
        box(1.355,1.43,.18,.034,.18,dark,.02,sign*.226)
        box(1.355,1.43,.10,.04,.10,gold,0,sign*.24)
        prism([(1.16,.76),(1.23,.75),(1.26,.93),(1.19,.94)],.014,gold,0,sign*.22)
    box(1.206,.46,.362,.51,.138,gold,.019)
    box(1.265,.6,.25,.53,.104,iron,.014)
finish('Dock')

# Floating faceted power cell, armored end caps and segmented transmission rings.
rotation=Matrix.Identity(3)
lathe([(.015,.845),(.21,.985),(.505,1.52),(.505,1.98),(.22,2.65),(.012,2.88)],plasma,8)
for i in range(8):
    rotation=Matrix.Rotation((i+.5)*pi/4,3,'Z')
    prism([(.20,.944),(.49,1.5),(.49,2.02),(.20,2.715),(.538,2.02),(.538,1.5)],.043,lamp)
    if i%2==0:
        prism([(.23,.99),(.53,1.54),(.62,1.64),(.59,1.42),(.32,1.04)],.23,iron,.016)
        prism([(.242,2.63),(.522,1.974),(.625,1.87),(.58,2.15),(.33,2.57)],.23,white,.014)
        prism([(.483,2.18),(.59,2.025),(.526,2.21)],.244,gold)
rotation=Matrix.Identity(3)
for z in [1.0,2.57]:
    strip(.375,z,.18,.105,dark,12)
    strip(.39,z+.04,.032,.044,gold,12)
for i in range(6):
    a=i*pi/3
    strip(.84,1.735,.08,.056,lamp,5,a,.84)
    strip(.86,1.71,.095,.10,iron,2,a,.17)
    strip(.864,1.718,.104,.084,white,2,a+.03,.09)
    strip(.79,2.73,.12,.068,silver,5,a,.86)
    strip(.804,2.74,.024,.043,lamp,4,a+.05,.73)
    strip(.73,2.798,.09,.058,gold,2,a,.16)
strip(.22,2.74,.19,.142,iron,12)
strip(.188,2.882,.17,.075,lamp,12)
finish('Transmitter')
bpy.ops.export_scene.fbx(filepath=str(out),object_types={'MESH'},use_mesh_modifiers=False,bake_space_transform=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',colors_type='SRGB',bake_anim=False,use_custom_props=False)
