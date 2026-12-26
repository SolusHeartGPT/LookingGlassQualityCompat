# 1.12.0

Not yet compiled or tested in game.

* Command and scrapper menus: LookingGlass passes no CharacterMaster there; the local player's is now used.
* "With another stack" previews include the new quality copy in the quality lines.
* Hoof, Syringe and Energy Drink: the quality bonus is added into LookingGlass's own line (needs UseEffectiveStacks).
  Example: 2 white + 2 Uncommon Hoof shows 78% movement speed instead of 56% plus 22%.
* White items now show quality lines when you own a quality copy.
* Skill-icon proc list: quality variants no longer add duplicate entries.

* 9 values the generator skips are now calculated (src/MixedTierData.cs), from Quality's code.
* Boss damage bonus: Rare and Epic follow the code (1.5% / 1.25%), not Quality's tooltip.

Code and tooltip disagree in Quality 0.8.8 (the code is followed):
* Boss damage bonus: Rare/Epic per-kill damage swapped.
* Legendary orb recharge: 2.5 s in code, 3 s in tooltip.
* Legendary Behemoth: 0.9 proc coefficient in code, 1.0 in tooltip.

* Luck is applied to 12 chance lines that Quality rolls with it (src/LuckRolls.cs). Single rolls are capped at 100%.

* Singularity Band: the quality damage line now includes the flat 200% Quality adds (one Uncommon: 500%, was 300%).
* White-item quality lines are skipped if another mod replaced the LookingGlass entry after registration.
