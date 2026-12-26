# When Quality updates

Run these from the mod folder. `<Q>` is the new Quality package's `plugins/Quality` folder. Python 3 only.

1. **See what changed**
   `python3 -B tools/check_update.py --quality <Q>`
2. **Regenerate**
   `python3 -B tools/gen_secondaries.py --items-txt <Q>/lang/en/Items.txt --dll <Q>/ItemQualities.dll --out src/Generated/QualitySecondaryData.g.cs --report docs/SECONDARY_COVERAGE.md`
   `python3 -B tools/gen_equipment.py <Q>/lang/en/Equipment.txt src/Generated/QualityEquipmentData.g.cs`
3. **Re-check by hand** each changed class the report listed, in this order:

   | If the item appears in | Look at |
   |---|---|
   | `src/MixedTierData.cs` | formula and corrections |
   | `src/LuckRolls.cs` | how the chance is rolled |
   | `src/BaseLineFolds.cs` and `MergeRules` in `src/QualitySecondaryStats.cs` | value folded into a base line |
   | `REVIEWED` / `HAND_CHECKED` in `tools/gen_secondaries.py` | hand-read values |
   | `docs/SECONDARY_COVERAGE.md` | lines the generator skipped, and why |

   To read the code, open `ItemQualities.dll` in ILSpy or dnSpyEx and go to the class.
4. Update the Quality dependency in `manifest.json`, bump the version, build.
5. In game, hover a few changed items with one copy, then with mixed tiers.
6. **Accept the new version**
   `python3 -B tools/check_update.py --quality <Q> --save`

## Common tweaks

* Change a label: `tools/labels.py`, then regenerate.
* Change a hand-written number: `src/MixedTierData.cs` (order is Uncommon, Rare, Epic, Legendary; 25% = 0.25f).
* Override a generated number: add a block under CORRECTIONS in `src/MixedTierData.cs`.
  Do not edit `*.g.cs`; regenerating overwrites it.
* New item: add its labels in `tools/labels.py`, regenerate, read the coverage report.

## Limits

* `tools/quality_snapshot.json` is Quality 0.8.8.
* The check covers Quality's English item and equipment descriptions and its DLL. It does not see prefab
  values, the base game, LookingGlass or ClassicItemsQuality.
