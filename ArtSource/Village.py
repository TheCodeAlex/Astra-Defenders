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
shop(0,[18,19,18],19);save("HavenSchool",(-17.6,8.85,0),.53)
shop(1,[9,10,9],10);save("HavenSmith",(17.6,8.85,0),-.53)
shop(2,[12,13,12],13);save("HavenInn",(0,15,0))
shop(3,[15,16,15],16);save("HavenGarden",(20,-4.75,0),-1.26)
shop(4,[30,31,30],30);save("HavenHall",(-20,-4.75,0),1.26)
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
# Residents face local -Y. Separate meshes pivot around necks, shoulders and wrists.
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
def band(z,r,h,k):cone(0,0,z,r,r,h,k,12)
def disc(x,y,z,r,d,k):
    def ring(v):return [(x+r*cos(q*pi/7),v,z+r*sin(q*pi/7)) for q in range(14)]
    solid(ring(y+d/2),ring(y-d/2),k)
def jewel(x,y,z,r,c):
    box(x,y,z,r,.07,r,7,0,pi/4)
    box(x,y-.05,z,r*.65,.05,r*.65,c,0,pi/4)
def flower(x,y,z,r,k):
    for i in range(5):oval(x+cos(i*pi*.4)*r,y,z+sin(i*pi*.4)*r,.67*r,.47*r,.67*r,k,6)
    oval(x,y-.034,z,.67*r,.51*r,.67*r,7,7)

for id,(name,cloth,trim,hair,skin,wx,wy) in enumerate([
 ("Aphelia",18,20,4,24,-14.4,4),
 ("Brian",21,6,6,23,14.4,4),
 ("Drake",30,10,21,24,-14.4,-5.7),
 ("Elissa",15,17,5,24,14.4,-5.7)]):
    scholar,smith,officer,keeper=[id==t for t in range(4)]
    w=[.34,.455,.385,.335][id]
    def part(label,x=0,y=0,z=0):save(name+label,(wx+x,wy+y,z))
    for s in (-1,1):
        x=s*w*.57
        box(x,-.06,.14,.32,.49,.25,21)
        box(x,-.06,.043,.33,.51,.077,0)
        cone(x,0,.2,.165,.152,.33,5)
        cone(x,0,.423,.172,.181,.079,6 if officer else 22)
        cone(x,0,.50,.144,.186,.33,1 if not smith else 21)
    if scholar:
        cone(0,0,.18,.56,.295,.88,18,12);band(.22,.55,.062,7)
        for i in range(8):
            a=pi*.25*i
            box(.438*sin(a),-.438*cos(a),.57,.097,.083,.54,19,-.29,0,a)
    else:
        cone(0,0,.64,w+.053,w-.03,.36,cloth,10)
        if officer:
            for s in [-1,1]:box(s*.291,.225,.706,.33,.17,.73,10,0,s*.14)
    cone(0,0,.88,w-.098,w,.61,cloth if not smith else 25,12)
    cone(0,0,1.49,w,.188,.132,cloth,12)
    if smith:
        box(0,-.377,1.06,.64,.14,.843,5)
        for s in [-1,1]:
            box(.244*s,-.392,1.39,.11,.14,.32,23,0,.25*s)
            disc(.24*s,-.47,1.384,.049,.044,7)
        box(-.135,-.46,.86,.297,.078,.18,22)
        box(-.159,-.462,.97,.041,.044,.21,2,0,.2)
    if officer or keeper:
        box(0,-.327,1.276,.116,.13,.73,22,0,.88)
        box(.29,-.337,.83,.278,.218,.314,22)
        box(.29,-.47,.91,.291,.067,.135,23)
        disc(.29,-.522,.887,.049,.04,7)
    band(.932,w+.007,.136,21)
    box(0,-w-.034,.991,.25,.081,.176,7)
    box(0,-w-.084,.991,.139,.04,.078,5)
    if keeper:
        box(0,.348,1.24,.69,.32,.71,22)
        oval(0,.414,1.63,.43,.148,.144,16)
    band(1.48,w+.014,.119,trim if officer else 19 if scholar else 22 if smith else 16)
    jewel(0,-w-.076,1.498,.159,trim if not officer else 14)
    part("Coat")
    # Soft faceted cheeks, sculpted hair, eyebrows and inset eyes
    oval(0,.046,.428,.538,.462,.538,hair,14)
    oval(0,-.079,.352,.501,.45,.465,skin,16)
    for s in (-1,1):
        oval(s*.504,-.052,.32,.087,.081,.133,skin)
        if not smith:gem(s*.49,-.103,.174,.059,7)
        oval(.192*s,-.481,.342,.065,.044,.106,0)
        oval(.186*s,-.519,.388,.021,.014,.026,27,6)
        oval(.29*s,-.439,.222,.072,.022,.035,6 if smith else 23)
        box(.184*s,-.485,.512,.166,.039,.037,5 if scholar else hair,0,-.17*s if smith or officer else .1*s)
    oval(0,-.523,.263,.066,.059,.054,skin)
    for s in [-1,1]:box(.043*s,-.496,.148,.094,.028,.022,21,0,-.16*s)
    if scholar:
        for s in (-1,1):
            for j in range(3):oval(s*(.446+.057*sin(j)),.014,.5-j*.31,.148,.24,.31,4)
            oval(s*.322,-.31,.701,.198,.117,.123,4)
        band(.72,.522,.097,19);band(.735,.53,.024,7)
        jewel(0,-.512,.684,.165,20)
        oval(0,.113,.964,.318,.288,.233,4)
        band(.911,.333,.047,7)
        for s in [-1,1]:
            box(s*.423,-.202,.888,.068,.071,.412,7,0,.49*s);gem(.52*s,-.202,1.087,.078,20)
    if smith:
        oval(0,-.306,.071,.465,.302,.286,5)
        for s in (-1,1):
            oval(.365*s,-.269,.183,.124,.168,.251,6)
            oval(.151*s,-.553,.159,.186,.106,.086,6)
            disc(.218*s,-.391,.714,.198,.147,21)
            disc(.218*s,-.483,.714,.16,.071,7)
            disc(.218*s,-.533,.714,.122,.043,12)
            box(.21*s,-.568,.748,.149,.032,.029,14,0,.55)
        band(.666,.541,.102,21)
        for j in range(3):oval((j-1)*.14,-.502,.015,.087,.092,.243,6)
        box(0,-.534,-.094,.313,.103,.071,7)
    if officer:
        for s in (-1,1):
            oval(s*.454,-.193,.47,.091,.149,.212,21)
            oval(s*.125,-.516,.185,.146,.069,.056,21)
        oval(0,-.392,.015,.162,.083,.132,21)
        oval(0,-.167,.607,.603,.565,.064,0)
        band(.635,.541,.119,10);band(.667,.563,.037,7)
        cone(0,0,.74,.568,.697,.242,30,10)
        band(.982,.702,.064,1)
        jewel(0,-.565,.807,.204,14)
        box(.567,0,1.187,.111,.14,.55,10,0,.36)
        box(.486,0,1.143,.047,.16,.411,7,0,.36)
    if keeper:
        for s in [-1,1]:
            for j in range(4):
                oval((.436+.038*(-1)**j)*s,-.165,.312-j*.175,.135-.01*j,.155,.16,5 if j%2 else 22)
            gem(.43*s,-.166,-.324,.11,17)
            for i in range(12):
                a=pi*i/6
                box(.196*s+.151*sin(a),-.524,.353+.137*cos(a),.082,.041,.022,6,0,a)
        box(0,-.54,.36,.113,.039,.03,6)
        oval(0,0,.699,.791,.717,.065,23)
        cone(0,0,.697,.526,.387,.343,24,14)
        band(.743,.528,.088,15)
        flower(.388,-.425,.81,.106,4);flower(.569,-.274,.779,.071,11)
    part("Head",0,0,1.55)
    for s in [-1,1]:
        # Hanging arms, hinged at the shoulder
        oval(0,0,-.105,.171,.179,.235,skin if smith else cloth)
        if officer:
            cone(0,0,-.086,.241,.205,.152,6)
            cone(0,0,.058,.203,.083,.076,7)
        cone(0,0,-.407,.129,.15,.247,skin if smith else cloth)
        cone(0,0,-.467,.136,.152,.145,22 if not officer else 0)
        cone(0,0,-.366,.155,.158,.046,7)
        oval(0,-.036,-.516,.142,.159,.137,21 if smith else skin)
        if s==1:
            if smith:
                box(0,-.203,-.522,.093,.821,.092,22)
                box(0,-.585,-.522,.54,.239,.242,1)
                for side in (-1,1):
                    box(.236*side,-.585,-.522,.11,.274,.261,2)
                    box(.077*side,-.585,-.522,.036,.25,.25,7)
            if scholar:
                cone(.128,-.079,-1.05,.05,.052,1.482,5)
                for j in range(3):cone(.128,-.079,.262+j*.086,.092+j*.026,.126,.06,7)
                gem(.128,-.079,.705,.214,20)
            if officer:
                box(0,-.125,-.46,.401,.12,.44,5,-.35)
                box(0,-.188,-.443,.352,.042,.394,24,-.35)
                for j in range(3):box(0,-.194-j*.027,-.591+.072*j,.205,.03,.017,22)
            if keeper:
                cone(0,-.089,-.48,.055,.049,.52,15)
                for k in range(3):flower(.145*(k-1)+.079,-.224,.03+.057*(k%2),.097,[7,4,11][k])
        elif keeper:
            cone(0,-.102,-.83,.164,.252,.296,6,10)
            for j in range(3):cone(0,-.102,-.8+j*.094,.19+j*.03,.197+j*.03,.022,5)
            for j in range(5):oval((j-2)*.076,-.131,-.526,.075,.09,.08,10 if j%2 else 17)
        elif scholar:
            box(0,-.104,-.46,.342,.124,.425,5,-.28)
            box(0,-.172,-.46,.357,.048,.431,19,-.28)
            jewel(0,-.23,-.472,.124,7)
        part("Right" if s==1 else "Left",s*(w+.084),0,1.41)
# Four open routes, a northern mill and a fenced orchard.
box(0,0,-.31,90,90,.5,16)
for i in range(-28,29):
    for j in range(-24,25):
        x=i*.75+(j%2)*.375;y=j*.62
        r=math.hypot(x,y)
        lane=abs(abs(y+.52)-min(abs(x),8)*.57)
        # Twin arcades lead to the relocated shops without stretching any paving stones.
        side=abs(abs(x)-14.25)<1.17 and abs(y)<6.6
        if r<4.64 or (abs(x)<1.86 and abs(y)<16) or side or (lane<1.38 and abs(x)<16.6) or (abs(abs(x)-8)<1.14 and abs(y)<6.2):
            c=pick([25,26,26,3]) if r<4.68 else pick([26,26,26,25,26])
            box(x,y,-.089+rng.uniform(-.009,.009),.72,.59,.16,c,0,0,rng.uniform(-.038,.038))
        elif rng.random()<.30:
            for k in range(3):cone(x+rng.uniform(-.22,.22),y,-.07,.08,.008,rng.uniform(.19,.42),pick([15,16,17]),3)
            if rng.random()<.48:gem(x,y,.23,.09,pick([8,10,20,7]))
# A small apple seller's cart to the west and sacks of grain by the fence
for x,y in [(-16.7,-9.6),(16.7,-9.6)]:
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

save("HavenSquare")
# Fruit trees, painted fences and the forest rim
for s in [-1,1]:
    for x,y in [(8.8,-13.7),(18,-9),(11.8,11.65),(18,11),(14,-13),(22,1),(21,6),(21,-5),(7,15),(4,-17)]:
        cone(s*x,y,-.1,.327,.20,2.77,22)
        for k in range(6):
            a=k*2.39
            oval(s*x+sin(a),y+cos(a),2.71+.28*k,1.51,1.32,1.23,pick([15,16,16]),7)
            for t in range(3):gem(s*x+sin(a+t*.27)*2.21,y+cos(a+t*.27)*2.18,2.7+.28*k,.144,pick([10,7]))
    for y in [-12.8,11.9]:
        for j in range(14):
            x=s*(2.75+j*1.12)
            box(x,y,.51,.155,.14,1.1,22)
            for z in [.36,.86]:box(x,y,z,1.13,.095,.12,23)
            if j%3==0:keg(x,y+.61)
            if j%2==1:lantern(x,y,1.05)
    for i in range(26):
        a=i*pi/26
        x,y=s*25*sin(a),19*cos(a)
        h=rng.uniform(4.8,9.5)
        cone(x,y,-.1,.42,.18,h*.72,5)
        for j in range(4):cone(x,y,h*(.18+j*.16),h*(.35-.048*j),.02,h*.41,[15,16,15,16][j],9)
    for i in range(12):
        a=i*pi/12
        cone(33*s*sin(a),26*cos(a),-2,9,.5,rng.uniform(12,21),pick([1,2,12]),6)
save("HavenPines")
# Pinwheel on the mill, herb beds and garlands
for s in [-1,1]:
    for z in [0,1.05,2.1]:
        box(s*17.83,z-1.6,.27,1.14,1.16,.54,22)
        for i in range(3):
            oval(s*17.84,-1.98+z+i*.36,.58,.54,.24,.34,15,7)
            flower(s*17.44,-1.98+z+i*.36,.91,.107,pick([7,20,10]))
    for y in [-12.25,8.35]:
        for x in [3.15,8.13]:
            cone(s*x,y,0,.135,.084,4.32,22)
            cone(s*x,y,.02,.29,.26,.42,1)
            lantern(s*x,y,4.31)
        for j in range(12):
            t=(j+.5)/12
            x=s*(3.15+4.98*t)
            z=4.26-.74*sin(t*pi)
            box(x,y,z,.462,.056,.05,5,0,s*.46*cos(pi*t))
            cone(x,y,z-.43,.016,.185,.42,[10,7,13,24][j%4],4)
save("HavenGarlands")
for j in range(4):
    a=j*pi/2+.24
    for r,w,h,c in [(1.665,.17,3.44,5),(2.14,.795,2.34,24),(3.18,.858,.211,10),(1.2,.828,.115,7)]:
        box(r*sin(a),0,r*cos(a),w,.127 if c==5 else .078,h,c,0,a)
    for i in range(6):
        r=1.28+i*.38
        box(r*sin(a),-.065,r*cos(a),.826,.048,.045,22,0,a)
disc(0,-.06,0,.537,.265,5);disc(0,-.245,0,.36,.15,7);disc(0,-.343,0,.218,.14,10)
save("HavenWindmill",(0,11.58,4.78))
# Anvil and embers in the smith's yard
for z,w,d,h,c in [(.29,.64,.59,.58,22),(.65,.75,.54,.17,1),(.81,.37,.31,.33,1),(.983,.892,.408,.157,2),(1.074,.96,.46,.075,3)]:
    box(0,0,z,w,d,h,c)
box(0,-.056,1.14,.384,.172,.07,28)
save("HavenAnvil",(14.94,3.20,0))
bpy.data.libraries.write(str(root/"ArtSource/Starfall.blend"),{scene},compress=True)
objs=list(scene.objects)
bpy.data.batch_remove(ids=[scene]+objs+[o.data for o in objs]+mats)
