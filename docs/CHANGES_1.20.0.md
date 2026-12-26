# 1.20.0

Built on 1.19.1. Not yet compiled or tested in game.

* LookingGlass's own lines now include the quality bonus for Lysate Cell Special cooldown reduction and Pearl health.
* Quality Will-o'-the-wisp's explosion bonus is added to the radius of Wisp, Voidsent Flame, Gasoline, Behemoth,
  Sticky Bomb, Shatterspleen and Faraday Spur (src/BaseLineFolds.cs).
* Clearer labels for Crowbar, Delicate Watch, Hopoo Feather, Bison Steak, Red Whip and Will-o'-the-wisp.
* manifest, PluginVersion and .csproj all read 1.20.0 (they disagreed in 1.19.1).

## Check in game
* With a quality Wisp: the seven radius lines. Voidsent Flame and Shatterspleen rely on their base-game
  blasts being DelayBlasts.
* Pearl: assumes Quality's health multiplier adds to Pearl's own.
