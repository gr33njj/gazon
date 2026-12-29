#!/usr/bin/env python3
"""Собирает людей «ГАЗОНА» из CC0-наборов Quaternius (Ultimate Modular Men / Women).

    python3 Tools/art/make_people.py <папка с M_*.gltf и F_*.gltf>

Исходники (по 3 МБ, с анимациями и пистолетом у офисного клерка) в репозиторий не кладём, берутся здесь:
https://quaternius.com/packs/ultimatemodularcharacters.html и .../ultimatemodularwomen.html → Individual Characters/glTF,
к имени файла добавлен префикс M_ или F_.

Что делает: меняет комплекцию (живот, рост, голова), чистит лишнее, переименовывает кости под CharacterAnimator,
складывает всё в один меш с одним материалом. Цвет детали — клетка палитры 16×1 (SLOTS), её красит CharacterLook.
Результат: Assets/Art/People/<имя>.glb и people.json с палитрами по умолчанию.
"""
import base64, json, os, struct, sys
import numpy as np

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Art', 'People')

# Порядок = CharacterLook.Slot.
SLOTS = ['skin', 'lips', 'hair', 'brow', 'eye', 'white', 'top', 'top2', 'top3', 'pants', 'pants2', 'shoe', 'shoe2',
         'metal', 'extra', 'extra2']
DEFAULT = dict(skin='#e2ab86', lips='#b8705c', hair='#3a261b', brow='#2b1b12', eye='#1d1a1c', white='#f4f1ea', top='#d23b32',
               top2='#f0ece2', top3='#2b2d36', pants='#34486b', pants2='#e8e4da', shoe='#2a2a30', shoe2='#efece4',
               metal='#d9b44a', extra='#5a3a22', extra2='#8a6a48')

BONES = {  # новая кость: (родитель, старые кости, вес которых она забирает, точка)
    'pelvis': (None, ['Hips', 'Root', 'Body'], 'Hips'),
    'spine_01': ('pelvis', ['Abdomen'], 'Abdomen'),
    'spine_02': ('spine_01', ['Torso'], 'Torso'),
    'spine_03': ('spine_02', ['Chest', 'Shoulder.L', 'Shoulder.R'], 'Chest'),
    'neck_01': ('spine_03', ['Neck'], 'Neck'),
    'Head': ('neck_01', ['Head'], 'Head'),
}
for s, S in (('l', 'L'), ('r', 'R')):
    BONES[f'upperarm_{s}'] = ('spine_03', [f'UpperArm.{S}'], f'UpperArm.{S}')
    BONES[f'lowerarm_{s}'] = (f'upperarm_{s}', [f'LowerArm.{S}'], f'LowerArm.{S}')
    BONES[f'hand_{s}'] = (f'lowerarm_{s}', [f'Wrist.{S}'] + [f'{f}{i}.{S}' for f in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb')
                                                              for i in range(1, 5)], f'Wrist.{S}')
    BONES[f'thigh_{s}'] = ('pelvis', [f'UpperLeg.{S}'], f'UpperLeg.{S}')
    BONES[f'calf_{s}'] = (f'thigh_{s}', [f'LowerLeg.{S}'], f'LowerLeg.{S}')
    BONES[f'foot_{s}'] = (f'calf_{s}', [f'Foot.{S}', f'PT.{S}'], f'Foot.{S}')
NAMES = list(BONES)
SCALE = .92  # исходники почти двухметровые, а стойка у нас обычная
ID = {n: i for i, n in enumerate(NAMES)}


# ---------- Чтение ----------

def load(path):
    d = json.load(open(path, encoding='utf-8'))
    data = [base64.b64decode(b['uri'].split(',')[1]) for b in d['buffers']]

    def acc(i):
        a = d['accessors'][i]
        v = d['bufferViews'][a['bufferView']]
        t = np.dtype({5126: '<f4', 5123: '<u2', 5125: '<u4', 5121: 'u1'}[a['componentType']])
        n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
        start = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        return np.frombuffer(data[v['buffer']], t, a['count'] * n, start).reshape(a['count'], n)
    return d, acc


class Mesh:
    """Копилка: вершины в T-позе, клетка палитры и веса уже по новым костям."""

    def __init__(self):
        self.p, self.n, self.slot, self.w, self.t, self.count = [], [], [], [], [], 0

    def add(self, points, tris, slot, weights, normals=None):
        points = np.asarray(points, float)
        if isinstance(weights, str):
            weights = {weights: 1.0}
        if isinstance(weights, dict):
            w = np.zeros((len(points), len(NAMES)))
            for k, v in weights.items():
                w[:, ID[k]] = v
            weights = w
        self.p.append(points)
        self.w.append(weights)
        self.slot.append(np.full(len(points), SLOTS.index(slot)) if isinstance(slot, str) else slot)
        self.t.append(np.asarray(tris, int) + self.count)
        self.count += len(points)

    def done(self):
        return np.vstack(self.p), np.concatenate(self.slot), np.vstack(self.w), np.vstack(self.t)


# ---------- Простые формы для аксессуаров ----------

def grid(fn, nu, nv, keep=None):
    """Поверхность fn(u, v), u — по кругу. keep(u, v) решает, оставлять ли клетку. Две стороны не нужны: наружу."""
    pts = [fn(i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)]
    tris = []
    for j in range(nv):
        for i in range(nu):
            if keep and not keep((i + .5) / nu, (j + .5) / nv):
                continue
            a = j * (nu + 1) + i
            b, c, d = a + 1, a + nu + 1, a + nu + 2
            tris += [(a, b, d), (a, d, c)]
    return np.array(pts), np.array(tris)


def flat(pts, tris):
    """Гранёный вид: у каждого треугольника свои вершины."""
    tris = np.asarray(tris)
    return np.asarray(pts)[tris].reshape(-1, 3), np.arange(len(tris) * 3).reshape(-1, 3)


def ball(center, r, nu=10, nv=6, v0=0., v1=1., keep=None):
    r = np.broadcast_to(np.asarray(r, float), 3)

    def fn(u, v):
        a, b = u * 2 * np.pi, (v0 + (v1 - v0) * v) * np.pi
        return np.asarray(center) + r * [np.sin(b) * np.sin(a), -np.cos(b), np.sin(b) * np.cos(a)]
    return grid(fn, nu, nv, keep)


def box(center, size):
    c, s = np.asarray(center, float), np.asarray(size, float) / 2
    v = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]) * s + c
    q = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    return v, np.array([t for a, b, c_, d in q for t in ((a, b, c_), (a, c_, d))])


def tube(a, b, profile, sides=10, squash=1.):
    """Тело вращения от a к b, profile — (доля пути, радиус)."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    axis = (b - a) / np.linalg.norm(b - a)
    side = np.cross(axis, [0, 0, 1.]) if abs(axis[2]) < .9 else np.array([1., 0, 0])
    side /= np.linalg.norm(side)
    front = np.cross(side, axis)

    def fn(u, v):
        t, r = profile[int(round(v * (len(profile) - 1)))]
        k = u * 2 * np.pi
        return a + (b - a) * t + side * (np.cos(k) * r * squash) + front * (np.sin(k) * r)
    pts, tris = grid(fn, sides, len(profile) - 1)
    return pts, tris[:, ::-1]


# ---------- Сборка одного человека ----------

def build(folder, name, spec):
    d, acc = load(os.path.join(folder, spec['base'] + '.gltf'))
    nodes, skin = d['nodes'], d['skins'][0]
    bind = np.linalg.inv(acc(skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float))
    old = {nodes[j]['name']: bind[k][:3, 3] for k, j in enumerate(skin['joints'])}
    owner = {o: n for n, (_, src, _) in BONES.items() for o in src}
    remap = np.zeros((len(skin['joints']), len(NAMES)))
    for k, j in enumerate(skin['joints']):
        remap[k, ID[owner[nodes[j]['name']]]] = 1
    finger = np.array([nodes[j]['name'][-3:-2].isdigit() for j in skin['joints']])
    joint = {n: old[src].copy() for n, (_, _, src) in BONES.items()}
    for s in 'lr':
        joint[f'foot_{s}'][1], joint[f'foot_{s}'][2] = .1, .03  # щиколотка, а не цель IK на полу

    mesh = Mesh()
    for node in nodes:
        if 'mesh' not in node or 'skin' not in node:
            continue  # лишнее без скелета
        part = node['name'].rsplit('_', 1)[-1].lower()
        if part == 'pistol' or part in spec.get('drop', ()):
            continue
        for prim in d['meshes'][node['mesh']]['primitives']:
            material = d['materials'][prim['material']]['name']
            slot = spec['map'].get(f'{part}/{material}', spec['map'].get(material, COMMON.get(f'{part}/{material}', COMMON.get(material))))
            if slot is None:
                if material not in spec['map'] and f'{part}/{material}' not in spec['map']:
                    print(f'{name}: куда красить {part}/{material}?')
                continue
            at = prim['attributes']
            p = acc(at['POSITION']).astype(float)
            j, w = acc(at['JOINTS_0']).astype(int), acc(at['WEIGHTS_0']).astype(float)
            w = w / w.sum(1, keepdims=True)
            curl(p, j, w, finger, old)
            weights = np.einsum('vk,vkb->vb', w, remap[j])
            tris = acc(prim['indices']).reshape(-1, 3).astype(int)
            slots = np.full(len(p), SLOTS.index(slot))

            def share(*names):
                return weights[:, [ID[n] for n in names]].sum(1)[tris].mean(1)
            repaint = None
            if slot in ('top', 'top2'):  # перчатки из рукава той же краской — в кожу
                repaint = share('hand_l', 'hand_r') > .6, 'skin'
            elif slot == 'skin' and part == 'body' and 'cover' in spec:  # под накинутой одеждой голого тела нет
                repaint = share('spine_03', 'upperarm_l', 'upperarm_r', 'lowerarm_l', 'lowerarm_r') > .2, spec['cover']
            if part == 'feet' and 'boot_top' in spec:
                tris = tris[p[tris][:, :, 1].max(1) < spec['boot_top']]
            if repaint and repaint[0].any():  # перекрашиваем гранями: общая вершина размазала бы палитру полосами
                own = tris[repaint[0]].reshape(-1)
                tris = np.vstack([tris[~repaint[0]], np.arange(len(own)).reshape(-1, 3) + len(p)])
                p, weights = np.vstack([p, p[own]]), np.vstack([weights, weights[own]])
                slots = np.concatenate([slots, np.full(len(own), SLOTS.index(repaint[1]))])
            used = np.unique(tris)
            back = np.zeros(len(p), int)
            back[used] = np.arange(len(used))
            mesh.add(p[used], back[tris], slots[used], weights[used])

    head = np.vstack([p[w[:, ID['Head']] > .9] for p, w, s in zip(mesh.p, mesh.w, mesh.slot) if (s == 0).any()])
    face = Face(joint, head, mesh)
    for piece in spec.get('wear', ()):
        WEAR[piece](mesh, joint, face)

    p, slot, w, t = mesh.done()
    p, joint = reshape(p, w, joint, spec.get('body', {}))
    p, joint = p * SCALE, {n: v * SCALE for n, v in joint.items()}
    p[:, 1] = np.maximum(p[:, 1], .001)  # крупная обувь не лезет подошвой под пол
    area = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]])
    n = np.zeros_like(p)
    for k in range(3):
        np.add.at(n, t[:, k], area)
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    n = smooth(p, heal(p, n, t), slot, t)
    write(os.path.join(OUT, name + '.glb'), name, p, n, slot, w, t, joint)
    # На скамейке бедро лежит: насколько оно толще сустава, настолько выше сидеть.
    hip = joint['thigh_l']
    under = p[(w[:, [ID['pelvis'], ID['thigh_l'], ID['thigh_r']]].sum(1) > .6) & (p[:, 1] < hip[1] + .02) & (p[:, 1] > hip[1] - .35)]
    return len(t), float(p[:, 1].max()), round(float(hip[2] - np.percentile(under[:, 2], 3)), 3)


def curl(p, j, w, finger, old):
    """Полусогнутые пальцы: в T-позе ладони вниз, значит, гнём вниз тем сильнее, чем дальше от запястья."""
    on = (w * finger[j]).sum(1)
    for sign, side in ((1, 'L'), (-1, 'R')):
        wrist = old[f'Middle1.{side}']
        far = np.maximum(0, (p[:, 0] - wrist[0]) * sign - .045) * (on > .05) * ((p[:, 0] * sign) > 0)
        a = np.minimum(far / .06, 1.) * 1.35
        base = p[:, 0] * sign - far
        p[:, 0] = sign * (base + np.where(a > 1e-4, far * np.sinc(a / np.pi), far))
        p[:, 1] -= far * a * .5
        p[:, 2] += (wrist[2] - p[:, 2]) * np.minimum(far / .05, 1.) * .3  # пальцы вместе, а не веером


class Face:
    """Опорные точки головы, чтобы аксессуары садились на любую модель."""

    def __init__(self, joint, skin, mesh):
        self.min, self.max = skin.min(0), skin.max(0)
        self.center = (self.min + self.max) / 2
        self.r = (self.max - self.min) / 2
        eyes = np.vstack([p[s == SLOTS.index('eye')] for p, s in zip(mesh.p, mesh.slot)])
        e = eyes[eyes[:, 0] > 0]
        self.eye = (e.min(0) + e.max(0)) / 2
        self.eye_front = e[:, 2].max()


# ---------- Комплекция ----------

def reshape(p, w, joint, b):
    """Кости ездят и тянутся, живот раздувается полем. Все числа — множители к исходнику."""
    leg, torso, arm, neck = b.get('leg', 1), b.get('torso', 1), b.get('arm', 1), b.get('neck', 1)
    # Стиль «плотнее»: крепкие руки и ноги, большие ладони и обувь. Общий для всех, личное — в PEOPLE.
    neck *= .85
    limb, wide, head = max(b.get('limb', 1) * 1.24, 1.12), b.get('wide', 1) * 1.06, b.get('head', 1.3) * 1.04
    hand, foot, shoulders = b.get('hand', 1.3), b.get('foot', 1.36), b.get('shoulders', wide)
    deep = b.get('deep', wide)

    scale, length = {}, {}
    for n in NAMES:
        kind = n.split('_')[0]
        scale[n] = np.array({
            'pelvis': (wide, torso, deep), 'spine': (wide, torso, deep), 'neck': (1 + (wide - 1) * .6, neck, 1 + (wide - 1) * .6),
            'Head': (head, head, head), 'upperarm': (arm, limb, limb), 'lowerarm': (arm, limb, limb),
            'hand': (hand, hand, hand), 'thigh': (limb, leg, limb), 'calf': (limb, leg, limb),
            'foot': (foot, foot, foot)}[kind], float)
    scale['spine_03'] = np.array([shoulders, torso, (deep + 1) / 2])
    new = {'pelvis': joint['pelvis'].copy()}
    for n, (parent, _, _) in BONES.items():
        if parent is None:
            continue
        s = scale[parent].copy()
        if n.startswith('thigh'):
            s = np.array([wide, 1, 1.])
        new[n] = new[parent] + (joint[n] - joint[parent]) * s
    floor = new['foot_l'][1] - joint['foot_l'][1] * foot
    q = np.zeros_like(p)
    for n in NAMES:
        q += w[:, [ID[n]]] * (new[n] + (p - joint[n]) * scale[n])

    belly = b.get('belly', 0)
    trunk = w[:, [ID[k] for k in ('pelvis', 'spine_01', 'spine_02', 'spine_03')]].sum(1)
    if belly:
        c = new['spine_01'] + [0, .07, 0]
        d = q - c
        lift = np.exp(-(d[:, 1] / np.where(d[:, 1] > 0, .17, .1)) ** 2) * trunk  # книзу круче: иначе майка торчит юбкой
        forward = np.clip(d[:, 2] / .12, -.35, 1)
        q[:, 2] += belly * lift * forward
        q[:, 0] += belly * .55 * lift * np.clip(d[:, 0] / .12, -1, 1)
    hips = b.get('hips', 0)
    if hips:
        c = new['pelvis'] - [0, .06, 0]
        d = q - c
        legs = trunk + w[:, [ID['thigh_l'], ID['thigh_r']]].sum(1)
        lift = np.exp(-(d[:, 1] / .2) ** 2) * legs
        q[:, 0] += hips * lift * np.clip(d[:, 0] / .1, -1, 1)
        q[:, 2] -= hips * .8 * lift * np.clip(-d[:, 2] / .08, 0, 1)

    off = np.array([0, floor, 0])
    return q - off, {n: v - off for n, v in new.items()}


# ---------- Вещи ----------

def cap(mesh, joint, f, slot='top', visor='top'):
    c = [f.center[0], f.eye[1] + .035, f.center[2]]
    r = [f.r[0] * 1.24, max((f.max[1] - c[1]) * 1.38, f.r[0] * 1.35), f.r[2] * 1.2]
    mesh.add(*flat(*ball(c, r, 14, 5, .5, 1.)), slot, 'Head')

    def peak(u, v):
        a = (u - .5) * 2.0
        k = 1 + v * .62 * np.cos(a * 1.15)
        return [c[0] + r[0] * np.sin(a) * (1 + v * .12), c[1] + .012 - v * .03, c[2] + r[2] * np.cos(a) * k]
    pts, tris = grid(peak, 10, 2)
    mesh.add(*flat(pts, tris), visor, 'Head')
    mesh.add(*flat(pts - [0, .008, 0], tris[:, ::-1]), visor, 'Head')


def ushanka(mesh, joint, f):
    c = [f.center[0], f.eye[1] + .04, f.center[2] - .005]
    r = [f.r[0] * 1.27, max((f.max[1] - c[1]) * 1.5, f.r[0] * 1.45), f.r[2] * 1.22]
    mesh.add(*flat(*ball(c, r, 12, 5, .5, 1.)), 'extra', 'Head')
    mesh.add(*flat(*tube([c[0], c[1] - .012, c[2]], [c[0], c[1] + .06, c[2]],
                         [(0, r[0] * .9), (0, r[0] * 1.16), (1, r[0] * 1.13), (1, r[0] * .8)], 12)), 'extra2', 'Head')
    for s in (-1, 1):  # одно ухо задрано — хозяин так и ходит с девяностых
        y = -.055 if s > 0 else .055
        mesh.add(*flat(*box([c[0] + s * r[0] * (1.08 if s > 0 else 1.2), c[1] + y, c[2] - .005], [.03, .13, .1])), 'extra2', 'Head')


def glasses(mesh, joint, f):
    z = f.eye_front + .02
    for s in (-1, 1):
        ring, tris = tube([s * f.eye[0], f.eye[1], z - .004], [s * f.eye[0], f.eye[1], z + .006],
                          [(0, .024), (0, .034), (1, .034), (1, .024), (0, .024)], 8)
        mesh.add(*flat(ring, tris), 'top3', 'Head')
        mesh.add(*flat(*box([s * f.r[0] * 1.06, f.eye[1] + .008, (z + f.center[2]) / 2], [.007, .009, z - f.center[2]])), 'top3', 'Head')
        mesh.add(*flat(*box([s * (f.eye[0] + f.r[0]) * .55, f.eye[1] + .008, z], [abs(f.r[0] * 1.06 - f.eye[0]) * .75, .008, .007])), 'top3', 'Head')
    mesh.add(*flat(*box([0, f.eye[1] + .006, z], [max(.01, 2 * f.eye[0] - .06), .008, .007])), 'top3', 'Head')


def eyes(mesh, joint, f):
    """Белки и зрачки поверх нарисованных глаз: без них у всех взгляд судебного пристава."""
    for i, s in enumerate(mesh.slot):
        s[s == SLOTS.index('eye')] = SLOTS.index('white')
    for s in (-1, 1):
        c = np.array([s * f.eye[0], f.eye[1] - .002, f.eye_front - .006])
        mesh.add(*ball(c, [.0215, .0185, .012], 10, 6), 'white', 'Head')
        mesh.add(*ball(c + [-s * .003, -.002, .0095], [.0085, .0105, .005], 8, 5), 'eye', 'Head')


def headphones(mesh, joint, f):
    c = f.center + [0, .01, -.005]
    arc = [(np.sin(a) * f.r[0] * 1.3, np.cos(a) * (f.max[1] - c[1]) * 1.42) for a in np.linspace(-1.5, 1.5, 11)]
    for (x0, y0), (x1, y1) in zip(arc, arc[1:]):
        mesh.add(*flat(*tube([x0, c[1] + y0, c[2]], [x1, c[1] + y1, c[2]], [(0, .011), (1, .011)], 6)), 'top3', 'Head')
    for s in (-1, 1):
        x = s * f.r[0]
        mesh.add(*flat(*tube([x * .98, c[1], c[2]], [x * 1.42, c[1], c[2]], [(0, .03), (.1, .042), (.8, .042), (1, .025), (1, 0)], 10)), 'extra', 'Head')


def moustache(mesh, joint, f):
    y, z = f.eye[1] - .062, f.eye_front + .012
    for s in (-1, 1):
        mesh.add(*flat(*ball([s * .02, y, z - .002], [.026, .011, .013], 8, 4)), 'hair', 'Head')


def scarf(mesh, joint, f):
    """Бабушкин платок: колпак с вырезом под лицо, узел под подбородком и косынка по спине."""
    c = f.center + [0, .012, -.008]
    r = f.r * [1.3, 1.24, 1.2]

    def hood(scale, v0, v1):
        def fn(u, v):  # меридианы идут от овала лица к затылку: край ровный
            k = u * 2 * np.pi
            x, y = .8 * np.cos(k), -.12 + .74 * np.sin(k)
            side, edge = np.arctan2(y, x), np.arcsin(min(.99, np.hypot(x, y)))
            t = edge + (np.pi - edge) * (v0 + (v1 - v0) * v)
            return c + r * scale * [np.sin(t) * np.cos(side), np.sin(t) * np.sin(side), np.cos(t)]
        return fn
    pts, tris = grid(hood(1, 0, 1), 22, 9)
    mesh.add(*flat(pts, tris[:, ::-1]), 'top', 'Head')
    pts, tris = grid(hood(.95, 0, 1), 22, 7)
    mesh.add(*flat(pts, tris), 'top2', 'Head')
    pts, tris = grid(lambda u, v: hood(1 - .05 * v, 0, 1)(u, 0), 22, 1)
    mesh.add(*flat(pts, tris), 'top2', 'Head')
    chin = np.array([0, f.min[1] - .012, f.center[2] + f.r[2] * .62])
    mesh.add(*flat(*ball(chin, [.024, .02, .02], 8, 4)), 'top', 'Head')
    for s in (-1, 1):
        mesh.add(*flat(*tube(chin, chin + [s * .045, -.075, .012], [(0, .006), (.6, .02), (1, .004)], 6)), 'top', 'Head')
    back = np.array([0, f.min[1] + .03, f.center[2] - f.r[2] * .9])
    v = np.array([back + [-.1, .03, .01], back + [.1, .03, .01], back + [0, -.15, -.05]])
    mesh.add(*flat(v, [(0, 1, 2), (0, 2, 1)]), 'top', {'Head': .5, 'spine_03': .5})


def spots(mesh, joint, f):
    """Горох на бабушкином платке."""
    c = f.center + [0, .012, -.008]
    r = f.r * [1.3, 1.24, 1.2]
    for y in (.35, .7):
        n = 9 if y < .5 else 6
        for i in range(n):
            a = (i + (y > .5) * .5) / n * 2 * np.pi
            k = np.sqrt(1 - y * y)
            d = np.array([k * np.sin(a), y, k * np.cos(a)])
            if d[2] > .45 and y < .6:
                continue
            q = c + r * d * 1.0
            mesh.add(*ball(q, .011, 6, 4), 'top2', 'Head')


def cardigan(mesh, joint, f):
    for s in 'lr':
        a, b, c = joint[f'upperarm_{s}'], joint[f'lowerarm_{s}'], joint[f'hand_{s}']
        mesh.add(*flat(*tube(a, b, [(-.1, .05), (0, .066), (1, .056)], 9)), 'top', f'upperarm_{s}')
        mesh.add(*flat(*tube(b, c, [(0, .056), (.6, .05), (.96, .056), (.96, .03)], 9)), 'top', f'lowerarm_{s}')
        mesh.add(*flat(*ball(a, .068, 10, 6)), 'top', {'spine_03': .5, f'upperarm_{s}': .5})
        mesh.add(*flat(*ball(b, .057, 9, 6)), 'top', {f'upperarm_{s}': .5, f'lowerarm_{s}': .5})


def flare(mesh, joint, f):
    for s in 'lr':
        a, b = joint[f'calf_{s}'], joint[f'foot_{s}'] * [1, 0, 1] + [0, .065, .0]  # край выше пола: на шаге голень клонится вперёд
        for flip in (False, True):
            pts, tris = tube(a, b, [(-.05, .07), (.3, .085), (.55, .11), (.8, .14), (1, .17)], 12)
            mesh.add(*flat(pts, tris[:, ::-1] if flip else tris), 'pants', f'calf_{s}')


def puffer(mesh, joint, f):
    n, k = joint['neck_01'], joint['spine_02']
    low = np.array([0, k[1] - .03, k[2] - .005])
    top = np.array([0, n[1] + .035, n[2] - .015])
    rings = [(0, .12), (0, .148), (.12, .17), (.24, .152), (.38, .176), (.52, .16), (.68, .165), (.82, .12), (.93, .082), (1, .07), (1, .05)]
    mesh.add(*flat(*tube(low, top, rings, 14, 1.12)), 'top3', {'spine_02': .4, 'spine_03': .6})
    for s in 'lr':
        a, b, c = joint[f'upperarm_{s}'], joint[f'lowerarm_{s}'], joint[f'hand_{s}']
        mesh.add(*flat(*tube(a, b, [(-.15, .05), (0, .078), (.2, .092), (.4, .074), (.62, .09), (.82, .072), (1, .084)], 10)), 'top3', f'upperarm_{s}')
        mesh.add(*flat(*tube(b, c, [(0, .084), (.25, .066), (.5, .08), (.75, .06), (.96, .066), (.96, .03)], 10)), 'top3', f'lowerarm_{s}')
        mesh.add(*flat(*ball(a, .085, 10, 6)), 'top3', {'spine_03': .5, f'upperarm_{s}': .5})
        mesh.add(*flat(*ball(b, .083, 10, 6)), 'top3', {f'upperarm_{s}': .5, f'lowerarm_{s}': .5})


def eyeliner(mesh, joint, f):
    """Стрелки до висков — фирменный знак."""
    z = f.eye_front + .004
    for s in (-1, 1):
        e = np.array([s * f.eye[0], f.eye[1], z])
        v = np.array([e + [-s * .02, .012, .004], e + [s * .018, .017, 0], e + [s * .05, .037, -.022], e + [s * .02, .008, 0]])
        t = np.array([(0, 1, 3), (1, 2, 3)])
        mesh.add(*flat(v, np.vstack([t, t[:, ::-1]])), 'eye', 'Head')


def can(mesh, joint, f):
    h = joint['hand_r'] + [-.085, -.045, .02]
    mesh.add(*flat(*tube(h - [0, 0, .06], h + [0, 0, .06], [(0, 0), (0, .022), (.08, .028), (.92, .028), (1, .022), (1, 0)], 10)), 'extra2', 'hand_r')


def stripes(mesh, joint, f):
    """Три полоски. Две — уже другая жизнь."""
    p, w = np.vstack(mesh.p), np.vstack(mesh.w)
    pants = np.concatenate(mesh.slot) == SLOTS.index('pants')
    for s, k in (('l', 1), ('r', -1)):
        leg = p[pants & (w[:, [ID[f'thigh_{s}'], ID[f'calf_{s}'], ID[f'foot_{s}']]].sum(1) > .5)]
        low = leg[:, 1].min()
        ys = np.linspace(low + .01, joint[f'thigh_{s}'][1] - .03, 7)
        levels = np.unique(leg[:, 1].round(2))
        edge = np.interp(ys, levels, [(leg[np.abs(leg[:, 1] - y) < .03, 0] * k).max() for y in levels]) + .005
        z = np.interp(ys, [.1, joint[f'calf_{s}'][1], joint[f'thigh_{s}'][1]], [joint[f'foot_{s}'][2] + .01, joint[f'calf_{s}'][2], joint[f'thigh_{s}'][2]])
        for i in (-1, 0, 1):
            pts, bones = [], np.zeros((0, len(NAMES)))
            for y, x, z0 in zip(ys, edge, z):
                pts += [[k * x, y, z0 + i * .02 - .006], [k * x, y, z0 + i * .02 + .006]]
                row = np.zeros((2, len(NAMES)))
                row[:, ID[f'thigh_{s}' if y > joint[f'calf_{s}'][1] else f'calf_{s}']] = 1
                bones = np.vstack([bones, row])
            tris = np.array([t for q in range(0, len(pts) - 2, 2) for t in ((q, q + 1, q + 3), (q, q + 3, q + 2))])
            mesh.add(pts, np.vstack([tris, tris[:, ::-1]]), 'pants2', bones)


def badge(mesh, joint, f):
    c = joint['spine_03'] + [.055, .0, .118]
    mesh.add(*flat(*box(c, [.075, .05, .012])), 'white', 'spine_03')
    mesh.add(*flat(*box(c + [0, .008, .004], [.055, .012, .012])), 'eye', 'spine_03')


def bag(mesh, joint, f):
    """Короб курьера за спиной."""
    c = joint['spine_02'] + [0, .13, -.225]
    mesh.add(*flat(*box(c, [.38, .4, .27])), 'top', {'spine_02': .3, 'spine_03': .7})
    mesh.add(*flat(*box(c + [0, .06, -.004], [.386, .05, .272])), 'white', {'spine_02': .3, 'spine_03': .7})


WEAR = {k: v for k, v in globals().items() if callable(v) and k in
        ('ushanka', 'glasses', 'eyes', 'headphones', 'moustache', 'scarf', 'spots', 'cardigan', 'flare', 'puffer', 'eyeliner',
         'can', 'stripes', 'badge', 'bag', 'cap')}

# ---------- Состав ----------

COMMON = {'Skin': 'skin', 'Skin_Darker': 'lips', 'Eyebrows': 'brow', 'Hair': 'hair', 'Eye': 'eye', 'Moustache': 'hair', 'Earrings': 'metal',
          'Hair_Blond': 'hair', 'Gold': 'metal', 'head/Hair_Brown': 'brow', 'head/Brown': 'eye'}

PEOPLE = {
    # --- мужики ---
    'M_student': dict(base='M_Casual_Hoodie', wear=['eyes', 'headphones'], map={'Purple': 'top', 'White': 'shoe2', 'LightBlue': 'pants', 'feet/Purple': 'shoe'},
                      body=dict(leg=1.1, limb=.82, wide=.86, arm=1.06, head=1.34, neck=1.3), colors=dict(extra='#8250c4', shoe='#3a3f52')),
    'M_uncle': dict(base='M_Casual_2', wear=['eyes', 'moustache'], map={'LightBrown': 'top', 'Red_Dark': 'shoe', 'White': 'shoe2', 'LightBlue': 'pants'},
                    body=dict(leg=.84, limb=1.14, wide=1.24, deep=1.2, belly=.15, arm=.95, head=1.34, neck=.6), colors=dict(shoe='#6b4a34')),
    'M_neighbour': dict(base='M_Beach', wear=['eyes'], map={'LightBrown': 'top', 'feet/Red_Dark': 'shoe', 'Red_Dark': 'pants', 'White': 'pants2'},
                        body=dict(leg=.95, limb=.92, wide=1.02, belly=.17, arm=1.02, head=1.32), colors=dict(shoe='#2f6fd6')),
    'M_dachnik': dict(base='M_Farmer', wear=['eyes'], map={'LightBlue': 'pants', 'body/Brown': 'top', 'feet/Brown': 'shoe', 'feet/Brown2': 'shoe2',
                                                            'Beige': 'extra2', 'Red': 'top', 'body/Beige': 'metal', 'legs/Brown': 'pants'},
                      body=dict(leg=.93, limb=1.12, wide=1.2, belly=.08, head=1.3), colors=dict(extra2='#d8c49a', shoe='#5b4634', shoe2='#3f3126')),
    'M_punk': dict(base='M_Punk', wear=['eyes'], map={'White': 'top', 'body/Black': 'top3', 'feet/Black': 'shoe', 'Red_Dark': 'lips', 'Red': 'hair', 'LightBlue': 'pants',
                                                       'head/Red_Dark': 'hair'},
                   body=dict(leg=1.02, limb=.86, wide=.9, head=1.36, neck=1.15), colors=dict()),
    'M_office': dict(base='M_Suit', wear=['eyes'], map={'Tie': 'top3', 'Suit': 'top', 'legs/Suit': 'pants', 'White': 'top2', 'Black': 'shoe'},
                     body=dict(leg=1.17, limb=.86, wide=.88, arm=1.1, torso=1.06, head=1.24, neck=1.5), colors=dict(pants='#2b2d36')),
    'M_tourist': dict(base='M_Adventurer', wear=['eyes'], map={'body/LightGreen': 'top', 'Green': 'extra', 'LightGreen': 'extra', 'Grey': 'shoe', 'Black': 'shoe2', 'Brown': 'pants', 'Brown2': 'extra2',
                                                                'feet/Black': 'shoe', 'legs/Brown2': 'pants', 'head/Brown': 'eye', 'backpack/Brown': 'extra2', 'backpack/Green': 'extra'},
                      body=dict(leg=.98, limb=1.16, wide=1.2, head=1.3, belly=.03), colors=dict(extra='#6d7a4a', extra2='#8a6a48')),
    'M_gop': dict(base='M_Casual_2', wear=['eyes', 'ushanka', 'stripes'], map={'LightBrown': 'top', 'Red_Dark': 'shoe', 'White': 'shoe2', 'LightBlue': 'pants'},
                  body=dict(leg=.9, limb=.95, wide=1.02, arm=1.08, head=1.36, neck=.8), colors=dict(extra='#4a3a30', extra2='#8d7a68', pants='#23252e', shoe='#e9e6de')),
    # --- женщины ---
    'F_casual': dict(base='F_Casual', wear=['eyes'], map={'White': 'top', 'Grey': 'shoe', 'Orange': 'pants'},
                     body=dict(leg=1.02, limb=.95, head=1.34, hips=.02)),
    'F_mother': dict(base='F_Casual', wear=['eyes'], map={'White': 'top', 'Grey': 'shoe', 'Orange': 'pants'},
                     body=dict(leg=.86, limb=1.2, wide=1.26, belly=.09, hips=.055, head=1.34, neck=.7, arm=.95)),
    'F_dress': dict(base='F_Formal', wear=['eyes'], map={'Red': 'hair', 'feet/Red': 'shoe', 'LimeGreen': 'top', 'Brown': 'eye'},
                    body=dict(leg=1.08, limb=.92, hips=.035, head=1.3, neck=1.25), colors=dict(shoe='#7a2430')),
    'F_punk': dict(base='F_Punk', wear=['eyes'], map={'body/Pink': 'top', 'head/Pink': 'hair', 'body/Black': 'top', 'Black': 'top3', 'feet/Black': 'shoe', 'feet/Grey': 'shoe2', 'legs/Black': 'pants'},
                   body=dict(leg=.88, limb=.86, wide=.86, arm=.92, head=1.42), colors=dict(shoe2='#80838d')),
    'F_office': dict(base='F_Suit', wear=['eyes', 'glasses'], map={'body/Black': 'top', 'feet/Black': 'shoe', 'legs/Black': 'pants', 'White': 'top2'},
                     body=dict(leg=1.12, limb=.86, wide=.9, head=1.26, neck=1.45, arm=1.04), colors=dict(pants='#2b2d36')),
    'F_sport': dict(base='F_Adventurer', wear=['eyes'], map={'White': 'top2', 'Brown2': 'extra2', 'LightGreen': 'extra', 'Green': 'top', 'body/Green': 'top', 'body/LightGreen': 'top',
                                                              'Brown_02': 'shoe', 'legs/Brown_02': 'pants', 'legs/LightGreen': 'pants', 'legs/White': 'top2'},
                    body=dict(leg=.98, limb=1.1, wide=1.08, shoulders=1.18, head=1.3), colors=dict(shoe='#5b4634', extra='#6d7a4a')),
    # --- особые ---
    'babka': dict(base='F_Formal', cover='top', wear=['eyes', 'cardigan', 'scarf', 'spots'], map={'Red': None, 'feet/Red': 'shoe', 'LimeGreen': 'pants', 'body/LimeGreen': 'top', 'Brown': 'eye'},
                  body=dict(leg=.9, limb=1.12, wide=1.24, belly=.08, hips=.06, arm=.9, head=1.42, neck=.6),
                  colors=dict(hair='#d5d5da', brow='#b9b9c0', pants='#5a4a63', shoe='#3a322e', skin='#e6b898')),
    'baddie': dict(base='F_Punk', cover='top3', boot_top=.17, wear=['eyes', 'flare', 'puffer', 'eyeliner', 'can'],
                   map={'body/Pink': 'top3', 'head/Pink': 'hair', 'body/Black': 'top3', 'head/Black': 'hair', 'feet/Black': 'shoe', 'feet/Grey': 'shoe2', 'legs/Black': 'pants', 'legs/Skin': 'pants'},
                   body=dict(leg=1.0, limb=.92, wide=.95, head=1.36), colors=dict(pants='#7090b5', top3='#22222a', shoe='#ecebea', shoe2='#d5d3cf', extra2='#33d95a')),
    'courier': dict(base='M_Worker', wear=['eyes', 'cap', 'bag'], map={'Worker_Vest': 'top', 'body/Worker_Yellow': 'white', 'head/Worker_Yellow': None, 'LightBrown': 'top2', 'Grey': 'shoe', 'Black': 'shoe2',
                                                                       'Brown': 'pants', 'Brown2': 'pants'},
                    body=dict(leg=1.04, limb=.9, wide=.95, head=1.32), colors=dict(top='#0a53e0', top2='#2b2d36', pants='#2b3550')),
}


# ---------- Запись ----------

def heal(p, n, t):
    """Нормаль длиной ноль на видеокарте превращается в «не число», а свечение раздувает его в белый шар на пол-экрана.
    Сходящиеся в ноль грани (полоски на двух сторонах штанины) берут нормаль любой своей грани."""
    bad = np.linalg.norm(n, axis=1) < .5
    n[bad] = (0, 1, 0)
    face = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]])
    size = np.linalg.norm(face, axis=1)
    for f in np.flatnonzero(bad[t].any(1) & (size > 1e-12)):
        for v in t[f][bad[t[f]]]:
            n[v] = face[f] / size[f]
    return n


def smooth(p, n, slot, t):
    """В исходнике грани не сварены. Сглаживаем внутри одного цвета, кроме резких углов: тело мягкое, а вырезы и подошвы чёткие."""
    area = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]])
    key = np.unique(np.hstack([p.round(4), slot[:, None]]), axis=0, return_inverse=True)[1].reshape(-1)
    total = np.zeros((key.max() + 1, 3))
    for k in range(3):
        np.add.at(total, key[t[:, k]], area)
    total /= np.maximum(np.linalg.norm(total, axis=1, keepdims=True), 1e-12)
    soft = total[key]
    return np.where((soft * n).sum(1, keepdims=True) > .55, soft, n)


def write(path, name, p, n, slot, w, t, joint):
    order = np.argsort(-w, axis=1)[:, :4]
    ww = np.take_along_axis(w, order, 1)
    ww /= ww.sum(1, keepdims=True)
    order[ww == 0] = 0
    uv = np.stack([(slot + .5) / len(SLOTS), np.full(len(slot), .5)], 1)
    # склеить одинаковые вершины
    key = np.hstack([p.round(5), n.round(3), uv, order, ww.round(3)])
    _, first, inverse = np.unique(key, axis=0, return_index=True, return_inverse=True)
    t = inverse.reshape(-1)[t]
    t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]
    p, n, uv, order, ww = p[first], n[first], uv[first], order[first], ww[first]

    blob, views, accs = bytearray(), [], []

    def put(a, ctype, kind, target=None, bounds=False):
        while len(blob) % 4:
            blob.append(0)
        views.append(dict(buffer=0, byteOffset=len(blob), byteLength=a.nbytes, **({'target': target} if target else {})))
        blob.extend(a.tobytes())
        accs.append(dict(bufferView=len(views) - 1, componentType=ctype, count=len(a) if kind != 'SCALAR' else a.size, type=kind,
                         **(dict(min=a.min(0).tolist(), max=a.max(0).tolist()) if bounds else {})))
        return len(accs) - 1
    assert len(p) < 65536
    at = dict(POSITION=put(p.astype('<f4'), 5126, 'VEC3', 34962, True), NORMAL=put(n.astype('<f4'), 5126, 'VEC3', 34962),
              TEXCOORD_0=put(uv.astype('<f4'), 5126, 'VEC2', 34962), JOINTS_0=put(order.astype('u1'), 5121, 'VEC4', 34962),
              WEIGHTS_0=put(ww.astype('<f4'), 5126, 'VEC4', 34962))
    index = put(t.reshape(-1).astype('<u2'), 5123, 'SCALAR', 34963)
    ibm = np.tile(np.eye(4), (len(NAMES), 1, 1))
    for i, b in enumerate(NAMES):
        ibm[i, 3, :3] = -joint[b]  # столбцы подряд
    ibm = put(ibm.reshape(-1, 16).astype('<f4'), 5126, 'MAT4')
    nodes = [dict(name=b, translation=[float(x) for x in joint[b] - (joint[BONES[b][0]] if BONES[b][0] else 0)]) for b in NAMES]
    for i, b in enumerate(NAMES):
        kids = [k for k, c in enumerate(NAMES) if BONES[c][0] == b]
        if kids:
            nodes[i]['children'] = kids
    nodes += [dict(name='Body', mesh=0, skin=0)]
    d = dict(asset=dict(version='2.0', generator='Tools/art/make_people.py; Quaternius, CC0'), scene=0, scenes=[dict(name=name, nodes=[0, len(NAMES)])],
             nodes=nodes, skins=[dict(joints=list(range(len(NAMES))), inverseBindMatrices=ibm, skeleton=0)],
             meshes=[dict(name=name, primitives=[dict(attributes=at, indices=index, material=0)])],
             materials=[dict(name='Person', pbrMetallicRoughness=dict(metallicFactor=0, roughnessFactor=.8))],
             bufferViews=views, accessors=accs)
    while len(blob) % 4:
        blob.append(0)
    d['buffers'] = [dict(byteLength=len(blob))]
    js = json.dumps(d, ensure_ascii=False, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    with open(path, 'wb') as f:
        f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(blob)))
        f.write(struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(blob), 0x004E4942) + bytes(blob))


def main():
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    os.makedirs(OUT, exist_ok=True)
    out, seat = {}, {}
    for name, spec in PEOPLE.items():
        tris, height, seat[name] = build(sys.argv[1], name, spec)
        out[name] = [dict(DEFAULT, **spec.get('colors', {}))[s] for s in SLOTS]
        print(f'{name:12} {tris:6} тр  {height:.2f} м')
    with open(os.path.join(OUT, 'people.json'), 'w', encoding='utf-8') as f:
        json.dump(dict(slots=SLOTS, people=[dict(name=k, seat=seat[k], colors=v) for k, v in out.items()]), f, ensure_ascii=False, indent=1)
        f.write('\n')


if __name__ == '__main__':
    main()
