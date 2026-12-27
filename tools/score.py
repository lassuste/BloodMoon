"""Render the original BloodMoon loops offline. Requires NumPy, SciPy and ffmpeg."""
import subprocess
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt

RATE = 24000
rng = np.random.default_rng(152)
assets = Path(__file__).resolve().parents[1] / "desktop/assets"


def render(name, samples):
    stereo = np.stack((samples, 0.8*samples+0.2*np.roll(samples, 343)), axis=1)
    pcm = (stereo * (0.73/np.max(np.abs(stereo)))).astype("<f4")
    subprocess.run(["ffmpeg", "-v", "error", "-f", "f32le", "-ar", str(RATE), "-ac", "2",
                    "-i", "-", "-c:a", "libvorbis", "-q:a", "4", "-y", str(assets / (name+".ogg"))],
                   input=pcm.tobytes(), check=True)


def music():
    song = np.zeros(48*RATE)
    def note(at, pitch, duration, level, pad=False):
        t = np.arange(round(duration*RATE))/RATE
        phase = 2*np.pi*440*2**((pitch-69)/12)*t
        if pad:
            env = np.sin(np.pi*t/duration)**1.5
            wave = np.sin(phase)+0.4*np.sin(phase*1.003)+0.14*np.sin(2*phase)
        else:
            env = (1-np.exp(-150*t))*np.exp(-1.7*t)*np.minimum(1, (duration-t)*7)
            wave = np.sin(phase)+0.38*np.sin(2.001*phase)+0.13*np.sin(3.008*phase)
        idx = (round(at*RATE)+np.arange(len(t)))%len(song)
        song[idx] += level*env*wave

    chords = [(38,45,53,57),(34,41,50,53),(41,48,53,57),(36,43,52,55),
              (38,45,53,57),(34,41,50,57),(31,38,46,53),(33,40,49,52)]
    melody = [(69,65,64,62),(65,62,60,57),(60,65,69,72),(67,64,62,60),
              (62,65,69,76),(74,69,65,62),(67,65,62,58),(57,64,61,57)]
    for bar, chord in enumerate(chords):
        start = bar*6
        for pitch in chord:
            note(start-1, pitch, 8, 0.14 if pitch<45 else 0.065, True)
        for i, index in enumerate([0,1,2,3,1,2,3,2]):
            note(start+0.75*i, chord[index], 3.8, 0.13 if i%4==0 else 0.068)
        for delay,pitch in zip([0,2.25,3,4.5],melody[bar]):
            note(start+delay, pitch, 4.8, 0.2)
    return song+0.24*np.roll(song,9000)+0.14*np.roll(song,18000)


def ambience(cave):
    t = np.arange(RATE*20)/RATE
    wind = sosfilt(butter(3, [80,350 if cave else 950], btype="bandpass", fs=RATE, output="sos"),
                   rng.normal(size=t.size))
    wind *= 0.6+0.18*np.sin(t*np.pi*0.3)+0.21*np.cos(t*np.pi*0.5)
    if cave:
        # A continuous bed of air and soft fire, without pitched calls.
        fire = sosfilt(butter(2, [550, 2800], btype="bandpass", fs=RATE, output="sos"),
                       rng.normal(size=t.size))
        wind += fire * (0.024 + 0.008*np.sin(3*t) + 0.006*np.cos(5.3*t))
        return wind*np.minimum(1,np.minimum(t,20-t)*3)
    for at in rng.integers(len(t), size=40):
        v=t[:RATE]
        hz=rng.uniform(2700,3400)
        wave=np.sin(2*np.pi*hz*(v+0.008*np.sin(15*v)))
        env=(1-np.exp(-180*v))*np.exp(-9*v)
        env*=np.sin(43*v)**4
        wind[(at+np.arange(RATE))%len(t)]+=0.18*env*wave
    return wind*np.minimum(1,np.minimum(t,20-t)*3)


if __name__ == "__main__":
    render("nocturne",music())
    render("embers",ambience(True))
    render("night",ambience(False))
