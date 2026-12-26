# 1.14.0

Not yet compiled or tested in game.

Added 54 hand-read formulas for 30 items (src/MixedTierData.cs). 132 of 145 quality items now have at least one
calculated line. SECONDARY_COVERAGE.md counts generator output only, not these formulas.

## Assumptions to check in game
* Polylute extra damage assumes the vanilla lightning proc coefficient of 0.2.
* Safer Spaces void damage assumes the fog buff's stacks equal your total quality copies.
* Old War Stealthkit threshold is 32.5% at one Uncommon by code; Quality's tooltip says 30%.

## Deliberately left out (formula not found or unclear)
* Queen's Gland trigger counts.
* Sonorous Whispers drop odds (the code scales drop-table weights, not the percentages in the tooltip).
* Genesis Loop chance of a lesser nova when damaged.
* Defense Nucleus construct count and shield radius.
* Runald's freeze duration (the same at every tier).
