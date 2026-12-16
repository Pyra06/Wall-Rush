"""Replaces the synthesised theme sounds with AI-generated ones (ElevenLabs sound-generation API).

    python Tools/ai_sfx.py --theme 5                 the five impact sounds of one theme
    python Tools/ai_sfx.py --theme 5 --only smash    one sound
    python Tools/ai_sfx.py --theme 5 --dry-run       show the prompts, costs nothing

It asks for the key when it starts (input is hidden and never saved), or reads ELEVENLABS_API_KEY.
Each result is trimmed, levelled like the other sounds and written over the .wav of the same name.
python Tools/make_sfx.py brings the original sounds back. Needs numpy, scipy and ffmpeg.
pass / close / diamond are notes tuned to the music, so they are skipped unless --melodic is given.
"""
import argparse, getpass, json, os, subprocess, sys, urllib.error, urllib.request
import numpy as np
from scipy.io import wavfile

URL = "https://api.elevenlabs.io/v1/sound-generation?output_format=mp3_44100_128"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Sfx")

WORLDS = {
    1: ("purple moonlit night with glowing crystals", "crystal and dark magic", "harp"),
    2: ("snowy mountain gate", "thick ice", "icy bells"),
    3: ("pirate island at night", "wooden planks and barrels", "steel drum"),
    4: ("black hole in deep space", "metal and electric energy", "glassy sci-fi synth"),
    5: ("alien valley with a UFO and glowing mushrooms", "alien energy shield with gooey bits", "bubbly theremin synth"),
    6: ("underwater sunken city", "muffled coral with a burst of bubbles", "water droplet"),
    7: ("desert with giant bones", "sandstone and dry bones", "oud"),
    8: ("pink candy garden", "hard candy with a bubbly pop", "cute music box pop"),
    9: ("haunted house at night", "old wood and bones", "detuned music box"),
}
SOUNDS = {  # name: (seconds, prompt)
    "smash": (1.0, "Punchy game impact: a wall of {material} smashed to pieces at high speed, instant attack, short debris tail, no music"),
    "death": (1.3, "Game over crash: the player hits a wall of {material} and shatters, instant attack, falling tone at the end, {place} mood"),
    "rush": (1.5, "Power-up burst for a speed boost: quick rising {instrument} run ending in a powerful whoosh, exciting, {place} mood"),
    "move": (0.5, "Very short soft whoosh for a quick sidestep, light and clean, {place} mood"),
    "morph": (0.5, "Very short snappy shape-shift sound made of {material}, satisfying click, {place} mood"),
}
MELODIC = {
    "pass": (0.7, "One single clean {instrument} note, pitch C5, short decay, no melody"),
    "close": (0.6, "Two quick high {instrument} notes, C6 then G6, sparkling, very short"),
    "diamond": (0.6, "Collecting a gem: one bright high {instrument} ping, pitch C6, sparkling, very short"),
}

# Same loudness targets as make_sfx.py: RMS of the loudest 50 ms
LEVEL = {"pass": .2, "close": .18, "smash": .3, "move": .1, "morph": .16, "diamond": .16, "rush": .26, "death": .3}
SR = 44100

def to_wav(audio, name, seconds, path):
    """Decode, cut the silence at the start so the sound lands on the hit, level it and fade the end."""
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", "pipe:0", "-ac", "1", "-ar", str(SR), "-f", "f32le", "pipe:1"],
                         input=audio, capture_output=True, check=True).stdout
    x = np.frombuffer(raw, np.float32).astype(float)
    if len(x) < SR * .03 or abs(x).max() < .005:
        sys.exit(f"{name}: the API returned silence; nothing was replaced.")
    loud = np.nonzero(abs(x) > abs(x).max() * (.1 if name in ("smash", "death") else .04))[0]
    x = x[max(0, loud[0] - int(SR * .002)):][:int(SR * (seconds + .3))].copy()
    x[-int(SR * .06):] *= np.linspace(1, 0, len(x[-int(SR * .06):]))
    w = int(SR * .05)
    x = np.tanh(x * LEVEL[name] / np.convolve(x ** 2, np.ones(w) / w, "same").max() ** .5) * .95
    wavfile.write(path, SR, (x * 32767).astype(np.int16))

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--theme", type=int, choices=range(1, 10), required=True)
    ap.add_argument("--only", choices=list(SOUNDS) + list(MELODIC))
    ap.add_argument("--melodic", action="store_true")
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()

    key = os.environ.get("ELEVENLABS_API_KEY")
    if not key and not a.dry_run:
        key = getpass.getpass("Paste your ElevenLabs API key and press Enter (it stays hidden): ").strip()
        if not key:
            sys.exit("No key given; nothing was changed.")

    sounds = {**SOUNDS, **MELODIC} if a.melodic or a.only in MELODIC else SOUNDS
    for n in [a.theme]:
        place, material, instrument = WORLDS[n]
        for name in [a.only] if a.only else sounds:
            seconds, text = sounds[name]
            prompt = text.format(place=place, material=material, instrument=instrument)
            print(f"Theme ({n})/{name} ({seconds}s): {prompt}")
            if a.dry_run:
                continue
            body = json.dumps({"text": prompt, "duration_seconds": seconds, "prompt_influence": 0.5}).encode()
            req = urllib.request.Request(URL, body, {"xi-api-key": key, "Content-Type": "application/json"})
            try:
                audio = urllib.request.urlopen(req, timeout=120).read()
            except urllib.error.HTTPError as e:
                sys.exit(f"The API refused the request ({e.code}): {e.read().decode(errors='replace')[:400]}")
            to_wav(audio, name, seconds, os.path.join(OUT, f"Theme ({n})", name + ".wav"))
            print("   saved")
    if not a.dry_run:
        print("\nAll done. Go back to Unity and press Play.")

main()
