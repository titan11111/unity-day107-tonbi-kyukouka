# Day107 cute adult beach people: seamless skinned body, vertex colours, calm / angry faces. Run inside Blender.
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Quaternion
ROOT = "/Volumes/開発用SSD/開発データ/Unity/Projects/TitanUnity100/Days/day107/"
MODELS = ROOT + "107 tonbi/Assets/Resources/Models/"
SHOTS = ROOT + "107 tonbi/Shots/cute/"
sc = bpy.data.scenes.get("D107_cute") or bpy.data.scenes.new("D107_cute")
win = bpy.context.window_manager.windows[0]; win.scene = sc
V = lambda *a: Vector(a)
def rgb(h): return tuple(int(h[i:i+2], 16)/255 for i in (0, 2, 4)) + (1.0,)

PEOPLE = {
 "ManA":   dict(f=False, skin="F6BE86", hair="3A2A26", swim="3F78C8", style="short"),
 "ManB":   dict(f=False, skin="C98552", hair="E8B84A", swim="2FAE8F", style="surf"),
 "ManC":   dict(f=False, skin="E8AE7C", hair="9A9A9E", swim="5A6B4A", style="part", glasses=True),
 "WomanGal":   dict(f=True, skin="D9955F", hair="E3AC5C", swim="FF5C9D", swim2="4A78B8", style="gal"),
 "WomanSeiso": dict(f=True, skin="FBD3B0", hair="201A20", swim="27407A", style="long"),
 "WomanMama":  dict(f=True, skin="F2BC8E", hair="6B4330", swim="1F8C8A", style="bob"),
}

PEOPLE.update({
 "KidCap":   dict(f=False, kid=True, skin="F6BE86", hair="3A2A26", swim="35A0D8", pants="2E4A78", style="short", hat="cap",    hatc="E8483C"),
 "KidStraw": dict(f=False, kid=True, skin="DDA070", hair="4A3226", swim="F2A03A", pants="4C7A4A", style="short", hat="straw",  hatc="E9C77A"),
 "KidTwin":  dict(f=True,  kid=True, skin="F8C9A2", hair="4A2E24", swim="F4D23C", pants="3E8FA8", style="twin",  hat=None,     hatc="FF6FA0"),
 "KidBob":   dict(f=True,  kid=True, skin="FBD3B0", hair="241C1E", swim="7BC86C", pants="7A5AA8", style="kidbob", hat="bucket", hatc="FFF2D8"),
})
def segments(fem):
    k = .86 if fem else 1.0
    S = {"hips": (V(0,0,.68), V(0,0,.86), .150 if fem else .150, .108 if fem else .130),
         "chest": (V(0,0,.86), V(0,0,1.12), .108 if fem else .130, .140 if fem else .175),
         "neck": (V(0,0,1.14), V(0,0,1.30), .070 if fem else .085, .068 if fem else .082)}
    sh = .155 if fem else .19
    for s, x in (("R", -1), ("L", 1)):
        S["arm"+s]   = (V(sh*x,0,1.11), V((sh+.10)*x,0,.92), .085*k*.92, .068*k)
        S["fore"+s]  = (V((sh+.10)*x,0,.92), V((sh+.145)*x,-.01,.72), .068*k, .054*k)
        S["hand"+s]  = (V((sh+.145)*x,-.01,.72), V((sh+.155)*x,-.02,.65), .060*k, .076*k)
        S["thigh"+s] = (V(.085*x,0,.68), V(.11*x,0,.39), .112 if fem else .118, .078 if fem else .086)
        S["shin"+s]  = (V(.11*x,0,.39), V(.12*x,0,.10), .076*k if fem else .084, .058*k if fem else .064)
        S["foot"+s]  = (V(.12*x,.01,.065), V(.125*x,-.13,.050), .070*k, .058*k)
    return S

def segdist(p, a, b, r0, r1):
    ab = b - a; t = max(0, min(1, (p - a).dot(ab)/ab.length_squared))
    return (p - (a + ab*t)).length - (r0 + (r1 - r0)*t)

class Group:
    """Collects coloured primitives into one mesh."""
    def __init__(s): s.v, s.f, s.c = [], [], []
    def add(s, bm, color):
        n = len(s.v); bm.verts.ensure_lookup_table(); bm.verts.index_update()
        s.v += [v.co.copy() for v in bm.verts]
        for f in bm.faces: s.f.append([n + v.index for v in f.verts]); s.c.append(color)
        bm.free()
    def ball(s, c, r, color, sub=2, rot=None):
        bm = bmesh.new(); R = rot or Matrix.Identity(3)
        for v in bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)["verts"]:
            v.co = Vector(c) + R @ Vector((v.co.x*r[0], v.co.y*r[1], v.co.z*r[2]))
        s.add(bm, color)
    def tuft(s, c, d, l, r, color):
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=r, radius2=r*.22, depth=l)
        q = Vector((0,0,1)).rotation_difference(Vector(d).normalized())
        bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c) + Vector(d).normalized()*l*.3) @ q.to_matrix().to_4x4(), verts=bm.verts)
        s.add(bm, color)
    def build(s, name):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); me.update()
        col = me.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
        for p in me.polygons:
            for li in p.loop_indices: col.data[li].color_srgb = s.c[p.index]
        o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o

def remesh(balls, voxel, ratio, smooth=5):
    bm = bmesh.new()
    for c, r, sq in balls:
        for v in bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)["verts"]:
            v.co = Vector((c[0]+v.co.x*r, c[1]+v.co.y*r*sq, c[2]+v.co.z*r))
    me = bpy.data.meshes.new("tmp"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("tmp", me); sc.collection.objects.link(o)
    m = o.modifiers.new("r", "REMESH"); m.mode = "VOXEL"; m.voxel_size = voxel
    m = o.modifiers.new("s", "SMOOTH"); m.factor = .6; m.iterations = smooth
    m = o.modifiers.new("d", "DECIMATE"); m.ratio = ratio
    with bpy.context.temp_override(window=win, scene=sc, view_layer=sc.view_layers[0]):
        dg = bpy.context.evaluated_depsgraph_get(); dg.update()
        out = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    bpy.data.objects.remove(o); return out

def chain(a, b, r0, r1, sq=1.0):
    a, b = Vector(a), Vector(b); n = max(3, int((b-a).length/.022))
    return [(a.lerp(b, i/n), r0 + (r1-r0)*i/n, sq) for i in range(n+1)]

def make_body(P, SEG):
    fem = P["f"]; balls = []
    for k, (a, b, r0, r1) in SEG.items(): balls += chain(a, b, r0, r1, .72 if k in ("hips","chest") else 1.0)
    for x in (-1, 1):
        if fem: balls += [(V(.058*x,-.062,1.035), .066, .8), (V(.135*x,0,1.10), .068, 1.0)]
        else:   balls += [(V(.075*x,-.055,1.055), .085, .6), (V(.17*x,0,1.12), .085, 1.0)]
    if P.get("kid"):
        balls = []
        for k, (a, b, r0, r1) in SEG.items(): balls += chain(a, b, r0*1.04, r1*1.04, .75 if k in ("hips","chest") else 1.0)
    me = remesh(balls, .013, .12)
    # swimwear bands, cut cleanly
    st = P["style"]
    bands = [(.49,.82,P["swim"])] if not fem else \
            [(.97,1.09,P["swim"]), (.60,.80,P["swim"])] if st == "gal" else [(.62,1.10,P["swim"])]
    if st == "gal": bands = [(.97,1.09,P["swim"]), (.70,.80,P["swim"]), (.56,.70,P["swim2"])]
    if P.get("kid"): bands = [(.81,1.27,P["swim"]), (.43,.81,P["pants"])]
    bm = bmesh.new(); bm.from_mesh(me)
    for lo, hi, _ in bands:
        for z in (lo, hi): bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=(0,0,z), plane_no=(0,0,1))
    g = Group(); bm.verts.index_update()
    g.v = [v.co.copy() for v in bm.verts]
    for f in bm.faces:
        c = f.calc_center_median(); nb = min(SEG, key=lambda k: segdist(c, *SEG[k]))
        color = rgb(P["skin"])
        if nb.startswith(("hips","chest","thigh")):
            for lo, hi, hx in bands:
                if lo < c.z < hi: color = rgb(hx)
        if P.get("kid") and (nb.startswith("arm") or nb == "neck") and c.z < 1.17 and c.z > .9: color = rgb(P["swim"])   # sleeves
        g.f.append([v.index for v in f.verts]); g.c.append(color)
    bm.free(); bpy.data.meshes.remove(me)
    return g.build("Body")

HC = V(0, -.005, 1.52)
def make_head(P):
    g = Group(); st = P["style"]; skin, hair = rgb(P["skin"]), rgb(P["hair"]); fem = P["f"]
    bm = bmesh.new()
    for v in bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)["verts"]:
        p = v.co.copy(); jaw = 1.0 - (0 if P.get("kid") else .24 if fem else .16)*max(0, -p.z)
        v.co = HC + Vector((p.x*.245*jaw, p.y*.225*jaw, p.z*.25))
    g.add(bm, skin)
    for x in (-1, 1):
        g.ball((.243*x,.01,1.49), (.032,.028,.056), skin)
        g.ball((.083*x,-.218,1.500), (.028,.015,.038), rgb("1E1412"))
        g.ball((.083*x-.009,-.234,1.514), (.009,.005,.009), rgb("FFFFFF"), 1)
        if fem or P.get("kid"):
            g.ball((.135*x,-.196,1.448), (.030,.010,.018), rgb("F48C86"), 1)
        if fem and not P.get("kid"):
            g.ball((.108*x,-.217,1.535), (.020,.008,.008), rgb("1E1412"), 1, Matrix.Rotation(-.6*x, 3, "Y"))   # lashes
    g.ball((0,-.229,1.452), (.020,.024,.024), tuple(c*.93 for c in skin[:3])+(1,), 1)
    # hair cap with an open face
    bm = bmesh.new()
    for v in bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)["verts"]:
        v.co = Vector((v.co.x*.264, .014 + v.co.y*.248, 1.532 + v.co.z*.270))
    kill = [f for f in bm.faces if (f.calc_center_median().y < -.075 and f.calc_center_median().z < 1.665) or (f.calc_center_median().y < .07 and f.calc_center_median().z < 1.44) or f.calc_center_median().z < 1.34]
    bmesh.ops.delete(bm, geom=kill, context="FACES")
    if P.get("hat"): bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().z > 1.66], context="FACES")
    g.add(bm, hair)
    random.seed(len(st)*11)
    def bang(x, z, tilt, w=.075, h=.052):
        g.ball((x, -.200 + abs(x)*.22, z), (w, .040, h), hair, 2, Matrix.Rotation(tilt, 3, "Y"))
    if st in ("short","surf","part"):
        for i in range(0 if P.get("hat") else 34):
            th = random.uniform(0, math.tau); ph = random.uniform(.05, 1.0)
            n = Vector((math.sin(ph)*math.cos(th), math.sin(ph)*math.sin(th), math.cos(ph)))
            if n.y < -.5 and n.z < .78: continue
            r = .085 if st != "part" else .055
            g.ball(Vector((0,.02,1.60)) + Vector((n.x*.20, n.y*.19, n.z*(.18 if st != "surf" else .21))), (r, r, r*.72), hair)
        if P.get("hat"): pass
        elif st == "part": bang(-.09, 1.71, -.35, .10, .045); bang(.07, 1.73, .25, .13, .05)
        else:
            for x, t in ((-.13,.5), (-.04,.45), (.06,.4), (.14,.3)): bang(x, 1.70, t, .072, .040)
        if st == "surf":
            for x in (-1,1): g.ball((.235*x,.04,1.47), (.055,.085,.10), hair)
    elif st in ("twin","kidbob"):
        for x, t, z in ((-.14,.55,1.665), (-.06,.35,1.690), (.03,.1,1.700), (.12,-.45,1.672)): bang(x, z - (.05 if P.get("hat") else 0), t, .075, .045)
        L = []
        for x in (-1,1):
            if st == "twin": L += chain((.25*x,.06,1.62), (.36*x,.08,1.34), .085, .060)
            else: L += chain((.215*x,.03,1.58), (.23*x,.03,1.40), .082, .075)
        if st == "kidbob": L += chain((-.12,.16,1.46), (.12,.16,1.46), .10, .10, .8)
        me = remesh(L, .016, .14, 3); bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me); g.add(bm, hair)
        if st == "twin":
            for x in (-1,1): g.ball((.255*x,.055,1.63), (.040,.040,.040), rgb(P["hatc"]), 1)
    else:
        for x, t, z in ((-.14,.55,1.665), (-.06,.35,1.690), (.03,.1,1.700), (.12,-.45,1.672)): bang(x, z, t, .075, .055)
        L = []
        low = {"long": 1.00, "gal": 1.06, "bob": 1.36}[st]
        for x in (-.15,-.05,.05,.15): L += chain((x,.15,1.62), (x*1.15,.17,low+.03), .11, .085 if st != "bob" else .10, .8)
        for x in (-1,1): L += chain((.225*x,.0,1.58), (.232*x,.01,low+.05 if st != "bob" else 1.37), .072, .062)
        if st == "gal":
            for i in range(30):      # loose curls
                x = random.choice((-1,1))*random.uniform(.12,.26); z = random.uniform(1.06,1.38)
                L.append((V(x, random.uniform(.03,.20), z), random.uniform(.052,.07), 1.0))
        me = remesh(L, .016, .14, 3); bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me); g.add(bm, hair)
    hat = P.get("hat")
    if hat:
        hc = rgb(P["hatc"])
        bm = bmesh.new()
        for v in bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)["verts"]:
            v.co = Vector((v.co.x*.285, .012 + v.co.y*.270, 1.665 + max(v.co.z, -.02)*.165))
        g.add(bm, hc)
        if hat == "cap": g.ball((0,-.27,1.668), (.15,.13,.014), hc, 2)
        else:
            w = .40 if hat == "straw" else .34
            g.ball((0,.012,1.662), (w, w*.95, .016), hc, 3)
            g.ball((0,.012,1.690), (.290,.276,.022), rgb("E8483C" if hat == "straw" else "6FB7E8"), 3)
    if st == "gal":
        for x, y in ((0,0),(.028,0),(-.028,0),(0,.028),(0,-.028)): g.ball((.17+x,-.165,1.69+y), (.020,.014,.020), rgb("FFE14A"), 1)   # hair clip
        for x in (-1,1): g.ball((.252*x,-.01,1.425), (.022,.022,.022), rgb("FFD34A"), 1)                                             # earrings
    if st == "long":
        for i in range(5):
            a = i*math.tau/5; g.ball((-.225+.036*math.cos(a), -.10, 1.66+.036*math.sin(a)), (.030,.016,.030), rgb("FFFFFF"), 1)
        g.ball((-.225,-.118,1.66), (.018,.010,.018), rgb("FFC83D"), 1)
    if P.get("glasses"):
        dark = rgb("2A2E36")
        for x in (-1,1):
            for i in range(18):
                a = i*math.tau/18; g.ball((.083*x+.052*math.cos(a), -.240, 1.500+.048*math.sin(a)), (.009,.006,.009), dark, 1)
        g.ball((0,-.242,1.51), (.028,.006,.007), dark, 1)
    return g

def make_faces(P):
    calm, angry = Group(), Group(); k = rgb("1E1412") if not P["f"] else rgb("4A2A26")
    for x in (-1,1):
        calm.ball((.085*x,-.222,1.574), (.048,.011,.012), k, 1, Matrix.Rotation(.06*x,3,"Y"))
        angry.ball((.084*x,-.226,1.560), (.060,.014,.019), k, 1, Matrix.Rotation(-.5*x,3,"Y"))
    lip = rgb("D9566B") if P["f"] else rgb("8A3B34")
    for i in range(13):
        t = (i-6)/6
        calm.ball((.056*t, -.208+.012*t*t, 1.386+.026*t*t), (.011,.008,.009), lip, 1)
    angry.ball((0,-.196,1.378), (.074,.028,.056), rgb("7A1F28"), 2)
    angry.ball((0,-.219,1.406), (.052,.010,.012), rgb("FFFFFF"), 1)     # teeth
    angry.ball((0,-.216,1.350), (.040,.014,.016), rgb("F0706A"), 1)     # tongue
    for x in (-1,0,1):                                                  # anger mark
        angry.ball((.19+.028*x,-.18,1.70+.010*abs(x)), (.022,.008,.008), rgb("FF3030"), 1)
        angry.ball((.19+.010*abs(x),-.18,1.70+.028*x), (.008,.008,.022), rgb("FF3030"), 1)
    return calm, angry

PARENT = {"chest":"hips","neck":"chest","head":"neck"}
for s in "RL": PARENT.update({"arm"+s:"chest","fore"+s:"arm"+s,"hand"+s:"fore"+s,"thigh"+s:"hips","shin"+s:"thigh"+s,"foot"+s:"shin"+s})

def build(name):
    for o in list(sc.collection.all_objects): bpy.data.objects.remove(o)
    P = PEOPLE[name]; SEG = segments(P["f"])
    body = make_body(P, SEG)
    arm = bpy.data.armatures.new("rig"); rig = bpy.data.objects.new("Rig", arm); sc.collection.objects.link(rig)
    for o in sc.collection.all_objects: o.select_set(False, view_layer=sc.view_layers[0])
    rig.select_set(True, view_layer=sc.view_layers[0]); sc.view_layers[0].objects.active = rig
    bones = dict(SEG); bones["head"] = (V(0,0,1.28), V(0,0,1.75), 0, 0)
    with bpy.context.temp_override(window=win, scene=sc, view_layer=sc.view_layers[0], active_object=rig, object=rig):
        bpy.ops.object.mode_set(mode="EDIT")
        for k, (a, b, *_r) in bones.items():
            e = arm.edit_bones.new(k); e.head = a; e.tail = b
        for k, p in PARENT.items(): arm.edit_bones[k].parent = arm.edit_bones[p]
        bpy.ops.object.mode_set(mode="OBJECT")
    groups = {k: body.vertex_groups.new(name=k) for k in SEG}
    for v in body.data.vertices:
        d = sorted((max(.004, segdist(v.co, *SEG[k]) + .03), k) for k in SEG)[:3]
        w = [(1/x)**7 for x, _ in d]; tot = sum(w)
        for wi, (_, k) in zip(w, d): groups[k].add([v.index], wi/tot, "REPLACE")
    S = Matrix.Translation((0,0,1.27)) @ Matrix.Scale(1.34 if P.get("kid") else 1.14, 4) @ Matrix.Translation((0,0,-1.29))
    calm, angry = make_faces(P)
    parts = [body]
    for g, n in ((make_head(P), "Head"), (calm, "FaceCalm"), (angry, "FaceAngry")):
        g.v = [S @ v for v in g.v]; o = g.build(n)
        o.vertex_groups.new(name="head").add(list(range(len(o.data.vertices))), 1.0, "REPLACE"); parts.append(o)
    for o in parts: o.modifiers.new("a", "ARMATURE").object = rig; o.parent = rig
    return rig, parts

def rot(rig, bone, x=0, y=0, z=0):
    pb = rig.pose.bones[bone]; M = rig.data.bones[bone].matrix_local.to_3x3()
    R = Matrix.Rotation(math.radians(z),3,"Z") @ Matrix.Rotation(math.radians(y),3,"Y") @ Matrix.Rotation(math.radians(x),3,"X")
    pb.rotation_mode = "QUATERNION"; pb.rotation_quaternion = (M.inverted() @ R @ M).to_quaternion()
POSES = {"stand": {}, "walk": {"thighR":(-28,0,0),"shinR":(12,0,0),"thighL":(24,0,0),"shinL":(26,0,0),"armR":(24,0,0),"foreR":(-15,0,0),"armL":(-28,0,0),"foreL":(-30,0,0)},
         "angry": {"armR":(-35,45,0),"foreR":(-105,30,0),"armL":(0,-28,0),"foreL":(-55,0,0),"thighR":(0,10,0),"thighL":(0,-10,0),"chest":(8,0,0),"head":(4,8,0)}}

def shoot(name, rig, parts, poses):
    cam = bpy.data.cameras.new("cam"); c = bpy.data.objects.new("D107cuteCam", cam); sc.collection.objects.link(c)
    cam.type = "ORTHO"; cam.ortho_scale = 2.2; c.location = (0,-6,1.02); c.rotation_euler = (math.pi/2,0,0); sc.camera = c
    sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading
    sh.light = "STUDIO"; sh.color_type = "VERTEX"; sh.show_shadows = False
    sc.view_settings.view_transform = "Standard"; sc.view_settings.exposure = .55
    sc.render.film_transparent = True; sc.render.resolution_x = 440; sc.render.resolution_y = 800
    for p in poses:
        for pb in rig.pose.bones: pb.rotation_mode = "QUATERNION"; pb.rotation_quaternion = Quaternion()
        for b, a in POSES[p].items(): rot(rig, b, *a)
        for o in parts:
            if o.name.startswith("Face"): o.hide_render = o.hide_viewport = (o.name.startswith("FaceAngry") != (p == "angry"))
        rig.rotation_euler = (0,0,math.radians(90) if p == "walk" else 0)
        bpy.context.view_layer.update()
        sc.render.filepath = SHOTS + name + "_" + p + ".png"
        bpy.ops.render.render(write_still=True, scene=sc.name)
    rig.rotation_euler = (0,0,0)
    for pb in rig.pose.bones: pb.rotation_quaternion = Quaternion()
    for o in parts: o.hide_render = o.hide_viewport = False
    bpy.context.view_layer.update()

def export(name, rig, parts):
    for o in sc.collection.all_objects: o.select_set(o == rig or o in parts, view_layer=sc.view_layers[0])
    with bpy.context.temp_override(window=win, scene=sc, view_layer=sc.view_layers[0], active_object=rig, object=rig):
        bpy.ops.export_scene.fbx(filepath=MODELS + "D107_Cute_" + name + ".fbx", use_selection=True, object_types={"ARMATURE","MESH"},
            axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False, bake_anim=False,
            colors_type="SRGB", path_mode="STRIP")

for name in [n for n in PEOPLE if n.startswith(ONLY)]:
    rig, parts = build(name)
    shoot(name, rig, parts, ["stand","walk"] if name.startswith("Kid") else ["stand","angry"])
    export(name, rig, parts)
    print(name, sum(len(o.data.polygons) for o in parts))
win.scene = bpy.data.scenes["Scene"]
