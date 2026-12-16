"""Synthesises the per-theme sound effects in Assets/Resources/Sfx/<theme>/<name>.wav.

Run from the project root:  python Tools/make_sfx.py            (needs numpy and scipy)
Melodic sounds (pass, close, diamond, rush) are written in C; ThemeSfx.cs shifts them to the key of the song.
To use a recorded or AI-made sound instead, put it in the same folder with the same name and delete the .wav.
"""
import os, sys
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, fftconvolve

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else "Assets/Resources/Sfx"
rng = np.random.default_rng(1)
C5, TAU = 523.25, 2 * np.pi

# ---------- building blocks ----------
def t(d): return np.arange(int(SR * d)) / SR
def env(x, attack, decay): return np.minimum(1, x / max(attack, 1e-4)) * np.exp(-x / decay)
def noise(d): return rng.uniform(-1, 1, int(SR * d))
def filt(x, kind, f): return sosfilt(butter(2, f, kind, fs=SR, output="sos"), x)
def lp(x, f): return filt(x, "lowpass", f)
def hp(x, f): return filt(x, "highpass", f)
def bp(x, lo, hi): return filt(x, "bandpass", (lo, hi))
def sweep(f0, f1, d, curve=1.0):
    k = np.linspace(0, 1, int(SR * d)) ** curve
    return np.sin(TAU * np.cumsum(f0 * (f1 / f0) ** k) / SR)
def mix(*parts):
    """parts = (signal, start seconds, gain)"""
    n = max(int(s * SR) + len(x) for x, s, g in parts)
    out = np.zeros(n)
    for x, s, g in parts:
        i = int(s * SR); out[i:i + len(x)] += x * g
    return out
def room(x, size=0.35, wet=0.2, bright=5000):
    tail = lp(noise(size) * np.exp(-t(size) / (size / 4)), bright)
    tail /= np.sqrt((tail ** 2).sum()) + 1e-9
    y = fftconvolve(np.concatenate([x, np.zeros(int(SR * size))]), tail)[:len(x) + int(SR * size)]
    y[:len(x)] = y[:len(x)] * wet + x
    y[len(x):] *= wet
    return y
def partials(f, d, parts):
    x = t(d)
    return sum(g * np.sin(TAU * f * r * x) * np.exp(-x / dec) for r, g, dec in parts) * np.minimum(1, x * 500)
def fm(f, d, ratio, index, dec, idec):
    x = t(d)
    return np.sin(TAU * f * x + index * np.exp(-x / idec) * np.sin(TAU * f * ratio * x)) * env(x, .002, dec)
def string(f, d, damp=.996, bright=.5):
    n = int(SR / f) + 1; buf = lp(rng.uniform(-1, 1, n), 2000 + 9000 * bright); out = np.empty(int(SR * d))
    for i in range(len(out)):
        out[i] = buf[i % n]; buf[i % n] = damp * .5 * (buf[i % n] + buf[(i + 1) % n])
    i = np.arange(len(out)) * f * (n - .5) / SR  # exact tuning: the loop above only does whole samples
    out = np.interp(i, np.arange(len(out)), out, right=0)
    return out / (abs(out).max() + 1e-9)
def thump(f0=130, f1=42, d=.35, dec=.1): return sweep(f0, f1, d, .5) * env(t(d), .001, dec)
def click(d=.012, f=3000): return hp(noise(d), f) * np.exp(-t(d) / .003)
def grains(d, count, make, spread=1.6):
    """count small sounds scattered over d seconds, dense at the start"""
    return mix(*[(make(), d * rng.random() ** spread, rng.uniform(.3, 1) * (1 - .6 * i / count)) for i in range(count)])

# ---------- instruments: one note at frequency f ----------
harp    = lambda f: room(string(f, .7, .995, .6), .4, .25)
bell    = lambda f: room(partials(f, .9, [(1, .6, .3), (2.76, .35, .2), (5.4, .2, .1), (8.9, .1, .05)]), .5, .3, 9000)
marimba = lambda f: room(partials(f, .45, [(1, 1, .13), (3.9, .35, .05), (9.2, .12, .02)]), .25, .15)
steel   = lambda f: room(partials(f, .6, [(1, .8, .2), (2, .6, .16), (3.01, .3, .1), (4.1, .15, .06)]) * (1 + .15 * np.sin(TAU * 7 * t(.6))), .3, .2)
glass   = lambda f: room(fm(f, .6, 3.5, 2.2, .16, .06) + .3 * fm(f * 2, .6, 1.41, 1, .1, .05), .5, .3)
def alien(f):
    x = t(.5); bend = f * (1 - .25 * np.exp(-x / .022)) * (1 + .012 * np.sin(TAU * 11 * x))
    ph = TAU * np.cumsum(bend) / SR
    return room((np.sin(ph + 1.6 * np.exp(-x / .07) * np.sin(ph * 2)) + .25 * np.sin(ph * 3.02) * np.exp(-x / .05)) * env(x, .004, .14), .45, .3)
def drop(f):
    x = t(.4); fr = f * (1 + .9 * np.minimum(1, x / .05)) / 1.9
    return room(np.sin(TAU * np.cumsum(fr) / SR) * env(x, .003, .09) + .35 * partials(f, .4, [(1, 1, .14)]), .5, .3, 3500)
oud     = lambda f: room(string(f, .6, .99, .35) + .3 * string(f * 1.003, .6, .99, .3), .25, .15)
def pop(f):
    x = t(.35); fr = f * (.55 + .45 * np.minimum(1, x / .018))
    return room(np.sin(TAU * np.cumsum(fr) / SR) * env(x, .001, .075) + .3 * partials(f * 2, .35, [(1, 1, .1), (3, .3, .04)]), .2, .12)
def ghost(f):
    x = t(.8); det = partials(f, .8, [(1, .6, .25), (2.01, .3, .18), (3.03, .2, .1), (5.2, .12, .05)]) + .5 * partials(f * 1.012, .8, [(1, .6, .25)])
    return room(det * (1 + .25 * np.sin(TAU * 6 * x)), .7, .4, 3000)

# ---------- what a wall is made of: how it breaks ----------
crystal_bit = lambda lo, hi: (lambda: partials(rng.uniform(lo, hi), .25, [(1, 1, .05), (2.7, .4, .03)]))
wood_bit    = lambda: bp(noise(.05), 500, 2600) * np.exp(-t(.05) / .01)
stone_bit   = lambda: bp(noise(.06), 200, 1500) * np.exp(-t(.06) / .014)
bubble_bit  = lambda: sweep(rng.uniform(300, 900), rng.uniform(1000, 2200), .06) * env(t(.06), .004, .02)
zap_bit     = lambda: sweep(rng.uniform(2500, 6000), rng.uniform(150, 500), .08, .5) * env(t(.08), .001, .025)
pop_bit     = lambda: sweep(rng.uniform(350, 700), rng.uniform(900, 1500), .04) * env(t(.04), .001, .012)

def smash(body, bits, count, length, crunch=(900, 6000), low=1.0):
    hit = bp(noise(.14), *crunch) * np.exp(-t(.14) / .03)
    return room(mix((click(), 0, .7), (thump(), 0, low), (hit, 0, .9), (body, 0, .5), (grains(length, count, bits), .02, .55)), .3, .16)

def whoosh(d, lo, hi, tone=0):
    x = t(d); k = x / d
    out = (bp(noise(d), lo, (lo + hi) / 2) * (1 - k) + bp(noise(d), (lo + hi) / 2, hi) * k) * np.sin(np.pi * k) ** 1.5
    return out + (tone * sweep(lo, hi, d) * np.sin(np.pi * k) if tone else 0)

def rise(inst, extra):
    """Rush start: a run up the minor pentatonic, a riser underneath and a hit at the top"""
    steps = [0, 3, 5, 7, 10, 12, 15, 19]
    notes = [(inst(C5 / 2 * 2 ** (s / 12)), i * .062, .5 + i * .05) for i, s in enumerate(steps)]
    x = t(.55); riser = hp(noise(.55), 1500) * (x / .55) ** 3
    top = len(steps) * .062
    return mix(*notes, (riser, 0, .25), (thump(150, 45, .5, .16), top, .9), (inst(C5 * 2), top, .8), (inst(C5 * 1.5), top, .5), (extra, top, .4))

def death(inst, breaking):
    fall = sweep(520, 70, .6, .6) * env(t(.6), .004, .22)
    return mix((breaking, 0, 1), (fall, .02, .45), (inst(C5 / 4), .05, .5), (inst(C5 / 4 * 2 ** (-1 / 12)), .16, .45), (thump(90, 30, .6, .2), .03, .8))

THEMES = {
    "Theme (1)": dict(inst=harp, hi=bell, smash=lambda: smash(bell(220)[:SR // 2], crystal_bit(1200, 4200), 16, .45),
                      move=lambda: whoosh(.17, 400, 2600), morph=lambda: mix((fm(330, .22, 2, 3, .07, .04), 0, 1), (whoosh(.15, 900, 4000), 0, .4))),
    "Theme (2)": dict(inst=bell, hi=bell, smash=lambda: smash(partials(1800, .3, [(1, .6, .05), (2.3, .5, .04), (3.9, .4, .03)]), crystal_bit(2600, 8000), 26, .5, (2500, 11000), .8),
                      move=lambda: whoosh(.18, 1400, 7000), morph=lambda: mix((partials(1568, .25, [(1, .7, .06), (2.76, .5, .04)]), 0, 1), (click(.02, 5000), 0, .8))),
    "Theme (3)": dict(inst=steel, hi=steel, smash=lambda: smash(wood_bit(), wood_bit, 24, .4, (350, 3200), 1.1),
                      move=lambda: whoosh(.2, 250, 1500), morph=lambda: mix((marimba(392), 0, .8), (wood_bit(), 0, .8), (wood_bit(), .05, .5))),
    "Theme (4)": dict(inst=glass, hi=glass, smash=lambda: smash(fm(95, .5, 1.41, 6, .14, .12), zap_bit, 8, .35, (500, 5000), 1.25),
                      move=lambda: whoosh(.2, 180, 1900, .25), morph=lambda: fm(180, .28, 1.5, 7, .08, .09)),
    "Theme (5)": dict(inst=alien, hi=alien, smash=lambda: smash(sweep(1900, 90, .3, .4) * env(t(.3), .001, .09), lambda: zap_bit() if rng.random() < .5 else bubble_bit(), 16, .42, (700, 5500), 1.15),
                      move=lambda: whoosh(.16, 500, 2800) * .7 + .35 * sweep(420, 980, .16) * np.sin(np.pi * t(.16) / .16),
                      morph=lambda: mix((sweep(260, 900, .13, 2) * env(t(.13), .004, .06), 0, 1), (sweep(1300, 520, .12) * env(t(.12), .003, .04), .06, .6))),
    "Theme (6)": dict(inst=drop, hi=drop, smash=lambda: lp(smash(sweep(500, 80, .35) * env(t(.35), .003, .1), bubble_bit, 26, .6, (250, 2600), 1.2), 5200),
                      move=lambda: lp(whoosh(.22, 200, 1400), 2200), morph=lambda: mix((bubble_bit(), 0, 1), (bubble_bit(), .05, .8), (bubble_bit(), .09, .6))),
    "Theme (7)": dict(inst=oud, hi=marimba, smash=lambda: smash(stone_bit(), stone_bit, 30, .5, (250, 2400), 1.3),
                      move=lambda: whoosh(.22, 700, 4200) * .9, morph=lambda: mix((stone_bit(), 0, 1), (stone_bit(), .045, .8), (thump(200, 90, .12, .04), 0, .8))),
    "Theme (8)": dict(inst=pop, hi=pop, smash=lambda: smash(pop(C5), lambda: pop_bit() if rng.random() < .6 else crystal_bit(1800, 4500)(), 18, .36, (1200, 7000), .75),
                      move=lambda: whoosh(.14, 900, 3800) * .6 + .4 * sweep(600, 1250, .14) * np.sin(np.pi * t(.14) / .14),
                      morph=lambda: mix((pop_bit(), 0, 1), (pop_bit(), .055, .9))),
    "Theme (9)": dict(inst=ghost, hi=ghost, smash=lambda: smash(partials(140, .5, [(1, .6, .12), (2.4, .5, .08), (4.1, .3, .05)]), lambda: wood_bit() if rng.random() < .6 else stone_bit(), 20, .45, (300, 2800), 1.2),
                      move=lambda: whoosh(.26, 300, 1300, .12), morph=lambda: mix((wood_bit(), 0, 1), (wood_bit(), .04, .8), (wood_bit(), .075, .9))),
}

# How loud each sound should feel (RMS of its loudest 50 ms), so every theme sits at the same level
LEVEL = dict(**{"pass": .2, "close": .18}, smash=.3, move=.1, morph=.16, diamond=.16, rush=.26, death=.3)

def save(theme, name, x):
    x = hp(np.asarray(x, float), 35)
    x[-int(SR * .015):] *= np.linspace(1, 0, int(SR * .015))
    w = int(SR * .05); p = np.convolve(x ** 2, np.ones(w) / w, "same").max() ** .5
    x = np.tanh(x * LEVEL[name] / p * 1.05) * .95
    quiet = np.nonzero(abs(x) > .0015)[0]; x = x[quiet[0]:quiet[-1] + 1]
    x[-int(SR * .004):] *= np.linspace(1, 0, int(SR * .004))
    os.makedirs(f"{OUT}/{theme}", exist_ok=True)
    wavfile.write(f"{OUT}/{theme}/{name}.wav", SR, (x * 32767).astype(np.int16))

for theme, s in THEMES.items():
    inst, hi = s["inst"], s["hi"]
    save(theme, "pass", mix((inst(C5), 0, 1), (inst(C5 * 2), 0, .22)))
    save(theme, "close", mix((hi(C5 * 2), 0, .8), (hi(C5 * 3), .045, .6)))
    save(theme, "diamond", mix((hi(C5 * 2), 0, .7), (partials(C5 * 4, .4, [(1, .5, .1), (2, .25, .06)]), .02, .6)))
    save(theme, "rush", rise(inst, s["smash"]()))
    save(theme, "smash", s["smash"]())
    save(theme, "death", death(inst, s["smash"]()))
    save(theme, "move", s["move"]())
    save(theme, "morph", s["morph"]())
print("done", OUT)
