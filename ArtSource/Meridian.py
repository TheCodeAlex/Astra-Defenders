# Run in Blender through Blender MCP. The artist's active scene is never switched.
import bpy, math, random
from math import sin, cos, pi
from mathutils import Vector, Euler
from pathlib import Path
root=Path("D:/Unity/Codex/Astra Defenders")
target=root/"Assets/_Game/Resources/Forge"
scene=bpy.data.scenes.new("Meridian • relics")
mats=[]
for i,h in enumerate((target/"Palette.txt").read_text().strip().split()):
    m=bpy.data.materials.new("Astra %02d"%i)
    m.diffuse_color=[(int(h[j:j+2],16)/255.)**2.2 for j in (0,2,4)]+[1]
    mats.append(m)
rng=random.Random(741)
pick=rng.choice
V,F,C=[],[],[]
def face(ids,c):
    F.append(tuple(ids));C.append(c)
def solid(a,b,c):
    i=len(V); n=len(a)
    V.extend(a+b)
    face(reversed(range(i,i+n)),c);face(range(i+n,i+2*n),c)
    for k in range(n):
        j=i+k;t=i+(k+1)%n
        face((j,t,t+n,j+n),c)
def box(x,y,z,w,d,h,c,rx=0,ry=0,rz=0):
    r=Euler((rx,ry,rz)).to_matrix()
    def side(q):return [Vector((x,y,z))+r@Vector((a*w/2,b*d/2,q*h/2)) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    solid(side(-1),side(1),c)
def cone(x,y,z,a,b,h,c,n=8):
    def ring(r,z):return [(x+r*cos(k*2*pi/n),y+r*sin(k*2*pi/n),z) for k in range(n)]
    solid(ring(a,z),ring(b,z+h),c)
def gem(x,y,z,r,c):
    cone(x,y,z-r,.01,r,r,c,5);cone(x,y,z,r,.01,r,c,5)
def save(name,pos=(0,0,0),angle=0):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(V,[],F)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    obj.location=pos;obj.rotation_euler.z=angle
    for m in mats:mesh.materials.append(m)
    uv=mesh.uv_layers.new()
    with (target/(name+".obj")).open("w",encoding="ascii",newline="\n") as out:
        out.write("o "+name+"\n")
        for x,y,z in V:out.write("v %.4f %.4f %.4f\n"%(-x,z,y))
        for i in range(32):out.write("vt %.6f 0.5\n"%((i+.5)/32))
        for p,c in zip(mesh.polygons,C):
            p.material_index=c
            for k in p.loop_indices:uv.data[k].uv=((c+.5)/32,.5)
            out.write("f "+" ".join("%d/%d"%(i+1,c+1) for i in p.vertices)+"\n")
    print(name,len(F))
    V.clear();F.clear();C.clear()

# Radial masonry and gold tracery. The empty centre fits around the live beacon.
def radial(a,r,z,w,d,h,c,lean=0):
    box(r*sin(a),r*cos(a),z,w,d,h,c,lean,0,-a)
def course(radius,z,w,h,c,n=48):
    for j in range(n):
        a=j*2*pi/n
        radial(a,radius,z,2*radius*math.tan(pi/n)+.012,w,h,c)
for r,z,w,h,c in [(2.42,.51,.18,.18,0),(2.43,.62,.18,.075,7),(2.21,.86,.27,.15,6),(2.24,3.54,.21,.17,6),(2.28,3.71,.23,.09,7),(2.36,4.16,.19,.15,1),(2.37,4.27,.17,.059,7)]:
    course(r,z,w,h,c,24)
for j in range(12):
    a=pi*j/6
    radial(a,2.188,2.24,.58,.11,2.46,0)
    radial(a,2.252,2.24,.425,.075,2.14,12)
    radial(a,2.304,2.28,.157,.055,1.52,14)
    for z in [1.32,3.19]:gem(2.31*sin(a),2.31*cos(a),z,.207,7)
    for s in [-1,1]:
        t=a+s*.153
        for z,r,w,d,h,c in [(1.26,2.16,.195,.33,.79,2),(2.34,2.11,.14,.27,1.68,1),(3.34,2.17,.17,.35,.37,2),(.935,2.23,.264,.378,.14,7),(1.642,2.185,.199,.32,.11,6),(3.1,2.185,.2,.29,.12,7)]:
            radial(t,r,z,w,d,h,c)
    radial(a,2.37,4.67,.452,.091,.54,1)
    gem(2.44*sin(a),2.44*cos(a),4.67,.142,7)
save("MeridianKeep")
# Three dimensional astrolabe, concentric inlaid surfaces and compass points.
course(2.08,0,.115,.121,6,64)
course(2.13,0,.069,.061,7,64)
course(1.93,0,.05,.058,7,64)
for j in range(48):
    a=pi*j/24
    radial(a,2.015,0,.041,.19,.084,8 if j%3 else 14)
    if j%6:continue
    for radius,z,k in [(.237,.0,1),(.2,.07,7),(.169,.117,6)]:
        cone(2.069*sin(a),2.069*cos(a),z-.06,radius,radius,.12,k,8)
    gem(2.069*sin(a),2.069*cos(a),.177,.141,14 if j%12==0 else 8)
    if j%12==0:
        radial(a,2.30,0,.09,.43,.075,7)
        gem(2.47*sin(a),2.47*cos(a),0,.097,7)
save("MeridianDial",(0,0,6.41))
# A double-sided winged soul, suspended over a rotating sovereign.
def kite(x,y,z,rx,ry,rz,c):
    i=len(V)
    V.extend([(x,y,z-rz),(x,y,z+rz)]+[(x+rx*cos(j*pi/3),y+ry*sin(j*pi/3),z-.08*rz) for j in range(6)])
    for j in range(6):
        a=i+j+2;b=i+2+(j+1)%6
        face((i,b,a),c);face((i+1,a,b),c)
kite(0,0,0,.167,.167,.332,19)
kite(0,-.071,.019,.106,.127,.234,20)
kite(0,.071,.019,.106,.127,.234,20)
for s in [-1,1]:
    box(s*.174,0,-.091,.066,.094,.355,6,0,s*.508)
    box(s*.229,0,.053,.041,.064,.272,7,0,s*.52)
    gem(s*.295,0,.189,.061,8)
gem(0,0,-.31,.089,7)
save("AetherWisp",(4,0,1.44))
# A green faceted vessel with a raised white cross on both faces.
def oval(x,y,z,a,b,c,k,n=10):
    i=len(V)
    for j in range(7):
        phi=-1.52+j*3.04/6
        V.extend([(x+a*cos(phi)*cos(2*pi*q/n),y+b*cos(phi)*sin(2*pi*q/n),z+c*sin(phi)) for q in range(n)])
    face(reversed(range(i,i+n)),k)
    for j in range(6):
        for q in range(n):
            u=i+j*n+q;v=i+j*n+(q+1)%n
            face((u,v,v+n,u+n),k)
    face(range(i+6*n,i+7*n),k)

oval(0,0,0,.405,.326,.398,16,12)
for side in [-1,1]:
    for w,h in [(.51,.135),(.135,.51)]:
        box(0,.318*side,0,w+.047,.058,h+.047,15)
        box(0,.351*side,0,w,.05,h,27)
    for i in range(3):
        box(side*(.359+.048*i),0,.098+.073*i,.061,.092,.32-.042*i,7,0,side*(.56+.115*i))
for i in range(32):
    a=i*pi/16
    box(.437*sin(a),0,.437*cos(a),.092,.106,.054,7 if i%4 else 8,0,a)
for z in [-.44,.44]:
    gem(0,0,z,.102,6);gem(0,-.077,z,.068,17)
save("SpringVessel",(5,0,1))
# Two alternating rows of uneven volcanic teeth. Local radius never exceeds one.
for j in range(32):
    a=j*pi/16
    r=rng.uniform(.734,.898)
    h=rng.uniform(.096,.272) if j%2==0 else rng.uniform(.049,.139)
    for k in range(2):
        t=a+k*.061
        x,y=(r-k*.066)*sin(t),(r-k*.066)*cos(t)
        cone(x,y,-.034,.073,.046,h*.75,21 if j%2 else 1,5)
        cone(x,y,h*.75-.034,.046,.039,.015,11,5)
        cone(x,y,h*.75-.019,.039,.001,.252*h,0,5)
    radial(a,r-.099,.014,.032,.141,.027,28)
save("RiftFangs",(-4,0,0))
bpy.data.libraries.write(str(root/"ArtSource/Meridian.blend"),{scene},compress=True)
objs=list(scene.objects)
bpy.data.batch_remove(ids=[scene]+objs+[o.data for o in objs]+mats)
