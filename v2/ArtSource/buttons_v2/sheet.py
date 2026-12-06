import sys, glob, os
from PIL import Image, ImageDraw
src, out = sys.argv[1], sys.argv[2]
fs = sorted(glob.glob(os.path.join(src, "*.png")))
cell = 270; cols = 5; rows = (len(fs) + cols - 1) // cols
sheet = Image.new("RGBA", (cell * cols, (cell + 18) * rows), (70, 70, 80, 255)); d = ImageDraw.Draw(sheet)
for i, f in enumerate(fs):
    im = Image.open(f).convert("RGBA"); im.thumbnail((cell - 10, cell - 10))
    x = (i % cols) * cell; y = (i // cols) * (cell + 18)
    sheet.alpha_composite(im, (x + (cell - im.width) // 2, y + (cell - im.height) // 2))
    d.text((x + 4, y + cell + 2), os.path.basename(f), fill=(255, 255, 255, 255))
sheet.save(out)
