# Run through Blender MCP. Share the palette, primitive builders and OBJ writer with Friends.
from pathlib import Path
art = Path("D:/Unity/Codex/Astra Defenders/ArtSource")
helpers = (art/"Friends.py").read_text(encoding="utf-8").split("# Kit, the striped courier.")[0]
exec(helpers.replace("Friends of Astra", "Elissa • Woodland companions"))
try:
    # Copper fox, snow-white ruff, dark stockings and a curled brush.
    ball(0,-.055,.405,.222,.385,.214,6,12)
    ball(0,.122,.406,.189,.239,.21,24)
    for s in [-1,1]:
        ball(.136*s,.118,.47,.114,.136,.14,27)
        ball(.112*s,-.238,.506,.108,.099,.085,7)
    scarf(.176,.529,.233,.208,12)
    ball(0,.21,.763,.319,.254,.266,6,12)
    for s in [-1,1]:
        badge([(s*.082,.937),(s*.302,1.228),(s*.318,.838)],.279,.152,21)
        badge([(s*.121,.94),(s*.28,1.175),(s*.279,.88)],.292,.028,6)
        badge([(s*.157,.965),(s*.254,1.112),(s*.256,.929)],.312,.029,24)
        badge([(s*.012,.604),(s*.216,.577),(s*.382,.745),(s*.213,.712),(s*.05,.665)],.404,.198,27)
        badge([(s*.236,.775),(s*.37,.818),(s*.286,.704)],.35,.143,6)
        eye(s,.426,.785,.14,.048)
        box(s*.158,.435,.85,.076,.022,.018,21,ry=-.26*s)
    ball(0,.434,.688,.134,.159,.094,27)
    ball(0,.569,.702,.061,.05,.044,0,8)
    badge([(-.05,.932),(0,.88),(.05,.932),(0,.994)],.438,.107,7)
    gem(0,.44,.933,.025,14)
    save("IskraCoat")
    feet("Iskra",21,0,.081,.332,.202,.128)
    for j in range(10):
        w=[.075,.114,.144,.171,.189,.192,.172,.143,.098,.048][j]
        ball(.006*j*j,-.086*j+.005*j*j,.019*j+.006*j*j,w,w*1.14,w*1.08,27 if j>=7 else 6,9)
    save("IskraTail",(0,-.34,.416))

    # White hare, glacier ear tips and a violet traveller's scarf.
    ball(0,-.058,.333,.261,.336,.259,4,12)
    ball(0,.12,.348,.211,.207,.19,27)
    ball(0,-.352,.442,.139,.121,.137,27)
    scarf(.139,.482,.233,.21,19)
    for j in range(2):
        box(-.198,-.074,.44-.061*j,.102,.41,.057,19-j,rx=.12,rz=-.34)
    ball(0,.16,.689,.305,.253,.254,27,12)
    for s in [-1,1]:
        ball(.086*s,.37,.617,.125,.082,.08,4)
        eye(s,.389,.742,.125,.054)
        ball(.205*s,.346,.679,.043,.019,.019,20,7)
        box(.183*s,.316,.817,.065,.016,.02,3,ry=-.2*s)
    badge([(-.048,.672),(.048,.672),(0,.637)],.465,.04,19)
    save("FrostHareCoat",(2,0,0))
    feet("FrostHare",4,27,.089,.256,.167,2.14)
    for s in [-1,1]:
        ball(.071*s,-.035,.243,.104,.082,.287,4,10)
        ball(.095*s,-.042,.417,.093,.076,.136,31,9)
        ball(.065*s,.025,.225,.059,.038,.209,20,9)
        gem(.095*s,.032,.434,.043,14)
        save("FrostHareLeft" if s<0 else "FrostHareRight",(2+.124*s,.109,.878))
    # Faceted collar star with two concentric bezels.
    for scale,y,c in [(1,0,5),(.86,.018,8),(.65,.036,12)]:
        badge([(0,.114*scale),(-.082*scale,0),(0,-.114*scale),(.082*scale,0)],y,.025,c)
    gem(0,.054,0,.054,14)
    save("PetMedal",(1,0,.8))
    assert len(scene.objects)==10
    for o in scene.objects:
        assert len(o.data.polygons) and not o.data.validate()
    bpy.data.libraries.write(str(art/"ElissaPets.blend"),{scene},compress=True)
finally:
    objs=list(scene.objects)
    bpy.data.batch_remove(ids=[scene]+objs+[o.data for o in objs]+mats)
