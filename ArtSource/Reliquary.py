# Run in Blender through Blender MCP. The artist's active scene is never switched.
import bpy, math, random
from math import sin, cos, pi
from mathutils import Vector, Euler
from pathlib import Path
root=Path("D:/Unity/Codex/Astra Defenders")
target=root/"Assets/_Game/Resources/Forge"
scene=bpy.data.scenes.new("Astra • Reliquary")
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
def item(name):
    i=len(scene.objects)
    save('Cache'+name,((i%5)*2.45-4.9,4+(i//5)*2.6,0))

def treasures():
    for x,z in [(-.32,.34),(.32,.34),(0,.88)]:
        def log(t):return (x+t*.33,t*.81,z+t*.15)
        shaft(log(-1),log(1),.337,.33,22,10)
        for t in [-.59,.48]:shaft(log(t),log(t+.13),.35,.35,6,10)
        for j,c in enumerate([24,23,24,5]):
            shaft(log(1+j*.018),log(1.02+j*.018),.292-j*.072,.292-j*.072,c,10)
    item('Wood')
    for x,y,z,r in [(0,-.17,.54,.73),(-.49,.19,.31,.44),(.44,.24,.31,.47)]:
        cone(x,y,z-r*.65,r*.74,r,r*.75,1,6)
        cone(x,y,z+.1*r,r,r*.43,r*.68,2,6)
        for i in range(4):
            a=1+i*1.65
            gem(x+cos(a)*r*.58,y+sin(a)*r*.58,z+.44*r,r*.424,7 if i%2 else 6)
    item('Ore')
    for i in range(3):
        x,y,z=(-.46,0,.24) if i==0 else (.46,0,.24) if i==1 else (0,-.08,.72)
        box(x,y,z,.88,1.08,.44,25 if i==1 else 2,rz=.14*i)
        box(x,y,z+.204,.83,1.04,.086,3,rz=.14*i)
        for j in range(2):box(x-.18+.32*j,y+.549,z,.125,.02,.2,1,ry=.67)
    item('Stone')
    for i in range(7):
        a=i*pi/3
        p=Vector((cos(a),sin(a),0)) if i<6 else Vector()
        t=p*.68+Vector((0,0,.8+.32*(i%2) if i<6 else 1.84))
        sweep([p*.26,t*.68,t],[.24,.21,.009],[18 if i%2 else 19,20],5)
    item('Crystal')
    for i in range(-2,3):
        tip=(i*.39,.072*abs(i),1.78-.41*abs(i))
        blade((0,0,.09),tip,.24,16,17)
        shaft((0,.07,0),(.88*tip[0],tip[1]+.1,.78*tip[2]),.04,.01,24,4)
    cone(0,0,.13,.21,.25,.13,7)
    item('Herb')
    shaft((0,0,0),(.12,0,1.17),.065,.038,16)
    for s in [-1,1]:blade((.06,0,.23),(.68*s,0,.59),.17,16,17)
    for i in range(8):
        a=i*pi/4
        blade((.12,0,1.06),(.12+.78*sin(a),.12,1.06+.78*cos(a)),.22,19,20)
    gem(.12,.25,1.06,.31,29)
    item('Flower')
    for s in [-1,1]:
        sweep([(0,0,.93),(.43*s,0,.52),(.46*s,.04,.22),(.71*s,0,.03)],[.24,.19,.099,.01],[22,23,24])
        blade((0,0,1.15),(.56*s,0,1.65),.23,16,17)
        gem(s*.17,.32,1,.063,14)
    cone(0,0,.68,.33,.41,.47,23)
    cone(0,0,1.15,.41,.19,.22,22)
    item('Root')
    for z,a,b,h,c in [(0,.46,.74,.38,22),(.38,.74,.49,.5,23),(.88,.49,.68,.18,24),(.89,.55,.55,.082,6)]:
        cone(0,0,z,a,b,h,c,10)
    for i in range(15):
        a=i*2.4
        gem(cos(a)*.5*i/15,sin(a)*.5*i/15,1.31-.018*i,.18,7 if i%2 else 8)
    jewel(0,.66,.54,.32,5,6,17)
    item('Seed')
    for life in [True,False]:
        n=10 if life else 6
        liquid=16 if life else 10
        bright=17 if life else 11
        for z,a,b,h,c in [(0,.38,.55,.13,6),(.13,.55,.68,.4,liquid),(.53,.68,.62,.22,bright),
                          (.75,.62,.26,.36,3),(1.11,.26,.26,.19,4),(1.28,.34,.34,.17,7),(1.45,.21,.25,.21,22),
                          (1.66,.25,.25,.04,24),(.74,.67,.67,.055,8)]:
            cone(0,0,z,a,b,h,c,n)
        if life:
            box(0,.684,.47,.44,.066,.15,27)
            box(0,.684,.47,.15,.07,.45,27)
        else:
            for s in [-1,1]:
                sweep([(.48*s,0,.72),(.79*s,0,.96),(.69*s,0,1.47)],[.21,.16,.008],[9,28])
            blade((-.24,.679,.23),(.24,.679,.69),.15,29,8)
        item('Potion' if life else 'Elixir')
    arc=[(-.36,0,.04),(-.67,0,.53),(-.55,0,1.04),(-.21,0,1.36),(.26,0,1.38),(.62,0,1.14),(.59,0,.62),(.31,0,.35)]
    for i,(p,q) in enumerate(zip(arc,arc[1:])):
        r=.36-.038*i
        shaft(p,q,r,.01 if i==6 else r*.82,[18,9,10,9,10,6,7][i],7)
        shaft(p,Vector(p).lerp(Vector(q),.2),r*1.1,r,7,7)
    gem(.35,0,.12,.12,17)
    item('Chitin')
    for ice in [True,False]:
        for s in [-1,1]:
            if ice:
                sweep([(0,0,.14),(.33*s,0,1.01),(.32*s,0,1.48)],[.045,.52,.06],[31,14],6)
                blade((0,.07,.05),(.96*s,.09,.96),.19,3,27)
            else:
                sweep([(0,0,0),(.43*s,0,.49),(.61*s,0,.86),(.48*s,0,1.45)],[.26,.34,.22,.006],[0,9,28])
        if not ice:blade((0,0,.16),(-.19,0,1.98),.45,11,28)
        jewel(0,.42,.71,.64,30 if ice else 10,13 if ice else 28,27 if ice else 29)
        item('FrostHeart' if ice else 'EmberHeart')
    for i in range(8):
        a=i*pi/4
        m=.74 if i%2 else 1
        blade((0,0,1),(sin(a)*m,0,1+cos(a)*m),.189,6,8)
        p=lambda a:(sin(a)*.54,-.06,1+cos(a)*.54)
        shaft(p(a),p(a+pi/4),.072,.072,7)
    jewel(0,.11,1,.54,8,18,14)
    item('Relic')

def coffer():
    # Coordinates of the lid are relative to the hinge at the rear lip.
    box(0,0,.12,2.38,1.42,.18,5)
    box(0,0,.23,2.42,1.44,.09,7)
    for s in [-1,1]:
        for i in range(3):
            box(0,.64*s,.38+i*.208,2.32,.11,.197,22 if i!=1 else 5)
            box(1.09*s,0,.38+i*.208,.1,1.27,.197,22 if i!=1 else 5)
        for t in [-1,1]:
            box(.91*s,.71*t,.56,.23,.09,.83,6)
            box(.91*s,.76*t,.56,.12,.028,.83,7)
            for i in range(3):gem(.91*s,.791*t,.32+i*.26,.059,8)
            box(1.1*s,.61*t,.12,.31,.31,.24,6)
        for z in [.94,1]:
            box(0,.695*s,z,2.4,.15,.07,6 if z<1 else 7)
            box(1.13*s,0,z,.15,1.4,.07,6 if z<1 else 7)
        blade((s*.18,.73,.47),(s*.82,.73,.86),.083,7,8)
        blade((s*.32,.73,.38),(s*.8,.73,.58),.057,6,7)
    box(0,0,.79,2.12,1.21,.13,7)
    for i in range(42):
        x,y=rng.uniform(-.88,.88),rng.uniform(-.41,.41)
        cone(x,y,.849,.126,.126,.07+rng.random()*.094,8 if i%2 else 29)
    for j in range(4): gem(-.69+.45*j,0,.946,.15,[14,20,17,11][j])
    jewel(0,.8,.67,.462,7,0,14)
    save('CacheBase',(5,4,0))
    for j in range(11):
        a=(j+.5)*pi/11
        y,z=.7+.65*cos(a),.13+.55*sin(a)
        box(0,y,z,2.34,.192,.119,22 if j%2 else 5,rx=a+pi/2)
        for s in [-1,1]:
            box(.91*s,y,z,.22,.21,.203,7,rx=a+pi/2)
            if j%2==0:gem(.91*s,y+.103*cos(a),z+.103*sin(a),.062,8)
    for s in [-1,1]:
        box(0,.7+s*.688,.083,2.4,.13,.166,7)
        shaft((1.07*s,.7,.047),(1.17*s,.7,.047),.607,.607,22,12)
        gem(1.18*s,.7,.18,.23,6)
    box(0,1.418,.139,.41,.122,.29,6)
    gem(0,1.52,.185,.135,8)
    save('CacheLid',(5,3.3,1.04))

def guardian(ice):
    name='Rime' if ice else 'Cinder'
    dx=-4 if ice else 4
    def part(key,x=0,y=0,z=0):save(name+key,(dx+x,y,z))
    dark,armor,edge,lit,hot=(30,31,3,14,27) if ice else (0,21,6,28,29)
    def plate(x,y,z,r,h):
        cone(x,y,z,r*.73,r,h*.68,dark)
        cone(x,y,z+h*.66,r*1.03,r*.94,h*.17,edge)
        cone(x,y,z+h*.83,r*.94,r*.74,h*.17,armor)
    if ice:
        for i in range(12):
            a=i*pi/6
            sweep([(1.17*cos(a),1.17*sin(a),.14+.41*(i%2)),(.91*cos(a),.91*sin(a),1.44),(.78*cos(a),.78*sin(a),2.13)],
                  [.017,.38,.28],[14 if i%2 else 31,30],5)
    else:
        for s in [-1,1]:
            for i in range(3):
                x=s*(.83+i*.28)
                y=.51-i*.6
                cone(x,y,0,.74,.46,1.68,0,6)
                cone(x,y,.36,.71,.67,.17,10,6)
                cone(x,y,.53,.67,.64,.088,28,6)
                cone(x,y,1.06,.61,.58,.14,6,6)
    plate(0,0,1,1.35,1.1)
    cone(0,0,1.96,1.06,1.83,1.28,dark,10)
    cone(0,0,3.17,1.86,1.22,.39,armor,10)
    cone(0,0,3.48,1.38,1.24,.14,edge,10)
    for s in [-1,1]:
        # Overlapping ribs framing the core.
        for j in range(4):
            start=(.17*s,1.24+j*.114,1.54+j*.38)
            end=((1.39+.14*j)*s,.42,2.25+j*.36)
            blade(start,end,.317,edge if j%2 else armor,dark)
            shaft(Vector(start)+Vector((0,.086,.07)),Vector(end)+Vector((0,.13,0)),.068,.014,lit,5)
        plate(1.76*s,0,2.81,.94 if ice else 1.07,1.16)
        for j in range(3):
            a=(s*(1.34+.42*j),.18,3.66)
            b=(s*(1.58+.76*j),.05,4.59+.47*(1-j%2) if ice else 4.52-.21*j)
            sweep([a,Vector(a).lerp(Vector(b),.47),b],[.36,.27,.012],[armor,lit if ice else 6],5)
        for j in range(3):
            x=s*(1.33+.42*j)
            jewel(x,.83,3.49,.31,edge,dark,lit)
    jewel(0,1.54,2.57,.96,edge,0,lit)
    blade((0,2.02,2.2),(0,1.99,2.99),.169,hot)
    part('Body')
    # Sunken visor, separate cheek guards and a forked chin.
    cone(0,.12,-.16,.62,.97,1.11,0,9)
    cone(0,.12,.95,1.02,.64,.42,armor,9)
    for s in [-1,1]:
        box(.39*s,1.05,.55,.57,.17,.146,lit,ry=-.25*s)
        gem(.32*s,1.15,.54,.092,hot)
        box(.51*s,1.06,.8,.967,.265,.211,edge,ry=-.32*s)
        blade((.53*s,1.11,-.39),(.96*s,.72,1.01),.255,armor,edge)
        for i in range(2):
            x=s*(.12+i*.19)
            blade((x,1.08,-.41+.138*i),(x,1.11,.34),.096,edge,lit if ice else 10)
        if not ice:
            sweep([(.67*s,0,.68),(1.21*s,.04,1.11),(1.5*s,.21,1.66),(1.41*s,.53,2.04),(.96*s,.74,2.49)],
                  [.42,.361,.232,.149,.007],[6,22,11,28],8)
    jewel(0,1.16,1,.49,edge,dark,hot)
    if ice:
        for i in range(-3,4):
            p=(i*.279,.88-abs(i)*.15,.84)
            blade(p,(i*.443,.48,2.79-.38*abs(i)),.27,31 if i%2 else 14,27)
    else:
        for i in range(-1,2):
            blade((.34*i,.22,.97),(.53*i,-.41,2.04-.27*abs(i)),.29,10,28)
    part('Mask',z=3.46)
    for s in [-1,1]:
        plate(0,0,-.52,.86,1.26)
        cone(0,0,.74,.68,.57,.55,dark,7)
        cone(0,0,.88,.69,.66,.161,lit,7)
        jewel(0,.81,.39,.45,edge,dark,hot)
        for j in range(4):
            x=(j-1.5)*.359
            if ice:
                sweep([(x,.44,.066),(x*1.36,.66,-.63),(x*.95,.94,-1.47+.121*abs(j-1.5))],
                      [.23,.161,.008],[31,14],5)
            else:
                box(x,.521,-.205,.333,.567,.88,21,rx=-.17)
                box(x,.842,-.22,.294,.136,.4,6,rx=-.17)
                gem(x,.927,-.22,.106,28)
        sweep([(-s*.48,.18,.04),(-s*.89,.45,-.151),(-s*.731,.83,-.66)],[.32,.224,.015],[edge,lit])
        part('Left' if s<0 else 'Right',2.03*s,1,2.05)
    for i in range(8):
        a=i*pi/4
        x,y=2.65*cos(a),2.65*sin(a)
        gem(x,y,.11,.19,hot)
        blade((x,y,-.4),(x,y,.61),.159,lit,armor)
    part('Orbit',z=1.4)
    for s in [-1,1]:
        if ice:
            for j in range(5):
                p=(0,0,-.11*j)
                q=((1.51+j*.219)*s,-.53,2.59-.71*j)
                blade(p,q,.382,31,14 if j%2 else 3)
                shaft(p,q,.077,.015,27,5)
        else:
            for j in range(3):
                p=(.48*j*s,-.39*j,0)
                q=((.24+.68*j)*s,-.38-.4*j,2.24-.32*j)
                v=Vector(p).lerp(Vector(q),.81)
                shaft(p,v,.551,.447,0,7)
                shaft(v,q,.54,.49,21,7)
                shaft(v,Vector(v).lerp(Vector(q),.35),.556,.561,10,7)
                gem(*q,.42,11)
                blade(q,Vector(q)+Vector((-.25*s,0,.87)),.222,28,29)
        part('West' if s<0 else 'East',1.17*s,-.83,3.03)

def equipment(hero,slot,rank):
    # Same hand/chest local origins as the original VictorySpoils set.
    metal=[2,3,7][rank]
    bright=[3,14,8][rank]
    aura=[11,20,28,17][hero]
    deep=[9,18,21,15][hero]
    accent=[10,19,6,16][hero]
    if slot==0:
        if hero!=3:
            start=[-.37,-.91,-.44][hero]
            stop=[.36,.74,.92][hero]
            cone(0,0,start,.065,.058,stop-start,deep,8)
            for i in range(7):
                cone(0,0,start+(stop-start)*i/7,.072,.072,.032,metal,8)
            gem(0,0,start,.094,bright)
        if hero==0:
            # Faceted fuller with a sunburst guard.
            h=1.55+rank*.076
            blade((0,0,.26),(0,0,h),.21,bright,3 if rank<2 else 7)
            for s in [-1,1]:
                blade((0,.121*s,.35),(0,.03*s,h-.125),.054,deep,aura)
                blade((0,0,.27),(.448*s,0,.49),.103,metal,bright)
                for i in range(rank):
                    blade((.16*s,0,.36),((.33-i*.077)*s,0,.636+i*.082),.064,bright,metal)
            jewel(0,.085,.36,.19,metal,deep,aura)
        elif hero==1:
            # Crescent of the eclipse.
            for s in [-1,1]:
                sweep([(0,0,.57),(.283*s,0,.771),(.351*s,0,1.083),(.205*s,0,1.389)],
                      [.116,.082,.068,.004],[metal,accent,bright],6)
                for i in range(rank):
                    blade((.29*s,0,.82+i*.09),((.58-.084*i)*s,0,1.04+i*.217),.072,metal,aura)
            jewel(0,0,1.031,.287,deep,accent,aura)
            gem(0,.17,1.026,.082,27)
            for i in range(3+rank):cone(0,0,.57-.079*i,.086,.093,.041,bright)
        elif hero==2:
            for s in [-1,1]:
                # Split axe cheeks and contrasting cutting edges.
                blade((0,0,.96),(.66*s,0,.96),.223,metal,deep)
                blade((.65*s,0,.54),(.65*s,0,1.396),.219,bright,metal)
                blade((.53*s,.095,.68),(.53*s,.095,1.274),.114,deep,accent)
                for i in range(rank):
                    gem((.272+.132*i)*s,.132,.96,.072,aura)
            blade((0,0,.81),(0,0,1.51),.144,metal,bright)
            jewel(0,.143,.96,.212,metal,deep,aura)
        else:
            shaft((0,-.35,0),(0,.921,0),.112,.074,22,8)
            shaft((0,-.31,0),(0,-.19,0),.125,.13,metal,8)
            shaft((0,.13,.11),(0,1.01,.11),.027,.027,24,6)
            shaft((0,.969,.11),(0,1.172,.11),.089,.004,bright,5)
            for s in [-1,1]:
                sweep([(0,.71,0),(.33*s,.65,0),(.69*s,.26,0),(.742*s,.36,0)],
                      [.108,.081,.044,.014],[metal,deep,bright],6)
                shaft((.69*s,.26,0),(0,.118,0),.016,.016,24,5)
                for i in range(rank+1):
                    x=.161+.148*i
                    blade((x*s,.651-.093*i,.061),((x+.167)*s,.863-.043*i,.089),.078,accent,bright)
            gem(0,.713,.11,.142,aura)
    elif slot==1:
        for s in [-1,1]:
            x=s*.452
            # Layered pauldrons conform to the shoulders. Front stays clear for the charm.
            for j in range(3):
                z=-.174+j*.09
                def ring(r,z):return [(x+r*cos(a*pi/5),1.31*r*sin(a*pi/5),z) for a in range(10)]
                r=.262-j*.012
                solid(ring(r,z),ring(r*.982,z+.034),metal)
                solid(ring(r*.982,z+.034),ring(r*.82,z+.125),deep if j!=2 else accent)
            solid(ring(.195,.126),ring(.078,.179),metal)
            for j in range(3):
                blade((s*.092,.424,-.385+j*.086),(s*.514,.31,-.23+j*.113),.064,metal if j%2==0 else deep,bright)
            jewel(x,.33,-.038,.142,metal,deep,aura)
            for j in range(1+rank):
                y=-.186+j*.155
                if hero==0:
                    blade((x,y,.04),(x+s*(.204+.046*j),y,.223+.045*j),.076,metal,bright)
                elif hero==1:
                    gem(x+s*.146,y,.155,.099,accent)
                    blade((x+s*.146,y,.135),(x+s*.225,y,.302+.041*j),.058,aura,bright)
                elif hero==2:
                    sweep([(x,y,.04),(x+s*.204,y,.165),(x+s*.265,y,.339)],[.087,.064,.003],[22,24],6)
                else:
                    blade((x,y,0),(x+s*.36,y-.147,.202+.032*j),.081,accent,aura)
    else:
        z=-.088
        jewel(0,.473,z,.166,metal,deep,aura)
        for s in [-1,1]:
            for i in range(rank+1):
                x=.152+.04*i
                if hero==0:
                    blade((s*.04,.49,z-.105),(x*s,.49,z+.126-.081*i),.049,metal,bright)
                elif hero==1:
                    a=(i-1)*.92
                    blade((0,.5,z),(x*s*cos(a),.5,z+x*sin(a)),.044,aura,bright)
                elif hero==2:
                    sweep([(.071*s,.501,z+.077),(.126*s,.5,z+.021),(.121*s+.025*s*i,.502,z-.146+.046*i)],
                          [.045,.041,.002],[metal,24],6)
                else:
                    blade((.04*s,.51,z-.021*i),(x*s,.51,z+.115-.071*i),.036,bright,accent)
        if hero==0:
            for s in [-1,1]:gem(.041*s,.579,z+.025,.028,8)
        elif hero==1:gem(0,.591,z,.045,27)
        elif hero==2:blade((0,.582,z+.029),(0,.576,z-.18),.049,24,8)
        else:blade((0,.593,z+.035),(0,.587,z-.102),.033,7,8)
    save('Spoil%d%d%d'%(hero,slot,rank),((hero*3+rank-5.5)*2.12,-4-slot*2.15,1))


try:
    treasures()
    coffer()
    guardian(True)
    guardian(False)
    for hero in range(4):
        for slot in range(3):
            for rank in range(3):
                equipment(hero,slot,rank)
    bpy.data.libraries.write(str(root/"ArtSource/Reliquary.blend"),{scene},compress=True)
    print("Saved",len(scene.objects),"meshes,",sum(len(o.data.polygons) for o in scene.objects),"faces")
finally:
    objs=list(scene.objects)
    bpy.data.batch_remove(ids=[scene]+objs+[o.data for o in objs]+mats)
