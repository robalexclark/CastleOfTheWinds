# Playable Light targeting

Episode I source SHA256: `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`.

Light is connected through `LevelWorld`, `OpeningGameSession`, cast/target/cancel API routes and learned-spell controls. Click a map tile or move the target caret with movement keys and press Enter. Escape cancels. Pending targeting blocks ordinary gameplay and survives session reload. Cancellation does not refund mana or consume time. A successful target applies the recovered clipping/lighting rules and then charges the saved50-unit action cost. Invalid IDs and coordinates reject before mutation; completed request retries do not repeat the effect or time charge.

`check_light_cast.py` executes72 complete original cast cases: normal, insufficient, wrapped and fatal Constitution-overdraw states, active nearby creatures,224 invalid cursor positions,42 target completions and14 Escape cancellations. `LightCastSelfTest` compares pending/final map, heap, flags, vitals, RNG, calendar and raw target state. The original targeted dispatcher restores phase1 even after fatal overdraw; the reconstruction preserves that behavior. Attribute death changes the phase byte while retaining the adjacent flags byte.

`check_lit_fixed_scenes.py` and `LitFixedSceneSelfTest` compare eight actual town/farm Light snapshots and10,892 native draw operations. Those outdoor casts leave their already-lit maps unchanged. `check_lit_second_scene.py` adds an actual occupied-area Light terrain trace. Graphics initializer1008:04ca supplies the lit terrain's previously missing brush mappings, including original bitmap181/182 patterns. Session town/farm scenes now read current world terrain, preserving whole-scene building anchors. Occupied scenes retain the existing live actor/floor composition.

`check_light_http.py` checks public routes across areas0/1/2, pending resume, blocked ordinary input, invalid bounds and identities, cancellation/completion retry safety, clock/mana charges and five changed occupied-area cells that retain lighting after leaving and revisiting. `check_play_controls.cjs` covers mouse coordinates, keyboard selection, Escape, failed-request recovery and current-scene refresh through a DOM/canvas double.

Run HTTP checks with `CASTLE_HTTP_BASE=http://127.0.0.1:5097 python3 CastleOfTheWinds/analysis/check_light_http.py`. Native scripts use `analysis/venv/bin/python`. Native effect geometry and original20-span overflow boundaries are documented in [LIGHT_EFFECTS.md](LIGHT_EFFECTS.md).

No original Windows rasterization or actual browser appearance proof is claimed. Campaigns, remaining spells and disk saves are unfinished; sessions are memory-only.
