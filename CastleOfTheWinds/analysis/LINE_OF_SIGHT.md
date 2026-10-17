# Original line of sight

Native10a0:14ce traverses intermediate cells through15e6;2260 tests bit40 of the terrain definition at CS21:010e+terrain*4. A set bit blocks sight. Source exports are in `evidence/ghidra/episode-1-line-of-sight`.

The traversal orders endpoints by X. Equal X starts at the second endpoint, including vertical lines. The major-axis error term starts at twice the minor delta minus the major delta; a nonnegative error advances the minor axis. Both endpoint cells are excluded from opacity tests, and identical points succeed immediately. The terrain opacity helper neither tests creatures nor map-cell visibility flags.

`VisibilityRules.HasLineOfSight` implements the traversal with a terrain predicate. `check_line_of_sight.py` executes the actual14ce,15e6 and2260 code without substituted helpers or API shims. Its4096 fixtures use original terrain definitions for all256 byte values, coordinate pairs across64x64 maps, clear/opaque/random/sparse patterns, and log each queried coordinate. C# compares every trace and the combined digest `48fd0eb6aa35e34a2f8e79c04c3c97c3aeea0de2f22856afa35c02e8fc308ddd`:1435 visible results and50188 queried cells.

The first trace comparison caught the native vertical-line endpoint ordering; that case remains in the permanent fixture. The test proves traversal and source terrain-opacity parity. It does not prove rendering, whole AI turns or the still-unconnected live creature action loop.
