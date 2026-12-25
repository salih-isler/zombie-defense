"""Kaynak simgelerini 3B ışın yürütmeyle çizer: python Tools/ikon_uret.py [ad ...]
Çıktı: Assets/Art/Resources/Ikonlar/<ad>.png (256 x 256, saydam). Yalnız numpy ve Pillow ister."""
import os, sys
import numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image

N, SS = 256, 2
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Art', 'Resources', 'Ikonlar')
A = lambda *v: np.array(v, dtype=np.float32)
norm = lambda v: v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-8)
mix = lambda a, b, t: a + (b - a) * t
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def noise(p):
    i = np.floor(p).astype(np.int64); f = (p - i).astype(np.float32); f = f * f * (3 - 2 * f); r = 0
    for k in range(8):
        o = np.array([k & 1, k >> 1 & 1, k >> 2 & 1]); q = i + o
        h = (q[:, 0] * 374761393 + q[:, 1] * 668265263 + q[:, 2] * 2147483647) & 0xffffffff
        h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; h = ((h ^ (h >> 16)) & 0xffff) / 65535.0
        w = np.prod(np.where(o == 1, f, 1 - f), axis=1); r = r + h * w
    return r.astype(np.float32)
def fbm(p, n=4): return sum(noise(p * 2 ** k + 17.3 * k) * 0.5 ** (k + 1) for k in range(n))

def rot(p, yaw=0, pitch=0, roll=0):
    for ang, a, b in ((yaw, 0, 2), (pitch, 1, 2), (roll, 0, 1)):
        if ang: c, s = np.cos(np.radians(ang)), np.sin(np.radians(ang)); q = p.copy(); q[:, a] = c * p[:, a] + s * p[:, b]; q[:, b] = -s * p[:, a] + c * p[:, b]; p = q
    return p
def cyl(p, r, h, e):  # ekseni y
    dx = np.hypot(p[:, 0], p[:, 2]) - r + e; dy = np.abs(p[:, 1]) - h + e
    return np.minimum(np.maximum(dx, dy), 0) + np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) - e

# Her nesne: sdf(p) -> (uzaklık, parça no); renk(p, n, parça) -> (renk, pürüz, metal)
LOGS = [(-0.50, -0.42, 0.03, 3), (0.50, -0.42, -0.06, 40), (0.0, 0.42, 0.05, 75)]
def log_local(p, k): x, y, z, a = LOGS[k]; q = p - A(x, y, z); q = rot(q, roll=a); return q
def odun_sdf(p, fine=True):
    ds = []
    for k in range(3):
        q = log_local(p, k); ang = np.arctan2(q[:, 1], q[:, 0]); r = np.hypot(q[:, 0], q[:, 1])
        ridge = 0
        if fine:
            c = np.stack([np.cos(ang) * 4.2, np.sin(ang) * 4.2, q[:, 2] * 0.9 + k * 9], 1); w = noise(c * 1.1); ridge = 0.085 * np.abs(fbm(c * A(2.2, 2.2, 1.0) + w[:, None] * 1.5, 3) - 0.45) * 2 + 0.02 * noise(c * 5)
        dx = r - 0.485 + ridge; dz = np.abs(q[:, 2]) - 0.98 + (0.012 * fbm(q * A(9, 9, 1), 2) if fine else 0)
        ds.append((np.minimum(np.maximum(dx, dz), 0) + np.hypot(np.maximum(dx, 0), np.maximum(dz, 0))) * 0.7)
    d = np.stack(ds); return d.min(0), d.argmin(0)
def odun_renk(p, n, m):
    col = np.zeros_like(p); rough = np.full(len(p), 0.85, np.float32)
    for k in range(3):
        s = m == k
        if not s.any(): continue
        q = log_local(p[s], k); r = np.hypot(q[:, 0] - 0.04, q[:, 1] + 0.03); ang = np.arctan2(q[:, 1], q[:, 0])
        wob = r + 0.035 * noise(q * A(3.5, 3.5, 0) + k * 5); rings = 0.5 + 0.5 * np.sin(wob * 88); grain = fbm(q * A(24, 24, 2), 3)
        end = mix(A(.80, .56, .31), A(.52, .29, .12), (rings ** 2 * .62)[:, None]) * (0.75 + 0.5 * grain)[:, None]; end = mix(end, A(.42, .23, .10), step(.30, .44, r)[:, None] * .45)
        crack = step(.05, .0, np.abs(np.sin(ang * 1.5 + k * 2 + noise(q * 6) * .5))) * step(.03, .1, r) * step(.4, .25, r); end = end * (1 - .65 * crack[:, None])
        c = np.stack([np.cos(ang) * 4.2, np.sin(ang) * 4.2, q[:, 2] * .9 + k * 9], 1); g = fbm(c * A(2.2, 2.2, 1.4), 4)
        depth = step(.485, .40, np.hypot(q[:, 0], q[:, 1])); bark = mix(A(.40, .26, .16), A(.09, .05, .03), depth[:, None]) * (0.55 + 1.0 * g)[:, None]
        is_end = step(.93, .965, np.abs(q[:, 2]))[:, None] * step(.48, .455, np.hypot(q[:, 0], q[:, 1]))[:, None]; col[s] = mix(bark, end, is_end)
    return col, rough, 0.0

ROCKS = [(A(-.12, -.05, -.12), .86, 1), (A(.72, -.52, .62), .43, 7), (A(-.78, -.60, .70), .34, 4)]
def tas_sdf(p, fine=True):
    ds = []
    for c, s, seed in ROCKS:
        q = (p - c) / s; g = np.random.default_rng(seed); d = np.linalg.norm(q * A(.92, 1.15, 1.0), axis=1) - 1.0
        for v in norm(g.normal(size=(16, 3))).astype(np.float32): d = np.maximum(d, q @ v - g.uniform(.66, .86))
        if fine: d = d + .11 * (fbm(q * 2.3 + seed, 4) - .47) + .02 * (noise(q * 17) - .5)
        ds.append(np.maximum(d * s * .7, -9))
    d = np.stack(ds); return np.maximum(d.min(0), -(p[:, 1] + .92)), d.argmin(0)
def tas_renk(p, n, m):
    g = fbm(p * 3 + 4, 4); sp = noise(p * 34); sp2 = noise(p * 21 + 50)
    col = mix(A(.29, .30, .32), A(.56, .55, .53), g[:, None] * 1.1); col = mix(col, A(.16, .16, .18), step(.70, .82, sp)[:, None] * .7); col = mix(col, A(.82, .80, .76), step(.74, .86, sp2)[:, None] * .6)
    return col * mix(.82, 1.12, step(-.2, .9, n[:, 1]))[:, None], np.full(len(p), .8, np.float32), 0.0

BARS = [(A(-.47, -.52, .0), 0), (A(.47, -.52, .0), 0), (A(0, .10, .02), 9)]
def demir_sdf(p, fine=True):
    ds = []
    for c, yaw in BARS:
        q = rot(p - c, yaw=yaw); t = .10 * (q[:, 1] / .3); e = .05
        b = np.stack([np.abs(q[:, 0]) - (.37 - t), np.abs(q[:, 1]) - .27, np.abs(q[:, 2]) - (.98 - t)], 1) + e
        d = np.linalg.norm(np.maximum(b, 0), axis=1) + np.minimum(b.max(1), 0) - e
        w = np.stack([np.abs(q[:, 0]) - .19, np.abs(q[:, 1] - .30) - .055, np.abs(q[:, 2]) - .72], 1) + .03; w = np.linalg.norm(np.maximum(w, 0), axis=1) + np.minimum(w.max(1), 0) - .03; d = np.maximum(d, -w)  # üstteki döküm yuvası
        if fine: d = d + .010 * (fbm(q * 7 + c * 9, 3) - .45) + .004 * (noise(q * 40) - .5)
        ds.append(d * .85)
    d = np.stack(ds); return d.min(0), d.argmin(0)
def demir_renk(p, n, m):
    g = fbm(p * 5 + m[:, None] * 7, 4); f = noise(p * 45); rust = step(.56, .74, fbm(p * 3.1 + 21 + m[:, None] * 3, 4))
    col = mix(A(.36, .39, .44), A(.62, .65, .70), g[:, None]) * (.88 + .24 * f)[:, None]; col = mix(col, A(.42, .20, .10), rust[:, None] * .55)
    return col, .34 + .22 * g + .3 * rust, 1.0

COINS = [(-.42, -.80 + .19 * k, -.30, .05 * np.sin(k * 2.3), .05 * np.cos(k * 1.7), 0, 0) for k in range(7)] + [(.50, -.80 + .19 * k, -.10, .05 * np.cos(k * 2.9), .04 * np.sin(k * 1.3), 0, 0) for k in range(4)] + [(-.10, -.79, .72, 0, 0, 0, 0), (.62, -.52, .78, 0, 0, 58, -14)]
def coin_local(p, c): return rot(p - A(c[0] + c[3], c[1], c[2] + c[4]), pitch=c[5], roll=c[6])
def altin_sdf(p, fine=True):
    ds = []
    for c in COINS:
        q = coin_local(p, c); r = np.hypot(q[:, 0], q[:, 2]); d = cyl(q, .50, .088, .025)
        if fine:
            ang = np.arctan2(q[:, 2], q[:, 0]); d = d + .007 * np.sin(ang * 64) * step(.46, .49, r)
            face = step(.05, .08, np.abs(q[:, 1])); star = r * (1 + .30 * np.cos(ang * 5)); d = d + face * (.026 * step(.43, .40, r) - .022 * step(.27, .24, star))
        ds.append(d * .8)
    d = np.stack(ds); return d.min(0), d.argmin(0)
def altin_renk(p, n, m): g = fbm(p * 6 + m[:, None], 3); return mix(A(1.0, .52, .07), A(1.0, .66, .15), g[:, None]), .17 + .16 * g, 1.0

def yiyecek_sdf(p, fine=True):
    q = p - A(0, -.08, 0); r = np.hypot(q[:, 0], q[:, 2]); ang = np.arctan2(q[:, 2], q[:, 0]); y = q[:, 1] * .86
    # Elma: alta doğru daralan halka gövde, üstte derin çukur
    k = 1 + .13 * y + .022 * np.cos(ang * 5) * step(.1, -.8, y); a = np.hypot(np.abs(r / k - .40), y * .93) - .54; body = np.where(r / k < .40, np.maximum(a, np.abs(y) * .93 - .54 + .55 * np.maximum(.40 - r / k, 0) ** 1.5 * 1.6), a) * .72
    s = q - A(0, .56, 0); bend = s[:, 0] - .22 * np.clip(s[:, 1], 0, 1) ** 2; h = np.clip(s[:, 1], -.15, .52); stem = np.sqrt(bend ** 2 + s[:, 2] ** 2 + (s[:, 1] - h) ** 2) - (.035 + .03 * np.clip(h, 0, 1))
    l = rot(q - A(.42, .86, .06), roll=-20, yaw=-12); w = .19 * np.sqrt(np.clip(1 - (l[:, 0] / .42) ** 2, 0, 1)); l_y = l[:, 1] + .30 * l[:, 0] ** 2 - .35 * np.abs(l[:, 2]) ** 1.5
    leaf = np.maximum(np.maximum(np.abs(l_y) - .014, np.abs(l[:, 2]) - w), np.abs(l[:, 0]) - .42) * .55
    d = np.stack([body, stem * .8, leaf]); return d.min(0), d.argmin(0)
def yiyecek_renk(p, n, m):
    q = p - A(0, -.08, 0); ang = np.arctan2(q[:, 2], q[:, 0]); st = fbm(np.stack([np.cos(ang) * 9, q[:, 1] * 1.2, np.sin(ang) * 9], 1), 4); r = np.hypot(q[:, 0], q[:, 2])
    red = mix(A(.42, .015, .02), A(.80, .08, .04), st[:, None] * 1.1); yel = step(.36, .10, r) * step(.0, .3, q[:, 1]) + .35 * step(.52, .75, st) * step(-.5, .5, q[:, 1]); red = mix(red, A(.82, .60, .16), np.clip(yel, 0, 1)[:, None] * .8)
    red = mix(red, A(.92, .72, .42), step(.86, .95, noise(q * 30))[:, None] * .22)
    l = rot(q - A(.42, .86, .06), roll=-20, yaw=-12); vein = step(.022, .004, np.abs(l[:, 2])) + .5 * step(.86, 1, np.sin((l[:, 0] - np.abs(l[:, 2]) * .8) * 48)); leaf = mix(A(.10, .34, .05), A(.32, .56, .16), np.clip(vein, 0, 1)[:, None]) * (.8 + .4 * noise(q * 18))[:, None]
    return np.where((m == 0)[:, None], red, np.where((m == 1)[:, None], A(.20, .11, .05), leaf)), np.where(m == 0, .22, np.where(m == 1, .8, .45)).astype(np.float32), 0.0

#        ad: (sdf, renk, kamera yönü (yaw, pitch), hedef, yarı genişlik)
ITEMS = {'odun': (odun_sdf, odun_renk, 32, 20, A(.0, .0, 0), 1.46), 'tas': (tas_sdf, tas_renk, 12, 27, A(-.02, -.12, .1), 1.32), 'demir': (demir_sdf, demir_renk, 34, 32, A(0, -.20, 0), 1.42),
         'altin': (altin_sdf, altin_renk, 8, 30, A(.06, -.28, .1), 1.24), 'yiyecek': (yiyecek_sdf, yiyecek_renk, 0, 20, A(.02, .15, 0), 1.17)}
EXPOSE = {'tas': .40, 'demir': .42, 'altin': .52}
KEY = norm(A(-.55, .95, .55)); RIM = norm(A(.8, .35, -.6))

def env(d, rough):
    """Stüdyo ortamı: gök, zemin ve iki yumuşak ışık kutusu; metal bunları yansıtır."""
    w = .08 + rough * .8; up = step(-.35 - w, .35 + w, d[:, 1]); c = mix(A(.07, .06, .055), A(.60, .68, .80), up[:, None])
    k = d @ KEY; c = c + (step(.80 - w * .6, .92 + w * .1, k) * (3.6 / (1 + rough * 3)))[:, None] * A(1, .96, .88); r = d @ RIM; return c + (step(.72 - w * .6, .9, r) * 1.5 / (1 + rough * 2))[:, None] * A(.75, .87, 1)

def march(sdf, o, d, far, steps, eps):
    t = np.zeros(len(o), np.float32); hit = np.zeros(len(o), bool); live = np.arange(len(o))
    for _ in range(steps):
        dist, _m = sdf(o[live] + d[live] * t[live, None]); t[live] += dist; h = dist < eps; hit[live[h]] = True; live = live[~h & (t[live] < far)]
        if len(live) == 0: break
    return t, hit

def render(name):
    sdf, color, yaw, pitch, target, half = ITEMS[name]; W = N * SS; y, p = np.radians(yaw), np.radians(pitch)
    fwd = -A(np.sin(y) * np.cos(p), np.sin(p), np.cos(y) * np.cos(p)); right = norm(np.cross(fwd, A(0, 1, 0))); up = np.cross(right, fwd)
    g = (np.arange(W) + .5) / W * 2 - 1; X, Y = np.meshgrid(g, -g); eye = target - fwd * 7
    d = norm(((target + half * (X.ravel()[:, None] * right + Y.ravel()[:, None] * up)) - eye).astype(np.float32)); o = np.broadcast_to(eye.astype(np.float32), d.shape)
    o = o + d * 4.6; t, hit = march(sdf, o, d, 5.5, 130, .0015); img = np.zeros((W * W, 4), np.float32); P = o[hit] + d[hit] * t[hit, None]; V = -d[hit]
    e = .0035; n = norm(np.stack([sdf(P + A(*(e if i == k else 0 for i in range(3))))[0] - sdf(P - A(*(e if i == k else 0 for i in range(3))))[0] for k in range(3)], 1)); mat = sdf(P)[1]
    col, rough, metal = color(P, n, mat); rough = np.clip(np.broadcast_to(rough, len(P)), .06, 1)[:, None]
    ao = np.ones(len(P), np.float32)
    for k in range(1, 6): h = .055 * k * k ** .4; ao -= (h - sdf(P + n * h, False)[0]) * .55 / k ** 1.1
    ao = np.clip(ao, .12, 1)[:, None]
    sh = np.ones(len(P), np.float32); st = np.full(len(P), .03, np.float32); q = P + n * .02  # yumuşak gölge
    for _ in range(36): h = sdf(q + KEY * st[:, None], False)[0]; sh = np.minimum(sh, np.clip(.5 + 9 * h / st, 0, 1)); st += np.clip(h, .02, .2)
    sh = sh[:, None]; ndl = np.clip(n @ KEY, 0, 1)[:, None]; ndv = np.clip((n * V).sum(1), .02, 1)[:, None]; H = norm(V + KEY); ndh = np.clip((n * H).sum(1), 0, 1)[:, None]; a2 = rough ** 4
    F0 = mix(np.full(3, .04, np.float32), col, metal); F = F0 + (np.maximum(1 - rough, F0) - F0) * (1 - ndv) ** 5; spec = a2 / (np.pi * (ndh ** 2 * (a2 - 1) + 1) ** 2) * .25 / np.maximum(ndv, .3)
    amb = mix(A(.20, .17, .15), A(.52, .58, .68), n[:, 1:2] * .5 + .5); R = norm(2 * (n * V).sum(1)[:, None] * n - V)
    out = (1 - metal) * col * (amb * ao + ndl * sh * A(2.5, 2.35, 2.1) + np.clip(n @ RIM, 0, 1)[:, None] * ao * A(.35, .42, .5)) + F * env(R, rough[:, 0]) * mix(ao, 1, .15) * (.45 + .55 * sh) + F * np.minimum(spec, 6) * ndl * sh * 2.2
    x = out * EXPOSE.get(name, .5); x = x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14); img[hit, :3] = np.clip(x, 0, 1); img[hit, 3] = 1  # film tonu
    img = img.reshape(W, W, 4); img = img.reshape(N, SS, N, SS, 4).mean((1, 3)); a = img[..., 3:]; rgb = np.where(a > 0, img[..., :3] / np.maximum(a, 1e-4), 0)
    rgb8 = np.where(rgb <= .0031308, rgb * 12.92, 1.055 * np.maximum(rgb, 1e-6) ** (1 / 2.4) - .055)
    known = a[..., 0] > 0  # saydam piksellere kenar rengi yayılır; küçültmede koyu halka çıkmaz
    for _ in range(24):
        s = np.zeros_like(rgb8); c = np.zeros(known.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): k = np.roll(known, (dy, dx), (0, 1)); s += np.roll(rgb8, (dy, dx), (0, 1)) * k[..., None]; c += k
        new = ~known & (c > 0); rgb8[new] = s[new] / c[new][:, None]; known |= new
    os.makedirs(OUT, exist_ok=True); Image.fromarray((np.clip(np.concatenate([rgb8, a], 2), 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, name + '.png')); return name

if __name__ == '__main__':
    with ProcessPoolExecutor(5) as ex:
        for n in ex.map(render, sys.argv[1:] or ITEMS): print(n, 'hazır')
