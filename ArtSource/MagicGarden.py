# Blender MCP. New scene only. Keep the artist's active scene unchanged.
from pathlib import Path
src=Path("D:/Unity/Codex/Astra Defenders/ArtSource/Village.py").read_text(encoding="utf-8")
exec(src[:src.index("def keg(")].replace("Starfall • village","Astra • celestial garden"))
# Faceted pointed leaf or petal. Blender Z is Unity Y.
def blade(x,y,z,a,length,rise,w,c,edge,curl=0,bend=0):
    i=len(V)
    def v(t,s,h):
        u=length*t
        side=s*w+bend*t*t
        return (x+cos(a)*u-sin(a)*side,y+sin(a)*u+cos(a)*side,z+rise*t+h)
    V.extend([v(0,0,0),v(.41,-1,curl),v(.73,-.69,curl*.61),v(1,0,0),v(.73,.69,curl*.61),v(.41,1,curl),v(.51,0,curl+w*.58),v(.51,0,curl-w*.42)])
    for k in range(6):
        face([i+k,i+(k+1)%6,i+6],c if k<3 else edge)
        face([i+(k+1)%6,i+k,i+7],edge)
def ring(n,r,h,w,z,c,d,phase=0,curl=0,bend=0):
    for j in range(n):blade(0,0,z,2*pi*j/n+phase,r,h,w,c,d,curl,bend)
def crown(n,r,z,c,sz):
    for k in range(n):
        a=k*2*pi/n
        gem(r*cos(a),r*sin(a),z+.025*sin(3*a),sz,c)
def seed(i):
    cone(0,0,0,.39,.28,.13,22,10)
    cone(0,0,.13,.28,.22,.038,23,10)
    cone(0,0,.156,.143,.172,.12,6,7)
    cone(0,0,.276,.172,.012,.169,light[i],7)
    cone(0,0,.236,.185,.181,.045,7)
    gem(0,0,.483,.069,accent[i])
def blossom(i,stage):
    ripe=stage==4
    if i==0: # tongues of flame
        ring(8,.46,.32,.14,.62,10,9,.21,.03,.13)
        ring(7,.38,.54,.127,.65,28,11,0,.114,.11)
        ring(5,.185,.569,.136,.7,29,7,.2,.04,.08)
        gem(0,0,1.116,.201,8)
        if ripe:
            for j in range(7):
                a=j*2.39
                gem(.375*sin(a),.375*cos(a),1.18+.26*sin(a*3),.045,29)
    elif i==1: # frost geode and split roots
        ring(6,.465,.26,.092,.331,31,14,0,.052)
        for k in range(6):
            a=k*pi/3
            x=.24*cos(a);y=.24*sin(a);z=.52+(k%2)*.17
            cone(x,y,.398,.087,.134,z-.183,30,5)
            cone(x,y,z+.215,.134,.004,.204,14 if k%2 else 3,5)
        cone(0,0,.4,.166,.212,.475,31,6)
        cone(0,0,.875,.212,.012,.438,4,6)
        if ripe:crown(6,.38,1.061,14,.061)
    elif i==2: # serrated storm fronds
        for j in range(5):
            a=j*pi*.4
            blade(0,0,.304,a,.368,.786,.119,18,19,.07,.155)
            blade(.18*cos(a),.18*sin(a),.741,a,.213,.174,.071,20,31,.02,-.06)
        ring(5,.285,.232,.13,.85,19,20,.47)
        gem(0,0,1.133,.176,14)
        if ripe:
            for j in range(3):
                x=.16-j*.092
                box(x,-.183,1.403-j*.131,.069,.056,.205,29,0,-.669 if j!=1 else 1.24)
    elif i==3: # silver grass and crescent
        for k in range(11):
            a=k*2.4
            blade(0,0,.068,a,.27+.1*sin(a),.49+.58*(k%4)/3,.066,13,14,.12,.166)
        if ripe:
            for k in range(10):
                a=.89+k*.50
                gem(.2*cos(a),0,1.204+.2*sin(a),.039+.042*sin(pi*k/9),8)
            gem(.136,0,1.19,.079,4)
        else:gem(0,0,1.09,.135,4)
    elif i==4: # star blossom
        ring(5,.549,.129,.166,.825,19,18,.29,.097)
        ring(5,.47,.256,.14,.851,7,8,.29,.034)
        ring(5,.307,.277,.133,.89,11,20,.93,.055)
        gem(0,0,1.142,.167,29)
        if ripe:crown(5,.419,1.24,8,.053)
    else: # crimson lotus
        ring(9,.53,.105,.15,.447,9,10,0,.104)
        ring(9,.466,.318,.142,.5,10,11,.34,.056)
        ring(7,.311,.411,.159,.562,11,10,.12,.062)
        ring(5,.203,.387,.117,.644,20,11,.24,.046)
        gem(0,0,.985,.146,7)
        if ripe:gem(0,0,1.277,.127,10)
    if ripe:
        cone(0,0,.037,.365,.36,.027,7,12)
        crown(9,.372,.16,light[i],.038)
light=[29,14,20,14,8,11]
accent=[28,31,19,13,7,10]
for i in range(6):
    for stage in range(5):
        if not stage: seed(i)
        else:
            h=[.726,.548,.794,.69,.884,.55][i]
            h=h if stage>=3 else [.1,.313,.577][stage]
            cone(0,0,.017,.066,.029,h,15,7)
            ring(2 if stage==1 else 5,.24 if stage==1 else .371,.227,.098,.03,16,17,i,.054)
            if stage==1:gem(0,0,h,.068,light[i])
            if stage>=2:
                ring(4,.349,.203,.086,h*.47,15,16,.47,.071)
                ring(3,.228,.234,.071,h*.57,accent[i],light[i],.17)
            if stage==2:
                cone(0,0,h,.071,.165,.135,accent[i],6)
                cone(0,0,h+.135,.165,.004,.195,light[i],6)
            if stage>=3:blossom(i,stage)
            if stage==3:
                V[:]=[(x*.79,y*.79,z*.83) for x,y,z in V]
        save("Flora%d_%d"%(i,stage),(1.54*i,1.759*stage,0))
# Empty raised beds with copper dividers, inset gems and brass feet.
for s in [-1,1]:
    box(.899*s,0,.196,.134,1.48,.343,22)
    box(0,.676*s,.196,1.74,.116,.341,23)
    box(.899*s,0,.366,.15,1.486,.047,6)
    box(0,.676*s,.366,1.755,.136,.047,6)
    box(.297*s,0,.233,.042,1.23,.241,6)
    for t in [-1,1]:
        box(.877*s,.663*t,.229,.166,.166,.421,5)
        cone(.877*s,.663*t,.429,.117,.086,.061,7,6)
        gem(.877*s,.663*t,.497,.065,14)
    for j in [-1,0,1]:
        box(.581*j,.736*s,.189,.148,.037,.148,7,0,pi/4)
        box(.581*j,.762*s,.189,.093,.027,.093,13,0,pi/4)
box(0,0,.155,1.725,1.31,.217,21)
box(0,0,.28,1.729,.052,.143,6)
for i in range(6):
    x=(i%3-1)*.58;y=i//3*.642-.33
    for j in range(4):box(x,y+(j-1.5)*.136,.281,.52,.112,.054,5 if j%2 else 22)
save("FloraBed",(-2,0,0))
bpy.data.libraries.write(str(root/"ArtSource/MagicGarden.blend"),{scene},compress=True)
print("Created",len(scene.objects),"objects in",scene.name,"Active scene",bpy.context.scene.name)
