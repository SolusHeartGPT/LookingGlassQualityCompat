# 1.21.1

## Faithful config defaults

Extracted from Faithful **1.6.2** source (`CreateQualitySetting` U/R/E/L defaults + `UpdateValues` scales).

* New `FaithfulSecondaryStats.cs` with verified lines for 20 items that define quality settings.
* Active when Faithful is loaded (not gated by `EnableUnverifiedAddonLines`).
* Note: in-game Risk of Options changes are **not** read live; tooltips use **defaults**.

### Defaults (U / R / E / L)

See docs or source. Examples:
* Copper Gear: AS 5/10/20/30%, duration 2.5/5/10/15s
* Longshot Geode: distance 35/30/25/20m, damage 25/35/50/75%
* Hermit's Shawl: block cost 4/3/2/1, heal 5/15/30/50
* No quality settings in source: Hastening Greave, Cauterizing Greave
