# 1.18.0

Not yet compiled or tested in game.

## Fixed
* Drone Weapons revive chance and Squid Polyp turret upgrade chance now include luck.
* Solus probe beam: shown as radius 1/3/8/14 m (was "width" 2/4/8/14 m, taken from the tooltip).
* Quail jump max speed: follows the code, 5 jumps per quality copy times the per-jump bonus of all copies.
  One copy matches the tooltip; two Uncommon give 400%, not 200%.

## Checked against code, values unchanged (now verified)
Bear immunity per 10% blocked, stored-healing immunity, Power Elixir burn damage, big lightning radius,
Slug max health cap, probe beam damage and duration.

## Still not fully confirmed (values unchanged)
* Bustling Fungus bubble radius and fire storm max radius: scale with the code's numbers, but the final size
  comes from a prefab.
* Equipment drone cooldown: the code gives drones 1/2/3/4 hidden items per copy; the 10% per item is the base game's.
* Chronobauble slow strength: the code adds 1/2/3/5 to the slow-down factor, which I could not turn into the
  tooltip's -75% to -90%.
