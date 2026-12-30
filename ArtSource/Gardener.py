# Blender MCP, private collection with the same UV palette as the rest of the village.
from pathlib import Path
art=Path("D:/Unity/Codex/Astra Defenders/ArtSource")
source=(art/"Village.py").read_text(encoding="utf-8")
exec(source.split("def keg(")[0].replace("Starfall • village","Miron • orchard"))
exec("def oval("+source.split("def oval(")[1].split("for id,(name,cloth")[0])
try:
    # Leather gaiters, moss apron, stitched patch pockets and seed satchel.
    for s in (-1,1):
        x=.19*s
        box(x,-.07,.145,.32,.5,.24,5)
        box(x,-.06,.051,.345,.525,.084,21)
        cone(x,0,.2,.17,.148,.3,22)
        cone(x,0,.46,.173,.178,.08,6)
        cone(x,0,.54,.146,.184,.34,30)
        box(x,-.147,.401,.109,.04,.074,7)
    cone(0,0,.672,.444,.344,.385,15,12)
    cone(0,0,.94,.361,.388,.471,17,12)
    cone(0,0,1.411,.389,.198,.204,16,12)
    band(.932,.407,.142,5)
    box(0,-.377,1.04,.598,.132,.79,30)
    for s in [-1,1]:
        box(.205*s,-.369,1.417,.103,.119,.342,22,0,-.255*s)
        disc(.185*s,-.456,1.331,.042,.04,7)
        box(.138*s,-.448,.9,.217,.066,.213,31)
        box(.138*s,-.485,1.01,.227,.032,.037,4)
        for j in range(3):box(s*(.087+j*.046),-.484,.818,.018,.02,.026,8)
    jewel(0,-.458,1.178,.146,17)
    oval(0,.29,1.238,.41,.275,.48,5,12)
    for i in range(3):box(0,.494,1.03+.179*i,.673,.107,.075,6)
    for j in range(5):oval((j-2)*.154,.342,1.666,.11,.14,.208+(j%2)*.116,16+j%2)
    band(1.47,.344,.14,9)
    save("MironCoat")
    # Kindly face, sweeping white moustache, braids and a straw hat with a flowering sprig.
    oval(0,.045,.41,.537,.47,.525,25,14)
    oval(0,-.087,.368,.501,.45,.464,23,16)
    oval(0,-.273,.096,.406,.224,.24,3,14)
    for s in [-1,1]:
        oval(s*.504,-.052,.32,.087,.081,.133,23)
        oval(.192*s,-.486,.371,.064,.043,.09,0)
        oval(.18*s,-.521,.41,.02,.016,.026,27,6)
        box(.188*s,-.5,.51,.185,.049,.043,4,0,s*.14)
        oval(.309*s,-.445,.267,.075,.026,.037,6)
        oval(.145*s,-.528,.177,.169,.065,.076,4,10)
        oval(.267*s,-.493,.19,.075,.052,.045,27)
        oval(.408*s,-.271,.452,.089,.125,.211,3)
    oval(0,-.547,.277,.098,.091,.083,23)
    box(0,-.51,.115,.114,.04,.029,21)
    for j in range(5):
        cone(0,0,.654+j*.021,.866-j*.057,.849-j*.057,.025,7 if j%2==0 else 6,20)
    cone(0,0,.707,.561,.404,.377,7,16)
    for j in range(4):band(.939+j*.04,.479-.014*j,.014,6)
    band(.752,.565,.144,15)
    band(.76,.57,.031,17)
    for s in (-1,1):box(.344+.095*s,-.455,.982,.11,.056,.29,16,0,-.44*s)
    flower(.34,-.501,.893,.118,8)
    disc(.34,-.562,.893,.066,.033,6)
    save("MironHead",(0,0,1.55))
    for s in [-1,1]:
        cone(0,0,-.382,.138,.184,.409,16)
        cone(0,0,-.381,.152,.162,.1,17)
        oval(0,0,-.452,.129,.143,.143,23)
        if s>0:
            # Copper watering can with spout and a raised brass bail.
            cone(0,-.046,-.925,.211,.164,.292,12,12)
            cone(0,-.046,-.924,.215,.218,.048,7,12)
            cone(0,-.046,-.654,.184,.177,.044,6)
            for x in [-.127,.127]:box(x,-.036,-.567,.043,.045,.211,7)
            box(0,-.036,-.468,.302,.048,.047,5)
            box(.271,-.061,-.683,.082,.099,.399,13,0,.86)
            oval(.42,-.061,-.552,.08,.113,.071,7)
            jewel(0,-.247,-.776,.124,14)
        else:
            box(0,0,-.456,.056,.07,.711,5)
            box(0,0,-.204,.081,.082,.064,7)
            box(0,0,-.742,.194,.079,.218,3)
            box(0,0,-.819,.14,.077,.14,25,0,pi/4)
            box(0,-.048,-.738,.027,.02,.182,4)
        save("MironRight" if s>0 else "MironLeft",(.42*s,0,1.41))
    # Three planting pockets on a tier which fits the original garden footprint.
    for s in (-1,1):
        box(.854*s,.065,-.313,.087,.12,.645,5)
        box(.854*s,.065,.013,.121,.149,.061,7)
        gem(.854*s,.065,.103,.073,14)
        box(.854*s,0,-.088,.095,.483,.184,22)
        box(0,.221*s,-.09,1.752,.062,.197,6)
        box(0,.221*s,-.021,1.758,.071,.032,7)
        box(.29*s,0,-.065,.038,.44,.141,5)
    for i in [-1,0,1]:
        box(.569*i,0,-.074,.527,.418,.15,21)
        box(.569*i,0,.008,.503,.392,.024,22)
        jewel(.569*i,-.244,-.096,.096,17)
    save("OrchardTier",(2.5,0,.65))
    # A hand-thrown pot for the botanical demonstration.
    cone(0,0,0,.297,.428,.431,6,12)
    band(.334,.462,.119,22)
    band(.443,.463,.049,7)
    band(.466,.399,.035,21)
    for i in range(12):
        a=i*pi/6
        box(.392*sin(a),-.392*cos(a),.258,.126,.048,.126,15,0,pi/4,a)
        gem(.403*sin(a),-.403*cos(a),.258,.052,17)
    save("MironPot",(-2,0,0))
    assert len(scene.objects)==6
    for o in scene.objects:
        assert len(o.data.polygons) and not o.data.validate()
    bpy.data.libraries.write(str(art/"Gardener.blend"),{scene},compress=True)
finally:
    objs=list(scene.objects)
    bpy.data.batch_remove(ids=[scene]+objs+[o.data for o in objs]+mats)
