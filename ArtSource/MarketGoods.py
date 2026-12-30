# Additional market furniture. Run from Blender MCP with Village.py in the same folder.
from pathlib import Path
src=Path("D:/Unity/Codex/Astra Defenders/ArtSource/Village.py").read_text(encoding="utf-8")
exec(src[:src.index("def keg(")].replace("Starfall • village","Astra • market goods"))
exec(src[src.index("def oval("):src.index("def disc(")])
def tray():
    for s in (-1,1):
        for t in (-1,1):box(s*.632,t*.249,.369,.113,.11,.73,5)
        box(s*.73,0,.785,.089,.774,.17,23)
        box(0,.334*s,.784,1.475,.081,.166,22)
    for i in range(-2,3):box(i*.29,0,.704,.283,.718,.094,23 if i%2 else 22)
    box(0,-.309,.567,1.407,.029,.251,18)
    for i in range(-3,4):
        box(i*.184,-.339,.53,.129,.036,.129,7,0,pi/4)
    for i in (-1,1):box(i*.266,0,.83,.044,.66,.17,5)
tray()
for x,k in [(-.48,10),(0,7),(.48,16)]:
    for s in (-1,1):
        for j in range(3):
            y=(j-1)*.178
            cone(x+s*.092,y,.783,.047,.101,.087,k)
            cone(x+s*.092,y,.87,.101,.052,.079,k)
            gem(x+s*.092,y,.95,.038,17)
    for a in [-1,1]:gem(x,a*.09,.973,.128,k)
save("FolkFruit")
tray()
for i in [-1,0,1]:
    for j in [-1,1]:
        oval(i*.472,j*.142,.915,.202,.123,.116,6,8)
        for q in (-1,0,1):box(i*.472+q*.087,j*.142,1.018,.034,.131,.021,8,0,0,.33)
save("FolkLoaves",(2,0,0))
for j in range(8):
    a=j*pi/4
    box(.32*sin(a),.32*cos(a),.16,.144,.13,.32,5,0,0,-a)
cone(0,0,.01,.355,.286,.442,22,10)
for j,r in enumerate([.301,.266,.187,.175,.094,.084]):cone(0,0,.451+j*.005,r,r,.01,[5,23,6,23,6,23][j],10)
cone(0,0,.478,.107,.116,.226,5)
cone(0,0,.704,.116,.116,.015,24)
for i in range(13):
    a=i*2.35
    box(.492*sin(a),.48*cos(a),.048,.144,.084,.05,23 if i%2 else 6,0,.3,a)
save("FolkStump",(4,0,0))
for s in (-1,1):
    box(.414*s,0,.204,.082,1.93,.399,22)
    box(0,.936*s,.204,.855,.076,.399,23)
box(0,0,.22,.809,1.82,.26,21)
for j in range(10):
    x=(-1 if j%2 else 1)*.168
    y=(j//2-2)*.34
    cone(x,y,.328,.04,.027,.41,16,5)
    for s in [-1,1]:box(x+.077*s,y,.534,.223,.083,.086,17,0,-.54*s)
    for a in range(5):gem(x+.09*cos(a*1.257),y+.09*sin(a*1.257),.737,.084,[20,10,8,11,14][j//2])
    gem(x,y,.768,.071,7)
save("FolkFlowerBox",(6,0,0))
bpy.data.libraries.write(str(root/"ArtSource/MarketGoods.blend"),{scene},compress=True)
print("Created separate scene",scene.name,"Active scene",bpy.context.scene.name)
