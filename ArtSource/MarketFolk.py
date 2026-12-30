# Execute via Blender MCP. Reuse village palette, UV layout and OBJ writer.
from pathlib import Path
src=Path("D:/Unity/Codex/Astra Defenders/ArtSource/Village.py").read_text(encoding="utf-8")
exec(src[:src.index("def keg(")].replace("Starfall • village","Astra • market folk"))
exec(src[src.index("def oval("):src.index("def disc(")])
def ball(x,y,z,a,b,c,k):oval(x,y,z,a,b,c,k,8)
# Local origins at ankles' parent hip, shoulders, neck and wrist.
cone(0,0,-.38,.112,.129,.39,1)
box(0,-.04,-.423,.236,.34,.15,21)
cone(0,0,-.372,.125,.129,.1,22)
cone(0,0,-.297,.14,.132,.047,6)
save("FolkLeg",(-.15,0,.50))
ball(0,0,0,.19,.118,.10,6)
for i in [-1,0,1]:box(i*.076,-.084,.055,.022,.024,.094,8,0,.63)
save("FolkBread",(0,-1,.8))
for i,(cloth,trim,hair,skin) in enumerate([(16,7,23,24),(10,4,21,23),(30,2,21,24),(13,17,5,24),(9,6,6,23),(19,7,0,24)]):
    name="Folk"+str(i)
    X=(i%3)*1.8;Y=i//3*2
    cone(0,0,0,.346,.288,.24,cloth,10)
    cone(0,0,.02,.349,.344,.043,trim,10)
    cone(0,0,.228,.273,.337,.42,cloth,10)
    cone(0,0,.19,.322,.316,.102,21)
    box(0,-.318,.239,.147,.05,.083,7)
    box(-.245,-.205,.185,.141,.115,.158,22)
    if i==1 or i==4:
        box(0,-.303,.348,.334,.059,.557,4 if i==1 else 22)
        box(0,-.342,.221,.214,.027,.123,24 if i==1 else 5)
    if i==2 or i==5:
        cone(0,0,.371,.342,.374,.25,2 if i==2 else 18)
        for side in (-1,1):box(.125*side,-.326,.49,.032,.054,.333,7,0,.62*side)
    cone(0,0,.61,.387,.245,.136,trim)
    gem(0,-.359,.597,.078,14 if i%2 else 7)
    save(name+"Body",(X,Y,.50))
    ball(0,0,.254,.369,.341,.369,skin)
    ball(0,.068,.361,.41,.373,.38,hair)
    for s in (-1,1):
        ball(.356*s,-.03,.22,.076,.068,.101,skin)
        box(s*.146,-.324,.252,.069,.044,.116,0)
        box(s*.146-.011,-.348,.282,.024,.012,.032,4)
        box(s*.146,-.325,.362,.122,.042,.034,hair,0,s*.14)
        ball(.314*s,-.134,.416,.069,.118,.172,hair)
        if i in (0,3,5):
            for j in range(3):ball(.34*s,.116,.226-.137*j,.093,.119,.122,hair)
            gem(.34*s,.116,-.121,.072,trim)
    box(0,-.343,.185,.091,.068,.068,skin)
    box(0,-.307,.104,.09,.024,.02,21)
    if i in (2,4):ball(0,-.192,.042,.254,.141,.156,hair)
    if i==1:
        cone(0,0,.463,.425,.45,.186,4)
        for a in range(6):ball(.247*cos(a*pi/3),.247*sin(a*pi/3),.719,.237,.231,.208,27)
    elif i==3:
        for j in range(12):
            a=pi*j/6
            gem(.416*cos(a),.416*sin(a),.514,.116,[17,20,8,16][j%4])
    else:
        brim=[.63,.40,.448,.40,.434,.489][i]
        cone(0,0,.478,brim,brim,.052,trim,12)
        cone(0,0,.527,.414,.26,.24,trim if i!=2 else 2,12)
        cone(0,0,.548,.423,.389,.074,cloth,12)
        cone(0,0,.761,.269,.03,.095,trim,12)
        if i in (2,5):
            for j in range(4):ball(0,.118*j,.87-.022*j,.068,.15,.142,10 if i==2 else 13)
            gem(0,-.418,.579,.081,7)
    save(name+"Face",(X,Y,1.205))
    cone(0,0,-.404,.108,.122,.396,cloth)
    ball(0,0,-.025,.142,.144,.146,2 if i==2 else cloth)
    cone(0,0,-.431,.115,.132,.081,trim)
    ball(0,-.018,-.486,.103,.119,.112,skin)
    save(name+"Arm",(X+.356,Y,1.105))
    if i in (0,2,4):
        box(0,0,.076,.068,.068,1.25 if i==2 else .932,22)
        if i==0:
            box(0,0,.502,.45,.071,.062,5)
            for x in range(-2,3):box(x*.09,0,.61,.032,.044,.23,2)
        elif i==2:
            cone(0,0,.667,.128,.004,.364,3,5)
            cone(0,0,.59,.109,.114,.088,7)
            box(0,0,-.236,.535,.21,.186,29)
            for x in (-.22,.22):box(x,0,-.236,.053,.224,.205,7)
        else:
            box(0,0,.431,.37,.09,.178,2)
            box(.199,0,.431,.11,.08,.28,3)
    elif i==1:
        box(0,0,.037,.448,.351,.078,5)
        for j in (-1,1):
            ball(.093*j,0,.129,.114,.167,.1,6)
            for k in (-1,1):box(.093*j,.057*k,.22,.112,.024,.019,8,0,0,.18)
    elif i==3:
        for j in range(5):
            box(j*.03,0,.121,.023,.022,.36,16,0,j*.06)
            gem(j*.057-.046,.043*(j%2),.306+j*.022,.088,[20,10,7,19,4][j])
    else:
        ball(0,0,-.123,.164,.151,.159,22)
        cone(0,0,-.047,.149,.065,.132,7)
        gem(0,-.152,-.112,.079,7)
    save(name+"Tool",(X+.356,Y-.372,.87))
bpy.data.libraries.write(str(root/"ArtSource/MarketFolk.blend"),{scene},compress=True)
print("Created separate scene",scene.name,"Active scene",bpy.context.scene.name)
