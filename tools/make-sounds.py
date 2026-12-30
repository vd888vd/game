#!/usr/bin/env python3
"""Собирает звуки игры в WAV по тем же нотам, что звучат в веб-версии. Запуск: python3 tools/make-sounds.py"""
import math, os, struct, wave

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Audio')

def shape(kind, p):
    p %= 1.0
    if kind == 'sine': return math.sin(2 * math.pi * p)
    if kind == 'square': return 1.0 if p < .5 else -1.0
    if kind == 'sawtooth': return 2 * p - 1
    return 1 - 4 * abs((p + .25) % 1 - .5)  # triangle

def tone(f, d=.12, kind='sine', vol=.12, to=None, delay=0.0):
    return dict(f=f, d=d, kind=kind, vol=vol, to=to or f, delay=delay)

def render(tones, length=None, loop=False, gain=2.6):
    n = int(RATE * (length or max(t['delay'] + t['d'] for t in tones) + .02))
    buf = [0.0] * n
    for t in tones:
        phase, start, total = 0.0, int(t['delay'] * RATE), int(t['d'] * RATE)
        for i in range(total):
            u = i / total
            phase += t['f'] * (t['to'] / t['f']) ** u / RATE
            if t.get('soft'):  # музыка: плавное начало за 20 мс
                a = min(1.0, i / (RATE * .02))
                env = t['vol'] * a if a < 1 else t['vol'] * (.0001 / t['vol']) ** ((i / RATE - .02) / (t['d'] - .02))
            else:
                env = t['vol'] * (.001 / t['vol']) ** u * min(1.0, i / 60)
            j = start + i
            if j >= n:
                if not loop: break
                j %= n
            buf[j] += shape(t['kind'], phase) * env
    return [max(-1.0, min(1.0, x * gain)) for x in buf]

def save(name, samples):
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(b''.join(struct.pack('<h', int(x * 32767)) for x in samples))

SCALE = [392, 440, 523, 587, 659, 784, 880, 1047, 1175, 1319]
SOUNDS = {
    'swap': [tone(320, .08, 'sine', .08, 460)],
    'bad': [tone(200, .16, 'square', .04, 130)],
    'tick': [tone(900, .04, 'square', .03)],
    'rocket': [tone(280, .3, 'sawtooth', .05, 1500)],
    'crack': [tone(240, .09, 'square', .06, 90)],
    'goal': [tone(1175, .1, 'sine', .05)],
    'boom': [tone(150, .4, 'triangle', .3, 35), tone(90, .3, 'square', .06, 30)],
    'fly': [tone(500, .45, 'sine', .07, 1100)],
    'star': [tone(f, .16, 'triangle', .1, f, i * .05) for i, f in enumerate([523, 659, 784, 1047])],
    'win': [tone(f, .25, 'triangle', .13, f, i * .1) for i, f in enumerate([523, 659, 784, 1047, 1319])],
    'lose': [tone(f, .28, 'triangle', .1, f, i * .16) for i, f in enumerate([392, 330, 262])],
}
for i, f in enumerate(SCALE):
    SOUNDS['match%d' % i] = [tone(f, .2, 'triangle', .14), tone(f * 2, .18, 'sine', .06, f * 2, .05)]

def music():
    """Тихий перебор: 32 доли по 260 мс, четыре аккорда по кругу."""
    chords = [[262, 330, 392, 523], [220, 330, 440, 523], [175, 349, 440, 523], [196, 294, 392, 587]]
    tune = [2, 3, 1, 2, 3, 2, 0, 1, 3, 2, 1, 3, 2, 1, 2, 0]
    out = []
    for beat in range(32):
        c, b, at = chords[beat >> 3], beat % 8, beat * .26
        def note(f, d, v, kind): out.append(dict(tone(f, d, kind, v, f, at), soft=True))
        note(c[2 if b % 2 else 1], .35, .014, 'triangle')
        if b % 4 == 0: note(c[0] / 2, .9, .035, 'sine')
        if b in (0, 3, 4, 6): note(c[tune[(beat >> 1) % 16]] * 2, .6, .022, 'sine')
    return out

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for name, tones in SOUNDS.items(): save(name, render(tones))
    save('music', render(music(), 32 * .26, loop=True))
