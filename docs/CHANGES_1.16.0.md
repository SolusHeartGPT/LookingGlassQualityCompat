# 1.16.0

Not yet compiled or tested in game.

* Sticky Bomb radius, Shuriken cooldown and Polylute proc coefficient now include the quality bonus in
  LookingGlass's own line (src/BaseLineFolds.cs); the duplicate quality lines are gone.
* Quality equipment numbers are off by default, since each description already shows them
  (new config key `ShowEquipmentValues`).
* Removed "(quality bonus)" from labels.
* A base line gets the quality diamond only while a bonus changes it.
