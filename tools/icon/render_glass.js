// Builds the app icon from its source image, tools/icon/usb-stick-256.png (the glass USB stick on
// a graphite tile, 256 px, the same in dark and light): big_icon.png is that image as it is, and
// icon.ico holds it at 16, 24, 32, 48, 64 and 256 px, each smaller size scaled down from the
// source with Lanczos. The old glass-screen icon and its SVGs are gone; this writes only the
// USB stick. To change the icon, replace usb-stick-256.png and run this again.
//
// Run from anywhere:  node tools/icon/render_glass.js
// Needs Python 3 with Pillow.
const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');

const root = path.resolve(__dirname, '..', '..');
const source = path.join(__dirname, 'usb-stick-256.png');
const sizes = [16, 24, 32, 48, 64, 256];

fs.copyFileSync(source, path.join(root, 'big_icon.png'));
execFileSync('python3', ['-c', `
import sys
from PIL import Image
src = Image.open(sys.argv[1]).convert("RGBA")
if src.size != (256, 256):
    sys.exit("the source must be 256 x 256, not %d x %d" % src.size)
src.save(sys.argv[2], format="ICO", sizes=[(s, s) for s in ${JSON.stringify(sizes)}])
`, source, path.join(root, 'icon.ico')], { stdio: 'inherit' });
console.log('big_icon.png and icon.ico written from tools/icon/usb-stick-256.png');
