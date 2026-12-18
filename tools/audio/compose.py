#!/usr/bin/env python3
"""Synthesize Starfall's original score and effects. Requires Python 3.10+ and numpy."""
import argparse
import io
import wave
from functools import lru_cache
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2] / "three/assets/Audio"
RATE = 32000
TAU = 2 * np.pi
BEAT = .5
BARS = 32
RNG = np.random.default_rng(240818)


def time(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def env(t, attack, release):
    """Raised-cosine ramps, with a zero at both ends of the buffer."""
    def ease(x):
        return .5 - .5 * np.cos(np.pi * np.clip(x, 0, 1))
    return ease(t / attack) * ease((t[-1] - t) / release)


def wind(t, cutoff):
    """A smooth moving-average noise generator, used for breath and air."""
    n = max(2, int(RATE / cutoff))
    noise = RNG.standard_normal(len(t) + n).cumsum()
    return (noise[n:] - noise[:-n]) / np.sqrt(n)


def pitch(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def sweep(t, start, end, glide):
    """Phase for a frequency that falls or rises exponentially toward end."""
    return TAU * (end * t + (start - end) * glide * (1 - np.exp(-t / glide)))


@lru_cache(maxsize=256)
def voice(instrument, note, duration):
    t = time(duration)
    f = pitch(note)
    p = TAU * f * t
    if instrument == "glass":
        # Long prismatic overtones over a soft wooden attack.
        y = np.sin(p) + .34 * np.sin(p * 2.003) * np.exp(-5*t)
        y += .12 * np.sin(p * 3.97) * np.exp(-12*t)
        y += .1 * np.sin(p * 5.17) * np.exp(-35*t)
        return y * env(t, .0035, .07) * np.exp(-4.2*t)
    if instrument == "harp":
        y = np.sin(p) + .36 * np.sin(2*p + .3) + .16*np.sin(3*p + .25)
        y += .18*np.sin(4.01*p) * np.exp(-9*t) + .1*wind(t, 2500)*np.exp(-75*t)
        return y * env(t, .003, .09) * np.exp(-5*t)
    if instrument == "string":
        bow = np.sin(t*TAU*4.9 + note) * .11
        y = .43*np.sin(p*.997 + bow) + .47*np.sin(p*1.003 - bow)
        y += .49*np.sin(p) + .25*np.sin(2*p) + .12*np.sin(3*p)
        return y * env(t, .39, .79) * (.86 + .14*np.sin(t*3.8))
    if instrument == "reed":
        p = sweep(t, f*.964, f, .031) + .23*np.sin(5.1*t*TAU)*np.minimum(1, t*4)
        y = np.sin(p) + .24*np.sin(2*p) + .087*np.sin(3*p)
        y += .035*wind(t, 2300) * (1 + 2*np.exp(-12*t))
        return y * env(t, .048, .16) * (.9 + .1*np.cos(5.3*t*TAU))
    if instrument == "drum":
        y = np.sin(sweep(t, f*2.5, f, .041)) + .26*np.sin(1.49*p)
        y += .46*wind(t, 1540)*np.exp(-68*t)
        return y * env(t, .0018, .091)*np.exp(-7*t)
    if instrument == "wood":
        y = .48*wind(t, 2600) + .5*np.sin(p) + .36*np.sin(2.8*p)
        return y * env(t, .0012, .038)*np.exp(-54*t)
    raise ValueError(instrument)


def score():
    """Airs above the Viaduct • 32 bars in D Dorian, at 120 BPM."""
    track = np.zeros((round(BARS * BEAT * 4 * RATE), 2))
    # Bass, third, fifth, top voice. Borrow Bb and resolve via a suspended A.
    chords = {
        "d": (38, 53, 57, 64), "f": (41, 57, 60, 62),
        "g": (43, 55, 59, 62), "e": (40, 55, 59, 62),
        "b": (34, 53, 57, 62), "c": (36, 52, 55, 62),
        "a": (33, 52, 55, 62), "h": (35, 53, 57, 62),
    }
    harmony = "dfgedbca" + "dfgegfca" + "bcdghfca" + "dfgedbca"
    # One phrase per bar, with rests to leave the warnings clear.
    tune = [
        [(0,74,1.4), (1.5,76,.48), (2,77,1.86)],
        [(0,81,.9), (1.5,79,.45), (2,77,1.5)],
        [(.5,74,.4), (1,71,1.1), (2.5,67,1.28)],
        [(0,71,.46), (.5,74,1.5), (2.5,76,.86)],
        [(0,77,1.86), (2,76,.42), (2.5,74,.42), (3,69,.83)],
        [(.5,65,.85), (1.5,69,.43), (2,74,1.62)],
        [(0,72,1.38), (1.5,67,.42), (2,64,1.82)],
        [(0,69,1.4), (1.5,74,.5), (2,76,1.56)]
    ]
    answer = [
        [(0,69,1.84), (2,77,1.59)],
        [(.5,76,.43), (1,74,.91), (2.5,72,1.23)],
        [(0,69,.46), (.5,74,1.43), (2,77,.86), (3.5,76,.39)],
        [(0,74,2.6)],
        [(0,71,.71), (1,74,.88), (2,77,1.48)],
        [(0,81,1.33), (1.5,84,.43), (2,81,1.8)],
        [(0,79,.9), (1,76,.83), (2,74,1.74)],
        [(0,69,1.7), (2.5,64,.96)],
    ]

    def play(at, instrument, note, length, strength, pan):
        samples = voice(instrument, note, length*BEAT)
        stereo = samples[:, None] * strength * np.sqrt([1-pan, 1+pan])
        start = round(at * RATE * BEAT) % len(track)
        room = min(len(track) - start, len(samples))
        track[start:start+room] += stereo[:room]
        track[:len(stereo)-room] += stereo[room:]

    for bar, letter in enumerate(harmony):
        start = 4 * bar
        section = bar // 8
        bass, third, fifth, top = chords[letter]
        for note, pan in zip((bass, bass+12, third, fifth, top), (0, .13, -.55, .51, -.16)):
            play(start-.24, "string", note, 5.1, .145 if note == bass else .062, pan)
        play(start, "harp", bass, 2.5, .42, -.07)
        play(start+2.5, "harp", bass+7, 1.74, .21, .11)
        pattern = (third, fifth, top, third+12, fifth, top, bass+12, fifth)
        for i, note in enumerate(pattern):
            if (section == 0 and i in (2,4,7)) or (bar >= 30 and i >= 4):
                continue
            play(start+i*.5, "harp", note + (12 if section == 2 else 0), 1.77,
                 .22 if i in (0,3,6) else .129, -.41 if i%2 == 0 else .38)
        if bar < 8 or bar in (11, 15, 19, 23, 27, 31):
            for step, note in ((.5,top), (2,fifth+12), (3.5,third+12)):
                play(start+step, "glass", note+12, 2.33, .127, .54)
        if 4 <= bar < 30:
            for step, n, amp in ((0,38,.43), (1.5,45,.25), (3,38,.32)):
                play(start+step, "drum", n, 1.3, amp, .03)
            for step in ((1,2.5) if bar < 8 else (.75,1,2.5,3.75)):
                play(start+step, "wood", 74 if step == 1 else 69, .39, .127, -.53)
        if 8 <= bar < 30:
            line = answer if section == 2 else tune
            for step, note, beats in line[bar % 8]:
                play(start+step, "reed", note-12, beats+.32, .19, -.17)
                if bar >= 24:
                    play(start+step, "glass", note, beats+.23, .107, .29)

    # Periodic, cross-channel hall reflections carry the final bar into bar one.
    dry = track.copy()
    for delay, gain in ((.047,.13), (.082,.1), (.157,.082), (.25,.13), (.375,.17),
                        (.5,.115), (.694,.051), (.79,.062), (1.143,.038), (1.538,.023)):
        track += np.roll(dry[:, ::-1], round(delay*RATE), axis=0)*gain
    return np.tanh(track * .88)


def effects():
    t = time(.34)
    chime = np.sin(sweep(t, 1436, 307, .047)) + .31*np.sin(sweep(t, 2347, 615, .056))
    dust = wind(t, 4800) - wind(t, 1450)*.46
    yield "bolt", (.65*chime*np.exp(-14*t) + .29*dust*np.exp(-16*t)) * env(t,.002,.07)

    t = time(.47)
    air = wind(t, 2050) + .26*wind(t, 7200)
    y = air * env(t,.076,.35) + .66*np.sin(sweep(t, 410, 87, .102))*env(t,.019,.43)
    yield "dash", np.tanh(y*.77)*env(t,.008,.027)

    t = time(.38)
    impact = np.sin(sweep(t, 312, 49, .042)) + .69*wind(t, 1580)*np.exp(-8*t)
    yield "hurt", np.tanh(impact*1.65)*env(t,.002,.074)*np.exp(-10*t)

    t = time(1.25)
    fall = np.sin(sweep(t, 471, 72, .31)) + .52*np.sin(sweep(t, 662, 109, .282))
    yield "fall", (fall*.75 + .38*wind(t, 726))*env(t,.006,.53)*np.exp(-2.65*t)

    def signal(notes, duration, instrument="glass"):
        y = np.zeros_like(time(duration))
        for start, note, amp in notes:
            i = round(start * RATE)
            y[i:] += amp * voice(instrument, note, (len(y)-i)/RATE)
        return y

    sparks = signal([(0,93,.82),(.052,86,.47)], .201)
    yield "spark", sparks + .35*voice("wood", 57, .201)
    t = time(.685)
    breakage = signal([(0,86,1),(.024,84,.52),(.107,77,.37),(.201,69,.25)], .685)
    shards = wind(t, 6040) * env(t,.004,.31) * np.exp(-9*t)
    yield "shatter", .55*breakage + .52*shards + .73*voice("drum", 45, .685)
    yield "switch", signal([(0,62,1),(.076,69,.84),(.16,74,.9),(.28,76,.5)], 1.04)
    yield "upgrade", signal([(i*.067,n,1-.06*i) for i,n in enumerate((62,65,69,72,76,81,86))], 1.41)
    t = time(1.98)
    fanfare = signal([(0,50,.8),(0,57,.5),(.01,69,.7),(.18,74,.9),
                      (.26,77,.6),(.5,69,.63),(.5,74,.7),(.5,81,.85),(.69,86,.52)], 1.98)
    yield "finish", fanfare + .37*voice("string",62,t[-1]+1/RATE)
    t = time(.394)
    warn = np.sin(TAU*581*t) + .39*np.sin(TAU*829*t) + .28*np.sin(TAU*1162*t)
    pulse = np.exp(-21*t) + np.exp(-22*np.abs(t-.158))
    yield "warning", warn * env(t,.003,.046)*pulse
    yield "click", signal([(0,74,1),(.027,81,.59)], .137, "wood")

    # Nova. A low D pressure wave under an ascending, suspended cluster.
    # Stagger the high partials so the initial hit stays clear.
    t = time(.96)
    pulse = sweep(t, 515, pitch(38), .025)
    wavefront = np.sin(pulse) + .32*np.sin(2*pulse) + .51*wind(t, 870)
    wavefront = np.tanh(wavefront*1.6)*env(t,.004,.35)*np.exp(-6.4*t)
    mist = wind(t, 5100) * env(t,.09,.85) * np.exp(-4*t)
    stars = signal([(.018,74,.35),(.057,81,.31),(.096,88,.27),(.147,86,.19),
                    (.233,93,.12),(.355,98,.08)], .96)
    yield "nova", wavefront + .28*mist + stars

    # Cleave. A broad rush gives way to a narrow whistle, then a struck
    # metal note with inharmonic modes that decay at different rates.
    t = time(.51)
    air = wind(t, 1270) + .36*wind(t, 6250)
    passby = np.sin(sweep(t, 1030, 191, .073)) * np.exp(-((t-.074)/.048)**2)
    cut = np.tanh(.78*air + passby) * env(t,.068,.433)
    cut *= np.exp(-((t-.069)/.092)**2)
    ring = time(.395)
    steel = sum(gain*np.sin(TAU*f*ring)*np.exp(-loss*ring)
                for f, gain, loss in ((787,.52,7), (1197,.35,11), (1834,.26,15), (3270,.18,25)))
    cut[-len(ring):] += steel*env(ring,.0018,.132)
    yield "cleave", cut

    # Ward. Four soft bell tones settle into open fifths over a low octave.
    t = time(.89)
    shield = .17*wind(t, 960)*env(t,.021,.7)*np.exp(-10*t)
    for start, note, gain in ((0,50,.55),(.014,57,.42),(.069,62,.52),(.126,69,.27)):
        i = round(start*RATE)
        u = t[:len(t)-i]
        p = sweep(u, pitch(note)*.935, pitch(note), .018)
        bell = np.sin(p) + .33*np.sin(2.008*p) + .15*np.sin(3.03*p)*np.exp(-7*u)
        shield[i:] += gain*bell*env(u,.012,.24)*np.exp(-3.85*u)
    yield "ward", shield

    # The short release leaves a gap even at the archer's full rate.
    def flight(ratio):
        t = time(.186)
        snap = wind(t, 7400) * np.exp(-131*t)
        string = np.sin(sweep(t, 619*ratio, 293*ratio, .008))*np.exp(-44*t)
        whistle = np.sin(sweep(t, 2170*ratio, 548*ratio, .064))
        slip = (.44*whistle + .56*wind(t, 4720))*np.exp(-((t-.047)/.039)**2)
        return np.tanh(.51*snap + .67*string + slip)*env(t,.001,.077)

    yield "arrow", flight(1)
    volley = signal([(.036,74,.19),(.123,81,.16),(.195,86,.11)], .48)
    for start, ratio, gain in ((0,.76,.9),(.041,.89,.7),(.094,1.09,.82),(.157,1.18,.63)):
        i = round(start*RATE)
        shot = flight(ratio)
        volley[i:i+len(shot)] += gain*shot
    yield "volley", volley

    # Blink. Pull a breath of air up three octaves, then resolve into
    # a glassy D and A above Nova's low wave. The last D is a faint echo.
    t = time(.44)
    p = sweep(t, pitch(50), pitch(86), .035)
    air = wind(t, 5400)
    rush = np.sin(p) + .35*np.sin(1.501*p) + .27*(air - np.roll(air, 6))
    blink = np.tanh(rush)*env(t,.016,.08)*np.exp(-((t-.045)/.033)**2)
    for start, note, gain in ((.079,86,.68), (.093,93,.35), (.162,86,.12)):
        i = round(start*RATE)
        u = t[:len(t)-i]
        p = TAU*pitch(note)*u
        ice = np.sin(p) + .31*np.sin(2.012*p)*np.exp(-13*u)
        ice += .14*np.sin(3.49*p)*np.exp(-36*u)
        blink[i:] += gain*ice*env(u,.002,.09)*np.exp(-10.8*u)
    yield "blink", blink


def encode(samples, peak):
    data = np.rint(samples * (32767 * peak / np.max(np.abs(samples)))).astype("<i2")
    file = io.BytesIO()
    with wave.open(file, "wb") as stream:
        stream.setframerate(RATE)
        stream.setsampwidth(2)
        stream.setnchannels(1 if data.ndim == 1 else data.shape[1])
        stream.writeframes(data.tobytes())
    return file.getvalue(), data


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Verify shipped files without rewriting")
    args = parser.parse_args()
    if not args.check:
        ROOT.mkdir(parents=True, exist_ok=True)

    for name, data in [("music", score()), *effects()]:
        peak = {"music":.5, "bolt":.68, "dash":.26, "blink":.42, "click":.57,
                "spark":.29, "shatter":.61, "warning":.62,
                "nova":.64, "cleave":.47, "ward":.67, "arrow":.28, "volley":.62}.get(name,.79)
        encoded, pcm = encode(data, peak)
        path = ROOT / (name + ".wav")
        if args.check:
            with wave.open(str(path), "rb") as original:
                assert original.getframerate() == RATE and original.getsampwidth() == 2, name
                assert original.getnchannels() == (2 if name == "music" else 1), name
                assert original.getnframes() == len(data), name
                old = np.frombuffer(original.readframes(len(data)), dtype="<i2").astype(np.int32)
                # Different CPUs may round transcendental functions a ULP apart.
                assert np.max(np.abs(old - pcm.ravel())) <= 1, f"{name} is stale"
        else:
            path.write_bytes(encoded)
        vals = pcm.astype(float)/32768
        rms = np.sqrt(np.mean(vals**2))
        assert .01 < rms < .5 and np.max(np.abs(vals)) < .9, name
        if name == "music":
            assert len(vals) == RATE*64 and np.max(np.abs(vals[0]-vals[-1])) < .015
        else:
            assert vals[0] == vals[-1] == 0, name
        print(f"{name:8s} {len(data)/RATE:6.3f}s  RMS {20*np.log10(rms):6.1f} dBFS")


if __name__ == "__main__":
    main()
