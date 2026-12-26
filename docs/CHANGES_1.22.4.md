# 1.22.4

Synced to ClassicItemsQuality 1.0.30 (Hotfix83). Uncompiled and untested in game.

- Permafrost: removed the "Freeze chance" line (CIQ has no freeze roll).
- Equipment: CIQ equipment tokens are `CLASSICITEMSRETURNS_EQUIPMENT_*` (Prescriptions is `DRUGS`), which the old `EQUIPMENT_` check never matched. Jar of Souls, Drone Repair Kit, Prescriptions, Gigantic Amethyst and Thqwibs get lines again (needs ShowEquipmentValues).
- Prescriptions: Overdose lines removed. Added "Kill stacks gained on reactivation" 1/2/3/4 and "Frenzy duration bonus" 1/2/4/7s.
- Royal Medallion: orb now drops from Elite hits only (label updated); added the stack cap 10/12/15/20.
- Hyper-Threader: added the red barrage lines (chance 8/10/12/15%, strikes 3/3/4/5, 80% per strike, 1s cooldown).
- Restored fixed-value lines: Access Codes barrage damage/radius/duration/stun, Mu Construct Overcharge duration, Tough Times armor duration, Smart Shopper cashback duration, Thallium ticks to saturate.
- Header comment now says ClassicItemsQuality 1.0.30.
- Mortar Tube: "Large mortar chance" now scales additively per copy (capped at 100%).
- Hyper-Threader: "Fracture burn damage over 4s" now shows the real total (2x the old multiplier value).
- Mortar Tube: the large-mortar chance label now says it applies when a mortar fires (CIQ rolls normal first, then large).
