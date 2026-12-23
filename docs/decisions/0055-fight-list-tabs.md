# 0055: Fight list with a tab per group, previews with room for ten kinds

Date: 2026-12-23. M11 task 1, following the task text in `docs/plan.md` (M11). M11 brings four kinds of enemy and at least three mixed fights, and the list was full at nine rows a column, the previews at six kinds (decisions 0052 and 0053). Claude proposed the layout, open for the owner's review in this task's pull request. The owner's hand test on 2026-12-23: ok, with two changes, the look of what is picked and the icons (`docs/manual/M11.md`). Replaces the three columns of 0052 and the preview sizes of 0052 and 0053.

- **A tab per group:** Training, One enemy, Mixed, Random and custom. Only the fights of one group show, in columns of six, two columns wide: room for twelve fights a group.
- **A tab picks a fight:** the one picked last in its group, or its first. So the picked fight is always on show, and going back to a group finds the fight left there. The screen opens on the group of the picked fight.
- **Preview:** up to three kinds as before, large and one under the other. More show at 40 px in two columns of five, in the random and in the custom fight alike.
- **What is picked (owner):** the picked tab, fight, hull card and difficulty share one look (`PickStyles`): nearly black with the bright blue edge the hull cards had.
- **Icons (owner):** a symbol for each tab, and on each fight the ships it brings, up to three at its right end, so the names stay in line. Ships are the game's sprites, so a new enemy needs no icon of its own; the symbols are drawn in code. Two tabs and one fight got shorter names to make room.
- **Nothing moves:** the list and the preview have a fixed width and their row a fixed height, so the hull cards and all below stay where they are whatever is picked.
- **Checks:** `LoadoutCheck` picks every fight and presses every tab; `LoadoutRoomCheck` shows ten kinds and a group of twelve, more than the game has, so a change that would not hold M11 fails now.
- **Rejected:** generated images for the icons (at 22 px they turn to mud, and the ships have sprites already); a scrolling list (hides fights); a drop-down for the fights (two clicks and no overview); a tab that only shows its group (the preview would then show a fight that is not in the list).
- **Revisit when:** a group gets a thirteenth fight, an eleventh kind comes, or M12 adds the choice of an arena: about 20 px of height are left.
