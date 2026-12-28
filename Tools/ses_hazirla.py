"""CC0 kaynak seslerden oyunun seslerini hazırlar: keser, tek kanala indirir, seviyeyi eşitler, döngüleri dikişsiz yapar.
Kullanım: python Tools/ses_hazirla.py <paketlerin açıldığı klasör>   (numpy, scipy, soundfile ister)
Kaynaklar ve lisans: Assets/Art/SES_KAYNAKLARI.md"""
import glob, os, sys
import numpy as np, soundfile as sf
from scipy.signal import resample_poly
SRC, OUT, R = sys.argv[1], 'Assets/Art/Resources/Sesler', 44100

def load(name):
    p = [q for q in glob.glob(f'{SRC}/**/{name}', recursive=True)]
    assert len(p) == 1, (name, p); x, r = sf.read(p[0], always_2d=True); m = x.mean(1)
    g = np.gcd(r, R); return resample_poly(m, R // g, r // g) if r != R else m
def cut(m, a=0.0, n=None):
    m = m[int(a * R):] if n is None else m[int(a * R):int((a + n) * R)]
    if n is None:  # baştaki ve sondaki sessizlik
        k = np.where(np.abs(m) > np.abs(m).max() * .01)[0]; m = m[max(0, k[0] - 60):k[-1] + 1]
    m = m.copy(); m -= m.mean(); f = min(44, len(m) // 4); t = min(int(.06 * R), len(m) // 3); m[:f] *= np.linspace(0, 1, f); m[-t:] *= np.linspace(1, 0, t) ** 2; return m
def level(m, db):  # en gürültülü 50 ms'nin seviyesi; tepe -1 dB'yi geçmez
    w = min(len(m), int(.05 * R)); e = np.sqrt(np.convolve(m ** 2, np.ones(w) / w, 'valid').max()); m = m * 10 ** (db / 20) / e; return m * min(1, .89 / np.abs(m).max())
def loop(m, fade):  # sonu başına karıştırılır, dikiş duyulmaz
    n = int(fade * R); t = np.linspace(0, np.pi / 2, n); y = m[:-n].copy(); y[:n] = m[:n] * np.sin(t) + m[-n:] * np.cos(t); return y

SHOTS = {
    'tabanca': [('cz.wav', a, n) for a, n in ((.20, .5), (2.79, .5), (5.51, .5), (4.02, .3))], 'tufek': [('mosin.wav', a, 1.0) for a in (.42, 3.53, 5.96, 8.82, 12.14)],
    'sapan': ['sfx100v2_air_03.ogg'], 'inilti': [f'zombie-{i}.wav' for i in (9, 16, 17, 18, 19, 21)], 'olum': [f'zombie-{i}.wav' for i in (1, 8, 12, 20)],
    'odun': ['sfx100v2_wood_hit_03.ogg', 'bfh1_wood_hit_03.ogg', 'sfx100v2_wood_hit_02.ogg'], 'devrilme': ['chop-tree-fall_0.ogg'], 'kaya': ['stones_04.ogg', 'bfh1_rock_falling_04.ogg', 'bfh1_rock_falling_05.ogg', 'bfh1_rock_hit_01.ogg'],
    'darbe': ['bfh1_wood_hit_01.ogg', 'bfh1_wood_hit_02.ogg', 'sfx100v2_wood_hit_01.ogg'], 'kirilma': ['bfh1_wood_breaking_03.ogg', 'bfh1_wood_falling_01.ogg'], 'yikim': ['bfh1_rock_breaking_01.ogg'],
    'altin': ['item_coins_01.ogg', 'item_coins_03.ogg'], 'dugme': ['click3.wav'], 'seviye': ['bell_01.ogg'], 'gece': ['gong_01.ogg'],
    'pompali': ['shotty.wav'], 'agir': [('sks.wav', a, .3) for a in (.30, 2.24, 5.96, 9.66)], 'patlama': ['explosion.ogg'],
}
LOOPS = {'gece_ortam': ('crickets.mp3', 1.0), 'gunduz_ortam': ('birds-isaiah658.ogg', 2.0), 'ates': ('fire-1_0.ogg', .5)}
os.makedirs(OUT, exist_ok=True)
for name, items in SHOTS.items():  # patlama yavaşlatılır: daha uzun ve kalın
    for i, it in enumerate(items): m = cut(load(it)) if isinstance(it, str) else cut(load(it[0]), it[1], it[2]); m = level(resample_poly(m, 8, 5) if name == 'patlama' else m, -14); sf.write(f'{OUT}/{name}_{i + 1}.wav', m, R, subtype='PCM_16'); print(f'{name}_{i + 1}: {len(m) / R:.2f} sn, tepe {np.abs(m).max():.2f}')
for name, (f, fade) in LOOPS.items():
    m = loop(load(f), fade); m *= 10 ** (-26 / 20) / np.sqrt((m ** 2).mean()); m *= min(1, .89 / np.abs(m).max()); jump = abs(m[0] - m[-1]) / np.abs(np.diff(m)).max(); sf.write(f'{OUT}/{name}.wav', m, R, subtype='PCM_16'); print(f'{name}: {len(m) / R:.1f} sn döngü, dikiş {jump:.2f}')
