# Playable Episode I spell casting (updated 2026-10-21)

The session connects six starter spells and learned Detect Monsters (8), Detect Traps (9), Levitation (11), Neutralize Poison (12), Heal Medium Wounds (14), Resist Fire/Cold/Lightning (18–20) and Healing (30). Unsupported spell indices remain unavailable. See `SHIELD_EXPIRY.md` for Shield stack/expiry/transition evidence, `OBJECT_DETECTION.md` for prepaid detection, ring timing and interruption, and `STARTER_CASTING.md` for original instructions and effect evidence. The source is episode I, SHA256 `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`.

## State and ordering

`OpeningGameSession.CastSpell` rejects unlearned/disabled spell bytes, unsupported indices and merchant/modal/dead states before mutation. Insufficient mana opens a resumable confirmation using original text IDs3f4/3f5. Mana, RNG, health and game time remain unchanged until the answer. No cancels without changing the native state. Yes invokes the original debit/overdraw rules, including permanent Constitution loss. Ordinary actions remain blocked while confirmation or animation is pending.

`LevelWorld.BeginHealingSpell` separates the original continuation at the animation boundary. The previous synchronous `CastHealingSpell` wrapper still runs the complete native fixtures. Animated healing/Shield and their scheduler charge run after animation; Detect Objects and Detect Traps prepay their300-unit charge and can be interrupted before animation. Levitation applies status plus its level+15 reverse callback immediately, then charges its50-unit action. Even fatal overdraw continues through the effect/time charge, preserving death phase/reason.

For an enabled animation, the session samples its host clock in centiseconds and emits100 original RNG-generated points. For healing, the browser paints them with the original COLORREF palette inside a32x32 elliptical clip, waits for its next animation frame, and acknowledges that batch. The server then performs the original deadline comparison, including hour/midnight rollover. It either emits another100-point batch or finishes healing and the original50-unit scaled time charge. Snapshot/scene reads do not consume animation RNG.

As in the original, the batch count depends on actual drawing/timing. Browser painting and request latency contribute to that time here; this does **not** assert that modern browser timing reproduces a particular Win3.1 machine's batch count. The native fixtures use injected deterministic clock samples to compare exact batches and RNG. The original pixel palette, positions and clip geometry are retained; exact Canvas-versus-Win16-GDI ellipse rasterization has not been verified.

Each cast has an ID and each animation batch has a sequence. Retrying the most recently acknowledged batch returns the current batch without advancing RNG. Retrying the final acknowledgement returns the completed state without another heal/time charge. Invalid/stale IDs, negative sequences and out-of-order frames are rejected. This protects state during ordinary sequential request retries; it is not a general replay log.

GET-session responses carry the pending confirmation or current animation batch. Reloading restores the modal or resumes that batch; a failed frame shows Resume casting. Server restarts still discard sessions because disk saves are not implemented. Input remains blocked during an interrupted cast until it resumes.

## Public routes

- POST `/api/games/{id}/spells/cast`, body `{ "index": 0 }`.
- POST `/api/games/{id}/spells/confirm`, body `{ "castId": "...", "proceed": true|false }`.
- POST `/api/games/{id}/spells/frame`, body `{ "castId": "...", "sequence": 0 }`.

Missing sessions return404; missing/malformed choices or unmatched frames return400; unavailable gameplay actions return409. Only the server computes animation RNG and spell/time effects. Shield uses spell index5 and destination pixel inversion; the same modal/frame protocol applies. `SpellView.CanCast` advertises the currently available action. Older previews without that field show spell names without a Cast control.

## Evidence

- `check_healing_cast.py` / `HealingCastSelfTest`: **72 complete native casts**, including cancellation, signed mana wrap, Constitution loss/five deaths, healing, animation/RNG, scheduler/calendar and every heap record. The last24 casts put an active original Kobold/Goblin/Giant Rat near the player; real post-animation movement/melee and original attack messages execute. GDI/device/sound/input presentation imports are shimmed, the animation clock is deterministic, and spawning/active effect queues are absent.
- `OpeningCastingSelfTest`: deterministic session clock crossing midnight; first100-point batch/300 RNG draws, unchanged world time until finish, modal action rejection, wrong ID/sequence rejection without native-state/item mutation, frame/final retries, insufficient-mana cancellation and confirmed overdraw, learned eligibility.
- `check_levitation_spell_cast.py` / `LevitationSpellCastSelfTest`: **32 complete native casts** cover mana confirmation/overdraw, signed Levitation status, the type62 level+15 expiry, messages, RNG, scheduler time and retained heap records. The learned session path is checked; no new HTTP/browser traversal was run for index11.
- `check_play_controls.cjs`: actual client code with a DOM/Canvas test double checks Cast/Yes/No/frame routing, focus trapping, original pixel drawing/clip calls, concurrent-action blocking, frame failure/resume, and reloaded confirmation/animation. This does not verify browser appearance.
- `check_casting_http.py`: actual running endpoints, all original opening prerequisites, normal casts,100-point/color/bounds checks, blocked conflicting actions, invalid requests, snapshot resume, frame/final retries, mana depletion, No leaving state unchanged and Yes charging overdraw.
- `check_encounter_http.py --death`: dead characters reject the new cast route and preserve state, alongside existing scene/assets/combat checks.

In this session, actual in-app-browser setup failed with no available backend; the separate browser-test fallback also returned Transport closed. No rendered-browser or native Windows appearance claim is made. Complete magic, later areas, both campaigns, broader inventory actions and disk saving remain unfinished.
