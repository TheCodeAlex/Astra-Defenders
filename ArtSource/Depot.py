# Run in Blender through Blender MCP. The artist's active scene is never switched.
import bpy, math, random
from math import sin, cos, pi
from mathutils import Vector, Euler
from pathlib import Path
root=Path("D:/Unity/Codex/Astra Defenders")
target=root/"Assets/_Game/Resources/Forge"
scene=bpy.data.scenes.new("Astra • South warehouse")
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
    assert len(mesh.polygons)==len(C) and not mesh.validate(), name
    V.clear();F.clear();C.clear()


def shaft(a,b,r,s,c,n=8):
    a,b=Vector(a),Vector(b)
    axis=(b-a).normalized()
    u=axis.orthogonal().normalized()
    v=axis.cross(u)
    rays=[u*cos(2*pi*i/n)+v*sin(2*pi*i/n) for i in range(n)]
    solid([a+r*d for d in rays],[b+s*d for d in rays],c)

def sweep(path,radii,colors,n=7):
    for i,(a,b) in enumerate(zip(path,path[1:])):
        shaft(a,b,radii[i],radii[i+1],colors[i%len(colors)],n)

def blade(a,b,w,c,d=None):
    a,b=Vector(a),Vector(b)
    axis=(b-a).normalized()
    side=axis.cross(Vector((0,1,0))).normalized()
    front=side.cross(axis)
    i=len(V)
    mid=a.lerp(b,.41)
    V.extend([a,mid+side*w,b,mid-side*w,mid+front*w*.58,mid-front*w*.58])
    for k in range(4):
        t=i+(k+1)%4
        face((i+k,t,i+4),c if k<2 or d==None else d)
        face((t,i+k,i+5),c)

def jewel(x,y,z,r,metal,inner,core):
    for i,(size,col) in enumerate([(1,metal),(.8,inner),(.57,core)]):
        blade((x,y+i*r*.21,z-size*r),(x,y+i*r*.21,z+size*r),r*size*.78,col)

def depot():
    # The market bell and the cube in the pediment mark the southern warehouse.
    box(0,0,.24,6.32,4.52,.62,1)
    box(0,0,1.99,5.97,4.14,3.09,24)
    box(0,0,3.52,6.4,4.51,.39,5)
    box(0,0,3.71,6.54,4.64,.12,7)
    for i in range(-4,5):
        h=2.345-abs(i)*.45
        box(i*.68,0,3.75+h/2,.67,4.14,h,22 if i%2 else 5)
    for i in range(3):
        box(0,2.52-i*.23,.09+.105*i,3.34-.18*i,.96,.207,2 if i<2 else 3)
    for s in [-1,1]:
        for x in [1.32,2.83]:
            box(x*s,2.15,1.96,.29,.47,3.39,5)
            box(x*s,2.4,1.96,.112,.085,3.18,23)
            for z,c in [(.46,2),(.79,6),(3.04,7),(3.31,22)]:box(x*s,2.15,z,.445,.64,.23,c)
        # Leaded windows and brackets.
        box(2.07*s,2.11,2.08,1.16,.19,1.91,22)
        box(2.07*s,2.23,2.08,.879,.146,1.66,29)
        for z in [1.56,2.05,2.54]:box(2.07*s,2.33,z,1.02,.08,.079,6)
        for u in [-1,1]:box((2.07+.168*u)*s,2.33,2.08,.064,.08,1.77,5)
        for j in range(4):
            box(s*(.139+.268*j),2.185,1.74,.253,.207,2.82,22 if j%2 else 5)
        for z in [.74,2.56]:
            box(.59*s,2.32,z,1.14,.122,.163,1)
            for j in range(3):gem(s*(.26+.32*j),2.43,z,.082,7)
        box(s*.58,2.32,1.64,.15,.13,1.94,23,ry=s*.44)
        box(0,2.24,3.27,2.54,.34,.158,22)
        box(s*2.37,2.35,3.69,2.15,.22,.21,5,ry=-.5*s)
        # Deep teal shingles, pale ridges, brass ornaments.
        for j in range(8):
            x=s*(.25+.447*j)
            z=6.37-.347*j
            for k in range(9):
                box(x,(k-4)*.624,z,.73,.604,.22,pick([12,30,30,13]),ry=s*.658)
            box(x,2.83,z,.72,.24,.31,5,ry=s*.658)
            box(x,2.976,z+.062,.72,.065,.132,7,ry=s*.658)
        box(s*3.53,0,3.79,.245,5.9,.331,6)
        jewel(s*3.49,2.96,3.8,.296,7,1,14)
        # Stone corners and hanging lamps.
        for j in range(4):
            box(s*3,1.64-j*1.12,1.96,.2,.19,3.33,22)
        box(s*1.42,2.72,3.31,.16,1.34,.14,5)
        for z,r,h,c in [(2.27,.184,.12,6),(2.39,.189,.424,29),(2.81,.248,.12,7),(2.93,.038,.41,0)]:
            cone(s*1.42,3.19,z,r,r,h,c,6)
        for j in range(4):
            x=s*(2.03+.14*(j%2))
            y=2.66+(j%2)*.81
            z=.44+.82*(j//2)
            if j==3 and s==1:continue
            box(x,y,z,.77,.77,.8,22)
            for u in [-1,1]:
                box(x+u*.318,y+.404,z,.094,.084,.813,6)
                box(x,y+.404,z+.324*u,.81,.079,.084,23)
                box(x,y+.44,z,.078,.073,.83,24,ry=u*pi/4)
    for k in range(5):box(0,1.24*k-2.42,6.53,.39,1.21,.249,6)
    for z,r,h,c in [(6.6,.24,.22,7),(6.82,.111,.52,5)]:cone(0,2.59,z,r,r,h,c)
    gem(0,2.59,7.36,.196,14)
    jewel(0,2.47,1.67,.531,7,0,14)
    # Gilt coffer sign on a dark timber shield.
    shaft((0,2.08,4.56),(0,2.56,4.56),1.01,1.01,6,8)
    shaft((0,2.57,4.56),(0,2.64,4.56),.91,.91,12,8)
    box(0,2.71,4.56,1.25,.16,.89,7)
    box(0,2.815,4.56,1.075,.062,.741,22)
    for x in [-.36,.36]:box(x,2.87,4.56,.122,.087,.89,8)
    box(0,2.91,4.68,1.25,.08,.09,7)
    jewel(0,2.98,4.53,.23,7,0,14)
    save("HavenDepot")

try:
    depot()
    bpy.data.libraries.write(str(root/"ArtSource/Depot.blend"),{scene},compress=True)
    print("HavenDepot faces",len(scene.objects[0].data.polygons))
finally:
    objs=list(scene.objects)
    bpy.data.batch_remove(ids=[scene]+objs+[o.data for o in objs]+mats)
