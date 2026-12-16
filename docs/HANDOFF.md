# Handoff

Overwrite this file when you stop. The old running log is in [archive/handoff-log.md](archive/handoff-log.md).

## Where things stand (2026-12-16, 0.0.108-dev)

- The build is **0.0.108-dev**, room protocol 39. It has the whole run: six zones, two Yetis, the final truck fight with Santa's
  drops, the Arctic exit with the train, and results. Both 0.419 compiles, `tools/bosssim` and `tools/routecheck` passed at `21f00f6`.
- The owner has played it solo and as host and guest in a two-human room. The barrels show on the guest, including the ammo
  barrel with blue bands. Still unconfirmed on a guest: the truck's front-pass freeze, and the Yeti's snow and ice effects.
- The work branch is the one the owner names in the chat. Don't hardcode one in the docs.
- The docs were cleaned up on 2026-12-16. History moved to [archive/](archive/). `CLAUDE.md`'s Status is now a short summary.

## Audit (2026-12-16)

The owner asked for a full audit, then a second multiplayer pass made by reading the Multiplayer mod's source
(`4l3x4nd3r0/HalfGripMods`, `mods/Multiplayer`, 1.1.1 at `47d3bab`). The owner's answers decide what is fixed.

**To fix next (agreed with the owner), in this order after the docs:**

1. **The ammo barrel can be taken twice.** A guest refills its rack as soon as its car touches the barrel and only then tells the
   host (`ChaseBarrel` touch → `BarrelAmmo.Refill`, `BossChase.AmmoTaken` → `SendToHost`). The host's `Msg.Ammo` handler ignores a
   failed `ClearAmmo`, so a second car (on the host or another guest) can also refill from the same barrel. Fix: the guest asks the
   host and refills only on the host's answer, as Santa's gift presents already do (`BossChase.cs` around 578–624).
2. **Red barrel damage on guests follows the PvP setting.** `ChaseBarrel.SettleBurst` runs `AreaBlast.Apply(…, BlastSource.World)`
   on the host only. A World source counts as player damage, so the Multiplayer mod scales the damage to each guest's car by the
   room's PvP Explosion setting (default 0.5) and sends it on (`Combat.RouteDamage`). Fix: each machine applies the blast to the
   cars it drives, as the ammo blast already does (`BossChase.ApplyAmmoBlast`).
3. **Stagger Village Streets' paired barrels** by about half a second on the shared race clock (owner). Now both launch on the same
   tick (`BossChase.cs` around 1603–1612).
4. **Error handling in `BossChase.FixedUpdate`.** `truck.ToStep()`, `TrackResults()` and the race-over branch are outside any
   try/catch, so one exception there repeats every physics step.
5. **The snow and frost whiteout can stay on after the race ends** (owner: "a huge bug"). `ChaseEffects` counts the whiteout down
   only while the chase drives it; if the race ends within 3 s of a hit the countdown stops and the white screen stays. It is
   cleared only from the `RaceOutcomeText.Show` patch. Fix: clear it on any race end and when the chase stops.
6. **One bad room message drops the rest of the batch.** `BossChase.ReadRoom` wraps the whole batch in one try/catch. Give each
   message its own.

After the fixes: compile with `tools/check.sh`, run both sims, bump the version, add the live checks to [TESTING.md](TESTING.md),
update this file and Status, commit and push.

**Owner tests next:** the factory front's collision ([checklist](TESTING.md#factory-front-collision)). Its `MeshCollider` uses a
mesh that `PackedMesh.ReadMesh` makes non-readable; the walls along the road are known to collide.

**Dropped by the owner:** ammo starvation when tailgating in the Arctic ("the player can just choose to not tailgate"); optional
mods looked up on every scene load; friendly fire (stays on for now).

**Waiting on the owner:** whether the Multiplayer mod's RANDOM map should be able to pick Santa's Workshop. It can now; nobody gets
dropped, since a room only admits players with the host's mods.

**Withdrawn audit findings** (checked and wrong, don't raise again): the Yeti escaping while a guest is on a catch-up tow (the exit
barricades stop the host finishing mid-fight, and `Escape()` does nothing once cleared); room results lost on a scene unload (neither
the game nor the Multiplayer mod loads scenes additively).

## Open multiplayer work

From the last room playtest, in [PLAN.md](PLAN.md#multiplayer-playtest-follow-up): add focused `Debug.VerboseLog` events for the
front-pass freeze and the Yeti's snow and ice effects on both machines, close the late-cue release gap (`ReadRoom`/`FollowTick`
only release a late barrel cue, so a late snow cloud, slick, frost bolt or ice wall can warn and never land), then run the
[two-human checks](TESTING.md#multiplayer-barrels-and-freeze).
