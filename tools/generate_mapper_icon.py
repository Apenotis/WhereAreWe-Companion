"""Rebuild the Mapper's multiresolution Windows icon (requires Pillow)."""
from io import BytesIO
from pathlib import Path
import struct
from PIL import Image, ImageDraw

SIZES = (16, 20, 24, 32, 40, 48, 64, 96, 128, 256)
ROOT = Path(__file__).resolve().parents[1]

def icon_frame(size):
    canvas = Image.new("RGBA", (256, 256))
    draw = ImageDraw.Draw(canvas)
    draw.rounded_rectangle((8, 8, 247, 247), 47, fill="#293d41")
    draw.rounded_rectangle((16, 16, 239, 239), 40, fill="#14262c")
    draw.rounded_rectangle((21, 21, 234, 234), 36, fill="#1e3439")
    def polygon(points, color):
        draw.polygon(points, fill=color)

    # Folded dungeon map, from left to right.
    polygon([(40,81),(95,59),(147,77),(203,57),(203,159),(147,180),(95,161),(40,182)], "#0c181c")
    polygon([(45,76),(95,55),(95,153),(45,175)], "#9edaac")
    polygon([(95,55),(148,74),(148,173),(95,153)], "#65b892")
    polygon([(148,74),(204,53),(204,151),(148,173)], "#8fd0a1")
    if size >= 32:
        draw.line([(46,77),(94,57),(148,76),(203,55)], fill="#d0e9b5", width=4)
    # Right angles evoke actual dungeon walls, not a road map.
    wall = "#28483d"
    draw.line([(61,91),(79,91),(79,113),(112,113),(112,91),(131,91)], fill=wall, width=9 if size >= 32 else 12, joint="curve")
    draw.line([(65,144),(84,144),(84,130),(117,130)], fill=wall, width=9 if size >= 32 else 12, joint="curve")
    if size >= 32:
        draw.line([(158,93),(184,93),(184,76)], fill=wall, width=8, joint="curve")
    # Gold compass needle overlaps the lower right; an outline separates it
    # from the map in the 16-pixel taskbar version.
    draw.ellipse((118,110,231,223),fill="#0b181d",outline="#42605b",width=5)
    draw.ellipse((127,119,222,214),fill="#162b30")
    polygon([(143,178),(203,135),(188,195),(174,176)], "#603e26")
    polygon([(138,174),(203,130),(186,192),(172,173)], "#ffd78b")
    polygon([(172,173),(203,130),(186,192)], "#dc9656")
    if size >= 48:
        draw.ellipse((173,178,180,185),fill="#203538")
    return canvas.resize((size,size),Image.Resampling.LANCZOS)

def build():
    frames = {size: icon_frame(size) for size in SIZES}
    ico = ROOT / "WhereAreWe-WPF" / "Assets" / "WhereAreWe.ico"
    ico.parent.mkdir(parents=True, exist_ok=True)
    data = []
    for frame in frames.values():
        buffer = BytesIO()
        frame.save(buffer,format="PNG",optimize=True)
        data.append(buffer.getvalue())
    with ico.open("wb") as file:
        file.write(struct.pack("<HHH",0,1,len(data)))
        offset = 6 + 16 * len(data)
        for size, blob in zip(SIZES,data):
            dimension = size % 256
            file.write(struct.pack("<BBBBHHII",dimension,dimension,0,0,1,32,len(blob),offset))
            offset += len(blob)
        file.write(b"".join(data))
    folder = ROOT / "artifacts" / "Mapper-Icon"
    folder.mkdir(parents=True, exist_ok=True)
    preview = Image.new("RGB",(510,210),"#172429")
    preview.paste("#edf2ed",(0,105,510,210))
    d = ImageDraw.Draw(preview)
    for x, size in zip((44,110,180,264,362,450),(16,24,32,48,64,96)):
        for y in (0,105):
            img = frames[size]
            preview.paste(img,(x-size//2,y+50-size//2),img)
            if y == 0:
                d.text((x-5,y+95),str(size),fill="#c4d2cc")
    preview.save(folder / "icon-preview.png")

if __name__ == "__main__":
    build()
