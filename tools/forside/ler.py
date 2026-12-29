"""Byggeklodser til forsidens spilbilleder: bløde "ler"-former i Blender (pakken bpy), lys, kamera og optagelse.

Alle mål er i meter i en lille verden på ca. 4 x 4 x 4. Jorden er z = 0, og kameraet ser mod +y (en figur har sit ansigt mod -y).
"""
import math

import bpy  # skal hentes først: bmesh og mathutils ligger inde i den
import bmesh
from mathutils import Matrix, Vector

_mat = {}


def nulstil():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _mat.clear()


# ---------- Farver ----------
def _lin(h):
    h = h.lstrip('#')
    return [((c / 12.92) if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4) for c in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))]


def farve(h, ru=0.42, metal=0.0, lys=0.0, blod=0.0, lak=0.0, glas=0.0):
    """Et materiale. ru: ruhed, lys: lyser selv, blod: lyset går lidt ind (hud, ost), lak: blank overflade, glas: gennemsigtigt."""
    n = (h, ru, metal, lys, blod, lak, glas)
    if n in _mat:
        return _mat[n]
    m = bpy.data.materials.new(str(n))
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    c = (*_lin(h), 1)
    b.inputs['Base Color'].default_value = c
    b.inputs['Roughness'].default_value = ru
    b.inputs['Metallic'].default_value = metal
    if lys:
        b.inputs['Emission Color'].default_value = c
        b.inputs['Emission Strength'].default_value = lys
    if blod:
        b.inputs['Subsurface Weight'].default_value = blod
        b.inputs['Subsurface Radius'].default_value = (0.12, 0.05, 0.03)
        b.inputs['Subsurface Scale'].default_value = 0.5
    if lak:
        b.inputs['Coat Weight'].default_value = lak
        b.inputs['Coat Roughness'].default_value = 0.08
    if glas:
        b.inputs['Transmission Weight'].default_value = glas
        b.inputs['IOR'].default_value = 1.2
    _mat[n] = m
    return m


def _m(f):
    return f if isinstance(f, bpy.types.Material) else farve(f or '#cccccc')


def _obj(me, f, sted=(0, 0, 0), drej=(0, 0, 0), glat=True):
    o = bpy.data.objects.new('del', me)
    bpy.context.scene.collection.objects.link(o)
    if f is not None:
        me.materials.append(_m(f))
    if glat:
        me.shade_smooth()
    o.location = sted
    o.rotation_euler = [math.radians(a) for a in drej]
    return o


def _bm(lav):
    bm = bmesh.new()
    lav(bm)
    me = bpy.data.meshes.new('m')
    bm.to_mesh(me)
    bm.free()
    return me


# ---------- Former ----------
def kugle(r, f, sted=(0, 0, 0), drej=(0, 0, 0)):
    """r er et tal eller (x, y, z)."""
    r = (r, r, r) if isinstance(r, (int, float)) else r
    me = _bm(lambda b: bmesh.ops.create_uvsphere(b, u_segments=48, v_segments=32, radius=1))
    me.transform(Matrix.Diagonal((*r, 1)))
    return _obj(me, f, sted, drej)


def _kant(o, r, led=5):
    if r:
        b = o.modifiers.new('kant', 'BEVEL')
        b.width = r
        b.segments = led
        b.limit_method = 'ANGLE'
        b.angle_limit = math.radians(35)
        b.use_clamp_overlap = True
        w = o.modifiers.new('n', 'WEIGHTED_NORMAL')
        w.keep_sharp = False
    return o


def kasse(b, d, h, f, sted=(0, 0, 0), r=0.05, drej=(0, 0, 0)):
    """Kasse med runde kanter, midten i `sted`."""
    me = _bm(lambda m: bmesh.ops.create_cube(m, size=1))
    me.transform(Matrix.Diagonal((b, d, h, 1)))
    return _kant(_obj(me, f, sted, drej), min(r, b / 2.01, d / 2.01, h / 2.01))


def cyl(r, h, f, sted=(0, 0, 0), r2=None, kant=0.03, drej=(0, 0, 0), sider=64):
    me = _bm(lambda m: bmesh.ops.create_cone(m, cap_ends=True, segments=sider, radius1=r, radius2=r if r2 is None else r2, depth=h))
    return _kant(_obj(me, f, sted, drej), kant)


def ring(R, r, f, sted=(0, 0, 0), drej=(0, 0, 0), fra=0, til=360):
    """En ring (donut). Med fra/til kun en bue."""
    if til - fra >= 360:
        return ror([(R * math.cos(a), R * math.sin(a), 0) for a in [i * math.tau / 48 for i in range(48)]], r, f, sted, drej, lukket=True)
    n = 32
    return ror([(R * math.cos(math.radians(fra + (til - fra) * i / n)), R * math.sin(math.radians(fra + (til - fra) * i / n)), 0) for i in range(n + 1)], r, f, sted, drej)


def ror(p, r, f, sted=(0, 0, 0), drej=(0, 0, 0), lukket=False, blodt=True, ender=True):
    """Et rør gennem punkterne. r er et tal eller en tykkelse pr. punkt. Enderne er runde."""
    c = bpy.data.curves.new('ror', 'CURVE')
    c.dimensions = '3D'
    c.bevel_depth = 1
    c.bevel_resolution = 8
    c.resolution_u = 12
    c.use_fill_caps = True
    s = c.splines.new('NURBS' if blodt and len(p) > 2 else 'POLY')
    s.points.add(len(p) - 1)
    rr = [r] * len(p) if isinstance(r, (int, float)) else r
    for q, (a, k) in enumerate(zip(p, rr)):
        s.points[q].co = (*a, 1)
        s.points[q].radius = k
    s.use_cyclic_u = lukket
    if s.type == 'NURBS':
        s.order_u = 4 if len(p) > 3 else 3
        s.use_endpoint_u = not lukket
    o = bpy.data.objects.new('ror', c)
    bpy.context.scene.collection.objects.link(o)
    c.materials.append(_m(f))
    o.location = sted
    o.rotation_euler = [math.radians(a) for a in drej]
    dele = [o]
    if ender and not lukket:
        for a, k in ((p[0], rr[0]), (p[-1], rr[-1])):
            e = kugle(k * 0.995, f, a)
            e.parent = o
            dele.append(e)
    return o


def pind(a, b, r, f, r2=None):
    """En rund pind fra a til b."""
    return ror([a, b], [r, r if r2 is None else r2], f, blodt=False)


def drejet(profil, f, sted=(0, 0, 0), drej=(0, 0, 0), sider=64, kant=0):
    """Drejet om z-aksen: profil er [(radius, højde), ...] nedefra."""
    def lav(m):
        v = [m.verts.new((r, 0, z)) for r, z in profil]
        e = [m.edges.new(q) for q in zip(v, v[1:])]
        bmesh.ops.spin(m, geom=v + e, cent=(0, 0, 0), axis=(0, 0, 1), dvec=(0, 0, 0), angle=math.tau, steps=sider, use_duplicate=False)
        bmesh.ops.remove_doubles(m, verts=m.verts, dist=1e-4)
        bmesh.ops.recalc_face_normals(m, faces=m.faces)
    return _kant(_obj(_bm(lav), f, sted, drej), kant)


def plade(p, h, f, sted=(0, 0, 0), drej=(0, 0, 0), kant=0.03, glat=0):
    """En flad figur ud fra omridset p (x, y), h tyk langs z. glat runder hjørnerne i omridset."""
    if glat:
        for _ in range(glat):
            p = [q for a, b in zip(p, p[1:] + p[:1]) for q in ((a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25), (a[0] * .25 + b[0] * .75, a[1] * .25 + b[1] * .75))]

    def lav(m):
        fl = m.faces.new([m.verts.new((x, y, -h / 2)) for x, y in p])
        g = bmesh.ops.extrude_face_region(m, geom=[fl])
        bmesh.ops.translate(m, vec=(0, 0, h), verts=[v for v in g['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(m, faces=m.faces)
    return _kant(_obj(_bm(lav), f, sted, drej), kant, 4)


def stjerne(R, r, h, f, sted, drej=(90, 0, 0), kant=0.03):
    return plade([((R if i % 2 == 0 else r) * math.sin(i * math.pi / 5), (R if i % 2 == 0 else r) * math.cos(i * math.pi / 5)) for i in range(10)], h, f, sted, drej, kant)


def ler(dele, f, fin=0.035, blod=6):
    """Smelter flere former sammen til én blød krop, som modellervoks."""
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    bm = bmesh.new()
    alle = []
    for o in dele:
        alle += [o, *o.children_recursive]
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    for o in alle:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        me.transform(o.matrix_world)
        bm.from_mesh(me)
    for o in alle:
        bpy.data.objects.remove(o)
    me = bpy.data.meshes.new('ler')
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    o = _obj(me, f)
    v = o.modifiers.new('v', 'REMESH')
    v.mode = 'VOXEL'
    v.voxel_size = fin
    v.use_smooth_shade = True
    s = o.modifiers.new('s', 'SMOOTH')
    s.factor = 0.5
    s.iterations = blod
    return o


def skaer(o, *huller):
    """Skær hullerne ud af o."""
    for h in huller:
        b = o.modifiers.new('hul', 'BOOLEAN')
        b.operation = 'DIFFERENCE'
        b.solver = 'EXACT'
        b.object = h
        h.hide_render = True
        h.hide_viewport = False
        h.display_type = 'WIRE'
    # hullet skæres før kanten rundes
    for h in huller:
        o.modifiers.move(len(o.modifiers) - 1, 0)
    return o


def gruppe(*dele, sted=(0, 0, 0), drej=(0, 0, 0), stor=1.0):
    e = bpy.data.objects.new('gruppe', None)
    bpy.context.scene.collection.objects.link(e)

    def flad(x):
        for d in x:
            if isinstance(d, (list, tuple)):
                yield from flad(d)
            elif d is not None:
                yield d
    for d in flad(dele):
        if d.parent is None:
            d.parent = e
    e.location = sted
    e.rotation_euler = [math.radians(a) for a in drej]
    e.scale = (stor,) * 3 if isinstance(stor, (int, float)) else stor
    return e


# ---------- Ansigter og andet, der går igen ----------
SORT = '#1d1a24'


def oje(sted, r=0.07, blik=True, f=SORT):
    """Et sort, blankt øje med et lille lyspunkt."""
    x, y, z = sted
    return [kugle((r, r * 0.6, r * 1.12), farve(f, 0.08, lak=1), sted)] + (
        [kugle(r * 0.32, farve('#ffffff', lys=1.2), (x - r * 0.3, y - r * 0.52, z + r * 0.42))] if blik else [])


def stort_oje(sted, r=0.2, kig=(0, 0), pupil=0.55):
    """Et hvidt øje med pupil, til de skøre figurer."""
    x, y, z = sted
    px, pz = x + kig[0] * r, z + kig[1] * r
    return [kugle(r, farve('#ffffff', 0.15, lak=1), sted),
            kugle((r * pupil, r * 0.3, r * pupil), farve(SORT, 0.08, lak=1), (px, y - r * 0.82, pz)),
            kugle(r * 0.15, farve('#ffffff', lys=1.5), (px - r * 0.17, y - r * 1.1, pz + r * 0.2))]


def smil(sted, b=0.16, r=0.018, f='#4a2616', dyb=0.6):
    x, y, z = sted
    n = 9
    return ror([(x + b * (2 * i / (n - 1) - 1), y + 0.05 * (2 * i / (n - 1) - 1) ** 2, z + b * dyb * ((2 * i / (n - 1) - 1) ** 2 - 1)) for i in range(n)], r, f)


def roeg(p, f='#ffffff'):
    """Runde røgskyer: [(x, y, z, r), ...]"""
    return ler([kugle(r, None, (x, y, z)) for x, y, z, r in p], farve(f, 0.9), 0.04, 3)


def trae(sted, s=1.0, f='#3f9d3a'):
    return gruppe(cyl(0.09, 0.5, farve('#8a5a32', 0.8), (0, 0, 0.25), r2=0.07), ler([kugle(0.42, None, (0, 0, 0.85)), kugle(0.3, None, (0.24, -0.05, 0.7)), kugle(0.3, None, (-0.24, 0.02, 0.72)), kugle(0.28, None, (0.03, -0.05, 1.18))], farve(f, 0.7), 0.04, 5), sted=sted, stor=s)


def gran(sted, s=1.0):
    return gruppe(cyl(0.08, 0.3, farve('#7a4d2a', 0.8), (0, 0, 0.15)), *[cyl(r, h, farve('#2f8a4a', 0.7), (0, 0, z), r2=0.02, kant=0.04) for r, h, z in ((0.42, 0.55, 0.5), (0.34, 0.5, 0.8), (0.24, 0.45, 1.1))], sted=sted, stor=s)


# ---------- Optagelsen ----------
def optag(fil, midt=(0, 0, 1.2), bredde=4.2, hoejde=20, drej=-18, px=640, proever=96, lysstyrke=1.0, jord=True):
    """Tager billedet. bredde er udsnittet i meter, hoejde vinklen ned over motivet, drej kameraets plads til siden (grader)."""
    s = bpy.context.scene
    s.render.engine = 'CYCLES'
    s.cycles.device = 'CPU'
    s.cycles.samples = proever
    s.cycles.use_adaptive_sampling = True
    s.cycles.adaptive_threshold = 0.02
    s.cycles.use_denoising = True
    s.cycles.max_bounces = 6
    s.render.film_transparent = True
    s.render.resolution_x = s.render.resolution_y = px
    s.render.image_settings.file_format = 'PNG'
    s.render.image_settings.color_mode = 'RGBA'
    s.view_settings.view_transform = 'Khronos PBR Neutral'
    s.view_settings.look = 'None'

    m = Vector(midt)
    h, d = math.radians(hoejde), math.radians(drej)
    ud = Vector((math.sin(d) * math.cos(h), -math.cos(d) * math.cos(h), math.sin(h)))
    cam = bpy.data.objects.new('kamera', bpy.data.cameras.new('kamera'))
    s.collection.objects.link(cam)
    cam.data.lens = 85
    afstand = bredde / (2 * math.tan(cam.data.angle / 2))
    cam.location = m + ud * afstand
    cam.rotation_euler = (-ud).to_track_quat('-Z', 'Y').to_euler()
    s.camera = cam

    def lampe(sted, styrke, str_, f):
        l = bpy.data.lights.new('l', 'AREA')
        l.energy = styrke * lysstyrke
        l.size = str_
        l.color = _lin(f)
        o = bpy.data.objects.new('l', l)
        s.collection.objects.link(o)
        o.location = cam.matrix_basis.to_3x3() @ Vector(sted) + m
        o.location.z = max(o.location.z, 5)  # set stejlt oppefra ville lyset bagfra ellers ligge under jorden
        o.rotation_euler = (m - o.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.view_layer.update()
    # x mod højre, y op og z mod kameraet, set fra kameraet: hovedlys fra venstre, blødt fyld og en lys kant bagfra
    lampe((-4.5, 6, 5), 620, 3.2, '#fff3e0')
    lampe((6, 1.5, 5), 170, 5, '#dcebff')
    lampe((3.5, 5, -6), 480, 3, '#ffffff')
    w = bpy.data.worlds.new('w')
    s.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.86, 0.93, 1, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = 0.55 * lysstyrke
    if jord:
        me = _bm(lambda b: bmesh.ops.create_grid(b, x_segments=1, y_segments=1, size=30))
        _obj(me, farve('#ffffff', 1), (0, 0, 0)).is_shadow_catcher = True
    s.render.filepath = fil
    bpy.ops.render.render(write_still=True)
