# Creature direction following and doors

`EntityMovementRules.FollowDirection` follows original1090:17c6: straight, alternating one/two/three eighth-turns, then opposite. No random number is consumed. A blocked creature clears its heading and pays its scaled50 action cost. `LevelWorld.MoveEntity` connects this decision to the recovered admission and relocation rules.

A selected closed door uses the original18fe branch. A creature with opening trait2 opens it to terrain17; otherwise it breaks to terrain42. The creature stays in place, pays its scaled50 cost and preserves cell flags/object ownership. Original33e/33f messages are added only when the player-to-door line of sight succeeds. Current fixed humanoids open doors; rats cannot admit a closed door.

Evidence: `check_direction_following.py` runs6,144 actual17c6 control cases across all headings, admission masks and three species. The candidate-query order, chosen position, heading, clock and original instructions produce the retained digest3745fc5d0abbb008a0c108126a4aea25a43b9c989812daba295f854bb7a8c804. `check_entity_live_movement.py --following` retains24 complete native0874 turns, including actual admission and18fe relocation. `--doors` retains48 complete turns including visible and hidden doors, original message IDs, every map/object byte, heap ownership, creature state, clock and RNG. The shared runtime fixture checks these against C#; the existing864 door-branch cases also cover breaking.

Rendering calls are shimmed. These comparisons do not establish browser appearance, full enemy message presentation, other creature handlers, occupied transitions or a completed campaign.
