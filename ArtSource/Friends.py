# Run in Blender through Blender MCP. The artist's active scene is never switched.
import bpy, math, random
from math import sin, cos, pi
from mathutils import Vector, Euler
from pathlib import Path
root=Path("D:/Unity/Codex/Astra Defenders")
target=root/"Assets/_Game/Resources/Forge"
scene=bpy.data.scenes.new("Friends of Astra")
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

# Round facets, shoulder pivots, and layered enamel. Positive Y becomes forward in Unity.
def ball(x,y,z,a,b,h,c,n=10):
    last=None
    for level,r in [(-1,.35),(-.67,.81),(-.08,1),(.48,.94),(.86,.61),(1,.27)]:
        row=[]
        for j in range(n):
            t=(j+.5)*2*pi/n
            row.append(len(V));V.append((x+a*r*cos(t),y+b*r*sin(t),z+level*h))
        if last is None: face(reversed(row),c)
        else:
            for j in range(n): face((last[j-1],last[j],row[j],row[j-1]),c)
        last=row
    face(last,c)
def badge(points,y,d,c):
    # Convex outline in the XZ plane, counterclockwise as seen from -Y.
    if sum(x*z1-x1*z for (x,z),(x1,z1) in zip(points,points[1:]+points[:1]))<0: points=points[::-1]
    solid([(x,y,z) for x,z in points],[(x,y-d,z) for x,z in points],c)
def eye(s,y,z,x=.118,r=.047):
    ball(s*x,y,z,r,.034,r*1.21,0,8)
    ball(s*x-.012,y+.031,z+.016,r*.31,.009,r*.32,27,6)
def feet(prefix,color,paw,r,h,d,x):
    for j in [-1,1]:
        ball(0,0,-h*.43,r,r*1.14,h*.57,color,8)
        ball(0,.026,-h+.069,r*1.12,r*1.42,.073,paw,8)
        save(prefix+("Fore" if j>0 else "Hind"),(x,j*d,h))
def scarf(y,z,a,b,c):
    ball(0,y,z,a,b,.09,c)
    badge([(0,z-.128),(.09,z),(0,z+.066),(-.09,z)],y+b+.025,.07,7)
    gem(0,y+b+.019,z-.024,.053,14)
# Kit, the striped courier.
ball(0,-.045,.375,.235,.375,.224,6)
ball(0,.158,.39,.21,.194,.217,27)
for j in range(3): box(0,-.23+.109*j,.564,.26,.058,.044,5,rx=-.26+.26*j)
scarf(.18,.50,.233,.215,10)
ball(0,.214,.717,.325,.267,.266,6,12)
for s in [-1,1]:
    badge([(s*.085,.891),(s*.282,1.108),(s*.31,.789)],.298,.162,6)
    badge([(s*.154,.896),(s*.26,1.042),(s*.269,.852)],.31,.025,11)
    ball(.086*s,.44,.642,.137,.075,.088,27)
    eye(s,.451,.755)
    for j in range(2):box(.29*s,.203,.70+.083*j,.049,.156,.036,5,rx=.2)
for i in [-1,0,1]:box(i*.072,.398,.91-.026*abs(i),.032,.04,.098,5,rx=.62)
badge([(-.051,.695),(.051,.695),(0,.648)],.533,.035,9)
save("KitCoat")
feet("Kit",6,27,.079,.304,.197,.132)
for j in range(8):
    ball(0,-.069*j,.025*j+.009*j*j,.077,.102,.107,27 if j>5 else (5 if j in [2,5] else 6),8)
save("KitTail",(0,-.32,.427))
# Bor, cinnamon bear with cream blaze.
ball(0,-.03,.453,.342,.462,.302,22,12)
ball(0,.274,.464,.274,.218,.241,24)
scarf(.244,.566,.319,.262,12)
ball(0,.293,.795,.385,.318,.322,22,12)
for s in [-1,1]:
    ball(s*.271,.231,1.028,.138,.093,.149,21)
    ball(s*.275,.297,1.028,.086,.051,.098,23)
    eye(s,.564,.84,.151,.052)
    box(s*.158,.551,.93,.108,.031,.023,21,ry=s*.16)
ball(0,.578,.725,.196,.134,.141,24)
ball(0,.696,.776,.098,.049,.06,0)
box(0,.711,.716,.013,.012,.044,21)
ball(0,-.473,.498,.102,.098,.102,21)
save("BorCoat",(2,0,0))
feet("Bor",22,21,.117,.36,.25,2.188)
# Luna, indigo owl with amber irises and two separate pinions.
ball(0,0,0,.291,.26,.353,18,12)
ball(0,.125,-.028,.238,.166,.268,4)
for s in [-1,1]:
    ball(s*.146,.159,.178,.184,.128,.187,24)
    ball(s*.145,.274,.195,.112,.048,.12,7)
    eye(s,.301,.194,.145,.075)
    badge([(s*.032,.293),(s*.327,.467),(s*.256,.283)],.214,.172,19)
    for j in range(3):box(s*(.055+.013*j),.292-.016*j,-.05-.065*j,.105,.018,.034,3,ry=-.5*s)
    ball(.127*s,.046,-.325,.069,.113,.054,7,8)
badge([(0,.026),(.058,.136),(-.058,.136)],.339,.061,6)
for i in [-1,0,1]:box(.093*i,-.232,-.219,.096,.32,.052,19,rx=.46,rz=i*.14)
save("LunaCoat",(-2,0,1))
for s in [-1,1]:
    ball(.132*s,0,0,.226,.183,.062,19)
    for j in range(5):
        d=.465-.047*j
        box(d*.73*s,.115-j*.072,-.02-.015*j,d,.103,.057,18 if j%2==0 else 19,ry=s*.08,rz=-s*j*.117)
        box(d*1.093*s,.115-j*.072-.027*j,-.031-.013*j,.056,.104,.062,20 if j==0 else 3,rz=-s*j*.117)
    save("LunaLeft" if s<0 else "LunaRight",(-2+.214*s,0,1.054))
# One uninterrupted surface for each feather. Separate depths prevent z-fighting.
for s in [-1,1]:
    for j in range(3):
        top=1.006+.066*j
        outer=.315+.044*j
        badge([(s*.041,.868+j*.035),(s*(outer-.039),top-.072),(s*outer,top),(s*.125,.951+j*.043)],
            .580+.027*j,.064,6+j)
    # Tiny drop hangs outside the moving brim rather than piercing it.
    box(s*.831,0,.498,.018,.019,.182,7)
    gem(s*.831,0,.387,.059,14)
for y,z,w,h,c in [(.674,.942,.125,.159,7),(.709,.942,.088,.117,12),(.741,.942,.069,.096,14)]:
    badge([(-w,z),(0,z-h),(w,z),(0,z+h)],y,.076,c)
save("MoonCrest",(0,2,0))
bpy.data.libraries.write(str(root/"ArtSource/Friends.blend"),{scene},compress=True)
objs=list(scene.objects)
bpy.data.batch_remove(ids=[scene]+objs+[o.data for o in objs]+mats)
