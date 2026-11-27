# ThirdPerson mirror pilot (1.0.1-ozlin.2)

From the already-tested OZLIN 1.0.1-ozlin.1 trace API compatibility source. Source license Apache-2.0 remains in LICENSE.

- `!mirror` opens a camera in front of your living character, facing its chest, subject to the same configured permission and enable switch as `!tp`. `!mirror` again restores first-person.
- `!tp` changes active mirror to the ordinary rear camera, and `!mirror` changes a rear camera to the front view without creating a second camera. A requested switch blocked by a wall retains the previous safe mode. `mirror` is reserved and cannot also be configured as a rear camera alias.
- The front camera follows yaw each tick, clips inward by a bounded hull trace and exits when the model cannot fit. Front mode uses immediate safe positions rather than lerping through walls; rear mode keeps its previous interpolation and collision behavior. Third-person damage policy stays in effect.
- Same camera pools plus per-session mirror mode enable existing player/round/map cleanup. Smooth delayed activation cannot reapply a retired camera; mirror unload restores the active client's view before deleting the camera.

Offline: 24 checks on real command bindings, cvar/permission guards, session mode, front look-at, wall handling, trace dimensions and CLR method preparation. Native camera rendering was not tested offline.

Pilot: at an idle time, back up original DLL and resources. Stage and hash-check the DLL before making it active, then merge new `tp.mirror.*` strings into en/es resources (do not discard local changes), and keep existing config. Test on a living client: `!mirror` in open space, rotate, walk toward a wall, `!mirror` off, then `!tp` → `!mirror` → `!tp`, check recovery after death. Roll back to the previous verified release if the pilot regresses.
