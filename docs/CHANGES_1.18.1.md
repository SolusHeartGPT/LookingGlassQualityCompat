# 1.18.1

Not yet tested in game. No Quality tooltip values change.

## Fixed
* Corrected the escaped Quality sprite markup in `TooltipCleanup.cs`, which prevented the 1.18.0 source from compiling.
* "With another stack" previews now include the previewed copy in LookingGlass base-effect calculations, matching the
  quality secondary lines.
* ClassicItemsQuality secondary lines now respect `ShowHighestTierLines`; highest-tier-only and custom-scaling lines
  keep their classifications (new `SecondaryKind.Custom`).

## Maintenance
* Notes in each source file on what depends on Quality and how to adjust it.
* `docs/UPDATING.md` and `tools/check_update.py` (lists what a Quality update changed).
* Log messages are plain ASCII and no longer mention old ClassicItemsQuality builds.

## Build
* The code fixes above were compiled against .NET Standard 2.1, the Risk of Rain 2 references, ItemQualities and
  DropPod LookingGlass 1.16.4 before the notes and log wording were merged in; the merge touches comments, headers and
  log strings only. Re-run a build after merging.
