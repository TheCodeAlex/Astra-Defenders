# Run in Blender through Blender MCP. The artist's active scene is never switched.
import bpy, math, random
from math import sin, cos, pi
from mathutils import Vector, Euler
from pathlib import Path
root=Path("D:/Unity/Codex/Astra Defenders")
target=root/"Assets/_Game/Resources/Forge"
scene=bpy.data.scenes.new("Starfall • village")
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
def keg(x,y):
    cone(x,y,0,.37,.45,.53,5,10);cone(x,y,.53,.45,.37,.53,22,10)
    for z,r in [(.15,.413),(.5,.46),(.88,.412)]:cone(x,y,z,r,r,.08,1,10)
    cone(x,y,1.06,.35,.35,.02,23)
def lantern(x,y,z):
    cone(x,y,z,.29,.2,.11,5,6);cone(x,y,z+.11,.17,.23,.43,29,6)
    cone(x,y,z+.54,.31,.05,.27,6,6);gem(x,y,z+.83,.09,7)
def shop(id,roof,accent):
    box(0,0,1.83,6,4.4,3.55,24)
    box(0,0,.31,6.17,4.56,.62,25)
    for x in [-3,-1,1,3]:
        box(x,0,1.94,.21,4.66,3.87,5)
        box(x,-2.36,.41,.35,.3,.81,2)
    for z in [.72,2.7,3.56]:box(0,0,z,6.36,4.65,.18,22)
    for s in [-1,1]:
        for x in [-1.34,1.34]:
            box(3.05*s,x,1.8,.14,1.16,1.64,5)
            box(3.14*s,x,1.8,.08,.91,1.36,8)
            box(3.2*s,x,1.8,.07,.08,1.36,22)
        box(2*s,-2.27,1.74,1.49,.18,1.69,5)
        for a in [-1,1]:
            for b in [-1,1]:box(2*s+a*.31,-2.38,1.75+b*.35,.54,.07,.61,29 if id!=0 else 14)
        box(2*s,-2.51,.99,1.57,.45,.31,22)
        for k in range(7):
            x=s*2+(k-3)*.21
            gem(x,-2.52,1.21,.19,16);gem(x,-2.55,1.34,.1,pick([10,8,11,20]))
    box(0,-2.3,1.38,1.83,.19,2.74,21)
    for i in range(7):box((i-3)*.218,-2.42,1.27,.20,.09,2.47,22 if i%2 else 23)
    for z in [.45,2.14]:box(0,-2.51,z,1.6,.12,.15,5)
    gem(.52,-2.57,1.22,.13,7)
    for i in range(3):box(0,-2.47-i*.33,.06,2.33+i*.26,.48,.54-.17*i,26)
    for s in [-1,1]:
        box(1.43*s,0,4.4,3.36,4.4,.22,5,0,s*.60)
        box(1.35*s,0,4.44,2.8,4.39,1.66,23)
        for j in range(7):
            x=(j+.46)*.51
            for k in range(8):
                box(s*x,(k-3.5)*.705,6.04-.69*x+rng.uniform(-.03,.03),.78,.685,.17,pick(roof),0,s*.60)
        box(s*1.78,-2.87,4.82,4.44,.24,.25,5,0,s*.60)
        box(s*1.78,-3.01,4.85,4.44,.05,.055,7,0,s*.60)
    box(0,0,6.1,.38,6,.29,5)
    box(0,0,4.61,1.64,4.52,1.72,24)
    box(2,1.1,5.08,.88,.87,2.68,25)
    box(2,1.1,6.41,1.06,1.02,.24,21)
    for a,c in [(.99,5),(.77,7),(.56,accent)]:box(0,-2.9-a*-.13,4.61,a,.10,a,c,0,pi/4)
    for s in [-1,1]:
        box(s*2.88,-3.43,1.61,.14,.15,3.25,5)
        lantern(s*2.88,-3.5,2.14)
    for i in range(11):
        c=accent if i%2==0 else 8
        box((i-5)*.56,-2.94,3.34,.556,1.68,.09,c,.31)
        box((i-5)*.56,-3.72,2.96,.556,.08,.31,c)
    keg(-3.33,-2.98);keg(-2.51,-3.43)
    # A stone chimney cap and contrasting half-timbering in the gable
    for s in [-1,1]:
        box(s*1.52,-2.36,4.27,1.75,.12,.17,5,0,s*.69)
    for k in range(3):box(2,1.1,5.69+k*.25,.93,.92,.07,2)
    if id==1:
        for z,w in [(.22,.75),(.67,.46),(1,1.32)]:box(1.98,-3.35,z,w,.73,.38,1)
        for i in range(5):gem(1.92+rng.uniform(-.44,.44),-3.34,1.22,.19,28)
    else:
        box(2,-3.36,.5,1.7,.88,1,22)
        box(2,-3.36,1.01,1.89,1,.14,5)
        for j in range(4):
            x=1.36+j*.4
            cone(x,-3.36,1.1,.16,.18,.31,pick([18,13,10,19]) if id==0 else 6)
            cone(x,-3.36,1.41,.096,.086,.14,8)
shop(0,[18,19,18],19);save("HavenSchool",(-8.5,5.1,0),.43)
shop(1,[9,10,9],10);save("HavenSmith",(8.5,5.1,0),-.43)
shop(2,[12,13,12],13);save("HavenInn",(0,12,0))
for i,(r,c) in enumerate([(2.81,1),(2.62,6),(2.54,2),(2.21,7),(2.13,0)]):
    cone(0,0,i*.101,r,r-.04,.104,c,32)
for i in range(32):
    a=pi*i/16
    for r,w,d,h,c in [(2.02,.405,.48,.42,1 if i%2 else 2),(1.8,.36,.53,.08,14),(2.27,.46,.54,.09,7)]:
        box(r*sin(a),0,2.59+r*cos(a),w,d,h,c,0,a)
    if i%4==0:
        for e,c in [(.61,6),(.45,7),(.28,14)]:
            box(2.12*sin(a),-.56+e*.39,2.59+2.12*cos(a),e,.16,e,c,0,a+pi/4)
for s in [-1,1]:
    for z,r,t,h,c in [(0,.68,.49,.59,0),(.59,.53,.37,.26,7),(.85,.38,.28,1.6,2),(2.45,.38,.5,.18,6),(2.63,.43,.33,.15,7)]:
        cone(2.48*s,0,z,r,t,h,c,6)
    gem(s*2.48,0,3.31,.45,14)
save("HavenGate")
# Flagstones, radial inlay, turf and flower beds
box(0,0,-.31,90,90,.5,15)
for i in range(-19,20):
    for j in range(-18,20):
        x=i*.75+(j%2)*.375;y=j*.62
        r=math.hypot(x,y)
        if r<4.64 or (abs(x)<2.06 and abs(y)<12) or (abs(y-.55)<1.86 and abs(x)<10):
            c=pick([25,26,26,3]) if r<4.68 else pick([26,26,26,25,26])
            box(x,y,-.089+rng.uniform(-.009,.009),.72,.59,.16,c,0,0,rng.uniform(-.038,.038))
        elif abs(y)<12 and abs(x)<12:
            box(x,y,-.1,.77,.64,.14,16)
            if rng.random()<.28:
                for k in range(3):
                    cone(x+rng.uniform(-.22,.22),y,.0,.08,.008,rng.uniform(.13,.35),pick([15,16,17]),3)
                if rng.random()<.5:gem(x,y,.23,.09,pick([8,10,20,7]))
# A small apple seller's cart to the west and sacks of grain by the fence
for x,y in [(-6,-3.6),(5.84,-3.92)]:
    box(x,y,.49,1.78,.81,.76,22)
    for j in range(4):box(x,y-.43,.25+.18*j,1.87,.06,.12,23)
    for s in (-1,1):box(x+s*.88,y,.59,.08,.91,.94,5)
    for j in range(6):
        for k in range(3):gem(x+(j-2.5)*.274,y+(k-1)*.25,.94+rng.uniform(-.05,.08),.17,pick([10,11,10]) if x<0 else pick([6,7,8]))
for i in range(56):
    a=2*pi*i/56
    for radius,c in [(4.42,6),(4.59,1),(3.23,7)]:
        box(radius*sin(a),radius*cos(a),.002,radius*.108,.109,.04,c,0,0,-a)
    if i%7==0:box(3.83*sin(a),3.83*cos(a),.009,.49,.49,.04,7,0,0,pi/4-a)
for s in [-1,1]:
    for x,y in [(6.88,-4.97),(8.63,-1.62),(4.52,6.17),(2.62,-9.41)]:
        cone(x*s,y,0,.37,.22,.46,1)
        cone(x*s,y,.46,.115,.095,1.67,5)
        for z in [.54,1.8,2.13]:cone(x*s,y,z,.16,.17,.1,7)
        lantern(x*s,y,2.2)
    for i in range(8):
        x=s*(4.88+i*.89)
        box(x,-5.1,.51,.155,.14,1.1,22)
        for z in [.36,.86]:box(x,-5.1,z,.91,.095,.12,23)
        if i%2==1:keg(x,-5.76)
save("HavenSquare")
for s in [-1,1]:
    for x,y in [(11,-7),(13,-4),(14,2),(14,8),(10,11),(6,12),(12,-11),(17,-1),(19,5),(16,12),(8,17),(2,18),(11,-15),(16,-15)]:
        x=s*x
        h=rng.uniform(3.7,8.48)
        cone(x,y,-.1,.42,.18,h*.72,5)
        for i in range(4):cone(x,y,h*(.18+i*.16),h*(.35-.048*i),.02,h*.41,[15,16,15,16][i],9)
        for i in range(4):
            gem(x+rng.uniform(-1.6,1.6),y+rng.uniform(-1.3,1.3),.15,rng.uniform(.5,1.2),pick([15,16,25]))
    for i in range(12):
        a=i*pi/12
        cone(26*s*sin(a),26*cos(a),-2,9,.5,rng.uniform(8,19),pick([1,2,12]),6)
save("HavenPines")
bpy.data.libraries.write(str(root/"ArtSource/Starfall.blend"),{scene},compress=True)
objs=list(scene.objects)
bpy.data.batch_remove(ids=[scene]+objs+[o.data for o in objs]+mats)
