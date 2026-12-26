# 1.22.1

## Hex token mapping (MoreQuality / Hallowed Concepts)

Corrected language-key → hex mapping from MoreQuality 0.4.2 `Items.txt`:

| Token | Hex |
|-------|-----|
| BLINDNESS | Blindness |
| HEXCURSE | Pain |
| HEXHAUNTING | Haunting |
| HEXMOUNTAIN | **Strife** (not Acceleration) |
| INCREASEDDIFFICULTY | **Rain** (not Strife) |
| LOWERHEALING | Famine |
| MIMICRY | Mimicry |
| OUTOFTPRADIUS | Patience |
| RANDOMDEBUFFONINTERACT | Misfortune |
| ROAMINGITEMDISABLE | Loss |
| SHAREITEMSWITHENEMIES | Greed |
| SLIPPERYGROUND | **Acceleration** (not Leaping) |
| WEAKASSHAMSTRING | **Leaping** |
| BARRIERENEMIESONKILL | Ossification |

Formulas rewritten to match language values. `MapHexAlias` maps `HexOf*` / HC-style names onto these keys.
