#!/usr/bin/env python3
"""
Mirror of QualitySecondaryStats.SecondaryLine.Evaluate (C#) + the 1.10.2 evaluation, for comparing results.
Prints what the tooltip lines show for a sample inventory, using the generated data.

    python3 selftest.py --items-txt .../Items.txt --dll .../ItemQualities.dll [--legacy table1102.json]
"""
import argparse, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_secondaries as g


def evaluate(kind, v, n):
    U, R, E, L = v
    nu, nr, ne, nl = n
    lin = U * nu + R * nr + E * ne + L * nl
    if kind == 'Sum':
        return lin
    if kind == 'Product':
        return 1 - ((1 - U) ** nu) * ((1 - R) ** nr) * ((1 - E) ** ne) * ((1 - L) ** nl)
    if kind == 'Hyperbolic':
        return lin / (1 + lin)
    for val, cnt in ((L, nl), (E, ne), (R, nr), (U, nu)):
        if cnt > 0:
            return val
    return 0.0


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--items-txt', required=True)
    ap.add_argument('--dll', required=True)
    ap.add_argument('--legacy')
    a = ap.parse_args()
    entries, complete, notes, stats = g.build(g.load_language(a.items_txt), g.mine_code(a.dll))
    legacy = json.load(open(a.legacy)) if a.legacy else {}
    counts = (2, 1, 0, 1)  # 2 Uncommon, 1 Rare, 0 Epic, 1 Legendary
    print('Sample inventory: %d Uncommon, %d Rare, %d Epic, %d Legendary copies\n' % counts)
    print('%-26s %-32s %-10s %13s %13s' % ('item', 'line', 'kind', 'new', 'old (1.10.2)'))
    names = {k.upper(): k for k in legacy}
    for item in ['HOOF', 'ATTACKSPEEDONCRIT', 'MOVESPEEDONKILL', 'BOOSTALLSTATS', 'SECONDARYSKILLMAGAZINE',
                 'UTILITYSKILLMAGAZINE', 'BARRIERONKILL', 'CHAINLIGHTNING', 'BEAR', 'MEDKIT',
                 'EXECUTELOWHEALTHELITE', 'EQUIPMENTMAGAZINE', 'HEADHUNTER', 'EXPLODEONDEATH']:
        new_lines = entries.get(item, [])
        old_lines = legacy.get(names.get(item, ''), [])
        for idx, s_ in enumerate(new_lines):
            pct = s_['units'] == 'Percentage'
            new = evaluate(s_['kind'], s_['values'], counts)
            old = '(no line)'
            # only pair lines when it is unambiguous (same number of lines on both sides, same position)
            if len(old_lines) == len(new_lines) and idx < len(old_lines):
                L = old_lines[idx]
                if L['decay']:
                    p = 1.0
                    for f, c in zip(L['v'], counts):
                        p *= (1 - f) ** c
                    o = (1 - p) * 100
                else:
                    o = sum(v * L['scale'] * c for v, c in zip(L['v'], counts))
                old = ('%.4g%%' % o) if L['un'].split('.')[-1] == 'Percentage' else '%.4g' % o
            print('%-26s %-32s %-10s %13s %13s' % (item, s_['label'][:32], s_['kind'],
                  ('%.4g%%' % (new * 100)) if pct else '%.4g' % new, old))


if __name__ == '__main__':
    main()
