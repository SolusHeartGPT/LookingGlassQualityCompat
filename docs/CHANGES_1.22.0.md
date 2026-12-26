# 1.22.0

## Faithful ItemDef name matching (2)

Faithful registers `itemDef.name` as `{SafeName}_FAITHFUL_{TOKEN}_ITEM` and
`nameToken` as `FAITHFUL_ITEM_{TOKEN}_NAME`. Lookup now resolves:

* `FAITHFUL_ITEM_COPPER_GEAR_NAME` → `COPPER_GEAR` → `CopperGear`
* `COPPER_GEAR_FAITHFUL_COPPER_GEAR_ITEM` → token / table key
* Explicit token map for all 20 quality-configured items

## MoreQuality leftovers (3)

* Added missing **item/hex** groups from MoreQuality 0.4.2 language (Diary, Galvanic Core,
  hex keys: Loss/Haunting/Famine/Mimicry/Leaping/Misfortune/Greed/Patience/Strife, Crucible, etc.).
* Added **Starstorm equipment** quality lines: Backthruster, Cloaking Headband, Greater Warbanner,
  Magnet, M.I.D.A.S., White Flag (`MoreQualityEquipment.cs`).

## Release hygiene (5)

* Version aligned to **1.22.0** in Plugin, csproj, and manifest.
* Source + plugin-ready zip packaging.

### Note

Some hex language keys are estimated from README pairing; if a hex token differs in-game, report the ItemDef name.
