"""Convert Apple Worm 1.2.4 levels (decrypted levels.json) into V2 LegacyLevelRecord JSON.

Usage: python Tools/convert_appleworm.py <decrypted-levels.json> [out.json]
Default output: Assets/Game/Content/AppleWorm/aw-levels.json (merged into legacy-catalog.json by LegacyLevelImporter).

Cell mapping (Apple Worm -> V2 legacy char):
  0 empty -> '0' | 1 head -> '9' | 2 body, 3 tail -> '3' | 103 wall -> '1' | 104 apple -> '2'
  105 exit -> 'X' | 102 movable (rock) -> '5' | 101 spikes -> g/h/i/j (orientation = away from adjacent wall)
Levels containing 106 (saw) or 107 (spik) are skipped: V2 has no equivalent mechanic.
Steps: 0=Left, 1=Right, 2=Up, 3=Down (inferred from head geometry over all 165 levels).
"""
import hashlib, json, os, sys

SRC = sys.argv[1]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(ROOT, 'Assets/Game/Content/AppleWorm/aw-levels.json')
W, H, N = 40, 30, 16
X0, Y0 = (W - N) // 2, (H - N) // 2
STEP = {0: 'L', 1: 'R', 2: 'U', 3: 'D'}
SIMPLE = {0: '0', 1: '9', 2: '3', 3: '3', 103: '1', 104: '2', 105: 'X', 102: '5'}
UNSUPPORTED = {106, 107}

def spike_char(g, r, c):
    def wall(rr, cc):
        return not (0 <= rr < N and 0 <= cc < N) or g[rr][cc] == 103
    if wall(r + 1, c): return 'g'   # base on floor, points up
    if wall(r - 1, c): return 'i'   # base on ceiling, points down
    if wall(r, c - 1): return 'h'   # base on left wall
    if wall(r, c + 1): return 'j'   # base on right wall
    return 'g'

levels = json.load(open(SRC, encoding='utf-8-sig'))['levels']
records, skipped = [], []
for lv in levels:
    g = lv['config']
    if {x for row in g for x in row} & UNSUPPORTED:
        skipped.append(lv['id']); continue
    cells = ['0'] * (W * H)
    for r in range(N):
        for c in range(N):
            v = g[r][c]
            ch = spike_char(g, r, c) if v == 101 else SIMPLE[v]
            cells[(Y0 + r) * W + X0 + c] = ch
    number = len(records) + 1
    sig = hashlib.sha256(json.dumps(lv, sort_keys=True).encode()).hexdigest()
    records.append({
        'id': 'aw-%03d' % number, 'mode': 'normal', 'number': 180 + number, 'width': W, 'height': H,
        'data': ''.join(cells), 'gravityReversed': False, 'slideBars': [], 'doorButtons': [],
        'doorButtonData': [], 'doors': [], 'teleports': [], 'teleportDirections': '',
        'doorInitiallyClosed': [], 'slideBarsHorizontal': [],
        'solution': ''.join(STEP[s] for s in lv['steps']),
        'sourcePath': 'AppleWorm_1.2.4/levels.json#id=%s' % lv['id'], 'sourceHash': sig})
os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump({'schemaVersion': 1, 'levels': records}, open(OUT, 'w', encoding='utf-8'), indent=1)
print('converted', len(records), 'skipped', len(skipped), '(saw/spik levels)')
