# 1.17.0

Fixes a 1.16.0 build error (SecondaryLine has no Label field).

Not yet compiled or tested in game.

* ClassicItemsQuality items are now covered here (src/ClassicItemsStats.cs), with formulas taken from its
  effect code. Luck, previews, mixed tiers, zero-line hiding and its item toggles / effect strength apply.
  Its own LookingGlass entries are replaced.
* Its equipment gets no extra lines (the descriptions already show the numbers).
* Not listed: Permafrost slow chance and duration (no code applies them).

## Differences from ClassicItemsQuality's old tooltips (this mod follows the code)
* Tough Times armor per stack is 4/7/11/16 (old table 4/6/9/12); max stacks start at 5/6/7/8 (old: 5).
* Added: Royal Medallion proc chance and duration, Snake Eyes stack chance, Infernal Retaliation radius.
