"""Extract two AR-15 takes from the CC0 recording; retain stereo, trim lead-in and fade tail."""
import math
import struct
import wave
from pathlib import Path

root = Path(__file__).resolve().parent.parent
source = root / '.downloads/AR15-D24P.wav'
with wave.open(str(source)) as audio:
    rate, channels = audio.getframerate(), audio.getnchannels()
    assert audio.getsampwidth() == 3 and rate == 96000 and channels == 2
    raw = audio.readframes(audio.getnframes())
samples = [int.from_bytes(raw[i:i+3], 'little', signed=True) / 8388608 for i in range(0, len(raw), 3)]
for index, (start, end) in enumerate(((.48, 1.5), (3.86, 4.88)), 1):
    # Locate actual transient, preserving 3 ms attack lead-in.
    first = next(i for i in range(int(start*rate), int((start+.15)*rate)) if max(abs(samples[i*2]), abs(samples[i*2+1])) > .12)
    first = max(0, first-int(.003*rate))
    frames = (int(end*rate)-first)//2
    output = []
    for i in range(frames):
        fade = min(1., (frames-1-i)/(48000*.14))
        for c in range(channels):
            # Pair averaging for 96 -> 48 kHz, then attenuate overlapping automatic shots.
            value = (samples[(first+i*2)*2+c]+samples[(first+i*2+1)*2+c])*.5*.65*fade
            output.append(int(max(-1,min(1,value))*32767))
    path=root/f'StandAlone/Assets/Audio/Weapons/RifleShot{index}.wav'
    with wave.open(str(path),'wb') as dest:
        dest.setparams((2,2,48000,frames,'NONE','not compressed'))
        dest.writeframes(struct.pack('<'+'h'*len(output),*output))
    print(path.name, round(frames/48000,3), 'seconds')
