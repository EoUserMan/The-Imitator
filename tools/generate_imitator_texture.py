from pathlib import Path
import random, struct, zlib

W = H = 64
random.seed(1628)
pixels = [[(18, 22, 24, 255) for _ in range(W)] for _ in range(H)]

palette = [
    (14, 18, 20, 255), (22, 27, 29, 255), (31, 37, 38, 255),
    (42, 47, 46, 255), (55, 58, 54, 255), (8, 10, 12, 255)
]
for y in range(H):
    for x in range(W):
        shade = random.choice(palette)
        if random.random() < 0.10:
            shade = (65, 67, 60, 255)
        pixels[y][x] = shade

# Faint desaturated teal streaks and cracked-looking marks.
for _ in range(90):
    x, y = random.randrange(W), random.randrange(H)
    length = random.randrange(1, 5)
    for k in range(length):
        xx = min(W - 1, x + k)
        if random.random() < 0.7:
            pixels[y][xx] = (38, 49, 48, 255)

# Red details for the narrow eye sockets and chest seams.
for y in range(15, 17):
    for x in list(range(0, 2)) + list(range(4, 6)):
        pixels[y][x] = (190, 18, 24, 255)
        if y == 15:
            pixels[y][x] = (255, 54, 45, 255)

for y in range(19, 27):
    x = 27 + ((y // 2) % 3)
    pixels[y][x] = (105, 22, 25, 255)
    if x + 1 < W:
        pixels[y][x + 1] = (45, 17, 19, 255)

def png_chunk(kind, data):
    body = kind + data
    return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xffffffff)

raw = b"".join(b"\x00" + b"".join(bytes(px) for px in row) for row in pixels)
png = (b"\x89PNG\r\n\x1a\n"
       + png_chunk(b"IHDR", struct.pack(">2I5B", W, H, 8, 6, 0, 0, 0))
       + png_chunk(b"IDAT", zlib.compress(raw, 9))
       + png_chunk(b"IEND", b""))
out = Path("src/main/resources/assets/the_imitator/textures/entity/imitator.png")
out.parent.mkdir(parents=True, exist_ok=True)
out.write_bytes(png)
print(f"Generated {out} ({len(png)} bytes)")
