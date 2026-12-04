"""Build original Arctic effect sprites and mono train cues."""
from math import cos, exp, pi, sin, tau
from pathlib import Path
import random
import struct
import sys
import wave

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
DEST = HERE.parents[1] / "SantasWorkshop/arctic"
RATE = 24000


def aurora():
    width, height = 384, 96
    image = Image.new("RGBA", (width, height))
    for x in range(width):
        phase = tau * x / (width - 1)
        lower = .61 + .13 * sin(2 * phase + .4) + .095 * sin(3 * phase - .8)
        pleats = .64 + .14 * cos(17 * phase + sin(6 * phase)) + .13 * sin(43 * phase)
        for y in range(height):
            v = (lower - y / (height - 1)) / .49
            if 0 < v < 1:
                intensity = (sin(pi * v) ** .56) * (1 - v) * pleats
                green = 1 - v
                color = (int(57 + 68 * v), int(142 + 109 * green), int(173 + 57 * v))
                image.putpixel((x, y), (*color, min(240, 12 * int(intensity * 35))))
    assert image.crop((0, 0, 1, height)).tobytes() == image.crop((width - 1, 0, width, height)).tobytes()
    return image


def snow():
    image = Image.new("RGBA", (48, 16))
    draw = ImageDraw.Draw(image)
    for offset, size in ((0, 2), (16, 3), (32, 4)):
        x, y = offset + 8, 8
        draw.line((x - size, y, x + size, y), fill=(224, 240, 255, 128))
        draw.line((x, y - size, x, y + size), fill=(212, 234, 255, 160))
        draw.line((x - 1, y, x + 1, y), fill=(253, 253, 255, 225))
        draw.point((x, y), fill=(255, 255, 255, 255))
    return image


def steam():
    image = Image.new("RGBA", (96, 32))
    for cell in range(3):
        rng = random.Random(442 + cell)
        puffs = [(rng.uniform(-.58, .58), rng.uniform(-.52, .52), rng.uniform(.23, .45))
                 for _ in range(10)]
        for y in range(32):
            for x in range(32):
                u, v = (x - 15.5) / 15, (y - 15.5) / 15
                edge = max(0, 1 - u * u - v * v)
                cloud = sum(exp(-3.4 * ((u - a) ** 2 + (v - b) ** 2) / r ** 2) for a, b, r in puffs)
                alpha = min(.92, edge ** 1.2 * (.34 + cloud * .40))
                if alpha > .035:
                    image.putpixel((cell * 32 + x, y), (232, 243, 252, 11 * int(alpha * 23)))
    return image


def write_wave(name, samples, level):
    peak = max(abs(value) for value in samples)
    assert peak > 0 and abs(samples[0]) < .02 and abs(samples[-1]) < .02, name
    with wave.open(str(DEST / f"{name}.wav"), "wb") as output:
        output.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        output.writeframes(struct.pack(f"<{len(samples)}h", *(int(value / peak * level * 32767) for value in samples)))


def bell(t):
    total = 0
    for strike in (0, .76, 1.54):
        elapsed = t - strike
        if elapsed >= 0:
            attack = min(1, elapsed * 330)
            for hz, strength, decay in ((148, .69, 2.65), (301, .4, 1.7), (511, .24, 2.9),
                                        (751, .27, 4.0), (1101, .12, 6.4), (1519, .12, 8.0)):
                total += attack * strength * exp(-elapsed * decay) * sin(tau * hz * elapsed)
    return total


def whistle(t):
    envelope = max(0, min(1, t / .16, (2.85 - t) / .52))
    envelope += .09 * envelope * sin(tau * 4.4 * t)
    phase = t - .025 * (1 - exp(-t * 9))
    return envelope * sum(weight * (sin(tau * hz * phase) + .20 * sin(tau * 2 * hz * phase))
                          for hz, weight in ((175, .47), (220, .40), (263, .34), (348, .24), (440, .14)))


def chuffs():
    rng = random.Random(67)
    roll = 0
    samples = []
    for frame in range(int(RATE * 1.8)):
        t = frame / RATE
        pulse = t % .45
        noise = rng.uniform(-1, 1)
        roll = .87 * roll + .13 * noise
        envelope = sin(pi * pulse / .45) ** 1.85 * exp(-pulse * 6)
        sample = envelope * (1.65 * roll + .40 * noise + .38 * sin(tau * 59 * t))
        samples.append(sample)
    return samples


def preview(images, path):
    plate = Image.new("RGBA", (1120, 430), (12, 22, 43, 255))
    glow, flakes, puffs = images
    plate.alpha_composite(glow.resize((1120, 280), Image.Resampling.NEAREST), (0, 0))
    draw = ImageDraw.Draw(plate)
    draw.text((24, 22), "ARCTIC ATMOSPHERE", fill=(215, 235, 247, 255))
    draw.line((24, 269, 1096, 269), fill=(57, 82, 113, 255))
    for i in range(3):
        flake = flakes.crop((i * 16, 0, i * 16 + 16, 16))
        puff = puffs.crop((i * 32, 0, i * 32 + 32, 32))
        plate.alpha_composite(flake.resize((96, 96), Image.Resampling.NEAREST), (28 + 114 * i, 298))
        plate.alpha_composite(puff.resize((112, 112), Image.Resampling.NEAREST), (551 + 128 * i, 290))
    draw.text((28, 395), "SNOW PARTICLES", fill=(215, 235, 247, 255))
    draw.text((551, 395), "STEAM PARTICLES", fill=(215, 235, 247, 255))
    plate.convert("RGB").save(path, quality=93)


if __name__ == "__main__":
    DEST.mkdir(parents=True, exist_ok=True)
    images = (aurora(), snow(), steam())
    for name, image in zip(("aurora", "snow", "steam"), images, strict=True):
        image.save(DEST / f"{name}.png", optimize=True)
    write_wave("train-bell", [bell(i / RATE) for i in range(RATE * 5)], .76)
    write_wave("train-whistle", [whistle(i / RATE) for i in range(RATE * 3)], .82)
    write_wave("train-chuff", chuffs(), .70)
    if len(sys.argv) > 1:
        preview(images, Path(sys.argv[1]))
