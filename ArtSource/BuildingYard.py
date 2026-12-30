# Blender MCP, independent scene. Reuse palette and coordinate conventions of the village.
from pathlib import Path
src=Path("D:/Unity/Codex/Astra Defenders/ArtSource/Village.py").read_text(encoding="utf-8")
exec(src[:src.index("def keg(")].replace("Starfall • village","Astra • building yard"))
exec(src[src.index("def oval("):src.index("def disc(")])
def finish(key):
    i=len(scene.objects)
    save("Yard"+key,((i%5)*3.2,(i//5)*3.2,0))
def planter(r):
    cone(0,0,.02,r*.76,r,.22,22,10)
    cone(0,0,.20,r,r,.06,6,10)
    cone(0,0,.26,r*.89,r*.89,.02,21,10)
def bloom(x,y,z,c):
    for j in range(5):gem(x+.072*cos(1.256*j),y+.072*sin(1.256*j),z,.068,c)
    gem(x,y,z+.04,.063,7)
planter(.42)
for j in range(8):
    a=2.4*j;x=.284*cos(a);y=.284*sin(a)
    cone(x,y,.27,.024,.021,.19,16,5)
    bloom(x,y,.46,[20,10,8,11][j%4])
bloom(0,0,.55,4)
finish("Flowers")
for j in range(5):
    a=2.4*j
    oval(.244*cos(a),.244*sin(a),.34,.344,.289,.35,15+j%3,7)
    gem(.47*cos(a),.47*sin(a),.51,.086,10)
finish("Hedge")
cone(0,0,.02,.223,.126,1.34,22,9)
for i in range(8):
    a=i*2.39
    oval(.49*sin(a),.49*cos(a),1.31+i*.144,.551,.517,.49,[15,16,16,17][i//2],8)
    for k in range(3):gem(.892*cos(a+.21*k),.892*sin(a+.21*k),1.36+i*.137,.117,[10,7,11][k])
finish("Tree")
for s in [-1,1]:
    box(.573*s,.075,.29,.145,.49,.58,5)
    box(.573*s,.25,.58,.1,.12,.721,5)
    box(.574*s,.26,.88,.14,.164,.063,7)
for j in range(3):box(0,j*.17-.164,.478,1.49,.157,.076,23)
for j in range(2):box(0,.226,.706+j*.17,1.48,.078,.147,22)
box(0,.175,.776,.217,.078,.217,7,0,pi/4)
finish("Bench")
for r,z,h,c in [(.92,.01,.16,2),(.85,.17,.14,3),(.91,.31,.11,4),(.818,.421,.028,13),(.23,.44,.49,2),(.47,.9,.13,7),(.4,1.03,.026,14)]:
    cone(0,0,z,r,r,h,c,12)
for i in range(6):
    a=i*pi/3
    for j in range(6):
        r=.36+j*.067
        gem(r*cos(a),r*sin(a),1.046-.021*j*j,.064,14)
gem(0,0,1.241,.22,14)
finish("Fountain")
for z,w,h,c in [(0,1.01,.22,1),(.22,.82,.16,7),(.38,.69,.66,2),(1.04,.84,.14,7)]:
    box(0,0,z+h*.5,w,w,h,c)
box(0,-.372,.741,.334,.082,.334,7,0,pi/4)
gem(0,0,1.66,.47,14)
for s in [-1,1]:
    for j in range(3):box(s*(.29+j*.12),0,1.424+j*.11,.14,.174,.47+j*.1,7,0,s*.43)
finish("Statue")
for z,r,h,c in [(0,.218,.2,1),(.2,.133,.27,6),(.47,.086,1.29,5),(1.76,.18,.08,7),(1.84,.302,.11,1),(1.95,.245,.434,29),(2.39,.31,.09,7)]:
    cone(0,0,z,r,r,h,c,8)
for s in (-1,1):
    for t in (-1,1):box(s*.163,t*.163,2.18,.032,.031,.51,5)
cone(0,0,2.48,.34,.018,.294,30,8)
gem(0,0,2.8,.079,7)
finish("Lamp")
for s in (-1,1):
    box(.69*s,0,.48,.156,.148,.96,22)
    box(.69*s,0,.876,.189,.181,.094,7)
    cone(.69*s,0,.954,.114,.011,.16,6,4)
for z in (.28,.68):box(0,0,z,1.375,.117,.141,23)
box(0,-.069,.482,1.358,.063,.078,5,0,.288)
finish("Fence")
for j in range(3):
    for k in range(2):box((k-.5)*.49,(j-1)*.321,.041,.464,.297,.083,[25,26,3][(j+k)%3])
finish("Paving")
for s in (-1,1):
    box(.899*s,0,.196,.134,1.48,.343,22)
    box(0,s*.676,.196,1.74,.116,.341,23)
    box(.297*s,0,.233,.065,1.23,.266,6)
    for t in (-1,1):gem(.881*s,.678*t,.382,.091,7)
box(0,0,.155,1.725,1.31,.217,21)
box(0,0,.28,1.729,.065,.187,6)
for i in range(6):
    x=(i%3-1)*.58;y=i//3*.642-.33
    for s in [-1,1]:box(x+.074*s,y,.364,.24,.086,.084,17,0,-.45*s)
    gem(x,y,.467,.091,14)
finish("Garden")
for key,roof,c in [("Home",10,7),("Workshop",30,28),("Store",13,7)]:
    box(0,0,.886,1.897,1.657,1.758,24)
    box(0,0,.21,1.997,1.783,.362,25)
    for s in [-1,1]:
        box(.916*s,0,.88,.126,1.839,1.76,5)
        for t in [-1,1]:
            box(.626*s,-.863,1.15+.19*t,.34,.086,.312,29)
            box(.626*s,-.918,1.15+.19*t,.037,.032,.311,5)
        box(.626*s,-.921,.736,.477,.224,.111,22)
        box(.52*s,0,2.067,1.387,1.959,.24,5,0,s*.641)
        for j in range(4):
            for k in range(6):
                box(s*(j+.53)*.296,(k-2.5)*.338,2.576-j*.22,.425,.324,.126,pick([roof,roof,roof+1]),0,s*.641)
        box(.551*s,-1.035,2.192,1.457,.113,.126,c,0,s*.641)
    box(0,0,1.81,1.14,1.81,.58,5)
    box(0,0,2.641,.23,2.19,.137,c)
    box(0,-.865,.744,.703,.136,1.49,21)
    for j in range(-2,3):box(j*.126,-.945,.707,.118,.053,1.38,22)
    for z in [.314,1.121]:box(0,-.99,z,.66,.041,.059,5)
    gem(.207,-1,.661,.076,7)
    box(0,-1.016,1.95,.592,.097,.593,1,0,pi/4)
    if key=="Store":
        box(0,-1.104,1.948,.485,.057,.322,7)
        box(0,-1.142,1.943,.377,.049,.21,22)
        gem(0,-1.17,1.94,.075,14)
    else:
        gem(0,-1.126,1.931,.21,c)
    if key=="Workshop":
        box(.65,.39,2.39,.337,.322,1.27,25)
        box(.65,.39,3.027,.417,.391,.142,5)
    finish(key)
bpy.data.libraries.write(str(root/"ArtSource/BuildingYard.blend"),{scene},compress=True)
print("Created",len(scene.objects),"objects in",scene.name,"Active scene",bpy.context.scene.name)
