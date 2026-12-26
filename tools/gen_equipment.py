#!/usr/bin/env python3
"""
Generates src/Generated/QualityEquipmentData.g.cs from Quality's Equipment.txt.

    python3 gen_equipment.py <Quality>/lang/en/Equipment.txt ../src/Generated/QualityEquipmentData.g.cs

Each value is the number that follows a quality diamond in one tier's description. Not checked against code.
"""
import re, sys

TIERS = ['UNCOMMON', 'RARE', 'EPIC', 'LEGENDARY']
WORDS = dict(once=1, second=1, four=4, five=5, six=6, eight=8)

def L(label, slot, unit='Number', kind='Utility'):
    """slot: diamond index, or one per tier (None = the tier has no such value, shown as nothing)."""
    return label, slot if isinstance(slot, list) else [slot] * 4, unit, kind

SPEC = {
    'CLEANSE': [L('Cleanse duration', 0, 'Seconds')],
    'VENDINGMACHINE': [L('Extra drinks', 0), L('Free drink interval', 1, 'Seconds')],
    'COMMANDMISSILE': [L('Missiles per missile item', 0, kind='Damage')],
    'MULTISHOPCARD': [L('Copies per stage', 0), L('Chance for one more', [None, 1, 1, 1], 'Percentage')],
    'DEATHPROJECTILE': [L('Doll duration', 0, 'Seconds'), L('Elite-kill trigger chance', 1, 'Percentage')],
    'PASSIVEHEALING': [L('Ghost duration', 0, 'Seconds'), L('Max ghosts', 1)],
    'TEAMWARCRY': [L('Cooldown reduction during frenzy', 0, 'Seconds')],
    'GAINARMOR': [L('Armor while barrier is up', 1, kind='Healing')],
    'MOLOTOV': [L('Molotovs', 0, kind='Damage'), L('Burn damage per second', 1, 'Percentage', 'Damage'),
                L('Burn area growth', 2, 'Percentage')],
    'CRITONUSE': [L('Buff duration', 0, 'Seconds'), L('Weak point duration', 2, 'Seconds'),
                  L('Weak point crit damage', 3, 'Percentage', 'Damage')],
    'BFG': [L('Zap radius', 0, 'Meters'), L('Explosion radius', 1, 'Meters'),
            L('Damage growth per second', 2, 'Percentage', 'Damage'), L('Cooldown', 3, 'Seconds')],
    'BLACKHOLE': [L('Pull radius', 0, 'Meters'), L('Duration', 1, 'Seconds'), L('Pull strength bonus', 2, 'Percentage')],
    'SCANNER': [L('Cloaked chests per stage', [0, 0, None, None]), L('Large cloaked chests per stage', [None, 'a', 'a', 0])],
    'LIGHTNING': [L('Lightning strikes', [None, 0, 0, 0], kind='Damage'),
                  L('Chance for one extra strike', [0, 1, 1, None], 'Percentage')],
    'SAW': [L('Saw blades', 0, kind='Damage')],
    'LIFESTEALONHIT': [L('Duration', 0, 'Seconds'), L('Max movement speed', 1, 'Percentage')],
    'DRONEBACKUP': [L('Strike drones', 0, kind='Damage')],
    'GOLDGAT': [L('Ricochet every Nth bullet', 0), L('Ricochets', 1), L('Max fire rate', 2, 'Percentage', 'Damage')],
    'FIREBALLDASH': [L('Extra damage per enemy hit', 0, 'Percentage', 'Damage'), L('Extra radius per enemy hit', 1, 'Meters')],
    'JETPACK': [L('Bug spawn interval', 0, 'Seconds'), L('Bugs per spawn', 1), L('Bug missile TOTAL damage', 2, 'Percentage', 'Damage'),
                L('Evade chance per bug use', 3, 'Percentage')],
    'PARRY': [L('Captured projectile damage', 0, 'Percentage', 'Damage')],
    'HEALANDREVIVECONSUMED': [L('Sprout duration', 0, 'Seconds')],
    'QUESTVOLATILEBATTERY': [L('Explosion damage', 0, 'Percentage', 'Damage'), L('Cooldown', 1, 'Seconds')],
    'FRUIT': [L('Temporary health', 0, 'Percentage', 'Health'), L('Buff duration increase', 1, 'Percentage')],
    'GATEWAY': [L('Orb spawn interval', 0, 'Seconds'), L('Orbs on placement', 1)],
}

def main(src, out):
    text = open(src, encoding='utf-8-sig').read()
    desc = {}
    for m in re.finditer(r'"EQUIPMENT_(\w+?)_(UNCOMMON|RARE|EPIC|LEGENDARY)_DESC"\s*:\s*"((?:\\.|[^"\\])*)"', text):
        s = m[3].replace('<sprite name=\\"Quality\\">', '\u25c6')
        desc[m[1], m[2]] = re.sub(r'<[^>]+>', '', s).split('\u25c6')[1:]

    rows = []
    for item, lines in SPEC.items():
        for ti, tier in enumerate(TIERS):
            entries = []
            for label, slots, unit, kind in lines:
                slot = slots[ti]
                if slot is None:
                    continue
                if slot == 'a':            # "A large cloaked chest" / no large chest in this tier
                    value = 1 if tier == 'EPIC' else None
                    if value is None:
                        continue
                else:
                    seg = desc[item, tier][slot]
                    m = re.match(r'[\s(]*\+?(\d+(?:\.\d+)?|%s)(?!\d)' % '|'.join(WORDS), seg)
                    if not m:
                        sys.exit('%s %s slot %d: no number in %r; update SPEC' % (item, tier, slot, seg[:40]))
                    value = WORDS.get(m[1]) or float(m[1])
                if unit == 'Percentage':
                    value /= 100.0
                entries.append('L("%s", ItemStatsDef.ValueType.%s, ItemStatsDef.MeasurementUnits.%s, %.7gf)'
                               % (label, kind, unit, value))
            rows.append('            ["%s|%d"] = new[] { %s },' % (item, ti, ', '.join(entries)))

    code = '''// DO NOT EDIT: change SPEC in tools/gen_equipment.py and rerun it (docs/UPDATING.md).
// <auto-generated> by tools/gen_equipment.py from Quality's Equipment.txt - do not edit. </auto-generated>
using System;
using System.Collections.Generic;
using LookingGlass.ItemStatsNameSpace;

namespace LookingGlassQualityCompat
{
    internal static partial class EquipmentStats
    {
        // Key: base equipment token body and tier (0 = Uncommon).
        private static readonly Dictionary<string, Line[]> Data =
            new Dictionary<string, Line[]>(StringComparer.OrdinalIgnoreCase)
        {
%s
        };
    }
}
''' % '\n'.join(rows)
    open(out, 'w', encoding='utf-8', newline='\n').write(code)
    print(len(SPEC), 'equipment,', len(rows), 'tier entries')

if __name__ == '__main__':
    main(*sys.argv[1:3])
