![icon](icon.png)
# LookingGlass Quality Compat

Compatibility bridge to makes [LookingGlass](https://thunderstore.io/package/DropPod/LookingGlass/) item tooltips show **Quality** stacking correctly: secondary lines, mixed-tier totals, equipment stats, and optional supports for other modded quality items. 

Me like numbers.

## Requirements

- [BepInEx](https://thunderstore.io/c/riskofrain2/p/bbepis/BepInExPack/)
- [LookingGlass](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/)
- [Quality](https://thunderstore.io/c/riskofrain2/p/Goorakh/Quality/)
- [Risk of Options (config UI)](https://thunderstore.io/c/riskofrain2/p/Rune580/Risk_Of_Options/)

## Features (1.0.2)

| Feature                             | Description                                                                                       |
| ----------------------------------- | ------------------------------------------------------------------------------------------------- |
| Quality-to-LookingGlass integration | Adds Quality information to LookingGlass item-stat displays.                                      |
| Effective stack calculation         | Can use total effective stacks across quality groups instead of treating each tier independently. |
| Tier-aware secondary stats          | Displays secondary stat formulas according to the item's quality tier.                            |
| Highest-tier-only support           | Handles bonuses where only the highest owned quality tier should determine the value.             |
| Luck & Unique secondary support           | Handles luck bonus for items that benefit from it to determine the value.             |
| Unique secondary support           | Handles secondary stats special interaction (Ex: Quality Will-o'-the-wisp will show increased explosion size on items that it work on like sticky bomb.             |
| Quality group discovery             | Detects and incorporates quality groups from supported mods.                                      |
| LookingGlass definition mirroring   | Reuses existing LookingGlass stat definitions where available.                                    |
| Fallback stat registration          | Registers fallback entries for items without existing LookingGlass definitions.                   |
| Expanded secondary formulas         | Adds quality-aware secondary stat calculations to existing item groups.                           |
| Optional mod detection              | Detects integrations such as ClassicItemsQuality, MoreQuality and Faithful.                       |
## Features Showcase
![](images/effective-stacks.png)

Simple additive tier stacking for quality items.

![](images/ATG-Mixed-Tier-Stacking.png)
![](images/ATG-Proc-Luck.png)

Different tiers of ATG both stacking additively for dmg and big missile proc chance + highest quality for normal missile proc chance.
Also proc chance scaling with clover.

![](images/unique-mixed-tier.png)
![](images/explosion_going_past_bonus.png)

Effects that does hyperbolic calculation and multiplicative.
Unique case like will o wisp quality effect increasing explosion size for affected items and extra dmg for going past 1.0 proc coef.

And more!

### Supported integrations 

- [Quality](https://thunderstore.io/c/riskofrain2/p/Goorakh/Quality/)
- ClassicItemsQuality (WIP)
- [MoreQuality(Starstorm2)](https://thunderstore.io/package/Rewouh/MoreQuality/)
- [Faithful](https://thunderstore.io/c/riskofrain2/p/SpilledSoup_Projects/Faithful/)

## Install

Thunderstore / r2modman recommended.

Manual: place `LookingGlassQualityCompat.dll` in `BepInEx/plugins/`.

## Credits & License

* **[LookingGlass](https://github.com/Wet-Boys/LookingGlass)** by **Wet-Boys (DropPod)** Referenced for UI/stat integration and adapted for quality items stats calculation formulas. Licensed under **LGPL-3.0**.
* **[Quality (RoR2_ItemQualities)](https://github.com/Goorakh/RoR2_ItemQualities)** by **Goorakh** Referenced for Quality tier hooks, formulas and item definitions. Licensed under the **MIT License** (`Copyright (c) 2025 Gorakh`).
* **[Starstorm2](https://github.com/TeamMoonstorm/Starstorm2)** by **TeamMoonstorm** Referenced for formulas and item definitions. Licensed under **GPL-3.0**.
* **[Faithful](https://github.com/Matt-Wild/faithful)** by **Matt-Wild** Referenced for Quality tier hooks, formulas and item definitions.

This compatibility mod is licensed under the **GNU Lesser General Public License v3.0 (LGPL-3.0)**. Full source code is available on [GitHub](https://github.com/SolusHeartGPT/LookingGlassQualityCompat).

