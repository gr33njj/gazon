#!/usr/bin/env python3
"""Лепит крупные вещи ПВЗ в одном стиле с людьми: толстые, с мягкими скруглёнными краями. Чужих моделей внутри нет.

    python3 Tools/art/make_props.py

Результат: Assets/Art/Props/*.glb в метрах, материалы внутри. Координаты — как в Unity (X вправо, Y вверх, Z вперёд).
Размеры стойки и стола повторяют RoomLayout.cs: поменял там — поменяй здесь.
"""
import json, os, struct
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Art', 'Props')

COLORS = {  # имя материала: (цвет, гладкость[, фактура из make_textures.py[, прозрачность]])
    'white': ('#e2dccf', .35, 'plastic'), 'blue': ('#2a57ad', .4, 'plastic'), 'deep': ('#1f4590', .4), 'glass': ('#25344a', .9), 'dark': ('#2a2c34', .2, 'plastic'),
    'metal': ('#9aa3b0', .6, 'brushed'), 'light': ('#ffe9a8', .8), 'red': ('#d8402f', .4), 'rust': ('#9a5531', .05, 'rusty'), 'primer': ('#8d9aa8', .1, 'rusty'),
    'orange': ('#d98a2c', .3), 'amber': ('#d97c12', .3), 'card': ('#c98f55', .08, 'cardboard'), 'tape': ('#f2c879', .4), 'wood': ('#a8703f', .2, 'wood'),
    'pink': ('#d8447f', .15), 'rose': ('#b93468', .15), 'green': ('#3a9a5b', .2), 'paper': ('#f4efe2', .1),
    'fur': ('#34343d', .15), 'belly': ('#e9e4da', .1), 'eye': ('#e8c23a', .7), 'nose': ('#d98a8a', .2),
    'pane': ('#cfe6ee', .95, None, .2), 'sofa': ('#a8382f', .05, 'fabric'), 'sofa2': ('#8b2b27', .05, 'fabric'), 'grey': ('#6b7280', .15, 'fabric'),
    'leaf': ('#3f8f3a', .35), 'leaf2': ('#5fae45', .35), 'clay': ('#b5613a', .1, 'plastic'), 'soil': ('#4a3426', 0.), 'oak': ('#c69a63', .3, 'wood'),
    'steel': ('#b2b3b3', .7, 'brushed'), 'cream': ('#dcd6c4', .3, 'plastic'), 'purple': ('#8c28be', .4, 'plastic'), 'violet': ('#6a1a94', .4, 'plastic'),
    'warm': ('#ffd9a0', .3), 'screen': ('#1d3f6e', .9), 'void': ('#050507', 0.), 'bubble': ('#dfeaf2', .85, 'plastic'), 'slat': ('#aeb3b6', .45, 'plastic'), 'facade': ('#ffffff', .1, 'facade'), 'facade_brick': ('#d9a08a', .1, 'facade'), 'roof': ('#5a5650', .05), 'road': ('#50545d', .15, 'plastic'), 'stone': ('#a9a69e', .1, 'plastic'), 'bulb': ('#ffdfa6', .3), 'bark': ('#5b4636', .05), 'moss': ('#5d7a48', .05), 'deck': ('#b8935f', .15, 'wood'), 'beam': ('#c9642b', .35, 'plastic'),
}

GLOW = {'warm': .7, 'screen': .5, 'light': .5}  # светятся сами: доля от своего цвета


# Крупные вещи из многих красок: для них рядом пишется отдельная модель тени.
SHADOWS = {'van', 'counter', 'returns', 'desk', 'rack', 'sofa', 'ficus', 'bin', 'coat_rack', 'office_chair', 'gate', 'gate_frame', 'door_frame', 'scales',
           'staff_door'}


class Prop:
    def __init__(self, soft=True):
        self.parts = {}
        self.soft = soft  # фон за окнами остаётся гранёным: его края всё равно не видно
        self.uv = None  # своя развёртка (точка, нормаль) -> (u, v) вместо метровой

    def tri(self, color, pts):
        """Грани списком точек (по три). Лицо — по часовой стрелке, как в Unity."""
        self.parts.setdefault(color, []).append(np.asarray(pts, float).reshape(-1, 3))
        return self

    def hull(self, color, rings, caps=True):
        """Оболочка по сечениям с одинаковым числом точек. Сторона грани выбирается сама: наружу от центра."""
        rings = [np.asarray(r, float) for r in rings]
        center = np.vstack(rings).mean(0)
        out = []

        def face(a, b, c):
            n = np.cross(b - a, c - a)
            if np.linalg.norm(n) < 1e-10:
                return
            out.extend((a, b, c) if np.dot(n, (a + b + c) / 3 - center) > 0 else (a, c, b))
        for r, s in zip(rings, rings[1:]):
            for i in range(len(r)):
                j = (i + 1) % len(r)
                face(r[i], r[j], s[j])
                face(r[i], s[j], s[i])
        if caps:
            for r in (rings[0], rings[-1]):
                for i in range(1, len(r) - 1):
                    face(r[0], r[i], r[i + 1])
        return self.tri(color, out)

    def box(self, color, at, size, bevel=.02, spin=None):
        """Брусок со снятыми фасками; at — центр. spin — поворот (ось, градусы) вокруг центра."""
        s = np.asarray(size, float) / 2
        b = min(bevel, s.min() * .9)
        if self.soft:  # крупное — мягче, а мелочи хватит прежней фаски: иначе папка похожа на карандаш
            b = max(b, min(bevel * 1.9, s.min() * .45))
            if b >= .024:
                return self.pillow(color, at, s, b, spin)
        if s.min() < .02 and bevel <= .012:  # тоньше 4 см фаски не видно, а граней без них вчетверо меньше
            b = 0


        def ring(y, k):
            if not b:
                return [(-s[0], y, -s[2]), (s[0], y, -s[2]), (s[0], y, s[2]), (-s[0], y, s[2])]
            x, z = s[0] - k, s[2] - k
            return [(-x + b, y, -z), (x - b, y, -z), (x, y, -z + b), (x, y, z - b), (x - b, y, z), (-x + b, y, z), (-x, y, z - b), (-x, y, -z + b)]
        rings = [np.array(r, float) for r in (ring(-s[1], b), ring(-s[1] + b, 0), ring(s[1] - b, 0), ring(s[1], b))][::1 if b else 3]
        if spin:
            m = turn(*spin)
            rings = [r @ m.T for r in rings]
        return self.hull(color, [r + np.asarray(at, float) for r in rings])

    def pillow(self, color, at, s, b, spin):
        """Брусок с настоящим скруглением радиуса b, s — половины размеров."""
        arc = np.linspace(0, np.pi / 2, 4 if b >= .03 else 3)
        levels = [(b * (1 - np.sin(t)), b * (1 - np.cos(t))) for t in arc]  # (отступ внутрь, высота от края)
        rings = []
        for k, y in [(k, y - s[1]) for k, y in levels] + [(k, s[1] - y) for k, y in levels[::-1]]:
            r = b - k
            rings.append(np.array([(sx * (s[0] - b) + r * np.cos(t + q), y, sz * (s[2] - b) + r * np.sin(t + q))
                                   for sx, sz, q in ((1, 1, 0), (-1, 1, np.pi / 2), (-1, -1, np.pi), (1, -1, np.pi * 1.5)) for t in arc]))
        if spin:
            rings = [r @ turn(*spin).T for r in rings]
        return self.hull(color, [r + np.asarray(at, float) for r in rings])

    def rod(self, color, a, b, r0, r1=None, sides=12, bevel=0.):
        a, b = np.asarray(a, float), np.asarray(b, float)
        r1 = r0 if r1 is None else r1
        axis = (b - a) / np.linalg.norm(b - a)
        side = np.cross(axis, [0, 0, 1.] if abs(axis[2]) < .9 else [1., 0, 0])
        side /= np.linalg.norm(side)
        up = np.cross(axis, side)
        k = np.linspace(0, 2 * np.pi, sides, endpoint=False) + np.pi / sides

        def ring(c, r):
            return [c + side * np.cos(t) * r + up * np.sin(t) * r for t in k]
        if not bevel:
            return self.hull(color, [ring(a, r0), ring(b, r1)])
        return self.hull(color, [ring(a, r0 - bevel), ring(a + axis * bevel, r0), ring(b - axis * bevel, r1), ring(b, r1 - bevel)])

    def quad(self, color, a, b, c, d, thick=.012):
        """Пластина по четырём углам."""
        q = np.array([a, b, c, d], float)
        n = np.cross(q[1] - q[0], q[2] - q[0])
        n /= np.linalg.norm(n)
        # Лицо и изнанку ставим явно: у скрученной пластины (складка шторы) «наружу от центра» врёт.
        up, down = q + n * thick, q - n * thick
        self.tri(color, [up[i] for i in (0, 1, 2, 0, 2, 3)] + [down[i] for i in (0, 2, 1, 0, 3, 2)])
        return self.hull(color, [down, up], caps=False)

    def tile(self, color, at, w, h, side):
        """Прямоугольник из двух граней лицом вдоль ±Z: болты, отверстия."""
        x, y, z = at
        q = [(x - w / 2, y - h / 2, z), (x - w / 2, y + h / 2, z), (x + w / 2, y + h / 2, z), (x + w / 2, y - h / 2, z)]
        if side < 0:
            q = q[::-1]
        return self.tri(color, [q[i] for i in (0, 2, 1, 0, 3, 2)])

    def save(self, name):
        blob, views, accs, prims, mats = bytearray(), [], [], [], []

        def flat(p):
            """Развёртка в метрах по той стороне, куда смотрит грань: фактура повторяется раз в метр."""
            side = np.abs(np.cross(p[1::3] - p[0::3], p[2::3] - p[0::3])).argmax(1).repeat(3)
            x, y, z = p.T
            return np.stack([np.where(side == 0, z, x), -np.where(side == 1, z, y)], 1)

        def put(a, ctype, kind, bounds=False):
            while len(blob) % 4:
                blob.append(0)
            views.append(dict(buffer=0, byteOffset=len(blob), byteLength=a.nbytes))
            blob.extend(a.tobytes())
            accs.append(dict(bufferView=len(views) - 1, componentType=ctype, count=a.size if kind == 'SCALAR' else len(a), type=kind,
                             **(dict(min=a.min(0).tolist(), max=a.max(0).tolist()) if bounds else {})))
            return len(accs) - 1
        total = 0
        for color, chunks in self.parts.items():
            u = flat(np.vstack(chunks))
            p = np.vstack(chunks) * [-1, 1, 1]  # glTF зеркален Unity по X; обход граней при этом переворачивается сам:
            n = np.cross(p[1::3] - p[0::3], p[2::3] - p[0::3])  # наружу считали в правой системе
            p = p.reshape(-1, 3, 3)[:, [0, 2, 1]].reshape(-1, 3)
            u = u.reshape(-1, 3, 2)[:, [0, 2, 1]].reshape(-1, 2)
            if self.uv:
                u = np.array([self.uv(q, m) for q, m in zip(p * [-1, 1, 1], np.repeat(n, 3, 0))])
            n = -np.repeat(n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9), 3, 0)
            if self.soft:
                n = soften(p, n)
            key, first, inv = np.unique(np.hstack([p.round(5), n.round(3), u.round(4)]), axis=0, return_index=True, return_inverse=True)
            total += len(p) // 3
            h, smooth = COLORS[color][:2]
            rgb = [(int(h[i:i + 2], 16) / 255) for i in (1, 3, 5)]
            linear = [c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in rgb]
            mats.append(dict(name='Prop_' + color, pbrMetallicRoughness=dict(baseColorFactor=linear + [1], metallicFactor=0, roughnessFactor=1 - smooth)))
            prims.append(dict(attributes=dict(POSITION=put(p[first].astype('<f4'), 5126, 'VEC3', True), NORMAL=put(n[first].astype('<f4'), 5126, 'VEC3'),
                                              TEXCOORD_0=put(u[first].astype('<f4'), 5126, 'VEC2')),
                              indices=put(inv.reshape(-1).astype('<u2'), 5123, 'SCALAR'), material=len(mats) - 1))
        while len(blob) % 4:
            blob.append(0)
        d = dict(asset=dict(version='2.0', generator='Tools/art/make_props.py'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name=name, mesh=0)],
                 meshes=[dict(name=name, primitives=prims)], materials=mats, bufferViews=views, accessors=accs, buffers=[dict(byteLength=len(blob))])
        js = json.dumps(d, separators=(',', ':')).encode()
        js += b' ' * (-len(js) % 4)
        with open(os.path.join(OUT, name + '.glb'), 'wb') as f:
            f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(blob)) + struct.pack('<II', len(js), 0x4E4F534A) + js
                    + struct.pack('<II', len(blob), 0x004E4942) + bytes(blob))
        print(f'{name:10} {total:5} тр, материалов {len(mats)}')
        if name in SHADOWS:
            self.save_shadow(name)

    def save_shadow(self, name):
        """Та же форма одним куском, только точки: модель из десяти красок рисуется в тень десять раз, а эта — один.
        Мелочь (болты, ручки, клавиши) тени не даёт. SceneBuilder.OwnModel подхватывает файл сам."""
        big = [c for chunks in self.parts.values() for c in chunks if len(c) and np.linalg.norm(np.ptp(c, axis=0)) > .15]
        p = (np.vstack(big) * [-1, 1, 1]).reshape(-1, 3, 3)[:, [0, 2, 1]].reshape(-1, 3)
        v, i = np.unique(p.round(4), axis=0, return_inverse=True)
        i = i.reshape(-1, 3)
        i = i[(i[:, 0] != i[:, 1]) & (i[:, 1] != i[:, 2]) & (i[:, 0] != i[:, 2])]
        v, i = v.astype('<f4'), i.astype('<u2')
        a, b = v.tobytes(), i.tobytes()
        blob = a + b + b'\0' * (-len(b) % 4)
        d = dict(asset=dict(version='2.0', generator='Tools/art/make_props.py'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name=name + '_shadow', mesh=0)],
                 meshes=[dict(name=name + '_shadow', primitives=[dict(attributes=dict(POSITION=0), indices=1)])],
                 bufferViews=[dict(buffer=0, byteOffset=0, byteLength=len(a)), dict(buffer=0, byteOffset=len(a), byteLength=len(b))],
                 accessors=[dict(bufferView=0, componentType=5126, count=len(v), type='VEC3', min=v.min(0).tolist(), max=v.max(0).tolist()),
                            dict(bufferView=1, componentType=5123, count=i.size, type='SCALAR')], buffers=[dict(byteLength=len(blob))])
        js = json.dumps(d, separators=(',', ':')).encode()
        js += b' ' * (-len(js) % 4)
        os.makedirs(os.path.join(OUT, 'Shadows'), exist_ok=True)
        with open(os.path.join(OUT, 'Shadows', name + '.glb'), 'wb') as f:
            f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(blob)) + struct.pack('<II', len(js), 0x4E4F534A) + js
                    + struct.pack('<II', len(blob), 0x004E4942) + blob)
        print(f'{"  тень":10} {len(i):5} тр')


def soften(p, n):
    """Нормаль вершины тянется к самой большой из сходящихся граней: плоскость остаётся ровной, а фаска выглядит круглой.
    Треугольников не прибавляется. Рёбра острее 60° не трогаем."""
    size = np.linalg.norm(np.cross(p[1::3] - p[0::3], p[2::3] - p[0::3]), axis=1)
    plane = np.unique(np.hstack([n[::3].round(2), (n[::3] * p[::3]).sum(1, keepdims=True).round(3)]), axis=0, return_inverse=True)[1].reshape(-1)
    size = np.bincount(plane, size)[plane].repeat(3)
    at = np.unique(p.round(4), axis=0, return_inverse=True)[1].reshape(-1)
    order = np.argsort(at, kind='stable')
    out = n.copy()
    for g in np.split(order, np.flatnonzero(np.diff(at[order])) + 1):
        _, first = np.unique(n[g].round(2), axis=0, return_index=True)
        u, w = n[g][first], size[g][first] ** 2
        for i in g:
            m = (u * (w * ((u @ n[i]) > .5))[:, None]).sum(0)
            length = np.linalg.norm(m)
            if length > 1e-12:
                out[i] = m / length
    return out


def turn(axis, degrees):
    a = np.radians(degrees)
    c, s = np.cos(a), np.sin(a)
    return np.array({'x': [[1, 0, 0], [0, c, -s], [0, s, c]], 'y': [[c, 0, s], [0, 1, 0], [-s, 0, c]], 'z': [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[axis])


# ---------- Вещи ----------

def van():
    """Газель, которую бережно передавали из рук в руки. Кузов — ±1 м по X: на борта вешаются вывески."""
    p = Prop()
    p.box('white', (0, 1.52, -.72), (1.98, 2.06, 3.56), .06)
    p.box('blue', (0, .62, -.72), (2.0, .2, 3.6), .03)
    for z in (-2.5, 1.04):
        for x in (-.97, .97):
            p.box('metal', (x, 1.52, z), (.09, 2.1, .09), .02)
    # кабина: сечения снизу вверх, к крыше уже
    prof = [(1.08, .45, 2.72, .93), (1.08, 1.0, 2.76, .95), (1.08, 1.22, 2.6, .95), (1.08, 1.42, 2.06, .93), (1.08, 2.12, 1.66, .8), (1.08, 2.24, 1.5, .72)]
    p.hull('white', [[(-w, y, z0), (w, y, z0), (w, y, z1 - .08), (w - .1, y, z1), (-w + .1, y, z1), (-w, y, z1 - .08)] for z0, y, z1, w in prof])
    p.quad('glass', (-.8, 1.47, 2.045), (.8, 1.47, 2.045), (.7, 2.07, 1.7), (-.7, 2.07, 1.7), .015)
    for s in (-1, 1):
        p.quad('glass', (s * .925, 1.46, 1.22), (s * .925, 1.46, 1.88), (s * .815, 2.03, 1.62), (s * .815, 2.03, 1.22), .015)
        # дверь водителя — с другой газели
        p.quad('primer' if s > 0 else 'white', (s * .945, .58, 1.16), (s * .945, .58, 1.98), (s * .945, 1.38, 1.98), (s * .945, 1.38, 1.16), .016)
        p.box('dark', (s * .97, 1.16, 1.28), (.03, .04, .14), .008)
        p.box('dark', (s * 1.1, 1.58, 1.98), (.1, .3, .07), .02)
        p.rod('dark', (s * .9, 1.5, 1.94), (s * 1.08, 1.5, 1.98), .016, sides=6)
    p.box('dark', (0, .92, 2.75), (1.1, .3, .06), .02)
    for i in range(3):
        p.box('metal', (0, .84 + i * .08, 2.785), (1.0, .025, .02), .005)
    p.rod('light', (-.7, .94, 2.7), (-.7, .94, 2.79), .13, bevel=.02)
    p.rod('dark', (.7, .94, 2.7), (.7, .94, 2.77), .13, bevel=.02)  # вторая фара — расходник
    p.box('tape', (.7, .94, 2.785), (.3, .05, .012), .004, ('z', 38))
    p.box('tape', (.7, .94, 2.79), (.3, .05, .012), .004, ('z', -40))
    p.box('dark', (-.02, .5, 2.8), (1.92, .2, .16), .04, ('z', 2.5))  # бампер висит, но держится
    p.box('paper', (0, .52, 2.89), (.46, .1, .02), .006, ('z', 2.5))
    p.box('dark', (0, .38, .1), (1.7, .2, 4.9), .03)
    for z in (1.86, -1.62):
        for s in (-1, 1):
            k = np.linspace(0, np.pi, 9)
            arch = [(np.cos(t) * .47, .36 + np.sin(t) * .47) for t in k]
            p.hull('rust' if s > 0 and z < 0 else 'dark', [[(s * x, y, z + c) for c, y in arch] for x in (.8, 1.005)])
            p.rod('dark', (s * .76, .36, z), (s * 1.03, .36, z), .36, sides=14, bevel=.05)
            p.rod('metal', (s * 1.0, .36, z), (s * 1.045, .36, z), .19, .15, sides=8)
    # крыша: запаска, лестница и чей-то матрас
    p.rod('dark', (0, 2.56, -1.9), (0, 2.74, -1.9), .36, sides=14, bevel=.05)
    p.rod('metal', (0, 2.6, -1.9), (0, 2.75, -1.9), .17, sides=8)
    p.box('paper', (-.12, 2.66, -.35), (1.25, .2, 1.8), .07)
    for z in (-.9, .2):
        p.box('red', (-.12, 2.67, z), (1.3, .23, .06), .02)
    # распашные двери сзади
    p.box('dark', (0, 1.5, -2.505), (.03, 1.9, .02), .004)
    for s in (-1, 1):
        p.box('metal', (s * .12, 1.4, -2.53), (.03, .5, .04), .01)
        p.box('red', (s * .86, .82, -2.52), (.14, .24, .04), .012)
    p.save('van')


def counter(w=.6, d=9.):
    """Стойка: центр у пола, +X — к клиентам, −X — к сотруднику."""
    p = Prop()
    p.box('deep', (0, .55, 0), (w - .06, .96, d - .04), .02)
    p.box('dark', (0, .05, 0), (w - .02, .1, d), .02)
    n = round(d / 1.0)
    step = d / n
    for i in range(n):  # накладные панели; между ними тень
        z = -d / 2 + step * (i + .5)
        p.box('blue', (w / 2 - .02, .55, z), (.06, .82, step - .045), .022)
    p.box('blue', (w / 2 + .01, .55, 0), (.07, .7, 2.6), .025)  # щит под вывеску
    for i in range(n):  # сторона сотрудника: тумбы и ниши
        z = -d / 2 + step * (i + .5)
        if i % 3 == 1:
            p.box('dark', (-w / 2 + .02, .55, z), (.03, .78, step - .1), .01)
            p.box('white', (-w / 2 - .0, .56, z), (.07, .035, step - .1), .01)
            for k, c in enumerate(('paper', 'green', 'red', 'paper', 'orange')):  # папки «на потом»
                p.box(c, (-w / 2 - .0, .7, z - .3 + k * .075), (.05, .24 - (k % 2) * .03, .055), .008, ('x', 9 if k == 4 else 0))
            p.box('card', (-w / 2 - .0, .24, z + .12), (.05, .22, .36), .01)
        else:
            for k in range(3):
                skew = 5 if (i, k) == (3, 1) else 0  # этот ящик заело ещё при открытии
                p.box('white', (-w / 2 + .01 - (.05 if skew else 0), .24 + k * .28, z), (.05, .25, step - .09), .015, ('y', skew) if skew else None)
                p.box('metal', (-w / 2 - .03 - (.05 if skew else 0), .28 + k * .28, z), (.035, .038, .22), .008)
    p.box('white', (0, 1.06, 0), (w + .2, .1, d + .2), .025)
    for s in (-1, 1):
        p.box('metal', (0, .5, s * (d / 2)), (w - .1, .06, .03), .01)
    p.save('counter')


def returns(w=2.2, d=1.1):
    """Стол возвратов: центр у пола, лицо в −Z (к залу)."""
    p = Prop()
    for s in (-1, 1):
        p.box('orange', (s * (w / 2 - .27), .43, .0), (.5, .84, d - .1), .025)
    p.box('amber', (0, .45, .12), (w - .5, .8, d - .36), .02)
    p.box('dark', (0, .04, 0), (w - .06, .08, d - .06), .02)
    p.box('white', (0, .845, 0), (w + .04, .11, d + .04), .028)
    f = -d / 2 + .05
    for k in range(3):
        p.box('amber', (-w / 2 + .27, .22 + k * .235, f - .008), (.42, .205, .03), .012)
        p.box('metal', (-w / 2 + .27, .26 + k * .235, f - .035), (.18, .036, .035), .008)
    # щель для возвратов: жуёт не глядя
    p.box('metal', (w / 2 - .27, .56, f - .01), (.42, .22, .03), .012)
    p.box('dark', (w / 2 - .27, .56, f - .02), (.34, .1, .03), .01)
    p.box('paper', (w / 2 - .24, .5, f - .05), (.16, .13, .008), .002, ('x', -14))
    # под столом копится то, что «сейчас разберём»
    p.box('card', (-.12, .2, -.26), (.42, .24, .3), .015, ('y', 8))
    p.box('card', (.2, .16, -.3), (.26, .17, .24), .012, ('y', -14))
    p.box('card', (-.08, .4, -.27), (.3, .16, .26), .012, ('y', -9))
    p.save('returns')


def parcel():
    """Коробка заказа 0,4×0,3×0,4. Всё нарисовано на картинке parcel_*.png: сетка 2×2 — верх, низ, перед/зад, бока."""
    p = Prop()
    p.box('card', (0, 0, 0), (.4, .3, .4), .012)

    def uv(q, n):
        a = int(np.abs(n).argmax())
        if a == 1:
            u, v, cell = q[0] / .4, q[2] / .4, (0, 0) if n[1] < 0 else (1, 0)
        else:
            u, v, cell = (q[0] if a == 2 else q[2]) / .4, q[1] / .4, (0, 1) if a == 2 else (1, 1)
        return (cell[0] + .5 + np.clip(u, -.49, .49)) / 2, (cell[1] + .5 - np.clip(v, -.49, .49)) / 2
    p.uv = uv
    p.save('parcel')


def curtain():
    """Штора примерочной 1×2×0,08: складки."""
    p = Prop()
    n = 9
    edge = [(-.5 + i / n, (.035 if i % 2 else -.035)) for i in range(n + 1)]
    for (x0, z0), (x1, z1) in zip(edge, edge[1:]):
        p.quad('pink' if z0 < z1 else 'rose', (x0, .02, z0 * 1.25), (x1, .02, z1 * 1.25), (x1, 1.98, z1 * .7), (x0, 1.98, z0 * .7), .006)
    p.save('curtain')


def cat():
    """Кот-батон: лежит, лапы подобраны, начало координат — под животом, морда в +Z. Не выше 0,3 м, иначе не влезет под полку."""
    p = Prop()
    k = np.linspace(0, 2 * np.pi, 10, endpoint=False)

    def ring(z, w, h, y):  # сечение поперёк тела: снизу приплюснуто
        return [(np.cos(t) * w, y + (np.sin(t) if np.sin(t) > 0 else np.sin(t) * .55) * h, z) for t in k]
    p.hull('fur', [ring(-.2, .05, .06, .075), ring(-.17, .1, .1, .075), ring(-.06, .125, .115, .075), ring(.06, .11, .1, .075),
                   ring(.14, .08, .085, .08), ring(.17, .04, .05, .08)])
    p.box('belly', (0, .06, .155), (.1, .09, .05), .02)
    for s in (-1, 1):
        p.box('belly', (s * .045, .017, .19), (.05, .034, .08), .014)
        p.box('fur', (s * .1, .035, -.09), (.06, .07, .14), .025)
    # голова крупная, как у людей
    head = (0, .175, .19)
    p.box('fur', head, (.15, .115, .12), .035)
    p.box('belly', (0, .15, .247), (.07, .045, .03), .014)
    p.box('nose', (0, .172, .262), (.02, .014, .01), .004)
    for s in (-1, 1):
        x, y, z = s * .047, .225, .185
        p.hull('fur', [[(x - .027, y, z - .015), (x + .027, y, z - .015), (x + .027, y, z + .015), (x - .027, y, z + .015)],
                       [(x + s * .008 - .002, y + .052, z - .002), (x + s * .008 + .002, y + .052, z - .002),
                        (x + s * .008 + .002, y + .052, z + .002), (x + s * .008 - .002, y + .052, z + .002)]])
        p.box('eye', (s * .037, .19, .249), (.032, .02, .008), .004)  # щурится: осуждает
        p.box('dark', (s * .037, .19, .2535), (.008, .02, .004), .002)
        for i in range(2):
            p.rod('belly', (s * .03, .152 - i * .01, .258), (s * .1, .158 - i * .018, .25), .0014, sides=4)
    tail = [(0, .05, -.18), (.09, .03, -.21), (.16, .025, -.14), (.17, .025, -.03), (.145, .025, .05)]
    for i, (a, b) in enumerate(zip(tail, tail[1:])):
        p.rod('belly' if i == 3 else 'fur', a, b, .023 - i * .002, .021 - i * .002, sides=8)
    p.save('cat')


# ---------- Двери ----------

def door_leaf(w=1.33, h=2.36):
    """Створка раздвижной двери: стекло в алюминии. Центр у пола."""
    p = Prop()
    for s in (-1, 1):
        p.box('metal', (s * (w / 2 - .035), h / 2, 0), (.07, h, .05), .008)
        p.box('steel', (s * .5, 1.05, -.045), (.044, .52, .036), .008)
        p.box('steel', (s * .5, 1.05, .045), (.044, .52, .036), .008)
    for y, t in ((.09, .18), (h - .04, .08)):
        p.box('metal', (0, y, 0), (w - .1, t, .05), .008)
    p.box('dark', (0, .02, 0), (w - .02, .03, .06), .006)
    p.box('pane', (0, h / 2 + .05, 0), (w - .12, h - .24, .012), .002)
    for z in (-.012, .012):  # полосы, чтобы не входили лбом
        p.box('blue', (0, 1.42, z), (w - .14, .05, .004), .001)
        p.box('white', (0, 1.36, z), (w - .14, .025, .004), .001)
    p.save('door_leaf')


def door_frame(w=2.6, h=2.4):
    """Короб входной двери с датчиком: проём w×h, центр у пола."""
    p = Prop()
    for s in (-1, 1):
        p.box('metal', (s * (w / 2 - .03), h / 2, 0), (.06, h, .24), .01)
    p.box('metal', (0, h - .03, 0), (w, .06, .24), .01)
    p.box('steel', (0, h + .07, .17), (w * 2 - .1, .16, .12), .02)  # рельса снаружи
    p.box('dark', (0, h - .1, -.13), (.26, .08, .07), .02)
    p.box('red', (.08, h - .1, -.17), (.02, .02, .01), .004)
    p.box('dark', (0, .006, .02), (w, .012, .3), .003)
    p.save('door_frame')


def gate(w=3.06, h=2.42):
    """Полотно ворот: ламели, ручка, вмятина от газели и заплатка. Лицо (в зал) — −Z."""
    p = Prop()
    n = 11
    step = h / n
    for i in range(n):
        y = step * (i + .5)
        dent = i in (2, 3)
        for x0, x1, z in ((-w / 2, -.35, 0), (-.35, .75, .025), (.75, w / 2, 0)) if dent else ((-w / 2, w / 2, 0),):
            p.box('slat', ((x0 + x1) / 2, y, z), (x1 - x0 + .002, step - .012, .045), .012)
    p.box('dark', (0, h / 2, .02), (w - .02, h, .02), .004)
    p.box('dark', (0, .025, 0), (w, .05, .06), .01)
    p.box('steel', (-.9, .42, -.05), (.36, .055, .045), .012)
    p.box('primer', (1.0, 1.0, -.026), (.42, .3, .012), .004, ('z', 4))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.box('dark', (1.0 + sx * .17, 1.0 + sy * .11, -.034), (.02, .02, .01), .004)
    p.save('gate')


def gate_frame(w=3., h=2.4):
    """Направляющие, вал и мотор над воротами."""
    p = Prop()
    for s in (-1, 1):
        p.box('metal', (s * (w / 2 + .05), h / 2, 0), (.12, h, .08), .012)
        p.box('orange', (s * (w / 2 + .05), .35, -.045), (.13, .7, .03), .01)
        for k in range(3):
            p.box('dark', (s * (w / 2 + .05), .16 + k * .22, -.062), (.14, .06, .008), .002, ('z', 30))
    p.box('metal', (0, h + .03, -.02), (w + .3, .08, .1), .012)
    p.box('cream', (w / 2 + .32, 1.45, -.04), (.2, .3, .1), .015)  # пульт: работает только «вниз»
    p.box('red', (w / 2 + .32, 1.52, -.095), (.06, .06, .03), .012)
    p.box('green', (w / 2 + .32, 1.4, -.095), (.06, .06, .03), .012)
    p.box('tape', (w / 2 + .32, 1.4, -.112), (.13, .035, .006), .001, ('z', 14))
    p.rod('dark', (w / 2 + .32, 1.6, -.04), (w / 2 + .32, 3.2, -.04), .012, sides=6)
    p.save('gate_frame')


def staff_door(w=1., h=2.3):
    """Служебный выход: железная дверь с доводчиком и штангой. Лицо в зал — −Z."""
    p = Prop()
    p.box('primer', (0, h / 2, .03), (w, h, .06), .01)
    p.box('dark', (0, h / 2, .0), (w - .12, h - .1, .03), .01)
    p.box('dark', (0, 1.55, -.02), (w - .34, .9, .015), .006)
    p.box('dark', (0, .5, -.02), (w - .34, .66, .015), .006)
    p.box('red', (0, 1.02, -.07), (w - .26, .08, .06), .018)
    for s in (-1, 1):
        p.box('steel', (s * .36, 1.02, -.04), (.07, .12, .06), .012)
    p.box('steel', (.25, 2.16, -.05), (.26, .07, .06), .012)
    p.rod('steel', (.18, 2.16, -.09), (-.18, 2.2, -.12), .01, sides=5)
    p.box('steel', (0, .1, -.022), (w - .1, .18, .012), .004)
    p.save('staff_door')


def shop_window(w=2.9, h=1.25):
    """Окно на улицу: рама, стекло, подоконник. Центр — середина проёма, комната — −Z."""
    p = Prop()
    for s in (-1, 0, 1):
        p.box('white', (s * (w / 2 - .03), 0, 0), (.06, h, .12), .01)
    for s in (-1, 1):
        p.box('white', (0, s * (h / 2 - .03), 0), (w, .06, .12), .01)
    p.box('pane', (0, 0, 0), (w - .1, h - .1, .012), .002)
    p.box('white', (0, -h / 2 - .032, -.2), (w + .16, .07, .34), .016)
    for i in range(7):  # жалюзи, одна ламель сдалась
        p.box('cream', (0, h / 2 - .1 - i * .035, -.08), (w - .12, .008, .05), .002, ('z', 3.5) if i == 6 else ('x', 25))
    p.save('shop_window')


def vilberis():
    """Вход конкурентов через дорогу: у них и двери ровные, и свет, и козырёк. Лицо — −Z, стена дома — z = 0."""
    p = Prop(soft=False)
    w, h, f = 6.6, 3.25, -.55
    p.box('violet', (0, h / 2, -.22), (w, h, .5), .04)
    for x in (-w / 2 + .12, -1.16, 1.16, w / 2 - .12):
        p.box('purple', (x, h / 2 - .4, f + .04), (.24, h - .8, .16), .02)
    p.box('purple', (0, h - .45, f - .02), (w + .1, .95, .3), .04)
    p.box('white', (0, h - .95, f - .05), (w + .1, .05, .32), .01)
    p.box('dark', (0, .08, f + .02), (w, .16, .2), .02)
    for s in (-1, 1):
        p.box('warm', (s * 2.17, 1.35, f + .08), (1.8, 1.9, .04), .01)  # витрины светятся
        p.box('steel', (s * .53, 1.17, f + .03), (1.0, 2.2, .04), .01)
        p.box('warm', (s * .53, 1.2, f + .015), (.86, 2.0, .03), .008)
        p.box('steel', (s * .1, 1.1, f - .03), (.035, .7, .04), .01)
        for k in range(3):  # полки, на которых всё лежит ровно
            p.box('white', (s * 2.17, .72 + k * .55, f + .02), (1.7, .035, .14), .008)
            for m in range(4):
                p.box(('purple', 'pink', 'white', 'violet')[(m + k) % 4], (s * 2.17 - .6 + m * .4, .84 + k * .55, f + .02), (.24, .2, .12), .012)
        p.rod('clay', (s * 1.55, .02, f - .5), (s * 1.55, .5, f - .5), .2, .26, sides=10, bevel=.02)
        p.rod('leaf', (s * 1.55, .48, f - .5), (s * 1.55, 1.35, f - .5), .3, .04, sides=9)
    # козырёк
    q = [(-1.5, 2.42, f), (1.5, 2.42, f), (1.5, 2.2, f - .9), (-1.5, 2.2, f - .9)]
    p.quad('purple', *q, .03)
    for x in (-1.45, 1.45):
        p.rod('steel', (x, 2.7, f), (x, 2.24, f - .85), .018, sides=5)
    p.box('grey', (0, .015, f - .7), (2., .03, 1.), .01)
    p.save('vilberis')


# ---------- Зал ----------

def sofa(w=1.9):
    """Диван ожидания: просел посередине, один подлокотник держится на скотче. Лицо — −Z."""
    p = Prop()
    p.box('sofa2', (0, .22, .02), (w - .1, .2, .74), .03)
    for s in (-1, 1):
        p.box('sofa', (s * (w / 2 - .1), .36, 0), (.2, .52, .84), .05)
        p.box('sofa2', (s * (w / 2 - .1), .3, -.425), (.13, .34, .015), .006)
        p.box('sofa', (s * .375, .39 - (.02 if s > 0 else 0), -.07), (.73, .17, .66), .05, ('z', s * -1.5))
        p.box('sofa', (s * .375, .66, .27), (.73, .46, .2), .06, ('x', 11))
        for z in (-.32, .34):
            p.rod('dark', (s * (w / 2 - .16), 0, z), (s * (w / 2 - .16), .13, z), .025, .035, sides=8)
        for k in range(2):  # пуговицы
            p.box('sofa2', (s * .375 - .16 + k * .32, .7, .155), (.035, .035, .02), .008)
    p.box('tape', (w / 2 - .1, .45, -.3), (.215, .36, .07), .02)
    p.box('grey', (-.52, .63, .1), (.36, .32, .12), .05, ('z', 14))
    p.box('paper', (.3, .49, -.12), (.22, .012, .3), .003, ('y', 24))
    p.box('red', (.3, .498, -.06), (.2, .006, .06), .001, ('y', 24))
    p.save('sofa')


def ficus():
    """Фикус в горшке. Часть листьев на полу, в горшке окурок."""
    p = Prop()
    rnd = np.random.default_rng(4)
    p.rod('clay', (0, 0, 0), (0, .34, 0), .15, .2, sides=12, bevel=.015)
    p.rod('clay', (0, .31, 0), (0, .37, 0), .215, .215, sides=12, bevel=.012)
    p.rod('soil', (0, .34, 0), (0, .372, 0), .18, sides=12)
    p.rod('paper', (.1, .37, -.05), (.12, .43, -.08), .008, sides=5)
    tops = []
    for k in range(3):
        a = k * 2.1
        mid = np.array([np.cos(a) * .06, .75, np.sin(a) * .06])
        top = np.array([np.cos(a) * .17, 1.12 + k * .09, np.sin(a) * .17])
        p.rod('wood', (np.cos(a) * .03, .35, np.sin(a) * .03), mid, .018, .014, sides=6)
        p.rod('wood', mid, top, .014, .007, sides=6)
        tops += [mid + (top - mid) * t for t in np.linspace(.0, 1, 11)]

    def leaf(at, yaw, droop, size, color):
        d = np.array([np.cos(yaw), 0, np.sin(yaw)])
        side = np.array([-d[2], 0, d[0]])
        a, b = np.asarray(at, float), np.asarray(at) + d * size * .5 + [0, .05 - droop * .03, 0]
        c = np.asarray(at) + d * size + [0, -droop * size * .7, 0]
        wide = side * size * .24
        up = np.array([0, .004, 0])
        for tri in ((a, b - wide, b), (a, b, b + wide), (b, b - wide, c), (b, c, b + wide)):
            t = np.array(tri)
            if np.cross(t[1] - t[0], t[2] - t[0])[1] < 0:
                t = t[[0, 2, 1]]
            p.tri(color, t + up).tri(color, t[[0, 2, 1]] - up)
    for i, at in enumerate(tops):
        for k in range(2):
            leaf(at, i * 2.4 + k * 2.9 + rnd.uniform(-.3, .3), rnd.uniform(.3, 1.1), rnd.uniform(.2, .3), 'leaf' if (i + k) % 3 else 'leaf2')
    for x, z, a in ((.3, -.12, .5), (-.25, -.24, 2.), (.1, -.34, 4.)):
        p.box('leaf2' if a < 1 else 'tape', (x, .005, z), (.16, .006, .07), .002, ('y', a * 57))
    p.save('ficus')


def bin_():
    """Урна. Переполнена, на крышке стаканчик."""
    p = Prop()
    p.rod('grey', (0, 0, 0), (0, .6, 0), .17, .2, sides=14, bevel=.02)
    p.rod('dark', (0, .57, 0), (0, .66, 0), .21, .2, sides=14, bevel=.02)
    for i, (x, z, r) in enumerate(((.06, .02, 20), (-.08, .05, -30), (0, -.08, 50))):
        p.box('paper' if i else 'card', (x, .68, z), (.13, .09, .11), .03, ('y', r))
    p.rod('white', (-.05, .7, -.04), (-.07, .81, -.05), .03, .04, sides=10)
    p.rod('paper', (.27, 0, -.16), (.36, .06, -.2), .035, .03, sides=8)
    p.save('bin')


def coat_rack():
    """Вешалка: чужая куртка с прошлой зимы и зонт. Хозяева не вернулись."""
    p = Prop()
    p.rod('oak', (0, .04, 0), (0, 1.75, 0), .036, .03, sides=10, bevel=.008)
    for k in range(4):
        a = np.pi / 4 + k * np.pi / 2
        c, s = np.cos(a), np.sin(a)
        p.rod('oak', (0, .14, 0), (c * .27, .028, s * .27), .03, .026, sides=8)
        p.rod('steel', (0, 1.6, 0), (c * .15, 1.68, s * .15), .016, sides=6)
        p.rod('oak', (c * .14, 1.67, s * .14), (c * .17, 1.72, s * .17), .024, sides=8)
    p.hull('grey', [[(x * w, y, z * d - .14) for x, z in ((-1, -.6), (-.5, -1), (.5, -1), (1, -.6), (1, .6), (.5, 1), (-.5, 1), (-1, .6))]
                    for y, w, d in ((.82, .23, .1), (1.05, .21, .11), (1.35, .21, .1), (1.52, .19, .07), (1.62, .06, .04))])
    p.box('dark', (0, 1.2, -.245), (.02, .72, .012), .004)
    for s in (-1, 1):
        p.rod('grey', (s * .18, 1.5, -.14), (s * .27, .95, -.15), .06, .045, sides=8)
    p.rod('dark', (.25, .02, .1), (.17, .85, .1), .012, .045, sides=8)
    p.rod('oak', (.17, .85, .1), (.16, .98, .1), .018, sides=8)
    p.save('coat_rack')


# ---------- Угол сотрудника ----------

def desk(w=1.6, d=.75):
    """Стол сотрудника: тумба, бумаги, кружка, клавиатура без одной клавиши. Лицо (стул) — −Z."""
    p = Prop()
    p.box('oak', (0, .72, 0), (w, .06, d), .014)
    p.box('oak', (-w / 2 + .04, .355, 0), (.06, .69, d - .06), .012)
    p.box('white', (w / 2 - .23, .355, .02), (.42, .69, d - .1), .012)
    for k in range(3):
        p.box('oak', (w / 2 - .23, .15 + k * .22, -d / 2 + .06 - (.05 if k == 1 else 0)), (.39, .2, .03), .01)
        p.box('steel', (w / 2 - .23, .17 + k * .22, -d / 2 + .035 - (.05 if k == 1 else 0)), (.14, .026, .024), .006)
    p.box('oak', (-.2, .5, d / 2 - .06), (w - .5, .4, .02), .004)
    top = .75
    for k, r in enumerate((3, -7, 12, 1)):
        p.box('paper', (.02, top + .006 + k * .009, -.08), (.21, .008, .29), .002, ('y', r))
    p.box('blue', (.12, top + .045, -.02), (.012, .012, .14), .003, ('y', 35))
    p.rod('red', (-.12, top, -.18), (-.12, top + .1, -.18), .038, .042, sides=12, bevel=.006)
    p.rod('dark', (-.12, top + .085, -.18), (-.12, top + .101, -.18), .034, sides=12)
    p.box('red', (-.175, top + .05, -.18), (.03, .06, .014), .005)
    for k in range(5):  # папка «штрафы» толще всех
        p.box(('red', 'blue', 'green', 'paper', 'orange')[k], (.36 + k * .062, top + .15, .22), (.09 if k == 0 else .05, .3, .22), .008)
    p.box('dark', (-.44, top + .012, -.2), (.4, .022, .14), .006)
    for r in range(3):
        for c in range(9):
            if (r, c) != (1, 4):
                p.box('cream', (-.6 + c * .04, top + .026, -.245 + r * .042), (.032, .01, .032), .003)
    p.save('desk')


def monitor():
    """Монитор ПВЗ: на экране очередь, на рамке стикер. Лицо — −Z."""
    p = Prop()
    p.box('dark', (0, .008, 0), (.2, .016, .16), .005)
    p.box('dark', (0, .08, .03), (.06, .14, .04), .01)
    p.box('dark', (0, .25, 0), (.46, .29, .035), .012)
    p.box('screen', (0, .255, -.018), (.42, .24, .006), .002)
    for k in range(4):
        p.box('white', (-.09, .33 - k * .04, -.022), (.18 - (k % 2) * .05, .012, .003), .001)
        p.box('green' if k else 'red', (.12, .33 - k * .04, -.022), (.05, .018, .003), .001)
    p.box('blue', (0, .165, -.022), (.4, .03, .003), .001)
    p.box('eye', (.2, .13, -.02), (.06, .06, .004), .001, ('z', 8))
    p.save('monitor')


def scanner():
    """Сканер на стойке: на подставке, провод замотан скотчем. Луч — −Z."""
    p = Prop()
    p.rod('dark', (0, 0, 0), (0, .02, 0), .07, .06, sides=12)
    p.rod('steel', (0, .02, 0), (0, .15, .02), .015, sides=8)
    p.box('blue', (0, .14, .03), (.05, .13, .045), .014, ('x', 14))
    p.box('dark', (0, .215, -.01), (.075, .06, .13), .018)
    p.box('red', (0, .215, -.077), (.05, .025, .006), .002)
    p.box('tape', (0, .13, .03), (.056, .03, .052), .012, ('x', 14))
    p.rod('dark', (0, .08, .045), (0, .012, .1), .009, sides=6)
    p.save('scanner')


def coffee_machine():
    """Кофеварка: капает. Лицо — −Z."""
    p = Prop()
    p.box('dark', (0, .02, 0), (.26, .04, .3), .01)
    p.box('dark', (0, .19, .09), (.26, .36, .13), .015)
    p.box('red', (0, .32, -.02), (.26, .11, .26), .02)
    p.rod('steel', (0, .27, -.06), (0, .24, -.06), .035, .025, sides=10)
    p.rod('white', (0, .042, -.06), (0, .12, -.06), .03, .037, sides=10)
    p.rod('soil', (0, .108, -.06), (0, .121, -.06), .033, sides=10)
    p.box('steel', (0, .045, -.06), (.2, .008, .15), .002)
    for k in range(3):
        p.box(('green', 'orange', 'dark')[k], (-.07 + k * .07, .33, -.152), (.03, .03, .01), .006)
    p.box('paper', (.06, .36, -.153), (.1, .03, .004), .001, ('z', -5))
    p.save('coffee_machine')


def radio():
    """Радио: антенна — вешалка для брюк. Лицо — −Z."""
    p = Prop()
    p.box('wood', (0, .1, 0), (.36, .2, .12), .015)
    p.box('dark', (-.08, .1, -.062), (.16, .15, .01), .004)
    for k in range(5):
        p.box('cream', (-.08, .05 + k * .025, -.069), (.14, .008, .006), .002)
    p.box('light', (.1, .14, -.063), (.11, .04, .008), .002)
    for x in (.065, .135):
        p.rod('steel', (x, .07, -.058), (x, .07, -.085), .02, sides=10)
    p.rod('steel', (.14, .2, .02), (.27, .42, .02), .004, sides=5)
    p.rod('steel', (.27, .42, .02), (.03, .4, .02), .004, sides=5)
    p.save('radio')


def office_chair():
    """Кресло: сиденье в скотче, пяти колёс из пяти нет. Лицо — −Z."""
    p = Prop()
    for k in range(5):
        a = k * 2 * np.pi / 5
        c, s = np.cos(a), np.sin(a)
        p.rod('dark', (0, .09, 0), (c * .27, .065, s * .27), .034, .026, sides=8)
        if k != 2:
            p.rod('dark', (c * .27 - s * .012, .03, s * .27 + c * .012), (c * .27 + s * .012, .03, s * .27 - c * .012), .03, sides=9)
    p.rod('steel', (0, .08, 0), (0, .42, 0), .034, sides=10)
    p.box('grey', (0, .47, 0), (.5, .11, .48), .035)
    p.box('tape', (.1, .5, -.05), (.07, .07, .49), .012, ('y', 12))
    p.box('dark', (0, .6, .23), (.06, .34, .03), .01, ('x', 8))
    p.box('grey', (0, .84, .25), (.46, .48, .1), .035, ('x', 8))
    for s in (-1, 1):
        p.box('dark', (s * .27, .57, .06), (.05, .2, .05), .012)
        p.box('dark', (s * .27, .68, .0), (.08, .05, .29), .016)
    p.save('office_chair')


# ---------- По стенам ----------

def radiator(n=9):
    """Чугунная батарея. Зимой холодная, летом нет. Спиной к стене z = 0, лицо — −Z."""
    p = Prop()
    for i in range(n):
        x = (i - (n - 1) / 2) * .085
        for z in (-.09, -.155):
            p.rod('cream', (x, .16, z), (x, .66, z), .033, sides=6)
        p.box('cream', (x, .17, -.122), (.07, .06, .12), .02)
        p.box('cream', (x, .65, -.122), (.07, .06, .12), .02)
    e = n * .085 / 2
    p.rod('cream', (-e, .65, -.122), (-e - .22, .65, -.122), .025, sides=8)
    p.rod('cream', (-e - .22, .67, -.122), (-e - .22, 0, -.122), .025, sides=8)
    p.box('red', (-e - .1, .69, -.122), (.09, .02, .03), .006)
    p.box('sofa2', (.2, .69, -.12), (.26, .03, .2), .01, ('y', 6))  # сохнет чей-то носок
    p.save('radiator')


def aircon():
    """Кондиционер: сплит из девяностых и трубка в бутылку. Спина — z = 0."""
    p = Prop()
    p.box('cream', (0, 0, -.11), (.86, .28, .21), .035)
    p.box('dark', (0, -.105, -.19), (.74, .035, .06), .008, ('x', 20))
    for k in range(4):
        p.box('white', (0, .02 + k * .025, -.218), (.76, .008, .006), .002)
    p.box('green', (.36, -.06, -.217), (.015, .015, .006), .003)
    p.rod('white', (.4, -.12, -.05), (.4, -1.35, -.05), .013, sides=6)
    p.rod('bubble', (.4, -1.62, -.07), (.4, -1.36, -.07), .045, .02, sides=9, bevel=.01)
    p.save('aircon')


def extinguisher():
    """Огнетушитель. Проверен в 2011. Спина — z = 0."""
    p = Prop()
    p.rod('red', (0, .02, -.09), (0, .42, -.09), .075, sides=12, bevel=.025)
    p.rod('steel', (0, .42, -.09), (0, .48, -.09), .025, sides=8)
    p.box('dark', (0, .49, -.12), (.03, .025, .13), .008)
    p.rod('dark', (.03, .45, -.09), (.11, .35, -.1), .016, sides=6)
    p.rod('dark', (.11, .35, -.1), (.1, .12, -.11), .016, .024, sides=6)
    p.box('paper', (0, .26, -.166), (.08, .13, .01), .002)
    p.box('steel', (0, .3, -.01), (.14, .04, .02), .005)
    p.save('extinguisher')


def camera():
    """Камера СБ: следит за сотрудником, а не за дверью. Спина — z = 0."""
    p = Prop()
    p.box('white', (0, 0, -.015), (.1, .1, .03), .01)
    p.rod('white', (0, 0, -.03), (0, -.04, -.12), .023, sides=8)
    p.box('white', (0, -.07, -.2), (.09, .08, .24), .02, ('x', -18))
    p.rod('dark', (0, -.11, -.31), (0, -.117, -.33), .034, sides=10)
    p.box('red', (.03, -.075, -.318), (.012, .012, .01), .003)
    p.save('camera')


def fuse_box():
    """Щиток: дверца открыта, пломба сорвана, внутри скотч. Спина — z = 0."""
    p = Prop()
    p.box('primer', (0, 0, -.06), (.5, .64, .12), .012)
    p.box('dark', (0, 0, -.118), (.42, .56, .01), .003)
    for r in range(2):
        for c in range(6):
            p.box('white', (-.15 + c * .06, .12 - r * .22, -.135), (.05, .11, .03), .006)
            p.box('red' if (r, c) == (1, 4) else 'dark', (-.15 + c * .06, .12 - r * .22 + (.02 if c % 3 else -.02), -.155), (.02, .03, .015), .004)
    p.box('primer', (-.36, 0, -.25), (.02, .62, .32), .006, ('y', -28))
    for k, c in enumerate(('red', 'blue', 'green')):
        p.rod(c, (.05 + k * .03, -.2, -.13), (.14 + k * .02, -.42 - k * .05, -.16), .007, sides=5)
    p.box('tape', (.09, -.24, -.14), (.14, .04, .03), .008, ('z', 10))
    p.rod('dark', (0, .32, -.05), (0, 1.55, -.05), .026, sides=8)
    p.save('fuse_box')


def clock():
    """Часы стоят на 13:47: перерыв не наступит. Спина — z = 0."""
    p = Prop()
    p.rod('dark', (0, 0, 0), (0, 0, -.04), .17, sides=20, bevel=.008)
    p.rod('paper', (0, 0, -.03), (0, 0, -.043), .15, sides=20)
    for k in range(12):
        a = k * np.pi / 6
        p.box('dark', (np.sin(a) * .13, np.cos(a) * .13, -.045), (.01, .022 if k % 3 else .034, .004), .001, ('z', -k * 30))
    for a, l, t in ((53.5, .08, .014), (282, .115, .009)):
        r = np.radians(a)
        p.box('dark', (np.sin(-r) * l / 2 * -1, np.cos(r) * l / 2, -.05), (t, l, .004), .001, ('z', -a))
    p.box('red', (0, 0, -.054), (.02, .02, .006), .002)
    p.save('clock')


def cooler():
    """Кулер: воды на два глотка, стаканчики кончились в марте. Лицо — −Z."""
    p = Prop()
    p.box('white', (0, .48, 0), (.32, .96, .32), .025)
    p.box('dark', (0, .72, -.15), (.24, .2, .04), .01)
    for x, c in ((-.05, 'blue'), (.05, 'red')):
        p.box(c, (x, .79, -.185), (.035, .035, .05), .008)
    p.box('steel', (0, .635, -.18), (.2, .015, .08), .004)
    p.rod('bubble', (0, .96, 0), (0, 1.0, 0), .07, .13, sides=14)
    p.rod('bubble', (0, 1.0, 0), (0, 1.32, 0), .135, sides=14, bevel=.03)
    p.rod('screen', (0, .99, 0), (0, 1.04, 0), .137, sides=14)
    p.box('paper', (0, .4, -.163), (.18, .13, .004), .001, ('z', 4))
    p.save('cooler')


def bucket():
    """Ведро: клининг был, видел, ушёл. Швабра — отдельно, её берут в руки."""
    p = Prop()
    p.rod('blue', (0, .02, 0), (0, .3, 0), .13, .17, sides=14, bevel=.01)
    p.rod('dark', (0, .25, 0), (0, .29, 0), .155, sides=14)
    p.save('bucket')


def window(name, w, h=1.25, bars=False):
    """Окно попроще: рама, стекло, подоконник. Решётка — с той стороны, чтобы не украли двор."""
    p = Prop()
    for s in (-1, 0, 1):
        p.box('white', (s * (w / 2 - .03), 0, 0), (.06, h, .12), .01)
    for s in (-1, 1):
        p.box('white', (0, s * (h / 2 - .03), 0), (w, .06, .12), .01)
    p.box('pane', (0, 0, 0), (w - .1, h - .1, .012), .002)
    p.box('white', (0, -h / 2 - .032, -.2), (w + .16, .07, .34), .016)
    if bars:
        n = round(w / .18)
        for i in range(1, n):
            p.rod('dark', (-w / 2 + i * w / n, -h / 2, .09), (-w / 2 + i * w / n, h / 2, .09), .015, sides=6)
        for y in (-.2, .2):
            p.box('dark', (0, y * h, .09), (w, .04, .024), .005)
    p.save(name)


def windows():
    window('window_street', 2.)
    window('window_yard', 1.6, bars=True)


# ---------- Город. Координаты сразу мировые: каждая модель ставится в ноль ----------

ROAD = (25.5, 31.)  # дорога по X
ENDS = (-78, 90)     # улица по Z, дальше стоят дома


def street_tree(p, x, z, h):
    """Подстрижено снизу: крона выше голов, под ней ходят прохожие."""
    low, wide = 2.35, 2.35 + (h - 2.35) * .4
    p.rod('bark', (x, -.1, z), (x, low + .5, z), .1, .07, sides=5)
    p.rod('moss', (x, low, z), (x, wide, z), .6, 1.2, sides=7)
    p.rod('moss', (x, wide, z), (x, h, z), 1.2, .3, sides=7)


def tree(p, x, z, h=4.5):
    p.rod('bark', (x, -.1, z), (x, h * .5, z), .13, .08, sides=5)
    p.rod('moss', (x, h * .3, z), (x, h * .62, z), h * .13, h * .27, sides=7)
    p.rod('moss', (x, h * .62, z), (x, h, z), h * .27, h * .07, sides=7)


def street():
    """Дорога, дальний тротуар, фонари и деревья одной моделью: дальше фонаря уже не мебель, а фон."""
    p = Prop(soft=False)
    a, b = ENDS
    mid, length = (a + b) / 2, b - a
    p.box('road', (sum(ROAD) / 2, -.1, mid), (ROAD[1] - ROAD[0], .1, length), 0)
    for x, w in ((ROAD[0], .16), (ROAD[1], .16)):
        p.box('cream', (x, -.04, mid), (w, .12, length), 0)
    p.box('stone', (32.45, -.06, mid), (2.9, .1, length), 0)
    for z0, z1 in ((a, -21), (33, b)):  # ближний тротуар за тем, что выложен плиткой
        p.box('stone', (23.85, -.07, (z0 + z1) / 2), (3.3, .1, z1 - z0), 0)
    for z in np.arange(a + 2, b, 4.):
        p.box('white', (sum(ROAD) / 2, -.046, z), (.12, .01, 1.8), 0)
    for k in range(6):  # зебра
        p.box('white', (25.95 + k * .92, -.045, 10.5), (.5, .01, 2.6), 0)
    for z in np.arange(-68, 88, 13.):
        p.rod('dark', (31.2, 0, z), (31.2, 4.7, z), .06, .045, sides=6)
        p.rod('dark', (31.2, 4.68, z), (30.1, 4.85, z), .035, sides=5)
        p.box('bulb', (29.95, 4.82, z), (.5, .08, .2), 0)
        street_tree(p, 31.2, z + 6.2, 4.8 + (z * 7 % 3) * .5)
    for z in (-26, -34, -43, -55, 37, 46, 56, 70):
        tree(p, 23.2, z, 5.)
    p.save('street')


HOUSES = [  # (x, z, ширина по X, глубина по Z, этажей): углы кратны трём метрам, иначе окно режется пополам
    (36, -57, 12, 36, 5), (36, 33, 12, 36, 5),                                            # продолжение ряда через дорогу
    (51, -48, 12, 30, 9), (51, -12, 12, 36, 9), (54, 30, 12, 30, 9), (51, 66, 12, 30, 12),  # второй ряд
    (72, -27, 15, 15, 16), (75, 9, 15, 15, 14), (72, 48, 15, 15, 16),                      # и третий, уже в дымке
    (15, -90, 36, 12, 9), (15, 90, 36, 12, 9),                                             # концы улицы
    (-39, -36, 12, 36, 9), (-39, 6, 12, 39, 9), (-24, 51, 21, 12, 5), (-24, -57, 21, 12, 5), (-60, -12, 15, 15, 16), (-60, 27, 15, 15, 14),
    (-3, 72, 15, 12, 9), (-3, -78, 15, 12, 9)]                                              # чтобы двор не кончался небом


def houses():
    """Панельки до самого горизонта. Окна — на картинке facade.png, вечером загораются (World/City.cs)."""
    p = Prop(soft=False)
    p.uv = lambda q, n: ((q[2] if abs(n[0]) > .5 else q[0]) / 12, -q[1] / 11.2)
    for x, z, w, d, floors in HOUSES:
        h = floors * 2.8
        c = (x + w / 2, z + d / 2)
        p.box('facade', (c[0], h / 2 - .2, c[1]), (w, h, d), 0)
        p.box('roof', (c[0], h + .1, c[1]), (w + .5, .4, d + .5), 0)
        p.box('roof', (c[0], h + 1.2, c[1] + d * .2), (3, 2, 4), 0)
        for k in (-.3, .1):
            p.rod('roof', (c[0] + 1, h, c[1] + d * k), (c[0] + 1, h + 3.4, c[1] + d * k), .05, sides=4)
    p.save('houses')


def rival_house():
    """Дом, в котором сидит Vilberis. Готовые дома не подошли: у них лавочки ровно там, где вход."""
    p = Prop(soft=False)
    x, z, w, d, h = 34.4, 1.5, 9., 9., 11.2
    p.uv = lambda q, n: ((q[2] - z if abs(n[0]) > .5 else q[0] - x) / 12, -q[1] / 11.2)
    p.box('facade_brick', (x + w / 2, h / 2, z + d / 2), (w, h, d), 0)
    p.box('roof', (x + w / 2, h + .1, z + d / 2), (w + .4, .3, d + .4), 0)
    p.box('stone', (x + w / 2 - 1., -.03, z + d / 2), (w + 2., .12, d + .4), 0)
    p.save('rival_house')


def yard():
    """Двор за воротами приёмки: гаражи, бетонный забор, турник, на котором выбивают ковры и мечты."""
    p = Prop(soft=False)
    doors = ('rust', 'green', 'primer', 'blue', 'rust', 'primer')
    for z0, count in ((13, 6), (-25, 6)):
        for k in range(count):
            z = z0 + k * 3.4
            p.box('primer', (-10.5, 1.15, z + 1.6), (5.4, 2.5, 3.2), .03)
            p.box('roof', (-10.5, 2.46, z + 1.6), (5.7, .12, 3.4), 0)
            p.box(doors[k], (-7.77, 1.02, z + 1.6), (.06, 2.05, 2.6), .01)
            p.box('dark', (-7.735, 1.02, z + 1.6), (.02, 2.05, .03), 0)
    for z in np.arange(-48, 48, 2.6):  # забор ПО-2, узнаётся с закрытыми глазами
        p.box('stone', (-20.5, 1.1, z + 1.3), (.14, 2.4, 2.5), .02)
        for r in range(3):
            for c in range(4):
                p.hull('cream', [[(-20.43, .45 + r * .65 + dy, z + .4 + c * .6 + dz) for dy, dz in ((-.26, 0), (0, .24), (.26, 0), (0, -.24))],
                                 [(-20.34, .45 + r * .65 + dy, z + .4 + c * .6 + dz) for dy, dz in ((-.02, 0), (0, .02), (.02, 0), (0, -.02))]], caps=False)
    for x, z in ((-16.5, 14.5), (-14.6, 14.5)):
        p.rod('steel', (x, -.1, z), (x, 2.3, z), .04, sides=5)
    p.rod('steel', (-16.5, 2.25, 14.5), (-14.6, 2.25, 14.5), .03, sides=5)
    p.quad('red', (-16.3, 2.3, 14.5), (-14.9, 2.3, 14.5), (-14.9, .9, 14.52), (-16.3, .9, 14.52), .015)
    for x, z in ((-5.6, 11.6), (-6.2, -3.4), (-18.8, 12), (-18.6, -4), (-5.2, 36), (-5.4, -32)):
        tree(p, x, z, 5.2)
    p.save('yard')


def mop():
    """Швабра тряпкой вниз. Ноль — низ черенка, наклон как в ведре."""
    p = Prop()
    p.rod('oak', (0, 0, 0), (.25, 1.32, .16), .019, sides=8)
    for k in range(9):
        a = k * 2 * np.pi / 9
        p.rod('cream', (np.cos(a) * .03, .2, np.sin(a) * .03), (np.cos(a) * .09, .04, np.sin(a) * .09), .022, sides=6)
    p.save('mop')


def lamps():
    """Корпуса и решётки всех светильников зала одной моделью (так рисуется быстрее). Места — как у ламп в SceneBuilder.BuildRoom."""
    p = Prop()
    for x in (2.75, 8.25, 13.75, 19.25):
        for z in (4.6, 8.6):
            for s in (-1, 1):
                p.box('white', (x, 0, z + s * .17), (1.46, .07, .03), 0)
                p.box('white', (x + s * .72, 0, z), (.03, .07, .34), 0)
            for k in range(7):
                p.box('steel', (x - .54 + k * .18, -.02, z), (.008, .04, .31), 0)
    p.save('lamps')


def underpass(w=2.2, h=2.9, d=2.8):
    """Подземный переход: отсюда клиенты приходят и сюда пропадают. Вход — −Z, внутри темно, за темнотой их и создают."""
    p = Prop(soft=False)
    for s in (-1, 1):
        p.box('cream', (s * (w / 2 - .06), h / 2, d / 2), (.12, h, d), .02)
        p.box('blue', (s * (w / 2 - .06), .6, -.01), (.14, 1.2, .03), .004)
    p.box('cream', (0, h / 2, d - .06), (w, h, .12), .02)
    p.box('primer', (0, h + .04, d / 2 - .15), (w + .3, .14, d + .5), .03)
    p.box('blue', (0, h - .22, -.02), (w, .46, .1), .015)
    p.box('dark', (0, .01, .5), (w - .2, .02, 1.), 0)
    p.box('void', (0, h / 2, 1.), (w - .2, h, .01), 0)
    for s in (-1, 1):
        p.rod('steel', (s * (w / 2 - .2), .9, .1), (s * (w / 2 - .2), .55, .95), .02, sides=6)
    p.save('underpass')


def rack(length=6., h=2.44, d=.7, sections=2, boards=(.25, .97, 1.7, 2.42)):
    """Складской стеллаж: стойки с перфорацией, балки на болтах, настил из ДСП. Верх второй полки = RoomLayout.ShelfBoardY.
    Секций столько (RoomLayout.RackSections), чтобы восемь ячеек делились на них поровну: иначе стойка пройдёт сквозь коробку."""
    p = Prop()
    step = length / sections
    for i in range(sections + 1):
        x = -length / 2 + i * step + (.03 if i == 0 else -.03 if i == sections else 0)
        for s in (-1, 1):
            z = s * (d / 2 - .04)
            p.box('blue', (x, h / 2, z), (.085, h, .07), .008)
            for k in range(int(h / .2)):
                p.tile('dark', (x, .14 + k * .2, z + s * .036), .024, .05, s)
            p.box('dark', (x, .018, z), (.15, .036, .12), .008)
        ys = np.linspace(.12, h - .12, 5)
        for k, (y0, y1) in enumerate(zip(ys, ys[1:])):  # раскосы рамы
            e = (d / 2 - .06) * (-1) ** k
            p.rod('blue', (x, y0, -e), (x, y1, e), .018, sides=6)
        for y in (.12, h - .12):
            p.box('blue', (x, y, 0), (.045, .045, d - .1), 0)
    for n, y in enumerate(boards):
        for i in range(sections):
            x = -length / 2 + (i + .5) * step
            tired = n == 0 and i == 1  # нижний настил просел ещё при прошлых хозяевах
            p.box('deck', (x, y - .012 - (.012 if tired else 0), 0), (step - .02, .024, d - .1), .004, ('z', .5) if tired else None)
            for s in (-1, 1):
                z = s * (d / 2 - .025)
                p.box('beam', (x, y - .055, z), (step - .09, .11, .05), .008)
                for e in (-1, 1):
                    p.box('beam', (x + e * (step / 2 - .05), y - .05, z + s * .011), (.07, .18, .04), 0)
                    for b in (-.045, .045):
                        p.tile('steel', (x + e * (step / 2 - .05), y - .05 + b, z + s * .0315), .028, .028, s)
    p.save('rack')


def supplies():
    """Упаковка на верхней полке стеллажа: рулоны пупырки, скотч, пустые лотки. На коробку заказа не похоже ничем."""
    p = Prop()
    for k, (x, r) in enumerate(((-.62, .19), (-.2, .15))):
        p.rod('bubble', (x, r, -.3), (x, r, .3), r, sides=14, bevel=.02)
        p.rod('card', (x, r, -.31), (x, r, .31), .04, sides=8)
    for k in range(4):
        p.rod('tape' if k % 2 else 'blue', (.12, .001 + k * .05, .1), (.12, .048 + k * .05, .1), .075, sides=12, bevel=.006)
    for k in range(3):  # лотки один в другом
        p.box('green', (.56, .07 + k * .05, 0), (.5, .12, .36), .02)
    p.box('dark', (.56, .232, 0), (.44, .008, .3), .002)
    p.save('supplies')


def cardboard():
    """Плоский картон пачкой и плёнка на поддоне: «сдадим, когда приедут». Приедут."""
    p = Prop()
    for k in range(9):
        p.box('card', ((k % 3 - 1) * .02, .02 + k * .032, (k % 2) * .025), (1.0, .026, .76), .006, ('y', (k * 7) % 5 - 2))
    p.rod('bubble', (-.25, .31, .1), (-.25, .85, .08), .11, sides=12, bevel=.015)
    p.rod('bubble', (-.25, .83, .08), (-.25, .9, .08), .035, sides=8)
    p.box('dark', (.1, .315, -.38), (.05, .012, .01), .002)
    for x in (-.3, .3):
        p.box('blue', (x, .16, 0), (.03, .33, .82), .004)
    p.save('cardboard')


def scales():
    """Напольные весы: врут на 2 кг в пользу компании. Лицо — −Z."""
    p = Prop()
    p.box('dark', (0, .035, 0), (.58, .07, .48), .015)
    p.box('steel', (0, .075, 0), (.54, .02, .44), .006)
    p.rod('steel', (0, .06, .21), (0, .95, .25), .028, sides=10)
    p.box('blue', (0, 1.0, .23), (.28, .18, .07), .02, ('x', 15))
    p.box('screen', (0, 1.02, .19), (.2, .08, .01), .003, ('x', 15))
    p.save('scales')


ALL = (van, counter, returns, parcel, curtain, cat, door_leaf, door_frame, gate, gate_frame, staff_door, shop_window, vilberis, sofa, ficus, bin_,
       coat_rack, desk, monitor, scanner, coffee_machine, radio, office_chair, radiator, aircon, extinguisher, camera, fuse_box, clock, cooler, windows, street, houses, rival_house, yard, bucket, mop,
       lamps, underpass, rack, supplies, cardboard, scales)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for make in ALL:
        make()
    with open(os.path.join(OUT, 'props.json'), 'w', encoding='utf-8') as f:  # SceneBuilder красит этим обычные материалы URP
        rows = [(k, *v, None, 1)[:5] if len(v) == 2 else (k, *v, 1)[:5] for k, v in COLORS.items()]
        json.dump(dict(materials=[dict(name='Prop_' + k, color=c, smoothness=s, texture=t or '', alpha=a, glow=GLOW.get(k, 0)) for k, c, s, t, a in rows]), f, indent=1)
        f.write('\n')
