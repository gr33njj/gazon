#!/usr/bin/env python3
"""Лепит крупные вещи ПВЗ в одном стиле с людьми: гранёные, со скошенными рёбрами. Чужих моделей внутри нет.

    python3 Tools/art/make_props.py

Результат: Assets/Art/Props/*.glb в метрах, материалы внутри. Координаты — как в Unity (X вправо, Y вверх, Z вперёд).
Размеры стойки и стола повторяют RoomLayout.cs: поменял там — поменяй здесь.
"""
import json, os, struct
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Art', 'Props')

COLORS = {  # имя материала: (цвет, гладкость)
    'white': ('#eef1f6', .35), 'blue': ('#0b58ea', .4), 'deep': ('#0a45bd', .4), 'glass': ('#25344a', .9), 'dark': ('#2a2c34', .2),
    'metal': ('#9aa3b0', .6), 'light': ('#ffe9a8', .8), 'red': ('#d8402f', .4), 'rust': ('#9a5531', .05), 'primer': ('#8d9aa8', .1),
    'orange': ('#f79a1e', .3), 'amber': ('#d97c12', .3), 'card': ('#ee6a1f', .1), 'tape': ('#f2c879', .4), 'wood': ('#a8703f', .2),
    'pink': ('#ff3b8d', .15), 'rose': ('#e02a78', .15), 'green': ('#3a9a5b', .2), 'paper': ('#f4efe2', .1),
    'fur': ('#34343d', .15), 'belly': ('#e9e4da', .1), 'eye': ('#e8c23a', .7), 'nose': ('#d98a8a', .2),
}


class Prop:
    def __init__(self):
        self.parts = {}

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

        def ring(y, k):
            x, z = s[0] - k, s[2] - k
            return [(-x + b, y, -z), (x - b, y, -z), (x, y, -z + b), (x, y, z - b), (x - b, y, z), (-x + b, y, z), (-x, y, z - b), (-x, y, -z + b)]
        rings = [np.array(r, float) for r in (ring(-s[1], b), ring(-s[1] + b, 0), ring(s[1] - b, 0), ring(s[1], b))]
        if spin:
            m = turn(*spin)
            rings = [r @ m.T for r in rings]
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

    def save(self, name):
        blob, views, accs, prims, mats = bytearray(), [], [], [], []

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
            p = np.vstack(chunks) * [-1, 1, 1]  # glTF зеркален Unity по X; обход граней при этом переворачивается сам:
            n = np.cross(p[1::3] - p[0::3], p[2::3] - p[0::3])  # наружу считали в правой системе
            p = p.reshape(-1, 3, 3)[:, [0, 2, 1]].reshape(-1, 3)
            n = -np.repeat(n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9), 3, 0)
            key, first, inv = np.unique(np.hstack([p.round(5), n.round(3)]), axis=0, return_index=True, return_inverse=True)
            total += len(p) // 3
            h, smooth = COLORS[color]
            rgb = [(int(h[i:i + 2], 16) / 255) for i in (1, 3, 5)]
            linear = [c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in rgb]
            mats.append(dict(name='Prop_' + color, pbrMetallicRoughness=dict(baseColorFactor=linear + [1], metallicFactor=0, roughnessFactor=1 - smooth)))
            prims.append(dict(attributes=dict(POSITION=put(p[first].astype('<f4'), 5126, 'VEC3', True), NORMAL=put(n[first].astype('<f4'), 5126, 'VEC3')),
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
                p.box('metal', (-w / 2 - .03 - (.05 if skew else 0), .28 + k * .28, z), (.03, .025, .2), .008)
    p.box('white', (0, 1.075, 0), (w + .2, .07, d + .2), .025)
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
    p.box('white', (0, .865, 0), (w, .07, d), .025)
    f = -d / 2 + .05
    for k in range(3):
        p.box('amber', (-w / 2 + .27, .22 + k * .235, f - .008), (.42, .205, .03), .012)
        p.box('metal', (-w / 2 + .27, .26 + k * .235, f - .035), (.16, .022, .03), .007)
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
    """Коробка заказа 0,4×0,3×0,4: клапаны, скотч и помятый угол."""
    p = Prop()
    p.box('card', (0, 0, 0), (.4, .3, .4), .012)
    p.box('tape', (0, .0, 0), (.075, .304, .404), .004)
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


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    van()
    counter()
    returns()
    parcel()
    curtain()
    cat()
    with open(os.path.join(OUT, 'props.json'), 'w', encoding='utf-8') as f:  # SceneBuilder красит этим обычные материалы URP
        json.dump(dict(materials=[dict(name='Prop_' + k, color=c, smoothness=s) for k, (c, s) in COLORS.items()]), f, indent=1)
        f.write('\n')
