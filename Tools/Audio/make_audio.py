"""
Bloom Beyond audio generator: every sound effect, the two theme songs and the intro score, synthesized from scratch
(no samples, no downloads), so everything is original and free to ship.

Run with any Python 3 that has numpy (Blender's bundled one works) and ffmpeg on hand:

    "C:/Program Files/Blender Foundation/Blender 5.3/5.3/python/bin/python.exe" -I Tools/Audio/make_audio.py <ffmpeg.exe>

Writes Ogg Vorbis files to Assets/_BloomBeyond/Resources/Audio/
    SFX/<name>_<n>.ogg        several variations of each sound (Sfx.cs picks one at random)
    Music/menu_theme.ogg      "Bloom Beyond" - the title screen theme (D major, 96 BPM, seamless loop)
    Music/rocket_theme.ogg    "Starlane" - flying the ship on the galaxy map (E minor, 124 BPM, seamless loop)
    Cutscenes/intro.ogg       the score for cutscene #1 (18 s, timed to intro.mp4)
    Ambience/amb_<world>.ogg  seamless background loops per world (marsh, cinder, ring, core)
Change a recipe below and run it again; Unity re-imports the files by itself.
"""
import os
import subprocess
import sys
import tempfile
import wave
import zlib

import numpy as np

SR = 44100
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "_BloomBeyond", "Resources", "Audio")
FFMPEG = sys.argv[1] if len(sys.argv) > 1 else "ffmpeg"
TMP = tempfile.mkdtemp(prefix="bb_audio_")
rng = np.random.default_rng(2026)

# ============================================================================ building blocks


def N(d):
    return max(1, int(round(d * SR)))


def T(d):
    return np.arange(N(d)) / SR


def noise(d, r=None):
    return (r or rng).standard_normal(N(d))


def mtof(m):
    return 440.0 * 2.0 ** ((m - 69) / 12.0)


def env_exp(d, tau, attack=0.002):
    t = T(d)
    return np.minimum(1.0, t / max(attack, 1e-5)) * np.exp(-t / tau)


def env_bell(d, peak=0.4):
    """Rises to its peak at 'peak' (fraction of d), then falls: a whoosh's swell."""
    t = T(d) / d
    a = np.where(t < peak, t / peak, (1 - t) / (1 - peak))
    return np.clip(a, 0, 1) ** 1.6


def adsr(d, a=0.01, dec=0.1, s=0.7, r=0.1):
    n = N(d)
    t = np.arange(n) / SR
    e = np.where(t < a, t / max(a, 1e-5), s + (1 - s) * np.exp(-(t - a) / max(dec, 1e-5)))
    rel = N(min(r, d * 0.9))
    e[n - rel:] *= np.linspace(1, 0, rel) ** 1.5
    return e


def glide(f0, f1, d, k=6.0):
    """Exponential approach from f0 to f1 (pitch drops of thumps and zaps)."""
    t = T(d) / d
    return f1 + (f0 - f1) * np.exp(-k * t)


def ramp(f0, f1, d, curve=1.0):
    t = (T(d) / d) ** curve
    return f0 * (f1 / f0) ** t


def blep(t, dt):
    y = np.zeros_like(t)
    m = t < dt
    x = t[m] / dt[m]
    y[m] = x + x - x * x - 1
    m = t > 1 - dt
    x = (t[m] - 1) / dt[m]
    y[m] = x * x + x + x + 1
    return y


def osc(freq, d, shape="sine", phase=0.0):
    n = N(d)
    f = np.broadcast_to(np.asarray(freq, dtype=float), (n,)) if np.ndim(freq) == 0 else np.asarray(freq, float)[:n]
    if len(f) < n:
        f = np.concatenate([f, np.full(n - len(f), f[-1])])
    ph = (np.cumsum(f) / SR + phase) % 1.0
    dt = np.clip(f / SR, 1e-6, 0.5)
    if shape == "sine":
        return np.sin(2 * np.pi * ph)
    if shape == "saw":
        return 2 * ph - 1 - blep(ph, dt)
    if shape == "square":
        return np.where(ph < 0.5, 1.0, -1.0) + blep(ph, dt) - blep((ph + 0.5) % 1.0, dt)
    if shape == "tri":
        return 2 * np.abs(2 * ph - 1) - 1
    raise ValueError(shape)


def fft_filter(x, lo=None, hi=None, order=2):
    """Zero-phase (circular) high/low-pass: filter raw sources, then shape them, so nothing rings ahead of a hit."""
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    g = np.ones_like(f)
    if hi:
        g /= np.sqrt(1 + (f / hi) ** (2 * order))
    if lo:
        g /= np.sqrt(1 + (lo / np.maximum(f, 1e-3)) ** (2 * order))
    return np.fft.irfft(X * g, len(x))


def svf(x, fc, q=0.7, mode="bp"):
    """A state-variable filter whose cutoff can move every sample (sweeps)."""
    n = len(x)
    fc = np.clip(np.broadcast_to(np.asarray(fc, float), (n,)) if np.ndim(fc) == 0 else np.asarray(fc, float)[:n], 20, SR * 0.45)
    g = np.tan(np.pi * fc / SR)
    k = 1.0 / q
    a1 = 1 / (1 + g * (g + k))
    a2 = g * a1
    a3 = g * a2
    ic1 = ic2 = 0.0
    y = np.empty(n)
    xs = x.tolist()
    A1, A2, A3 = a1.tolist(), a2.tolist(), a3.tolist()
    for i in range(n):
        v3 = xs[i] - ic2
        v1 = A1[i] * ic1 + A2[i] * v3
        v2 = ic2 + A2[i] * ic1 + A3[i] * v3
        ic1 = 2 * v1 - ic1
        ic2 = 2 * v2 - ic2
        y[i] = v1 if mode == "bp" else v2 if mode == "lp" else xs[i] - k * v1 - v2
    return y


def sat(x, drive=2.0):
    return np.tanh(x * drive) / np.tanh(drive)


def place(dst, src, at):
    """Adds src into dst starting at sample 'at' (grows nothing; clips at the end)."""
    at = int(at)
    if at >= len(dst):
        return dst
    m = min(len(src), len(dst) - at)
    dst[at:at + m] += src[:m]
    return dst


def mix(*parts):
    n = max(len(p) + int(at) for p, at in parts)
    out = np.zeros(n)
    for p, at in parts:
        place(out, p, at)
    return out


def ir(decay, lp=6000, pre=0.012, r=None):
    r = r or rng
    n = N(decay * 1.3)
    t = np.arange(n) / SR
    h = r.standard_normal(n) * np.exp(-6.9 * t / decay)
    h = fft_filter(h, hi=lp)
    h[:N(pre)] = 0
    return h / np.sqrt(np.sum(h ** 2))


def reverb(x, decay=0.8, wet=0.15, lp=6000):
    h = ir(decay, lp)
    n = len(x) + len(h)
    y = np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(h, n), n)
    out = np.zeros(n)
    out[:len(x)] = x
    return out + wet * y


def bell(f, d, partials=((1, 1.0, 1.0), (2.76, 0.5, 0.55), (5.4, 0.3, 0.3), (8.93, 0.15, 0.18)), tau=0.8):
    t = T(d)
    out = np.zeros(len(t))
    for ratio, amp, life in partials:
        out += amp * np.sin(2 * np.pi * f * ratio * t) * np.exp(-t / (tau * life))
    return out * np.minimum(1, t / 0.002)


def fade_tail(x, d=0.02):
    n = min(len(x), N(d))
    x[-n:] *= np.linspace(1, 0, n)
    return x


def finish(x, peak=0.8):
    x = np.asarray(x, float)
    # Trim trailing silence.
    a = np.abs(x)
    th = a.max() * 0.002 + 1e-9
    last = np.nonzero(a > th)[0]
    if len(last):
        x = x[: min(len(x), last[-1] + N(0.03))]
    x = fade_tail(x, 0.015)
    return x * (peak / (np.abs(x).max() + 1e-9))


# ============================================================================ files


def write_wav(path, data, stereo=False):
    data = np.clip(data, -1, 1)
    pcm = (data * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(2 if stereo else 1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def save(folder, name, data, stereo=False, quality=5):
    os.makedirs(os.path.join(OUT, folder), exist_ok=True)
    wav = os.path.join(TMP, name + ".wav")
    if stereo:
        inter = np.empty(len(data[0]) * 2)
        inter[0::2], inter[1::2] = data[0], data[1]
        write_wav(wav, inter, True)
    else:
        write_wav(wav, data)
    ogg = os.path.join(OUT, folder, name + ".ogg")
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", str(quality), ogg], check=True)
    os.remove(wav)


# ============================================================================ sound effects
# Each recipe takes a random generator (r) and a jitter factor (p, around 1.0) so its variations differ a little.


def s_hit(r, p):
    body = osc(glide(170 * p, 52 * p, 0.18, 7), 0.18) * env_exp(0.18, 0.05)
    crack = fft_filter(noise(0.05, r), lo=2500) * env_exp(0.05, 0.007)
    smack = svf(noise(0.1, r), 950 * p, 1.3) * env_exp(0.1, 0.022)
    x = mix((body, 0), (0.45 * crack, 0), (0.9 * smack, 0))
    return reverb(sat(x, 2.6), 0.35, 0.07)


def s_bosshit(r, p):
    body = osc(glide(130 * p, 38 * p, 0.35, 6), 0.35) * env_exp(0.35, 0.1)
    crack = fft_filter(noise(0.06, r), lo=2000) * env_exp(0.06, 0.01)
    smack = svf(noise(0.15, r), 620 * p, 1.0) * env_exp(0.15, 0.04)
    ring = bell(410 * p, 0.6, ((1, 1, 1), (2.41, 0.6, 0.6), (3.9, 0.4, 0.35)), 0.25) * 0.18
    x = mix((1.2 * body, 0), (0.5 * crack, 0), (1.0 * smack, 0), (ring, 0))
    return reverb(sat(x, 3.0), 0.6, 0.12)


def s_hurt(r, p):
    hitx = osc(glide(210 * p, 70, 0.22, 6), 0.22) * env_exp(0.22, 0.06)
    zap = fft_filter(osc(glide(950 * p, 190, 0.3, 4), 0.3, "saw"), hi=3200) * env_exp(0.3, 0.09) * 0.35
    fizz = svf(noise(0.25, r), 3200, 1.5) * env_exp(0.25, 0.06) * (r.random(N(0.25)) > 0.55) * 0.8
    return reverb(sat(mix((hitx, 0), (zap, 0), (fizz, 0)), 2.2), 0.4, 0.08)


def whoosh(r, d, f0, fpk, f1, q=1.4, peak=0.42):
    t = T(d) / d
    fc = np.where(t < peak, f0 * (fpk / f0) ** (t / peak), fpk * (f1 / fpk) ** ((t - peak) / (1 - peak)))
    return svf(noise(d, r), fc, q) * env_bell(d, peak)


def s_swing(r, p):
    return whoosh(r, 0.19 * p, 550 * p, 2800 * p, 900, 1.6)


def s_whoosh(r, p):
    w = whoosh(r, 0.36 * p, 260 * p, 1500 * p, 380, 1.1, 0.5)
    low = fft_filter(noise(0.36 * p, r), hi=420) * env_bell(0.36 * p, 0.5) * 0.7
    return w + low


def s_jump(r, p):
    w = whoosh(r, 0.15, 700 * p, 2600 * p, 1800, 1.4, 0.35)
    puff = fft_filter(noise(0.12, r), hi=900) * env_exp(0.12, 0.03) * 0.6
    blip = osc(ramp(260 * p, 430 * p, 0.09), 0.09) * env_exp(0.09, 0.03) * 0.25
    return mix((w, 0), (puff, 0), (blip, 0))


def s_land(r, p):
    th = osc(glide(115 * p, 44, 0.17, 6), 0.17) * env_exp(0.17, 0.05)
    dirt = fft_filter(noise(0.14, r), hi=950 * p) * env_exp(0.14, 0.03) * 0.8
    grit = fft_filter(noise(0.05, r), lo=3000) * env_exp(0.05, 0.01) * 0.25
    return sat(mix((th, 0), (dirt, 0), (grit, 0)), 1.8)


def s_footstep(r, p):
    th = osc(glide(95 * p, 50, 0.07, 5), 0.07) * env_exp(0.07, 0.018) * 0.7
    scuff = fft_filter(noise(0.07, r), lo=300, hi=2200 * p) * env_exp(0.07, 0.012 * p)
    tick = fft_filter(noise(0.012, r), lo=4000) * env_exp(0.012, 0.003) * 0.3
    return mix((th, 0), (scuff, N(0.004 * r.random())), (tick, 0))


def s_dash(r, p):
    d = 0.3
    jet = svf(noise(d, r), ramp(3200 * p, 550, d, 0.7), 0.9) * env_exp(d, 0.1, 0.006)
    zap = fft_filter(osc(glide(1500 * p, 240, d, 5), d, "saw"), hi=3500) * env_exp(d, 0.07) * 0.3
    air = whoosh(r, d, 400, 1600, 600, 1.0, 0.3) * 0.6
    return reverb(mix((jet, 0), (zap, 0), (air, 0)), 0.35, 0.08)


def s_kiblast(r, p):
    d = 0.42
    f = glide(1700 * p, 300 * p, d, 7)
    core = osc(f, d) + 0.5 * osc(f * 1.5, d, "tri")
    fm = osc(f + 220 * osc(55, d), d, "sine") * 0.6
    sizzle = fft_filter(noise(d, r), lo=4500) * env_exp(d, 0.08) * 0.5
    body = (core + fm) * env_exp(d, 0.11, 0.003)
    thump = osc(glide(140, 60, 0.12), 0.12) * env_exp(0.12, 0.03) * 0.6
    return reverb(sat(mix((body, 0), (sizzle, 0), (thump, 0)), 1.8), 0.5, 0.15)


def s_beam(r, p):
    d = 1.35
    t = T(d)
    sweep = np.clip(t / 0.18, 0, 1)
    out = np.zeros(len(t))
    for f in (110, 165, 220, 330):
        for det in (-0.004, 0.004):
            out += osc(f * p * (1 + det) * (1 + 0.04 * sweep), d, "saw")
    out = svf(out * 0.15, 700 + 3200 * sweep, 0.8, "lp")
    trem = 1 + 0.25 * np.sin(2 * np.pi * 19 * t)
    roar = svf(noise(d, r), 1300, 0.5) * 0.7
    whine = osc(ramp(880 * p, 1400 * p, d), d) * 0.15
    e = adsr(d, 0.03, 0.2, 0.8, 0.45)
    return reverb(sat((out * trem + roar + whine) * e, 1.8), 0.9, 0.15)


def s_spit(r, p):
    blob = fft_filter(noise(0.12, r), hi=1300) * env_exp(0.12, 0.03)
    gulp = osc(glide(440 * p, 170, 0.14, 4), 0.14) * env_exp(0.14, 0.04) * 0.8
    bub = osc(ramp(500 * p, 900 * p, 0.04), 0.04) * env_exp(0.04, 0.012) * 0.4
    return mix((blob, 0), (gulp, 0), (bub, N(0.06)))


def s_reflect(r, p):
    ping = bell(1420 * p, 0.6, ((1, 1, 1), (2.32, 0.6, 0.6), (4.25, 0.35, 0.35), (6.63, 0.2, 0.2)), 0.22)
    click = fft_filter(noise(0.01, r), lo=3000) * env_exp(0.01, 0.002)
    return reverb(mix((ping, 0), (click * 0.5, 0)), 0.5, 0.12)


def s_stun(r, p):
    out = np.zeros(N(0.7))
    for i in range(4):
        f0, f1 = (1800, 2700) if i % 2 == 0 else (2200, 3000)
        c = osc(ramp(f0 * p, f1 * p, 0.08), 0.08) * env_bell(0.08, 0.3)
        place(out, c, N(0.12 * i + 0.01 * r.random()))
    return reverb(out, 0.4, 0.1)


def s_coin(r, p):
    a = bell(988 * p, 0.08, ((1, 1, 1), (2, 0.35, 0.6), (3, 0.15, 0.4)), 0.5)
    b = bell(1319 * p, 0.45, ((1, 1, 1), (2, 0.35, 0.6), (3, 0.15, 0.4)), 0.18)
    sh = fft_filter(noise(0.3, r), lo=7000) * env_exp(0.3, 0.06) * 0.08
    return reverb(mix((a, 0), (b, N(0.065)), (sh, N(0.06))), 0.4, 0.1)


def brass(m, d, bright=2600):
    f = mtof(m)
    t = T(d)
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * t) * np.clip((t - 0.15) / 0.2, 0, 1)
    x = osc(f * vib, d, "saw") + 0.6 * osc(f * 1.003 * vib, d, "saw")
    x = svf(x, bright * np.minimum(1, 0.35 + t / 0.06), 0.8, "lp")
    return x * adsr(d, 0.02, 0.15, 0.75, 0.12)


def s_victory(r, p):
    out = np.zeros(N(2.2))
    for i, m in enumerate((72, 76, 79)):
        place(out, brass(m, 0.15), N(0.12 * i))
    for m in (72, 76, 79, 84):
        place(out, brass(m, 1.2, 3200) * 0.6, N(0.38))
    for i in range(3):
        place(out, osc(glide(110, 60, 0.25), 0.25) * env_exp(0.25, 0.08) * 0.6, N(0.12 * i))
    place(out, fft_filter(noise(1.4, r), lo=5000) * env_exp(1.4, 0.4) * 0.12, N(0.38))
    return reverb(out * 0.5, 1.2, 0.2)


def s_defeat(r, p):
    out = np.zeros(N(2.2))
    for i, m in enumerate((67, 65, 63)):
        place(out, brass(m, 0.32, 1800), N(0.3 * i))
    place(out, brass(48, 1.2, 900) * 0.8, N(0.9))
    place(out, brass(55, 1.2, 900) * 0.5, N(0.9))
    return reverb(out * 0.5, 1.2, 0.2)


def s_confirm(r, p):
    a = (osc(1046 * p, 0.05) + 0.4 * osc(1046 * p, 0.05, "tri")) * env_exp(0.05, 0.02)
    b = (osc(1568 * p, 0.12) + 0.4 * osc(1568 * p, 0.12, "tri")) * env_exp(0.12, 0.04)
    return reverb(mix((a, 0), (b, N(0.045))), 0.3, 0.12)


def s_select(r, p):
    tone = osc(1700 * p, 0.035) * env_exp(0.035, 0.009)
    tick = fft_filter(noise(0.006, r), lo=5000) * env_exp(0.006, 0.0015) * 0.3
    return reverb(mix((tone, 0), (tick, 0)), 0.2, 0.08)


def s_hover(r, p):
    return osc(2300 * p, 0.025) * env_exp(0.025, 0.006) * 0.8


def s_error(r, p):
    b = fft_filter(osc(146 * p, 0.09, "square"), hi=1300) * adsr(0.09, 0.004, 0.05, 0.6, 0.03)
    return mix((b, 0), (b, N(0.12)))


def s_clank(r, p):
    f = 620 * p
    ring = bell(f, 0.7, ((1, 1, 1), (1.48, 0.7, 0.7), (2.21, 0.5, 0.45), (3.35, 0.35, 0.3), (4.1, 0.25, 0.2)), 0.28)
    tr = fft_filter(noise(0.02, r), lo=2500) * env_exp(0.02, 0.004)
    return reverb(sat(mix((ring, 0), (tr * 0.8, 0)), 1.5), 0.5, 0.1)


def s_break(r, p):
    out = np.zeros(N(0.8))
    place(out, osc(glide(95 * p, 38, 0.35, 5), 0.35) * env_exp(0.35, 0.09), 0)
    place(out, fft_filter(noise(0.04, r), lo=1800) * env_exp(0.04, 0.006) * 0.9, 0)
    for i in range(int(6 + r.integers(0, 4))):
        d = 0.03 + 0.05 * r.random()
        g = fft_filter(noise(d, r), lo=400, hi=2500 + 3500 * r.random()) * env_exp(d, d * 0.3)
        place(out, g * (0.9 - 0.08 * i), N(0.02 + 0.32 * r.random() ** 1.5))
    return reverb(sat(out, 2.0), 0.55, 0.1)


def s_shard(r, p):
    out = np.zeros(N(1.3))
    for i, f in enumerate((1047, 1319, 1568, 2093)):
        place(out, bell(f * p, 0.6, tau=0.35) * 0.6, N(0.07 * i))
    place(out, svf(noise(1.0, r), 6500, 2.0) * env_exp(1.0, 0.3, 0.05) * 0.4, N(0.2))
    return reverb(out, 1.0, 0.2)


def s_chime(r, p):
    return reverb(bell(1047 * p, 1.6, tau=0.7), 1.0, 0.15)


def s_gate(r, p):
    d = 1.3
    rumble = fft_filter(noise(d, r), hi=160) * adsr(d, 0.1, 0.4, 0.7, 0.4) * 2.0
    servo = fft_filter(osc(glide(190 * p, 120, d, 2), d, "saw"), hi=900) * adsr(d, 0.15, 0.3, 0.6, 0.3) * 0.35
    c1 = s_clank(r, 0.7) * 0.5
    c2 = s_clank(r, 0.55) * 0.7
    return reverb(mix((rumble, 0), (servo, 0), (c1, 0), (c2, N(1.0))), 0.8, 0.15)


VOWELS = ((730, 1090), (530, 1840), (400, 2000), (570, 840), (300, 870), (660, 1700))


def s_talk(r, p, k=0):
    d = 0.065
    src = osc(ramp(200 * p, 175 * p, d), d, "saw")
    f1, f2 = VOWELS[k % len(VOWELS)]
    v = svf(src, f1, 4.0) + 0.6 * svf(src, f2, 5.0)
    return v * adsr(d, 0.006, 0.03, 0.6, 0.02)


def s_roar(r, p):
    d = 1.15
    t = T(d)
    f = (78 * p) * (1 + 0.2 * np.sin(np.pi * t / d)) * (1 + 0.02 * np.sin(2 * np.pi * 6 * t))
    growl = osc(f, d, "saw") * (0.65 + 0.35 * osc(28, d, "square"))
    growl = svf(growl, 900, 0.9, "lp")
    breath = svf(noise(d, r), 650, 0.7) * 0.8
    e = adsr(d, 0.08, 0.3, 0.85, 0.35)
    return reverb(sat((growl + breath) * e, 2.2), 0.8, 0.15)


def s_wave(r, p):
    w = whoosh(r, 0.75, 220 * p, 1600 * p, 320, 1.0, 0.35)
    boom = osc(glide(85 * p, 38, 0.6, 4), 0.6) * env_exp(0.6, 0.16)
    sh = bell(1320 * p, 0.8, tau=0.4) * 0.12
    return reverb(sat(mix((w, 0), (boom, 0), (sh, N(0.05))), 1.6), 0.9, 0.18)


def s_rumble(r, p):
    d = 1.3
    am = 0.6 + 0.4 * fft_filter(noise(d, r), hi=7) * 6
    x = fft_filter(noise(d, r), hi=130 * p) * np.clip(am, 0, 2) * adsr(d, 0.12, 0.4, 0.7, 0.45)
    return sat(x * 3, 1.5)


def s_pickup(r, p):
    out = np.zeros(N(0.9))
    for i, f in enumerate((659, 880, 1175, 1568)):
        place(out, bell(f * p, 0.4, tau=0.25) * 0.7, N(0.055 * i))
    place(out, fft_filter(noise(0.5, r), lo=6000) * env_exp(0.5, 0.15) * 0.1, N(0.1))
    return reverb(out, 0.7, 0.15)


def s_explosion(r, p):
    d = 2.0
    boom = osc(glide(72 * p, 28, 1.2, 4), 1.2) * env_exp(1.2, 0.35) * 1.3
    blast = svf(noise(d, r), ramp(3500 * p, 160, d, 0.5), 0.7, "lp") * env_exp(d, 0.45, 0.004)
    crack = fft_filter(noise(0.05, r), lo=1500) * env_exp(0.05, 0.01)
    out = mix((boom, 0), (blast * 1.4, 0), (crack, 0))
    for i in range(18):
        c = fft_filter(noise(0.012, r), lo=2000) * env_exp(0.012, 0.003) * (0.5 * r.random())
        place(out, c, N(0.05 + 1.0 * r.random() ** 2))
    return reverb(sat(out, 2.4), 1.5, 0.2)


def s_splash(r, p):
    d = 0.9
    body = svf(noise(d, r), 1600 * p, 0.6) * env_exp(d, 0.18, 0.015)
    slosh = fft_filter(noise(d, r), hi=600) * env_exp(d, 0.3, 0.04) * 0.8
    out = mix((body, 0), (slosh, 0))
    for i in range(10):
        f0 = 380 + 500 * r.random()
        bd = 0.03 + 0.03 * r.random()
        b = osc(ramp(f0, f0 * 2.2, bd), bd) * env_exp(bd, bd * 0.4, 0.003) * (0.25 + 0.25 * r.random())
        place(out, b, N(0.05 + 0.5 * r.random()))
    return reverb(out, 0.5, 0.12)


def s_warp(r, p):
    d = 1.7
    f = ramp(110 * p, 880 * p, d, 1.6)
    stack = sum(osc(f * m * (1 + det), d, "saw") for m in (1, 1.5, 2) for det in (-0.005, 0.005)) * 0.12
    stack = svf(stack, ramp(400, 6000, d, 1.2), 0.9, "lp")
    shimmer = svf(noise(d, r), ramp(2000, 9000, d), 3.0) * 0.5
    e = adsr(d, 0.4, 0.3, 1.0, 0.25) * np.linspace(0.6, 1.0, N(d))
    tail = whoosh(r, 0.6, 400, 3500, 900, 1.0, 0.25)
    out = mix(((stack + shimmer) * e, 0), (tail, N(d - 0.35)))
    return reverb(out, 1.2, 0.2)


def s_powerup(r, p):
    d = 1.1
    t = T(d)
    f = ramp(220 * p, 880 * p, d, 1.3)
    trem = 1 + 0.35 * np.sin(2 * np.pi * np.cumsum(ramp(6, 24, d)) / SR)
    x = (osc(f, d, "tri") + 0.5 * osc(f * 2, d) + 0.25 * osc(f * 3, d)) * trem
    sp = s_pickup(r, p * 2) * 0.4
    out = mix((x * adsr(d, 0.15, 0.3, 0.9, 0.2), 0), (sp, N(d - 0.2)))
    return reverb(out, 0.9, 0.18)


def s_bounce(r, p):
    d = 0.38
    t = T(d)
    f = 210 * p * (1 + 0.9 * np.exp(-t / 0.05)) * (1 + 0.06 * np.sin(2 * np.pi * 17 * t) * np.exp(-t / 0.15))
    x = osc(f, d) + 0.3 * osc(f * 2, d, "tri")
    return x * env_exp(d, 0.12, 0.003)


def s_heal(r, p):
    out = np.zeros(N(1.2))
    for i, m in enumerate((72, 76, 79, 84)):
        n = (osc(mtof(m) * p, 0.8) + 0.3 * osc(mtof(m + 12) * p, 0.8)) * adsr(0.8, 0.08, 0.3, 0.5, 0.4) * 0.5
        place(out, n, N(0.08 * i))
    place(out, svf(noise(0.9, r), 7000, 2) * env_exp(0.9, 0.3, 0.1) * 0.25, N(0.1))
    return reverb(out, 1.0, 0.2)


def s_engine_loop():
    """The ship's engine hum: exactly 2 s and built from whole-loop frequencies, so it repeats without a seam."""
    d = 2.0
    t = T(d)
    x = sum(a * osc(f, d, "saw") for f, a in ((55, 1.0), (55.5, 0.8), (110, 0.5), (82.5, 0.3)))
    x = fft_filter(x, hi=420) * 0.3
    hiss = fft_filter(noise(d), lo=500, hi=1400) * 0.25    # FFT filtering is circular: the noise loops cleanly.
    wob = 1 + 0.12 * np.sin(2 * np.pi * 1.5 * t)
    return (x + hiss) * wob


SFX = {
    # name: (recipe, variations, peak)
    "hit": (s_hit, 4, 0.85), "bosshit": (s_bosshit, 3, 0.9), "hurt": (s_hurt, 3, 0.85), "swing": (s_swing, 4, 0.7),
    "whoosh": (s_whoosh, 3, 0.75), "jump": (s_jump, 3, 0.6), "land": (s_land, 3, 0.7), "footstep": (s_footstep, 5, 0.6),
    "dash": (s_dash, 3, 0.75), "kiblast": (s_kiblast, 3, 0.75), "beam": (s_beam, 2, 0.8), "spit": (s_spit, 3, 0.7),
    "reflect": (s_reflect, 2, 0.7), "stun": (s_stun, 2, 0.6), "coin": (s_coin, 3, 0.6), "victory": (s_victory, 1, 0.8),
    "defeat": (s_defeat, 1, 0.8), "confirm": (s_confirm, 2, 0.55), "select": (s_select, 2, 0.45), "hover": (s_hover, 2, 0.35),
    "error": (s_error, 1, 0.55), "clank": (s_clank, 3, 0.7), "break": (s_break, 4, 0.85), "shard": (s_shard, 1, 0.7),
    "chime": (s_chime, 1, 0.6), "gate": (s_gate, 1, 0.8), "roar": (s_roar, 3, 0.85), "wave": (s_wave, 2, 0.8),
    "rumble": (s_rumble, 2, 0.8), "pickup": (s_pickup, 2, 0.6), "explosion": (s_explosion, 3, 0.9), "splash": (s_splash, 3, 0.75),
    "warp": (s_warp, 1, 0.8), "powerup": (s_powerup, 1, 0.75), "bounce": (s_bounce, 2, 0.65), "heal": (s_heal, 1, 0.6),
}


def make_sfx():
    for name, (fn, count, peak) in SFX.items():
        for i in range(count):
            r = np.random.default_rng(zlib.crc32(f"{name}{i}".encode()))
            p = 1.0 + (i - (count - 1) / 2) * 0.05 + r.uniform(-0.015, 0.015)
            save("SFX", f"{name}_{i + 1}", finish(fn(r, p), peak))
    for k in range(len(VOWELS)):
        r = np.random.default_rng(100 + k)
        save("SFX", f"talk_{k + 1}", finish(s_talk(r, 1.0 + 0.03 * (k % 3), k), 0.45))
    eng = s_engine_loop()
    save("SFX", "engine_1", eng * (0.7 / np.abs(eng).max()))
    print("sfx done")


# ============================================================================ music


class Song:
    def __init__(self, bpm, bars):
        self.beat = 60.0 / bpm
        self.n = N(bars * 4 * self.beat)
        self.bus = {k: np.zeros((2, self.n)) for k in ("pad", "bass", "arp", "lead", "bell", "drums", "fx")}
        self.kicks = []

    def s(self, beat):
        return int(round(beat * self.beat * SR))

    def add(self, bus, beat, sig, pan=0.0):
        """Adds a mono or stereo signal at a beat, wrapping past the end (the song loops)."""
        at = self.s(beat) % self.n
        sig = np.asarray(sig)
        if sig.ndim == 1:
            l, rr = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
            sig = np.vstack([sig * l * 1.414, sig * rr * 1.414])
        m = sig.shape[1]
        first = min(m, self.n - at)
        self.bus[bus][:, at:at + first] += sig[:, :first]
        if first < m:
            self.bus[bus][:, :m - first] += sig[:, first:]

    # ---- instruments
    def pad(self, beat, chord, beats, gain=1.0, bright=1.0):
        d = beats * self.beat + 0.8
        for m in chord:
            f = mtof(m)
            l = osc(f * 0.9965, d, "saw") + osc(f * 1.0021, d, "saw")
            r = osc(f * 1.0035, d, "saw") + osc(f * 0.9979, d, "saw")
            e = adsr(d, 0.35, 0.6, 0.85, 0.8) * gain * 0.18
            self.add("pad", beat, np.vstack([l * e, r * e]))

    def bass(self, beat, m, beats, gain=1.0):
        d = beats * self.beat
        f = mtof(m)
        x = osc(f, d, "saw") * 0.7 + osc(f, d, "square") * 0.3 + osc(f / 2, d) * 0.6
        self.add("bass", beat, x * adsr(d, 0.004, 0.18, 0.65, 0.04) * gain * 0.5)

    def pluck(self, beat, m, beats, gain=1.0, pan=0.0, bus="arp"):
        d = beats * self.beat + 0.35
        f = mtof(m)
        t = T(d)
        x = np.zeros(len(t))
        for k in range(1, 12):
            if f * k > SR * 0.45:
                break
            x += np.sin(2 * np.pi * f * k * t) / k * np.exp(-t / (0.32 / k ** 0.8))
        self.add(bus, beat, x * np.minimum(1, t / 0.002) * gain * 0.28, pan)

    def lead(self, beat, m, beats, gain=1.0):
        d = beats * self.beat
        f = mtof(m)
        t = T(d)
        vib = 1 + 0.006 * np.sin(2 * np.pi * 5.6 * t) * np.clip((t - 0.18) / 0.25, 0, 1)
        x = osc(f * vib, d, "saw") * 0.6 + osc(f * 1.004 * vib, d, "square") * 0.25 + osc(f * 2 * vib, d) * 0.15
        self.add("lead", beat, x * adsr(d, 0.02, 0.25, 0.8, 0.1) * gain * 0.32)

    def bellnote(self, beat, m, gain=1.0, pan=0.0):
        self.add("bell", beat, bell(mtof(m), 1.6, tau=0.55) * gain * 0.22, pan)

    def kick(self, beat, gain=1.0):
        d = 0.42
        x = mix((osc(glide(150, 44, d, 9), d) * env_exp(d, 0.16, 0.001), 0), (fft_filter(noise(0.01), lo=2000) * env_exp(0.01, 0.002) * 0.3, 0))
        self.add("drums", beat, sat(x, 1.6) * gain * 0.9)
        self.kicks.append(beat)

    def snare(self, beat, gain=1.0):
        d = 0.25
        x = svf(noise(d), 1900, 0.7) * env_exp(d, 0.07) + osc(glide(210, 175, d), d) * env_exp(d, 0.05) * 0.6
        self.add("drums", beat, x * gain * 0.55)

    def clap(self, beat, gain=1.0):
        out = np.zeros(N(0.3))
        for i in range(3):
            place(out, svf(noise(0.02), 1400, 1.0) * env_exp(0.02, 0.006), N(0.011 * i))
        place(out, svf(noise(0.25), 1400, 1.0) * env_exp(0.25, 0.06), N(0.033))
        self.add("drums", beat, out * gain * 0.6, 0.1)

    def hat(self, beat, gain=1.0, open_=False):
        d = 0.18 if open_ else 0.04
        x = fft_filter(noise(d), lo=7500) * env_exp(d, 0.06 if open_ else 0.012)
        self.add("drums", beat, x * gain * 0.22, -0.25)

    def crash(self, beat, gain=1.0):
        d = 2.2
        x = fft_filter(noise(d), lo=4200) * env_exp(d, 0.7, 0.002)
        self.add("drums", beat, np.vstack([x, fft_filter(noise(d), lo=4200) * env_exp(d, 0.7, 0.002)]) * gain * 0.2)

    def riser(self, beat, beats, gain=1.0):
        d = beats * self.beat
        x = svf(noise(d), ramp(500, 9000, d, 1.5), 1.5) * np.linspace(0, 1, N(d)) ** 2
        self.add("fx", beat, x * gain * 0.35)

    # ---- mixing
    def render(self, levels, duck=0.55, reverb_send=None, delay_beats=0.75, delay_fb=0.33):
        b = self.bus
        b["pad"] = np.vstack([fft_filter(c, hi=2400) for c in b["pad"]])
        b["bass"] = np.vstack([fft_filter(c, hi=650) for c in b["bass"]])
        b["lead"] = np.vstack([fft_filter(c, hi=4200) for c in b["lead"]])
        # Sidechain: pads and bass breathe with the kick.
        g = np.ones(self.n)
        tail = np.exp(-np.arange(N(0.35)) / (0.09 * SR))
        for k in self.kicks:
            env = np.zeros(self.n)
            place(env, tail, self.s(k) % self.n)
            g = np.minimum(g, 1 - duck * env)
        for k in ("pad", "bass"):
            b[k] = b[k] * g
        # Dotted-eighth delay on the lead and arp (circular: echoes past the end land at the start).
        lag = self.s(delay_beats)
        for k, amt in (("lead", 1.0), ("arp", 0.6), ("bell", 0.7)):
            echo = np.zeros_like(b[k])
            cur = b[k]
            for i in range(4):
                cur = np.roll(cur[::-1], lag, axis=1) * delay_fb   # Each echo swaps sides: ping-pong.
                echo += cur
            b[k] = b[k] + echo * amt
        dry = sum(levels[k] * b[k] for k in levels)
        send = sum((reverb_send or {}).get(k, 0) * b[k] for k in b)
        if reverb_send:
            wet = np.vstack([self.circ_conv(send[c], ir(2.6, 5000, 0.02, np.random.default_rng(c + 9))) for c in range(2)])
            dry = dry + wet * 0.55
        dry = np.vstack([fft_filter(c, lo=28) for c in dry])
        out = np.tanh(dry * 1.15)
        return out * (0.89 / np.abs(out).max())

    def circ_conv(self, x, h):
        H = np.zeros(self.n)
        H[: len(h)] = h[: self.n]
        return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(H), self.n)


CH = {  # Pad voicings (MIDI), bass roots.
    "D": ([62, 66, 69], 38), "A": ([61, 64, 69], 45), "Bm": ([62, 66, 71], 47), "G": ([62, 67, 71], 43),
    "Em": ([64, 67, 71], 40), "F#m": ([61, 66, 69], 42), "C": ([64, 67, 72], 36), "Am": ([64, 69, 72], 45),
    "B": ([63, 66, 71], 47),
}


def arp_bar(song, bar, chord, step=0.5, gain=1.0, octave=12, pattern=(0, 1, 2, 3, 2, 1, 2, 3)):
    tones = chord + [chord[0] + 12]
    k = 0
    b = 0.0
    while b < 4 - 1e-6:
        m = tones[pattern[k % len(pattern)]] + octave
        song.pluck(bar * 4 + b, m, step, gain * (1.0 if k % 2 == 0 else 0.75), pan=(-0.35 if k % 2 else 0.35))
        b += step
        k += 1


MENU_A = [(0, 1.5, 69), (1.5, .5, 66), (2, 1, 69), (3, 1, 74), (4, 1.5, 73), (5.5, .5, 71), (6, 1, 69), (7, 1, 64),
          (8, 1, 66), (9, 1, 71), (10, 1, 74), (11, 1, 78), (12, 2, 76), (14, 1, 74), (15, 1, 71),
          (16, 1.5, 69), (17.5, .5, 66), (18, 1, 69), (19, 1, 74), (20, 1.5, 76), (21.5, .5, 78), (22, 1, 76), (23, 1, 73),
          (24, 1, 71), (25, 1, 74), (26, 1, 79), (27, 1, 78), (28, 3, 76), (31, 1, 73)]
MENU_B = [(0, 2, 78), (2, 2, 74), (4, 3, 74), (7, 1, 71), (8, 2, 69), (10, 2, 74), (12, 3, 73), (15, 1, 76),
          (16, 2, 78), (18, 1, 81), (19, 1, 78), (20, 3, 79), (23, 1, 78), (24, 2, 76), (26, 1, 79), (27, 1, 78), (28, 4, 76)]


def make_menu_theme():
    """'Bloom Beyond': hopeful and spacey. Intro 4 bars, A 8, B 8, A again (fuller) 8, outro 4 that leads back in."""
    s = Song(96, 32)
    A = ["D", "A", "Bm", "G", "D", "A", "G", "A"]
    B = ["Bm", "G", "D", "A", "Bm", "G", "Em", "A"]
    plan = ["D", "A", "Bm", "G"] + A + B + A + ["D", "A", "G", "A"]
    for bar, name in enumerate(plan):
        chord, root = CH[name]
        sec = "intro" if bar < 4 else "A1" if bar < 12 else "B" if bar < 20 else "A2" if bar < 28 else "outro"
        s.pad(bar * 4, chord, 4, gain=0.8 if sec in ("intro", "outro") else 1.0)
        arp_bar(s, bar, chord, 0.5 if sec in ("intro", "outro", "A1") else 0.25, 0.7 if sec in ("intro", "outro") else 0.9)
        if sec != "intro":
            if sec in ("B", "A2"):
                for e in range(8):
                    s.bass(bar * 4 + e * 0.5, root if e % 4 != 3 else root + 12, 0.45, 0.9)
            else:
                s.bass(bar * 4, root, 1.9)
                s.bass(bar * 4 + 2, root, 1.9)
        # Drums.
        if sec == "A1":
            s.kick(bar * 4)
            s.kick(bar * 4 + 2.5, 0.7)
            s.snare(bar * 4 + 2, 0.8)
            for e in range(8):
                s.hat(bar * 4 + e * 0.5, 0.8 if e % 2 else 0.5)
        elif sec in ("B", "A2"):
            for k in (0, 1.5, 2.5):
                s.kick(bar * 4 + k, 1.0 if k == 0 else 0.8)
            s.snare(bar * 4 + 1)
            s.snare(bar * 4 + 3)
            for e in range(8):
                s.hat(bar * 4 + e * 0.5, 0.9 if e % 2 else 0.55, open_=(e == 7))
        elif sec == "outro":
            s.kick(bar * 4, 0.8)
            if bar == 31:
                for i in range(8):
                    s.snare(bar * 4 + 2 + i * 0.25, 0.3 + 0.08 * i)
        if bar in (4, 12, 20):
            s.crash(bar * 4, 0.9)
        if bar in (0, 2):
            s.bellnote(bar * 4, chord[2] + 12, 0.6, 0.4)
            s.bellnote(bar * 4 + 2, chord[0] + 24, 0.5, -0.4)
    s.riser(11 * 4, 4, 0.6)
    s.riser(19 * 4, 4, 0.7)
    s.riser(31 * 4, 4, 0.5)
    for b, d, m in MENU_A:
        s.lead(4 * 4 + b, m, d * 0.95, 0.9)
        s.lead(20 * 4 + b, m, d * 0.95, 1.0)
        s.bellnote(20 * 4 + b, m + 12, 0.35)
    for b, d, m in MENU_B:
        s.lead(12 * 4 + b, m, d * 0.95, 0.95)
    out = s.render({"pad": 0.75, "bass": 0.8, "arp": 0.55, "lead": 0.7, "bell": 0.6, "drums": 0.75, "fx": 0.5},
                   duck=0.4, reverb_send={"pad": 0.5, "arp": 0.5, "lead": 0.45, "bell": 0.7, "drums": 0.12, "fx": 0.4})
    save("Music", "menu_theme", out, stereo=True, quality=6)
    print("menu theme done", round(s.n / SR, 1), "s")


ROCKET_A = [(0, .75, 76), (.75, .75, 79), (1.5, .5, 83), (2, 1, 81), (3, 1, 79), (4, 1.5, 76), (5.5, .5, 74), (6, 2, 72),
            (8, .75, 74), (8.75, .75, 79), (9.5, .5, 83), (10, 1, 86), (11, 1, 83), (12, 3, 81), (15, 1, 78),
            (16, .75, 76), (16.75, .75, 79), (17.5, .5, 83), (18, 1, 81), (19, 1, 79), (20, 1.5, 84), (21.5, .5, 83), (22, 2, 79),
            (24, 1, 79), (25, 1, 81), (26, 1, 83), (27, 1, 86), (28, 2, 88), (30, 1, 86), (31, 1, 81)]
ROCKET_B = [(0, 2, 81), (2, 2, 84), (4, 2, 83), (6, 2, 79), (8, 3, 79), (11, 1, 78), (12, 4, 78),
            (16, 2, 81), (18, 2, 84), (20, 2, 88), (22, 2, 86), (24, 2, 83), (26, 2, 87), (28, 4, 83)]


def make_rocket_theme():
    """'Starlane': driving synthwave for flying between planets. Intro 4, A 8, B 8, A again 8, breakdown 4."""
    s = Song(124, 32)
    A = ["Em", "C", "G", "D", "Em", "C", "G", "D"]
    B = ["Am", "C", "Em", "D", "Am", "C", "B", "B"]
    plan = ["Em", "C", "G", "D"] + A + B + A + ["Am", "C", "B", "B"]
    for bar, name in enumerate(plan):
        chord, root = CH[name]
        sec = "intro" if bar < 4 else "A1" if bar < 12 else "B" if bar < 20 else "A2" if bar < 28 else "break"
        s.pad(bar * 4, chord, 4, gain=0.9 if sec != "break" else 1.1)
        arp_bar(s, bar, chord, 0.25, 0.75 if sec != "A2" else 0.9, 12 if sec != "A2" else 24, (0, 2, 1, 3, 2, 1, 3, 2))
        if sec != "break":
            for e in range(8):   # Octave-bouncing eighths.
                s.bass(bar * 4 + e * 0.5, root + (12 if e % 2 else 0), 0.42, 0.95)
        else:
            s.bass(bar * 4, root, 3.8, 0.8)
        for e in range(16 if sec != "break" else 0):
            s.hat(bar * 4 + e * 0.25, 0.7 if e % 2 else 0.35, open_=(e % 4 == 2 and sec != "intro"))
        if sec in ("A1", "B", "A2"):
            for q in range(4):
                s.kick(bar * 4 + q)
            s.snare(bar * 4 + 1)
            s.snare(bar * 4 + 3)
            if sec != "A1":
                s.clap(bar * 4 + 1, 0.7)
                s.clap(bar * 4 + 3, 0.7)
        elif sec == "intro" and bar >= 2:
            s.kick(bar * 4)
            s.kick(bar * 4 + 2)
        if bar == 31:
            for i in range(16):
                s.snare(bar * 4 + i * 0.25, 0.2 + 0.05 * i)
        if bar in (4, 12, 20):
            s.crash(bar * 4)
    s.riser(3 * 4, 4, 0.7)
    s.riser(11 * 4 + 2, 2, 0.6)
    s.riser(19 * 4, 4, 0.8)
    s.riser(30 * 4, 8, 0.8)
    for b, d, m in ROCKET_A:
        s.lead(4 * 4 + b, m - 12, d * 0.92, 1.0)
        s.lead(20 * 4 + b, m - 12, d * 0.92, 1.0)
        s.lead(20 * 4 + b, m, d * 0.92, 0.45)
    for b, d, m in ROCKET_B:
        s.lead(12 * 4 + b, m - 12, d * 0.95, 1.0)
        s.bellnote(12 * 4 + b, m, 0.3)
    out = s.render({"pad": 0.6, "bass": 0.85, "arp": 0.5, "lead": 0.75, "bell": 0.5, "drums": 0.8, "fx": 0.55},
                   duck=0.6, reverb_send={"pad": 0.4, "arp": 0.35, "lead": 0.35, "bell": 0.6, "drums": 0.08, "fx": 0.4})
    save("Music", "rocket_theme", out, stereo=True, quality=6)
    print("rocket theme done", round(s.n / SR, 1), "s")


# ============================================================================ island themes (one per planet)

CH.update({
    "F": ([60, 65, 69], 41), "Dm": ([62, 65, 69], 38), "Bb": ([62, 65, 70], 46), "Gm": ([62, 67, 70], 43),
    "Cm": ([60, 63, 67], 36), "Ab": ([60, 63, 68], 44), "Eb": ([63, 67, 70], 39), "Fm": ([60, 65, 68], 41),
    "Fmaj7": ([64, 65, 69, 72], 41), "G6": ([62, 64, 67, 71], 43), "Cmaj7": ([64, 67, 71, 72], 36),
})


def tom(s, beat, m=45, gain=1.0, pan=0.0):
    """A war drum: a pitch-dropping body plus a slap of noise."""
    d = 0.7
    f = mtof(m)
    x = mix((osc(glide(f * 1.6, f, d, 14), d) * env_exp(d, 0.22, 0.001), 0), (svf(noise(0.06), 900, 0.8) * env_exp(0.06, 0.015) * 0.5, 0))
    s.add("drums", beat, sat(x, 1.4) * gain * 0.6, pan)


def shaker(s, beat, gain=1.0):
    d = 0.09
    x = fft_filter(noise(d), lo=5000, hi=11000) * env_bell(d, 0.35)
    s.add("drums", beat, x * gain * 0.16, 0.3)


def marimba(s, beat, m, gain=1.0, pan=0.0):
    """Wooden mallet: a fundamental plus the bright 4th partial, both dying fast."""
    d = 0.9
    f = mtof(m)
    t = T(d)
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.35) + 0.35 * np.sin(2 * np.pi * f * 3.93 * t) * np.exp(-t / 0.06)
    s.add("arp", beat, x * np.minimum(1, t / 0.0015) * gain * 0.3, pan)


def croak(s, beat, m, gain=1.0):
    """The marsh bass: a soft round note with a little throat-wobble."""
    d = 0.6
    f = mtof(m)
    t = T(d)
    x = osc(f * (1 + 0.03 * np.sin(2 * np.pi * 18 * t) * np.exp(-t / 0.08)), d, "tri") + osc(f / 2, d) * 0.5
    s.add("bass", beat, x * adsr(d, 0.006, 0.2, 0.5, 0.15) * gain * 0.6)


def anvil(s, beat, gain=1.0, pan=0.0):
    s.add("bell", beat, bell(1180, 1.2, ((1, 1.0, 0.5), (2.41, 0.6, 0.35), (3.9, 0.4, 0.2), (5.6, 0.25, 0.12)), 0.35) * gain * 0.25, pan)


def gust(s, beat, beats, gain=1.0, pan=0.0):
    """Wind: noise through a slowly sweeping band-pass, swelling in and out."""
    d = beats * s.beat
    t = T(d)
    fc = 600 + 900 * (0.5 + 0.5 * np.sin(2 * np.pi * t / d * 1.5 + pan * 3))
    x = svf(noise(d), fc, 2.2) * np.sin(np.pi * np.clip(t / d, 0, 1)) ** 2
    s.add("fx", beat, x * gain * 0.35, pan)


def choir(s, beat, chord, beats, gain=1.0):
    """A breathy 'aah': detuned sines with formant-ish filtering."""
    d = beats * s.beat + 1.0
    t = T(d)
    for i, m in enumerate(chord):
        f = mtof(m + 12)
        vib = 1 + 0.004 * np.sin(2 * np.pi * (4.8 + i * 0.3) * t)
        x = osc(f * vib, d, "saw") * 0.5 + osc(f * 1.006 * vib, d, "saw") * 0.5
        x = svf(x, 800, 1.6, "bp") + svf(x, 1150, 2.0, "bp") * 0.6
        s.add("pad", beat, x * adsr(d, 0.9, 0.5, 0.85, 1.0) * gain * 0.32, (i - 1) * 0.4)


MARSH_A = [(0, 1, 76), (1, .5, 74), (1.5, .5, 72), (2, 1.5, 69), (4, 1, 72), (5, 1, 74), (6, 2, 76),
           (8, 1, 79), (9, .5, 76), (9.5, .5, 74), (10, 1.5, 72), (12, 1, 74), (13, 1, 72), (14, 2, 69),
           (16, 1, 76), (17, .5, 74), (17.5, .5, 72), (18, 1.5, 69), (20, 1, 72), (21, 1, 74), (22, 1, 76), (23, 1, 79),
           (24, 1.5, 81), (25.5, .5, 79), (26, 1, 76), (27, 1, 74), (28, 3, 76), (31, 1, 72)]
MARSH_B = [(0, 2, 72), (2, 1, 74), (3, 1, 76), (4, 3, 77), (7, 1, 76), (8, 2, 74), (10, 1, 72), (11, 1, 71),
           (12, 4, 72), (16, 2, 76), (18, 1, 77), (19, 1, 79), (20, 3, 81), (23, 1, 79), (24, 2, 77), (26, 2, 76), (28, 4, 74)]


def make_marsh_theme():
    """'Glimmer Marsh' (planet 1-1): a lazy, curious swamp stroll. Marimba, croaking bass, shaker, soft drums."""
    s = Song(88, 32)
    A = ["Am", "F", "C", "G", "Am", "F", "G", "Am"]
    B = ["F", "G", "Em", "Am", "F", "G", "Em", "G"]
    plan = ["Am", "F", "Am", "G"] + A + B + A + ["F", "G", "Am", "G"]
    for bar, name in enumerate(plan):
        chord, root = CH[name]
        sec = "intro" if bar < 4 else "A1" if bar < 12 else "B" if bar < 20 else "A2" if bar < 28 else "outro"
        s.pad(bar * 4, chord, 4, gain=0.55, bright=0.6)
        tones = chord + [chord[0] + 12]
        for e, k in enumerate((0, 2, 1, 3, 2, 0, 3, 1)):   # A bouncing marimba figure, swung slightly.
            marimba(s, bar * 4 + e * 0.5 + (0.06 if e % 2 else 0), tones[k] + 12, 0.9 if e % 2 == 0 else 0.65, -0.3 if e % 2 else 0.3)
        if sec != "intro":
            croak(s, bar * 4, root)
            croak(s, bar * 4 + 1.5, root + 7, 0.7)
            croak(s, bar * 4 + 2, root, 0.85)
            croak(s, bar * 4 + 3.5, root + (12 if bar % 2 else 10), 0.6)
        if sec in ("A1", "B", "A2"):
            s.kick(bar * 4, 0.7)
            s.kick(bar * 4 + 2.5, 0.5)
            s.snare(bar * 4 + 2, 0.45 if sec == "A1" else 0.6)
            for e in range(8):
                shaker(s, bar * 4 + e * 0.5 + (0.06 if e % 2 else 0), 1.0 if e % 2 else 0.6)
        if sec in ("intro", "outro") and bar % 2 == 0:
            s.bellnote(bar * 4 + 3, chord[2] + 24, 0.35, 0.5)
        if bar in (4, 20):
            s.crash(bar * 4, 0.5)
    for b, d, m in MARSH_A:
        s.lead(4 * 4 + b, m - 12, d * 0.9, 0.55)
        s.bellnote(4 * 4 + b, m, 0.35, 0.2)
        s.lead(20 * 4 + b, m - 12, d * 0.9, 0.7)
    for b, d, m in MARSH_B:
        s.lead(12 * 4 + b, m - 12, d * 0.92, 0.65)
    out = s.render({"pad": 0.55, "bass": 0.8, "arp": 0.75, "lead": 0.5, "bell": 0.7, "drums": 0.6, "fx": 0.4},
                   duck=0.25, reverb_send={"pad": 0.5, "arp": 0.35, "lead": 0.4, "bell": 0.7, "drums": 0.1}, delay_beats=0.5, delay_fb=0.25)
    save("Music", "marsh_theme", out, stereo=True, quality=6)
    print("marsh theme done", round(s.n / SR, 1), "s")


CINDER_A = [(0, 1.5, 74), (1.5, .5, 72), (2, 1, 70), (3, 1, 69), (4, 3, 74), (7, 1, 77),
            (8, 1.5, 76), (9.5, .5, 74), (10, 1, 72), (11, 1, 70), (12, 4, 69),
            (16, 1.5, 74), (17.5, .5, 77), (18, 1, 79), (19, 1, 77), (20, 2, 81), (22, 1, 79), (23, 1, 77),
            (24, 1.5, 76), (25.5, .5, 74), (26, 1, 73), (27, 1, 76), (28, 4, 74)]


def make_cinder_theme():
    """'Cinder Forge' (planet 1-2): heavy and smouldering. War drums, a grinding bass ostinato, brass, anvils."""
    s = Song(104, 32)
    A = ["Dm", "Bb", "C", "A", "Dm", "Bb", "Gm", "A"]
    B = ["Gm", "Dm", "Bb", "A", "Gm", "Dm", "Bb", "A"]
    plan = ["Dm", "Dm", "Bb", "A"] + A + B + A + ["Dm", "Bb", "A", "A"]
    for bar, name in enumerate(plan):
        chord, root = CH[name]
        sec = "intro" if bar < 4 else "A1" if bar < 12 else "B" if bar < 20 else "A2" if bar < 28 else "outro"
        s.pad(bar * 4, [m - 12 for m in chord], 4, gain=0.7)
        for e, off in enumerate((0, 0, 12, 0, 1, 0, 12, 3)):   # The grinding ostinato (with a flat-2 snarl).
            if sec == "intro" and bar < 2 and e % 2:
                continue
            s.bass(bar * 4 + e * 0.5, root + off - (12 if off < 12 else 12), 0.45, 0.95 if e % 4 == 0 else 0.75)
        if sec != "intro":
            tom(s, bar * 4, 40, 1.0, -0.2)
            tom(s, bar * 4 + 1.5, 43, 0.7, 0.2)
            tom(s, bar * 4 + 2, 40, 0.9, -0.2)
            if sec != "A1":
                tom(s, bar * 4 + 3, 47, 0.6, 0.3)
                tom(s, bar * 4 + 3.5, 45, 0.6, 0.1)
            s.kick(bar * 4, 0.8)
            s.kick(bar * 4 + 2, 0.7)
            s.snare(bar * 4 + 1, 0.5)
            s.snare(bar * 4 + 3, 0.6)
        else:
            tom(s, bar * 4, 38, 0.8)
        if bar % 2 == 1 or sec == "intro":
            anvil(s, bar * 4 + 3.5, 0.5 if sec != "intro" else 0.7, 0.5)
        if sec in ("B", "A2"):   # Brass stabs on the chord.
            for k in (0, 1.5):
                for m in chord:
                    s.add("lead", bar * 4 + k, brass(m, 0.4 * s.beat * 2, 1800) * 0.16)
        if bar in (4, 12, 20):
            s.crash(bar * 4, 0.8)
        if bar == 31:
            for i in range(8):
                tom(s, bar * 4 + 2 + i * 0.25, 45 - i, 0.4 + 0.07 * i)
    s.riser(11 * 4, 4, 0.5)
    s.riser(19 * 4, 4, 0.6)
    for b, d, m in CINDER_A:
        s.add("lead", 4 * 4 + b, brass(m - 12, d * s.beat * 0.95, 2200) * 0.32)
        s.add("lead", 20 * 4 + b, brass(m - 12, d * s.beat * 0.95, 2800) * 0.32)
        s.add("lead", 20 * 4 + b, brass(m - 24, d * s.beat * 0.95, 1600) * 0.2)
    for b, d, m in CINDER_A:   # B: the same tune a fourth lower, on the lead synth, darker.
        s.lead(12 * 4 + b, m - 17, d * 0.92, 0.7)
    out = s.render({"pad": 0.5, "bass": 0.85, "arp": 0.5, "lead": 0.75, "bell": 0.6, "drums": 0.85, "fx": 0.5},
                   duck=0.35, reverb_send={"pad": 0.35, "lead": 0.35, "bell": 0.6, "drums": 0.18, "fx": 0.4}, delay_beats=1.0, delay_fb=0.2)
    save("Music", "cinder_theme", out, stereo=True, quality=6)
    print("cinder theme done", round(s.n / SR, 1), "s")


RING_A = [(0, 2, 81), (2, 1, 79), (3, 1, 76), (4, 3, 77), (7, 1, 79), (8, 2, 81), (10, 1, 83), (11, 1, 84),
          (12, 4, 79), (16, 2, 81), (18, 1, 83), (19, 1, 84), (20, 3, 88), (23, 1, 86), (24, 2, 84), (26, 2, 83), (28, 4, 81)]


def make_ring_theme():
    """'Whisper Ring' (planet 1-3): floating sky islands. Wide Lydian pads, wind, chiming bells, a light pulse."""
    s = Song(76, 32)
    A = ["Fmaj7", "G6", "Am", "Cmaj7", "Fmaj7", "G6", "Em", "Am"]
    B = ["Dm", "G6", "Cmaj7", "Fmaj7", "Dm", "G6", "Em", "G6"]
    plan = ["Fmaj7", "G6", "Fmaj7", "G6"] + A + B + A + ["Fmaj7", "G6", "Cmaj7", "G6"]
    for bar, name in enumerate(plan):
        chord, root = CH[name]
        sec = "intro" if bar < 4 else "A1" if bar < 12 else "B" if bar < 20 else "A2" if bar < 28 else "outro"
        s.pad(bar * 4, chord, 4, gain=0.9)
        if bar % 2 == 0:
            gust(s, bar * 4 + 0.5, 7, 0.8 if sec in ("intro", "outro") else 0.5, -0.6 if bar % 4 == 0 else 0.6)
        arp_bar(s, bar, chord[:3], 0.5 if sec in ("intro", "outro", "A1") else 0.25, 0.55, 24, (0, 2, 1, 3, 2, 1, 0, 3))
        if sec != "intro":
            s.bass(bar * 4, root, 3.8, 0.55)
        if sec in ("B", "A2"):
            s.kick(bar * 4, 0.55)
            s.kick(bar * 4 + 2.5, 0.4)
            for e in range(8):
                s.hat(bar * 4 + e * 0.5, 0.5 if e % 2 else 0.25)
            s.clap(bar * 4 + 2, 0.4)
        for k, m in enumerate(chord[1:3]):
            s.bellnote(bar * 4 + 1 + k * 2, m + 24, 0.25, 0.6 if k else -0.6)
        if bar in (12, 20):
            s.crash(bar * 4, 0.4)
    s.riser(19 * 4, 4, 0.35)
    for b, d, m in RING_A:
        s.lead(4 * 4 + b, m - 12, d * 0.95, 0.45)
        s.bellnote(4 * 4 + b, m, 0.4)
        s.lead(20 * 4 + b, m - 12, d * 0.95, 0.6)
        s.bellnote(20 * 4 + b, m + 12, 0.25)
    for b, d, m in RING_A:
        s.lead(12 * 4 + b, m - 15, d * 0.95, 0.5)
    out = s.render({"pad": 0.65, "bass": 0.6, "arp": 0.5, "lead": 0.5, "bell": 0.65, "drums": 0.5, "fx": 0.6},
                   duck=0.2, reverb_send={"pad": 0.6, "arp": 0.55, "lead": 0.55, "bell": 0.8, "drums": 0.15, "fx": 0.5}, delay_beats=1.5, delay_fb=0.4)
    save("Music", "ring_theme", out, stereo=True, quality=6)
    print("ring theme done", round(s.n / SR, 1), "s")


CORE_A = [(0, 3, 72), (3, 1, 71), (4, 3, 68), (7, 1, 67), (8, 2, 72), (10, 2, 75), (12, 4, 74),
          (16, 3, 75), (19, 1, 74), (20, 2, 72), (22, 2, 68), (24, 3, 67), (27, 1, 66), (28, 4, 67)]


def make_core_theme():
    """'Hollow Core' (the finale): hollow and dread-filled. A heartbeat, a creeping bass, choir, eerie detuned bells."""
    s = Song(92, 32)
    A = ["Cm", "Ab", "Fm", "G", "Cm", "Ab", "Eb", "G"]
    B = ["Ab", "Eb", "Fm", "Cm", "Ab", "Eb", "Fm", "G"]
    plan = ["Cm", "Cm", "Ab", "G"] + A + B + A + ["Cm", "Ab", "G", "G"]
    for bar, name in enumerate(plan):
        chord, root = CH[name]
        sec = "intro" if bar < 4 else "A1" if bar < 12 else "B" if bar < 20 else "A2" if bar < 28 else "outro"
        if sec in ("intro", "outro", "A1"):
            s.pad(bar * 4, [m - 12 for m in chord], 4, gain=0.6)
        else:
            choir(s, bar * 4, chord, 4, 0.9)
            s.pad(bar * 4, [m - 12 for m in chord], 4, gain=0.4)
        # Heartbeat: lub-dub every bar, quickening in the second half.
        s.kick(bar * 4, 0.75)
        s.kick(bar * 4 + 0.4, 0.5)
        if sec in ("B", "A2"):
            s.kick(bar * 4 + 2, 0.7)
            s.kick(bar * 4 + 2.4, 0.45)
        if sec != "intro":
            for e in range(4):   # Creeping bass: root, root, flat-6 lean, back.
                s.bass(bar * 4 + e, root + (0, 0, 1, -1)[e] - 12, 0.9, 0.8)
        if sec in ("A1", "B", "A2"):
            for e in range(8):
                s.hat(bar * 4 + e * 0.5 + 0.25, 0.35 if e % 2 else 0.2)
            s.snare(bar * 4 + 3, 0.35)
        # Eerie bells: a detuned pair (a ghostly beat between them).
        m = chord[(bar % 3)] + 24
        s.add("bell", bar * 4 + 1.5, (bell(mtof(m), 2.4, tau=0.9) + bell(mtof(m) * 1.012, 2.4, tau=0.9)) * 0.11, 0.5 if bar % 2 else -0.5)
        if bar in (12, 20):
            s.crash(bar * 4, 0.6)
    s.riser(19 * 4, 4, 0.5)
    s.riser(28 * 4, 8, 0.4)
    for b, d, m in CORE_A:
        s.lead(4 * 4 + b, m - 12, d * 0.95, 0.5)
        s.lead(12 * 4 + b, m - 12, d * 0.95, 0.65)
        s.lead(20 * 4 + b, m, d * 0.95, 0.45)
        s.lead(20 * 4 + b, m - 12, d * 0.95, 0.6)
    out = s.render({"pad": 0.7, "bass": 0.85, "arp": 0.5, "lead": 0.55, "bell": 0.8, "drums": 0.7, "fx": 0.5},
                   duck=0.45, reverb_send={"pad": 0.55, "lead": 0.5, "bell": 0.9, "drums": 0.2, "fx": 0.5}, delay_beats=0.75, delay_fb=0.35)
    save("Music", "core_theme", out, stereo=True, quality=6)
    print("core theme done", round(s.n / SR, 1), "s")


# ============================================================================ intro score (cutscene #1)


def make_intro():
    """Timed to intro.mp4 (24 fps): the Hollow Core's quickening pulses, the implosion, the shatter at frame 228,
    the three Star-Seeds launching at 290 and landing at 392, the title at 372, fade-out to 432."""
    d = 18.0
    L = np.zeros(N(d))
    R = np.zeros(N(d))
    fr = lambda f: (f - 1) / 24.0

    def put(sig, t, pan=0.0, gain=1.0):
        l, r = np.cos((pan + 1) * np.pi / 4) * 1.414, np.sin((pan + 1) * np.pi / 4) * 1.414
        place(L, sig * l * gain, N(t))
        place(R, sig * r * gain, N(t))

    FLASH, LAUNCH, ARRIVE = 228, 290, 392
    # A deep space drone (D) that swells toward the flash.
    dd = fr(FLASH) + 0.1
    t = T(dd)
    drone = sum(osc(mtof(m) * (1 + det), dd, "saw") for m in (26, 33, 38) for det in (-0.003, 0.003))
    drone = svf(drone * 0.1, 180 + 900 * (t / dd) ** 2, 0.8, "lp") * np.clip(t / 1.2, 0, 1) * (0.5 + 0.7 * (t / dd) ** 2)
    put(drone, 0, 0, 0.8)
    put(svf(noise(dd), 3000 + 4000 * (t / dd), 2.0) * np.clip(t / 2, 0, 1) * 0.05, 0, 0.3)
    # The pulses (same schedule as intro_build.py): heartbeat booms, closer and louder.
    tt, period, i = 1.0, 48.0, 0
    while tt < FLASH - 14:
        amp = 0.35 + 0.65 * (tt / FLASH)
        boom = mix((osc(glide(95, 36, 0.6, 5), 0.6) * env_exp(0.6, 0.18), 0), (svf(noise(0.3), 600, 0.8) * env_exp(0.3, 0.05) * 0.4, 0))
        put(sat(boom, 1.6), fr(tt) + 0.05, 0, amp * 0.9)
        put(bell(mtof(74 + (i % 3) * 2), 1.2, tau=0.4) * 0.12 * amp, fr(tt) + 0.06, 0.4 if i % 2 else -0.4)
        tt += period
        period = max(7.0, period * 0.8)
        i += 1
    # Tension riser into the implosion, then the reverse suck.
    rs = fr(FLASH) - 4.2
    rd = 4.2
    t = T(rd)
    put(svf(noise(rd), ramp(300, 7000, rd, 1.6), 1.8) * (t / rd) ** 2.5 * 0.5, rs, 0)
    put(osc(ramp(110, 440, rd, 1.4), rd, "saw") * (t / rd) ** 3 * 0.12, rs, 0)
    suck = (fft_filter(noise(0.6), lo=1500) * np.linspace(0, 1, N(0.6)) ** 3)
    put(suck * 0.6, fr(FLASH) - 0.6)
    # THE SHATTER: explosion + glassy crack + sub drop + a long ring.
    put(finish(s_explosion(np.random.default_rng(5), 0.8), 1.0) * 1.0, fr(FLASH))
    put(finish(s_break(np.random.default_rng(6), 1.3), 0.6), fr(FLASH) + 0.02, 0.3)
    put(finish(s_break(np.random.default_rng(7), 1.5), 0.6), fr(FLASH) + 0.05, -0.3)
    put(bell(mtof(62), 5.0, tau=2.5) * 0.25, fr(FLASH) + 0.1)
    put(bell(mtof(69), 5.0, tau=2.2) * 0.18, fr(FLASH) + 0.1, 0.5)
    put(finish(s_wave(np.random.default_rng(8), 0.7), 0.6), fr(FLASH) + 0.1)
    # Seeds spiral: three sparkles (teal / amber / violet), a soft choir pad (D major) underneath.
    cd = fr(ARRIVE) - fr(FLASH) + 1.5
    t = T(cd)
    for m, pan in ((62, -0.5), (66, 0.0), (69, 0.5), (74, 0.2)):
        v = osc(mtof(m), cd) + 0.4 * osc(mtof(m) * 2.001, cd) + 0.2 * osc(mtof(m) * 3, cd, "tri")
        put(v * adsr(cd, 1.2, 1.0, 0.9, 1.5) * 0.08 * (1 + 0.1 * np.sin(2 * np.pi * 4.5 * t)), fr(FLASH) + 0.8, pan)
    for k, (m, pan) in enumerate(((81, -0.6), (85, 0.0), (88, 0.6))):
        for j in range(6):
            put(bell(mtof(m + (j % 3) * 5), 0.9, tau=0.3) * 0.13, fr(FLASH) + 0.9 + k * 0.25 + j * 0.33, pan)
    # Launch: three streaks.
    for k, pan in enumerate((-0.7, 0.0, 0.7)):
        w = whoosh(np.random.default_rng(20 + k), 1.4, 300, 3000, 700, 1.2, 0.3)
        zing = osc(glide(1800, 600, 1.4, 3), 1.4) * env_exp(1.4, 0.35) * 0.15
        put((w + zing) * 0.6, fr(LAUNCH) + k * 0.12, pan)
    # Title swell (the theme's opening motif on brass + bells) and the planets lighting up.
    for m in (50, 57, 62, 66, 69):
        put(brass(m, 2.6, 2000) * 0.16, fr(372) - 0.2)
    motif = ((0, 69), (0.45, 66), (0.6, 69), (0.9, 74))
    for b, m in motif:
        put(brass(m, 0.55 if b < 0.9 else 1.4, 3200) * 0.3, fr(392) - 0.95 + b)
        put(bell(mtof(m + 12), 1.5, tau=0.6) * 0.15, fr(392) - 0.95 + b, 0.3)
    for k, (m, pan) in enumerate(((86, -0.6), (90, 0.6), (93, 0.0))):
        put(bell(mtof(m), 1.8, tau=0.6) * 0.18, fr(ARRIVE) + k * 0.15, pan)
        put(osc(glide(120, 55, 0.4), 0.4) * env_exp(0.4, 0.1) * 0.3, fr(ARRIVE) + k * 0.15, pan)
    # Reverb, then fade out with the picture (frames 412 → 432).
    h = ir(2.4, 6000, 0.02)
    out = []
    for c in (L, R):
        wet = np.fft.irfft(np.fft.rfft(c, len(c) + len(h)) * np.fft.rfft(h, len(c) + len(h)))[: len(c)]
        out.append(c + 0.35 * wet)
    out = np.vstack(out)
    fade = np.ones(out.shape[1])
    a, b = N(fr(412)), N(d)
    fade[a:b] = np.linspace(1, 0, b - a) ** 1.5
    out = np.tanh(out * fade * 1.2)
    save("Cutscenes", "intro", out * (0.9 / np.abs(out).max()), stereo=True, quality=6)
    print("intro score done")


# ============================================================================ extra sound effects
# Added later, with their own random seed, so (re)making them never changes any sound above.


def s_tell(r, p):
    """An enemy winding up an attack: a quick bright metallic glint that rises (a "shing!"), so you know to stop mashing."""
    d = 0.32
    glint = osc(ramp(1500 * p, 3100 * p, 0.09), d) * env_exp(d, 0.07, 0.003)
    ring = bell(2600 * p, d, partials=((1, 1.0, 1.0), (2.4, 0.35, 0.5), (4.1, 0.2, 0.3)), tau=0.12)
    air = fft_filter(noise(0.08, r), lo=4000) * env_exp(0.08, 0.02) * 0.15
    return reverb(mix((glint * 0.6, 0), (ring * 0.5, N(0.02)), (air, 0)), 0.3, 0.12)


def make_extra_sfx():
    r = np.random.default_rng(91)
    for i in range(3):
        save("SFX", f"tell_{i + 1}", finish(s_tell(r, 1.0 + 0.04 * (i - 1)), 0.55))
    print("extra sfx: tell")


# ============================================================================ ambience
# Seamless background loops for each world (Ambience.cs crossfades them by scene). Everything is built CIRCULARLY:
# noise is FFT-filtered (which wraps around) and every event that runs past the end wraps to the start, so the loop
# point is invisible. Stereo: the two sides get their own events, for width.

AMB_LEN = 24.0


def place_wrap(dst, src, at):
    """Adds src into dst at sample 'at', wrapping anything past the end back to the start (seamless loops)."""
    at = int(at) % len(dst)
    m = min(len(src), len(dst) - at)
    dst[at:at + m] += src[:m]
    if m < len(src):
        place_wrap(dst, src[m:], 0)
    return dst


def slow_lfo(d, rate, r, depth=1.0):
    """A smooth random wobble that loops: a few sines at whole-loop frequencies with random phases."""
    t = T(d)
    out = np.zeros(len(t))
    for k in (1, 2, 3, 5):
        f = round(rate * d * k) / d
        out += np.sin(2 * np.pi * f * t + r.uniform(0, 2 * np.pi)) / k
    return 1 + depth * out / 1.8


def amb_marsh(r):
    d = AMB_LEN
    sides = []
    for side in range(2):
        x = np.zeros(N(d))
        water = fft_filter(r.standard_normal(N(d)), lo=150, hi=900) * 0.05 * slow_lfo(d, 0.15, r, 0.6)   # Lapping water.
        x += water
        for _ in range(int(d * 2.2)):                                             # Cricket chirp trains.
            f = r.uniform(4200, 5200)
            n = r.integers(3, 6)
            chirp = np.zeros(N(0.05 * n + 0.05))
            for k in range(n):
                place(chirp, osc(f, 0.03) * env_exp(0.03, 0.012, 0.003), N(0.05 * k))
            place_wrap(x, chirp * r.uniform(0.012, 0.03), r.uniform(0, d) * SR)
        for _ in range(int(d * 0.35)):                                            # Frog croaks: low pulsed buzz.
            f = r.uniform(110, 170)
            dur = r.uniform(0.18, 0.32)
            t = T(dur)
            croak = osc(f, dur, "saw") * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * r.uniform(28, 40) * t)))
            croak = svf(croak, r.uniform(500, 800), 2.0) * adsr(dur, 0.02, 0.05, 0.8, 0.08)
            for rep in range(r.integers(1, 3)):
                place_wrap(x, croak * r.uniform(0.05, 0.1), (r.uniform(0, d) + rep * (dur + 0.12)) * SR)
        for _ in range(int(d * 0.6)):                                             # Drips / plops.
            place_wrap(x, osc(glide(r.uniform(900, 1400), 300, 0.08), 0.08) * env_exp(0.08, 0.02) * 0.04, r.uniform(0, d) * SR)
        sides.append(x)
    return sides


def amb_cinder(r):
    d = AMB_LEN
    sides = []
    for side in range(2):
        x = fft_filter(r.standard_normal(N(d)), hi=110) * 0.5 * slow_lfo(d, 0.08, r, 0.5)   # Deep rumble.
        x += fft_filter(r.standard_normal(N(d)), lo=300, hi=1200) * 0.018 * slow_lfo(d, 0.12, r, 0.8)   # Hot wind.
        for _ in range(int(d * 1.6)):                                             # Lava blubs.
            dur = r.uniform(0.08, 0.18)
            blub = osc(glide(r.uniform(160, 260), r.uniform(60, 90), dur), dur) * env_exp(dur, dur * 0.4, 0.004)
            place_wrap(x, blub * r.uniform(0.05, 0.12), r.uniform(0, d) * SR)
        for _ in range(int(d * 9)):                                               # Ember crackle.
            click = fft_filter(r.standard_normal(N(0.006)), lo=2500) * env_exp(0.006, 0.0015, 0.0005)
            place_wrap(x, click * r.uniform(0.02, 0.07), r.uniform(0, d) * SR)
        sides.append(x)
    return sides


def amb_ring(r):
    d = AMB_LEN
    notes = [79, 81, 84, 86, 88, 91, 93]                                          # A soft pentatonic for the chimes.
    sides = []
    for side in range(2):
        gust = slow_lfo(d, 0.1, r, 0.9)
        wind = svf(r.standard_normal(N(d)), 700, 0.9) * 0.05 + fft_filter(r.standard_normal(N(d)), lo=1800, hi=4500) * 0.012
        x = wind * np.clip(gust, 0.15, None)
        for _ in range(int(d * 0.45)):                                            # Distant wind chimes.
            ch = bell(mtof(notes[r.integers(len(notes))]), 2.5, tau=0.9) * 0.05
            place_wrap(x, ch, r.uniform(0, d) * SR)
        sides.append(x)
    return sides


def amb_core(r):
    d = AMB_LEN
    t = T(d)
    sides = []
    for side in range(2):
        drone = sum(a * np.sin(2 * np.pi * (round(f * d) / d) * t) for f, a in ((55, 0.5), (55.25 + side * 0.25, 0.4), (82.5, 0.25), (110, 0.12)))
        x = drone * 0.12 * slow_lfo(d, 0.05, r, 0.3)
        x += fft_filter(r.standard_normal(N(d)), lo=200, hi=700) * 0.012          # Cavern air.
        for _ in range(int(d * 0.5)):                                             # Crystal shimmer.
            f = mtof(r.choice([88, 91, 95, 98, 100]))
            place_wrap(x, bell(f, 3.0, tau=1.2) * 0.022, r.uniform(0, d) * SR)
        sides.append(x)
    return sides


def make_ambience():
    r = np.random.default_rng(77)   # Its own seed: regenerating these never changes any other sound.
    for name, fn in (("marsh", amb_marsh), ("cinder", amb_cinder), ("ring", amb_ring), ("core", amb_core)):
        left, right = fn(r)
        peak = max(np.abs(left).max(), np.abs(right).max())
        save("Ambience", f"amb_{name}", (left * 0.6 / peak, right * 0.6 / peak), stereo=True, quality=4)
        print("ambience", name)


if __name__ == "__main__":
    only = sys.argv[2:] or ["sfx", "menu", "rocket", "intro", "islands", "ambience"]
    if "sfx" in only:
        make_sfx()
    if "sfx" in only or "extra" in only:
        make_extra_sfx()
    if "menu" in only:
        make_menu_theme()
    if "rocket" in only:
        make_rocket_theme()
    if "intro" in only:
        make_intro()
    if "islands" in only or "marsh" in only:
        make_marsh_theme()
    if "islands" in only or "cinder" in only:
        make_cinder_theme()
    if "islands" in only or "ring" in only:
        make_ring_theme()
    if "islands" in only or "core" in only:
        make_core_theme()
    if "ambience" in only:
        make_ambience()
    os.rmdir(TMP)
