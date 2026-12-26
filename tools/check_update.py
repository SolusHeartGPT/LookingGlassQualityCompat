#!/usr/bin/env python3
"""
Lists what a Quality update changed, so you know which hand-written values to re-check.

    Compare a new Quality against the snapshot:
        python3 -B tools/check_update.py --quality <Quality>/plugins/Quality
    After you have re-checked everything, accept the new version:
        python3 -B tools/check_update.py --quality <Quality>/plugins/Quality --save

<Quality> is the unzipped Thunderstore package; the folder passed in holds ItemQualities.dll and lang/en.
It reports: (1) tooltip text that changed, (2) code classes that changed, with the item groups each one reads.
A compiler or build change can flag a class whose behaviour is the same, so a report means "look", not "broken".
"""
import argparse, collections, hashlib, json, os, re, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dn

SNAPSHOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'quality_snapshot.json')


def digest(text):
    return hashlib.sha1(text.encode('utf-8')).hexdigest()[:12]


def stable(line):
    """Removes the parts of an IL line that move when unrelated code is added."""
    line = re.sub(r'^IL_\w+: ', '', line)
    line = re.sub(r'IL_\w+', 'IL', line)
    line = re.sub(r'(TypeSpec|MemberRef|MethodSpec)#\d+', r'\1', line)
    line = re.sub(r'__DisplayClass\d+_\d+', '__DisplayClass', line)
    return re.sub(r'\|\d+_\d+', '', line)


def read_code(dll):
    pe = dn.PE(dll)
    bodies, groups = collections.defaultdict(list), collections.defaultdict(set)
    for ti in range(len(pe.tables[2])):
        for mi in pe.methods_of(ti):
            full = pe.method_full(mi)
            cls, _, method = full.partition('::')
            # compiler-generated closure types are reordered freely between builds
            if cls.startswith('<') or '__DisplayClass' in cls:
                continue
            il = [stable(x) for x in dn.disasm(pe, mi)]
            bodies[cls].append(re.sub(r'\|\d+_\d+', '', method) + '\n' + '\n'.join(il))
            for x in il:
                m = re.search(r'ldsfld .*ItemQualityGroups::(\w+)', x)
                if m:
                    groups[cls].add(m.group(1))
    return {c: {'hash': digest('\n'.join(sorted(b))), 'reads': sorted(groups[c])} for c, b in bodies.items()}


def read_text(folder):
    out = {}
    for name in ('Items.txt', 'Equipment.txt'):
        txt = open(os.path.join(folder, 'lang', 'en', name), encoding='utf-8-sig').read()
        for m in re.finditer(r'"((?:ITEM|EQUIPMENT)_\w+_DESC)"\s*:\s*"((?:\\.|[^"\\])*)"', txt):
            out[m.group(1)] = digest(m.group(2))
    return out


def compare(title, old, new, describe):
    rows = []
    for key in sorted(set(old) | set(new)):
        if key not in old:
            rows.append('  added    ' + key + describe(new[key]))
        elif key not in new:
            rows.append('  removed  ' + key + describe(old[key]))
        elif old[key] != new[key]:
            rows.append('  changed  ' + key + describe(new[key]))
    print('%s: %d' % (title, len(rows)))
    print('\n'.join(rows))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--quality', required=True, help='folder holding ItemQualities.dll and lang/en')
    ap.add_argument('--save', action='store_true', help='record this Quality as the checked version')
    a = ap.parse_args()
    now = {'text': read_text(a.quality), 'code': read_code(os.path.join(a.quality, 'ItemQualities.dll'))}
    if a.save:
        with open(SNAPSHOT, 'w', encoding='utf-8') as f:
            json.dump(now, f, indent=0, sort_keys=True)
        print('saved', SNAPSHOT)
        return
    with open(SNAPSHOT, encoding='utf-8') as f:
        old = json.load(f)
    compare('Tooltip text', old['text'], now['text'], lambda v: '')
    compare('Code classes', old['code'], now['code'],
            lambda v: '  (reads: %s)' % ', '.join(v['reads']) if v['reads'] else '')


if __name__ == '__main__':
    main()
