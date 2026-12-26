# 1.21.0

Built on 1.20.3.

## MoreQuality (Starstorm 2 / Hallowed Concepts)

* New `MoreQualitySecondaryStats.cs` with **39** item groups and **73** calculated lines sourced from MoreQuality **0.4.2** README + language tokens.
* Lookup runs when `HasMoreQuality` is true (soft dep already present).
* Most values use **Highest** tier semantics (absolute per quality tier), matching how MoreQuality describes effects.
* Coverage is strongest on Starstorm commons/uncommons with clear numbers; some unique SS2/HC effects remain token-only.
* Faithful still uses placeholder `AddonSecondaryStats` (config `EnableUnverifiedAddonLines`); Faithful quality numbers are largely config-driven templates.

## Still not full addon coverage

* Faithful: need config defaults from Faithful.dll / Risk of Options to mark verified.
* Remaining SS2 beta items and some HC hexes / equipment without clean numeric extraction.
