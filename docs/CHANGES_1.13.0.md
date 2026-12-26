# 1.13.0

Not yet compiled or tested in game.

* 19 more item values (16 items plus the second Zoea and Sticky Bomb slots), each read from Quality 0.8.8's code
  (`REVIEWED` in tools/gen_secondaries.py). Coverage: 169 lines, 108 of 145 items.
* Big missile chance and Stealthkit chance are affected by luck.
* Quality equipment tooltips show that tier's values (tools/gen_equipment.py, src/EquipmentStats.cs).
  Read from tooltips only, not checked against code. Config: `ShowEquipmentLines`; also off with `ShowTextDerivedLines`.
* Removed the "Quality equipment tier present" placeholder.
* White items without a LookingGlass entry show quality lines only while you own (or preview) a quality copy.

## To check in game
* Log line "EquipmentStats: registered N variants": far below 100 means some equipment tokens did not match.
* Preon, Capacitor (all four tiers) and Radar Scanner tooltips.
* A white item with no LookingGlass entry, with and without a quality copy.

## Updating equipment values
    python3 tools/gen_equipment.py <Quality>/lang/en/Equipment.txt src/Generated/QualityEquipmentData.g.cs
