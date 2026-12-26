#!/usr/bin/env python3
"""
Generates Generated/QualitySecondaryData.g.cs from Quality's own files.

    python3 gen_secondaries.py --items-txt <Quality>/plugins/Quality/lang/en/Items.txt \
                               --dll       <Quality>/plugins/Quality/ItemQualities.dll \
                               --out       ../Generated/QualitySecondaryData.g.cs \
                               --report    ../docs/SECONDARY_COVERAGE.md

Where the numbers come from
---------------------------
* Per-tier values are read from Quality's English item descriptions: every number that Quality marks with the
  <sprite name="Quality"> diamond is a "quality effect" value, and the "(+X per stack)" text next to it says how it stacks.
* Those values are then checked against the coefficients that Quality's compiled code really uses (mined from the
  IL of ItemQualities.dll: sequences of  c * UncommonCount + c * RareCount + ...).  A slot whose four tooltip values
  match a mined coefficient set is marked "verified".
* Items whose tier text replaces the base description (no {0}) show the *total* per copy, not the bonus. For those
  only slots that can be tied to a mined coefficient set are emitted, using the real bonus (tooltip value - base value).

Only the labels (labels.py) are hand-written. Re-run this script when Quality updates.
"""
import argparse, collections, json, os, re, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dn  # minimal .NET metadata/IL reader (tools/dn.py)
from labels import LABELS

TIERS = ['UNCOMMON', 'RARE', 'EPIC', 'LEGENDARY']
DIAMOND = '<sprite name="Quality">'
TIER_FIELDS = ['UncommonCount', 'RareCount', 'EpicCount', 'LegendaryCount']
# Items the generator leaves alone (MixedTierData.cs handles FALLBOOTS).
EXCLUDED_ITEMS = {'FALLBOOTS', 'ITEMDROPCHANCEONKILL'}

# Slots whose combination was read by hand from Quality 0.8.8's IL although the automatic rules skip them:
# key -> (kind, per-copy quality bonus in tooltip units). Skipped again if the tooltip or the code constants change.
def _r(kind, *v):
    return kind, list(v)

# IF QUALITY UPDATES: a mismatch is listed in docs/SECONDARY_COVERAGE.md; re-read the code, then edit the entry.
REVIEWED = {
    'CHAINLIGHTNINGVOID|0': _r('Sum', .1, .3, .5, .8),
    'CLOVERVOID|0': _r('Sum', 10, 25, 35, 50),
    'CRITGLASSESVOID|0': _r('Sum', 15, 25, 35, 50),
    'EQUIPMENTMAGAZINEVOID|1': _r('Sum', 10, 20, 40, 50),
    'EXPLODEONDEATHVOID|0': _r('Sum', 50, 70, 100, 150),
    'ICERING|1': _r('Hyperbolic', 5, 10, 20, 40),          # (1 - base) * sum / (1 + sum)
    'JUMPDAMAGESTRIKE|1': _r('Sum', 150, 250, 350, 500),
    'MISSILE|1': _r('Sum', 10, 15, 25, 40),
    'MISSILE|2': _r('Sum', 150, 300, 600, 800),
    'MISSILEVOID|0': _r('Sum', 100, 200, 300, 500),
    'NEARBYDAMAGEBONUS|0': _r('Sum', 10, 20, 35, 50),
    'PHASING|1': _r('Sum', 5, 15, 30, 60),
    'SEED|0': _r('Sum', 1, 3, 6, 10),
    'SLOWONHITVOID|0': _r('Sum', 4, 7, 10, 15),
    'STICKYBOMB|0': _r('Sum', 50, 80, 120, 200),           # tooltip first value also includes the base 180%
    'STICKYBOMB|1': _r('Sum', 20, 50, 100, 200),
    'THORNS|0': _r('Sum', 100, 200, 300, 500),
    'VOIDMEGACRABITEM|0': _r('Sum', 10, 30, 50, 100),
    'VOIDMEGACRABITEM|1': _r('Sum', 30, 50, 70, 100),      # 3/5/7/10 BoostDamage items, +10% each
}

# Lines the automatic rules leave unverified whose combination was checked by hand against Quality 0.8.8's IL:
# key -> tooltip values the check applies to. A changed tooltip drops the line back to unverified.
HAND_CHECKED = {
    'BEAR|0': [0.2, 0.5, 1, 1.5],
    'HEALINGPOTION|0': [250, 600, 1000, 1600],
    'HEALWHILESAFE|1': [100, 200, 400, 600],
    'INCREASEHEALING|0': [0.2, 0.4, 0.6, 0.8],
    'LIGHTNINGSTRIKEONHIT|2': [7, 10, 15, 20],
    'ROBOBALLBUDDY|1': [300, 600, 900, 1200],
    'ROBOBALLBUDDY|2': [4, 8, 12, 16],
}


# ---------------------------------------------------------------------------------------------- language file
def load_language(path):
    txt = open(path, encoding='utf-8-sig').read()
    out = {}
    for m in re.finditer(r'"(ITEM_[A-Z0-9_]+)"\s*:\s*"((?:\\.|[^"\\])*)"', txt):
        out[m.group(1)] = m.group(2).replace('\\"', '"').replace('\\n', '\n')
    return out


def strip_tags(t):
    return re.sub(r'<[^>]+>', '', t)


def slots_of(raw):
    """Diamond-marked values of one tier description."""
    t = raw.replace(DIAMOND, '\u25c6').replace('{0}', '')
    s = strip_tags(t)
    inc_spans = [(m.start(), m.end()) for m in re.finditer(r'\([+\-][^)]*per stack[^)]*\)', s)]
    in_inc = lambda p: any(a <= p < b for a, b in inc_spans)
    nums = [(m.start(), m.group()) for m in re.finditer(r'-?\d+(?:\.\d+)?', s) if not in_inc(m.start())]
    diamonds = [m.start() for m in re.finditer('\u25c6', s)]
    raw_diamonds = [m.start() for m in re.finditer('\u25c6', t)]
    out = []
    for di, pos in enumerate(diamonds):
        nxt = [(p, v) for p, v in nums if p > pos]
        if not nxt:
            continue
        p, v = nxt[0]
        if di + 1 < len(diamonds) and p > diamonds[di + 1]:
            continue
        tail = s[p + len(v):]
        im = re.match(r'[^\d(]{0,12}\(([+\-][^)]*per stack[^)]*)\)', tail[:60])
        inc = None
        if im:
            n = re.search(r'\d+(?:\.\d+)?', im.group(1))
            if n:
                inc = float(n.group()) * (1 if im.group(1).startswith('+') else -1)
        after = tail[:14]
        unit = '%' if after.startswith('%') else ('m' if re.match(r'm\b', after) else
                                                  ('s' if re.match(r'\s*seconds?\b', after) else ''))
        # style wrapping the value (innermost tag between the diamond and the number)
        style = ''
        sm = re.match(r'\s*((?:<style=\w+>\s*)*)', t[raw_diamonds[di] + 1:])
        if sm:
            tags = re.findall(r'<style=(\w+)>', sm.group(1))
            style = tags[-1] if tags else ''
        out.append(dict(v=float(v), inc=inc, unit=unit, style=style))
    return out


# ---------------------------------------------------------------------------------------------- IL mining
def _cls_key(pe, ti):
    cls = pe.typename(ti + 1).split('.')[-1]
    return re.sub(r'(QualityItemBehavior|ProjectileController|Controller|ExtraStatsTracker)$', '', cls).upper()


def mine_code(dll):
    """
    Inspect Quality's compiled code and report, per item class, how per-tier constants are combined:
      sums      - c*UncommonCount + c*RareCount + ...                      (linear)
      hyper     - the same sum, then Util.ConvertAmplificationPercentageIntoReduction*   (x / (1 + x))
      products  - b^UncommonCount * b^RareCount * ...  (Mathf.Pow)          (multiplicative stacking)
      highest   - class reads ItemQualityCounts.HighestQuality              (non-stacking values)
    """
    pe = dn.PE(dll)

    def parse(il):
        res = []
        for l in il:
            m = re.match(r'IL_(\w+): (\S+) ?(.*)', l)
            res.append((m.group(2), m.group(3).strip()))
        return res

    sums = collections.defaultdict(list)
    hyper = collections.defaultdict(list)
    products = collections.defaultdict(list)
    highest = set()

    def scan(il, end_op_check, store_fn):
        i = 0
        while i < len(il):
            j, consts, ok = i, [], True
            for t in range(4):
                if j + 5 > len(il):
                    ok = False
                    break
                a, b, c, d, e = il[j:j + 5]
                if not (a[0].startswith('ldc.') and b[0].startswith(('ldloc', 'ldarg')) and c[0] == 'ldfld'
                        and c[1].endswith('::' + TIER_FIELDS[t]) and d[0] == 'conv.r4' and end_op_check(e)):
                    ok = False
                    break
                try:
                    consts.append(float(a[1]))
                except ValueError:
                    ok = False
                    break
                j += 5
                if t < 3 and j < len(il) and il[j][0] in ('add', 'mul'):
                    j += 1
            if ok:
                store_fn(consts, il, j)
                i = j
            else:
                i += 1

    for ti, _ in enumerate(pe.tables[2]):
        cls = _cls_key(pe, ti)
        for m in pe.methods_of(ti):
            try:
                il = parse(dn.disasm(pe, m))
            except Exception:
                continue
            if any(op in ('call', 'callvirt') and arg.endswith('::get_HighestQuality') for op, arg in il):
                highest.add(cls)

            def store_sum(consts, il_, j):
                window = il_[j:j + 14]
                if any(op in ('call', 'callvirt') and 'ConvertAmplificationPercentageIntoReduction' in arg for op, arg in window):
                    hyper[cls].append(consts)
                else:
                    sums[cls].append(consts)

            scan(il, lambda e: e[0] == 'mul', store_sum)
            scan(il, lambda e: e[0] == 'call' and e[1].endswith('Mathf::Pow'),
                 lambda consts, il_, j: products[cls].append(consts))
    return dict(sums=sums, hyper=hyper, products=products, highest=highest)


def match_sum(coefs, vals):
    """('direct', None) | ('extra', [per-tier bonus in tooltip units]) | None"""
    for c in coefs:
        for sc in (1, 0.01, 100):
            if all(abs(vals[i] * sc - c[i]) < 1e-4 * max(1, abs(c[i])) for i in range(4)):
                return 'direct', None
    for c in coefs:
        for sc in (0.01, 1):
            offs = [vals[i] * sc - c[i] for i in range(4)]
            if max(offs) - min(offs) < 1e-4 * max(1, abs(offs[0])) and abs(offs[0]) > 1e-6 and all(x > 0 for x in c):
                return 'extra', [x / sc for x in c]
    return None


def match_direct(coefs, vals):
    for c in coefs:
        for sc in (1, 0.01, 100):
            if all(abs(vals[i] * sc - c[i]) < 1e-4 * max(1, abs(c[i])) for i in range(4)):
                return True
    return False


def match_product(factors, vals_pct):
    """tooltip says "reduce by V%": the code multiplies by (1 - V/100)^count."""
    for f in factors:
        if all(abs(vals_pct[i] - 100.0 * (1.0 - f[i])) < 1e-3 for i in range(4)):
            return True
    return False


# ---------------------------------------------------------------------------------------------- build
STYLE_TO_VALUETYPE = {
    'cIsDamage': 'Damage', 'cIsUtility': 'Utility', 'cIsHealing': 'Healing', 'cIsHealth': 'Health',
    'cIsVoid': 'Void', 'cStack': 'Stack', 'cIsDamageDot': 'Damage',
}
UNIT_TO_LG = {'%': 'Percentage', 'm': 'Meters', 's': 'Seconds', '': 'Number', 'm/s': 'Number', 'proc': 'ProcCoeff'}


def build(lang, code):
    sums, hyper, products, highest = code['sums'], code['hyper'], code['products'], code['highest']
    bases = sorted({k[:-len('_UNCOMMON_DESC')] for k in lang if k.endswith('_UNCOMMON_DESC')})
    entries = collections.OrderedDict()
    notes = []
    complete = set()
    stats = collections.Counter()
    for b in bases:
        item = b[5:]
        texts = {t: lang.get('%s_%s_DESC' % (b, t)) for t in TIERS}
        if any(v is None for v in texts.values()):
            continue
        replacement = not any('{0}' in v for v in texts.values())
        mixed = any('{0}' in v for v in texts.values()) and not all('{0}' in v for v in texts.values())
        per = {t: slots_of(texts[t]) for t in TIERS}
        counts = [len(per[t]) for t in TIERS]
        if item in EXCLUDED_ITEMS:
            notes.append((item, '*', 'excluded (unusual tooltip format)'))
            continue
        if len(set(counts)) != 1:
            notes.append((item, '*', 'slot structure differs between tiers'))
            continue
        if mixed:
            notes.append((item, '*', 'tier texts mix additive and replacement forms'))
            continue
        n = counts[0]
        slots_out = []
        for si in range(n):
            sl = [per[t][si] for t in TIERS]
            vals = [x['v'] for x in sl]
            incs = [x['inc'] for x in sl]
            key = '%s|%d' % (item, si)
            if len({x['unit'] for x in sl}) > 1:
                notes.append((item, si, 'unit differs between tiers'))
                continue
            unit_detected = sl[0]['unit']
            is_pct = unit_detected == '%'
            sm = match_sum(sums.get(item, []), vals)
            kind = None
            verified = False
            values = vals
            reviewed = REVIEWED.get(key)
            if reviewed:
                bonus = [x['inc'] if x['inc'] is not None else x['v'] for x in sl]
                in_code = key == 'VOIDMEGACRABITEM|1' or match_direct(sums.get(item, []), bonus)
                if bonus != reviewed[1] or not in_code:
                    notes.append((item, si, 'reviewed value changed in Quality; re-check the code'))
                    continue
                kind, values, verified = reviewed[0], bonus, True
            elif replacement:
                if not sm or sm[0] != 'extra':
                    notes.append((item, si, 'replacement-style text and no matching code coefficients (tooltip shows total per copy, bonus unknown)'))
                    continue
                kind, values, verified = 'Sum', sm[1], True
            else:
                all_inc = all(i is not None for i in incs)
                linear = all_inc and all(abs(i - v) < 1e-9 for i, v in zip(incs, vals))
                if all(i is None for i in incs):
                    kind = 'Highest'
                    verified = False   # reading HighestQuality in the class supports, but does not prove, this slot
                elif linear:
                    # how does Quality's code actually combine copies?
                    if is_pct and match_product(products.get(item, []), vals):
                        kind, verified = 'Product', True
                    elif match_direct(hyper.get(item, []) + hyper.get('CHARACTERBODY', []), vals):
                        # some stats are computed in the shared CharacterBodyExtraStatsTracker rather than in a class named after the item
                        kind, verified = 'Hyperbolic', True
                    else:
                        kind = 'Sum'
                        verified = bool(sm and sm[0] == 'direct')
                elif all_inc and all(i < 0 for i in incs):
                    notes.append((item, si, 'decaying per-stack value'))
                    continue
                else:
                    notes.append((item, si, 'first value differs from per-stack value (mixed-tier combination unknown)'))
                    continue
            if HAND_CHECKED.get(key) == vals:
                verified = True
            if key not in LABELS:
                notes.append((item, si, 'no label defined in labels.py'))
                continue
            label, _, unit_override = LABELS[key].partition('|')
            unit = unit_override if unit_override else unit_detected
            if unit not in UNIT_TO_LG:
                notes.append((item, si, 'unsupported unit %r' % unit))
                continue
            # LookingGlass's Percentage formatter multiplies by 100, so store percentages as fractions.
            # Hyperbolic values are fractions in the formula as well.
            if UNIT_TO_LG[unit] == 'Percentage':
                values = [v / 100.0 for v in values]
            vt = STYLE_TO_VALUETYPE.get(sl[0]['style'], 'Utility')
            suffix = ' (m/s)' if unit == 'm/s' else ''
            slots_out.append(dict(label=label + suffix, vt=vt, units=UNIT_TO_LG[unit], kind=kind,
                                  verified=verified, values=values))
            stats[(kind, 'verified' if verified else 'text')] += 1
        if slots_out:
            entries[item] = slots_out
            if len(slots_out) == n:
                complete.add(item)
    return entries, complete, notes, stats


# ---------------------------------------------------------------------------------------------- emit
def cs(s):
    return '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'


def fl(x):
    r = ('%.7g' % x)
    if 'e' in r or '.' not in r:
        r = '%.7f' % x if 'e' in r else r
    return r + 'f'


def emit(entries, complete, path):
    L = []
    L.append('// DO NOT EDIT: rerun the generator (docs/UPDATING.md). Labels are in tools/labels.py,')
    L.append('// overrides and corrections in src/MixedTierData.cs.')
    L.append('// L(label, colour, unit, how copies combine, checked against code, Uncommon, Rare, Epic, Legendary)')
    L.append('// <auto-generated> by tools/gen_secondaries.py from Quality\'s Items.txt + ItemQualities.dll - do not edit. </auto-generated>')
    L.append('using System;')
    L.append('using System.Collections.Generic;')
    L.append('using LookingGlass.ItemStatsNameSpace;')
    L.append('')
    L.append('namespace LookingGlassQualityCompat')
    L.append('{')
    L.append('    internal static partial class QualitySecondaryData')
    L.append('    {')
    L.append('        private static QualitySecondaryStats.SecondaryLine L(string label, ItemStatsDef.ValueType vt,')
    L.append('            ItemStatsDef.MeasurementUnits units, SecondaryKind kind, bool verified, float u, float r, float e, float l)')
    L.append('        {')
    L.append('            return new QualitySecondaryStats.SecondaryLine')
    L.append('            {')
    L.append('                Description = "<sprite name=\\"Quality\\"> " + label + ": ",')
    L.append('                ValueType = vt, Units = units, Kind = kind, Verified = verified,')
    L.append('                Uncommon = u, Rare = r, Epic = e, Legendary = l,')
    L.append('            };')
    L.append('        }')
    L.append('')
    L.append('        // Key: base item token body, e.g. ITEM_HOOF_NAME -> "HOOF". Percentages are stored as fractions.')
    L.append('        internal static readonly Dictionary<string, QualitySecondaryStats.SecondaryLine[]> Items =')
    L.append('            new Dictionary<string, QualitySecondaryStats.SecondaryLine[]>(StringComparer.OrdinalIgnoreCase)')
    L.append('        {')
    for item, slots in entries.items():
        L.append('            [%s] = new[]' % cs(item))
        L.append('            {')
        for s_ in slots:
            L.append('                L(%s, ItemStatsDef.ValueType.%s, ItemStatsDef.MeasurementUnits.%s, SecondaryKind.%s, %s, %s, %s, %s, %s),' % (
                cs(s_['label']), s_['vt'], s_['units'], s_['kind'], 'true' if s_['verified'] else 'false',
                *[fl(v) for v in s_['values']]))
        L.append('            },')
    L.append('        };')
    L.append('')
    L.append('        // Items where every quality-marked value in the tooltip is covered by Items[...] above.')
    L.append('        internal static readonly HashSet<string> CompleteItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase)')
    L.append('        {')
    for item in sorted(complete):
        L.append('            %s,' % cs(item))
    L.append('        };')
    L.append('    }')
    L.append('}')
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    open(path, 'w', encoding='utf-8', newline='\n').write('\n'.join(L) + '\n')


def write_report(entries, complete, notes, stats, path, total_items):
    L = ['# Secondary-line coverage', '',
         'Generated by `tools/gen_secondaries.py`. "verified" = the per-tier values match constants that Quality\'s compiled code',
         'really uses (and, for Product / Hyperbolic, the way the code combines copies); "text" = taken from the tooltip, whose',
         'stacking text is unambiguous.', '']
    L.append('* Items with at least one computed line: **%d** of %d' % (len(entries), total_items))
    L.append('* Items where every quality value in the tooltip is covered: **%d**' % len(complete))
    L.append('* Lines emitted: **%d**' % sum(len(v) for v in entries.values()))
    for k, v in sorted(stats.items()):
        L.append('  * %s / %s: %d' % (k[0], k[1], v))
    L.append('')
    L.append('## Not computed (and why)')
    c = collections.Counter(r for _, _, r in notes)
    for r, n in c.most_common():
        L.append('* %s: %d' % (r, n))
    L.append('')
    L.append('| Item | Slot | Reason |')
    L.append('|---|---|---|')
    for item, slot, r in sorted(notes, key=lambda x: (x[0], str(x[1]))):
        L.append('| %s | %s | %s |' % (item, slot, r))
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    open(path, 'w', encoding='utf-8').write('\n'.join(L) + '\n')


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--items-txt', required=True)
    ap.add_argument('--dll', required=True)
    ap.add_argument('--out', required=True)
    ap.add_argument('--report')
    a = ap.parse_args()
    lang = load_language(a.items_txt)
    code = mine_code(a.dll)
    entries, complete, notes, stats = build(lang, code)
    emit(entries, complete, a.out)
    total = len({k[:-len('_UNCOMMON_DESC')] for k in lang if k.endswith('_UNCOMMON_DESC')})
    if a.report:
        write_report(entries, complete, notes, stats, a.report, total)
    print('items with data: %d / %d  | lines: %d | complete items: %d | skipped: %d'
          % (len(entries), total, sum(len(v) for v in entries.values()), len(complete), len(notes)))
    print('kinds:', dict(collections.Counter(k[0] for k in stats.elements())))


if __name__ == '__main__':
    main()
