# 1.20.3

Built on 1.20.2 Hotfix67.

## Base Quality MixedTier gaps closed

* **Queen's Gland (`BEETLEGLAND`)**: on-take-damage trigger count on the Guard — `1 / 3 / 6 / 10` per U/R/E/L copy (from `Items.BeetleGland`).
* **Sonorous Whispers (`ITEMDROPCHANCEONKILL`)**: rarity weight boost from code (`1 / 2 / 4 / 8` per U/R/E/L); green weight × `(1+boost)`, red weight × `(1+boost)²`.
* **Ice Ring (`ICERING`)**: freeze-execute line forced to **Sum** of the Quality reduction coefficients so tooltips match the token (generator had marked it Hyperbolic incorrectly for display).

## Hygiene

* Aligned `PluginVersion`, `.csproj` Version, and `manifest.json` to **1.20.3**.

Laser Turbine kill-window / explosion-radius bonuses were already covered by generated lines matching Quality's code.
