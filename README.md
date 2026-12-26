# LookingGlass Quality Compat 1.22.0

Soft-dependency bridge so **LookingGlass** shows calculated stats for **Quality** variants.

## Supports

* **Quality** (vanilla) — effective stacks + secondary formulas + MixedTier
* **ClassicItemsQuality** — CIR secondaries (incl. Permafrost HF67); defers when CIQ owns LookingGlass
* **MoreQuality** — Starstorm 2 / Hallowed Concepts items, hexes, equipment
* **Faithful** — quality secondaries from CreateQualitySetting defaults + robust name matching

## Install

1. LookingGlass, Quality (and optional CIQ / MoreQuality / Faithful)
2. Drop `LookingGlassQualityCompat.dll` into `BepInEx/plugins`

## Config

`BepInEx/config/com.LookingGlassQualityCompat.cfg` (also Risk of Options when present)

* `UseEffectiveStacks` — base formulas use group total stacks
* `ShowTextDerivedLines` / `ShowEquipmentValues` / `HideZeroLines` / etc.

## Build

Point csproj HintPaths at your RoR2 + mod assemblies, then `dotnet build -c Release`.


## 1.22.3

Updated ClassicItemsQuality Royal Medallion stats for the Hotfix80 Royal Favor collectible blue-orb implementation.
