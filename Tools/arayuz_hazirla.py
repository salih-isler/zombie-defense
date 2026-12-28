"""Arayüz görselleri: game-icons.net simgelerini beyaz PNG yapar, kâğıt taramasından yırtık kenarlı sayfa ve fırça izi keser.
Kullanım: python Tools/arayuz_hazirla.py <Paper003_1K-JPG_Color.jpg>   (numpy, scipy, pillow, resvg-py ister; simgeleri internetten okur)
Kaynaklar ve lisans: Assets/Art/ARAYUZ_KAYNAKLARI.md"""
import io, os, re, sys, urllib.request
from concurrent.futures import ThreadPoolExecutor
import numpy as np, resvg_py
from PIL import Image, ImageFilter
from scipy.ndimage import gaussian_filter, gaussian_filter1d
OUT = 'Assets/Art/Resources/Arayuz'; os.makedirs(OUT, exist_ok=True); rng = np.random.default_rng(11)
ICONS = {
    'karakterler': 'delapouite/three-friends', 'insa': 'lorc/hammer-nails', 'aksam': 'lorc/night-sky', 'sabah': 'lorc/sunrise', 'kapat': 'sbed/cancel', 'onay': 'delapouite/check-mark', 'geri': 'lorc/return-arrow', 'onar': 'lorc/spanner', 'yukselt': 'delapouite/upgrade',
    'yik': 'lorc/demolish', 'tasi': 'delapouite/move', 'kapi': 'delapouite/door', 'sur': 'delapouite/stone-wall', 'hasar': 'lorc/bullets', 'hiz': 'lorc/stopwatch', 'can': 'delapouite/heart-beats', 'canta': 'delapouite/backpack', 'ayar': 'lorc/cog', 'cikis': 'delapouite/exit-door',
    'kafatasi': 'sbed/death-skull', 'ses': 'delapouite/sound-on', 'sessiz': 'delapouite/sound-off', 'sarsinti': 'lorc/screen-impact', 'parlama': 'lorc/sun', 'titresim': 'delapouite/vibrating-smartphone', 
    'balta': 'lorc/wood-axe', 'kazma': 'lorc/mining', 'tabanca': 'john-colburn/pistol-gun', 'tufek': 'skoll/winchester-rifle', 'sapan': 'delapouite/slingshot', 'ates': 'lorc/campfire', 'defter': 'delapouite/notebook',
    'magaza': 'delapouite/shop', 'kilit': 'lorc/padlock', 'altipatlar': 'skoll/revolver', 'pompali': 'delapouite/sawed-off-shotgun', 'arbalet': 'carl-olsen/crossbow', 'makineli': 'skoll/thompson-m1', 'bombaatar': 'lorc/grenade', 'nisanci': 'delapouite/eye-target', 'agir': 'skoll/machine-gun',
    'kamp': 'delapouite/camping-tent', 'tel': 'lorc/barbed-wire', 'atolye': 'lorc/anvil', 'alet': 'delapouite/toolbox', 'bileme': 'delapouite/sharp-axe', 'cephane': 'sbed/ammo-box', 'depo': 'delapouite/wooden-crate', 'nobet': 'lorc/flying-flag',
}
HALO = ('karakterler', 'insa', 'aksam', 'sabah', 'kamp', 'kafatasi', 'magaza', 'geri', 'onar', 'yukselt')  # haritanın üstünde duranlar: koyu hale ile okunur

def icon(it):
    name, path = it; svg = urllib.request.urlopen(f'https://raw.githubusercontent.com/game-icons/icons/master/{path}.svg', timeout=40).read().decode()
    svg = re.sub(r'<path d="M0 0h512v512H0z"[^>]*/>', '', svg, count=1); svg = svg.replace('<svg ', '<svg fill="#fff" ', 1)
    a = np.asarray(Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=512, height=512)))).convert('RGBA'))[..., 3]
    assert 0.02 < (a > 128).mean() < 0.8, (name, 'zemin silinmedi'); a = Image.fromarray(a)
    def save(alpha, rgb, file): Image.merge('RGBA', (rgb, rgb, rgb, alpha)).resize((128, 128), Image.LANCZOS).save(f'{OUT}/{file}.png')
    save(a, Image.new('L', a.size, 255), 's_' + name)
    if name in HALO:
        s = Image.new('L', (512, 512), 0); s.paste(a.resize((424, 424), Image.LANCZOS), (44, 44)); m = np.asarray(s) / 255.; h = np.clip(gaussian_filter(m, 13) * 1.7, 0, .8); al = m + h * (1 - m); c = np.where(al > 0, m / np.maximum(al, 1e-4), 0)
        rgba = np.stack([c, c, c, al], 2); Image.fromarray((rgba * 255).astype(np.uint8)).resize((160, 160), Image.LANCZOS).save(f'{OUT}/h_{name}.png')
    return name

def ragged(n, rough, fine): return gaussian_filter1d(rng.normal(size=n), 26, mode='wrap') * 26 ** .5 * rough + gaussian_filter1d(rng.normal(size=n), 2.2, mode='wrap') * fine
def paper(src, w, h, file, pad=16, tear=3.0):
    t = np.asarray(Image.open(src).convert('L').resize((1024, 1024))).astype(np.float32) / 255; t = np.tile(np.concatenate([t, t[:, ::-1]], 1), (2, 1)); t = np.concatenate([t, t[::-1]], 0)[:h, :w]
    t = (t - t.mean()) / t.std(); yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.minimum.reduce([yy - pad - ragged(w, tear, 1.6)[None, :], h - pad - yy - ragged(w, tear, 1.6)[None, :], xx - pad - ragged(h, tear, 1.6)[:, None], w - pad - xx - ragged(h, tear, 1.6)[:, None]])
    m = np.clip(d + .5, 0, 1); worn = np.exp(-np.maximum(d, 0) / 26); stain = gaussian_filter(rng.normal(size=(h // 8 + 1, w // 8 + 1)), 9).repeat(8, 0).repeat(8, 1)[:h, :w]; stain /= stain.std()
    col = np.array([.89, .81, .655])[None, None] * (1 + .045 * t + .018 * stain - .20 * worn)[..., None]; col = col * (1 - np.array([0, .03, .10])[None, None] * worn[..., None]); rim = np.clip(1 - d / 2.2, 0, 1) * m; col = col + (np.array([.97, .93, .83]) - col) * (rim * .75)[..., None]
    sh = np.clip(gaussian_filter(np.roll(m, 4, 0), 6) * .55, 0, 1); al = m + sh * (1 - m); rgb = np.clip(col, 0, 1) * (m / np.maximum(al, 1e-4))[..., None]
    Image.fromarray((np.concatenate([rgb, al[..., None]], 2) * 255 + .5).astype(np.uint8)).save(f'{OUT}/{file}.png')
def brush(w, h, file, body, edge=20, spread=9):
    """Kuru fırça izi: yatay kıl çizgileri, uçlarda dağılır."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); hair = gaussian_filter1d(gaussian_filter1d(rng.normal(size=(h, w)), 70, axis=1), 1.1, axis=0); hair /= hair.std()
    mid = h / 2 + gaussian_filter1d(rng.normal(size=w), 90) * 90 ** .5 * 1.6; half = h * body / 2 * (1 + .10 * gaussian_filter1d(rng.normal(size=w), 40) * 40 ** .5); y = np.abs(yy - mid[None]) - half[None] + hair * 1.8
    end = gaussian_filter1d(rng.normal(size=(h, 2)), 1.3, axis=0); end = end / end.std() * spread; left = xx - edge - end[:, :1]; right = w - edge * 1.3 - xx - end[:, 1:] * 1.6; dry = np.clip((xx / w - .62) / .38, 0, 1) * 1.5
    a = np.clip(.5 - y / 1.6, 0, 1) * np.clip(left / 3, 0, 1) * np.clip(right / 3, 0, 1) * np.clip(1.9 - dry - hair * .55, .0, 1); Image.fromarray(np.stack([np.full((h, w), 255.)] * 3 + [a * 255], 2).astype(np.uint8)).save(f'{OUT}/{file}.png')

def pen(w, h, file):
    """Elle çekilmiş ince kalem çizgisi: hafif dalgalı, kalınlığı oynar, uçlarda incelir. Bir de dik çeşidi yazılır."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); wave = gaussian_filter1d(rng.normal(size=w), 110); wave *= h * .13 / np.abs(wave).max(); tip = np.clip(np.minimum(xx[0], w - 1 - xx[0]) / (w * .06), 0, 1) ** .6
    thick = (1.25 + .35 * gaussian_filter1d(rng.normal(size=w), 18) * 18 ** .5) * tip; ink = np.clip(.86 + .5 * gaussian_filter1d(rng.normal(size=w), 7) * 7 ** .5 * .5, .45, 1)
    a = np.clip(thick[None] + .5 - np.abs(yy - (h - 1) / 2 - wave[None]), 0, 1) * ink[None]; m = Image.fromarray(np.stack([np.full((h, w), 255.)] * 3 + [a * 255], 2).astype(np.uint8)); m.save(f'{OUT}/{file}.png'); m.transpose(Image.ROTATE_90).save(f'{OUT}/{file}_dik.png')

if __name__ == '__main__':
    with ThreadPoolExecutor(8) as ex: print(*ex.map(icon, ICONS.items()))
    paper(sys.argv[1], 1240, 760, 'kagit'); paper(sys.argv[1], 760, 90, 'serit', 10, 2.0); paper(sys.argv[1], 1440, 170, 'tezgah', 12, 2.6); brush(512, 150, 'firca', .72); brush(210, 150, 'firca_kisa', .76, 9, 4); brush(512, 40, 'cizgi', .30); pen(1024, 14, 'ayrac')
