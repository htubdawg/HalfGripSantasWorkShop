# Handoff

Overwrite this file when you stop. The old running log is in [archive/handoff-log.md](archive/handoff-log.md).

## Where things stand (2026-12-16, 0.0.109-dev)

- The build is **0.0.109-dev**, room protocol **40** (the ammo message changed). It has the whole run: six zones, two Yetis, the
  final truck fight with Santa's drops, the Arctic exit with the train, and results.
- The six code fixes the owner agreed after the 2026-12-16 audit are in (below). Checked: 0.419 compile with the stand-in HalfGripTools
  (0 warnings, 0 errors), `tools/bosssim` (new ammo message and pair stagger checks) and `tools/routecheck` passed. Nothing run in game.
- The owner has played earlier builds solo and as host and guest. Still unconfirmed on a guest: the truck's front-pass freeze and the
  Yeti's snow and ice effects.
- The work branch is the one the owner names in the chat. Don't hardcode one in the docs. History is in [archive/](archive/).

## Audit fixes (0.0.109-dev)

1. **One taker per ammo barrel.** A guest's touch or shot is now only a claim: the guest keeps its copy and asks the host (again
   after 0.55 s if still touching). The host gives the barrel to the first claim, or to its own car or AI if they got there first, and
   sends every machine the barrel's number and the winner's peer id (`BossRoom.Ammo(seq, winner)`). Every guest clears the barrel;
   only the named winner refills, and only if it had asked (`ChaseBarrel.ReceiveAmmoClaim`).
2. **Red barrel damage per machine.** The host no longer runs the stock `AreaBlast` for the explosive barrel. Every machine applies
   the confirmed blast to the cars it drives (`BossChase.ApplyBlast`, same falloff and 26 × attack-scale damage), once per barrel
   number, even if its copy is already gone. Guests now take full damage, not the PvP share.
3. **Village pairs staggered.** The second barrel launches `BarrelRules.PairStagger` (0.5 s) after the first on the race clock,
   counted from the cue's release so a late guest stays in step; it is dropped if the fight stops first. Not yet seen: how the second
   barrel looks leaving the bay half a second after the throw.
4. **Physics step guarded.** In `BossChase.FixedUpdate`, the truck's step pose, the results and the race-end wind-down each have their
   own try/catch and log once.
5. **Whiteout cleared at race end.** `ChaseEffects.ClearDriverView` lifts the snow and frost whiteout and front ice when the race
   ends for this driver, including the host who finished while others fight on.
6. **Room messages one at a time.** `ReadRoom` hands each message to `ReadMessage` in its own try/catch.

Next: the owner's [live checks](TESTING.md#audit-fixes-00109-dev) and the [factory front test](TESTING.md#factory-front-collision).

**Dropped by the owner:** ammo starvation when tailgating in the Arctic ("the player can just choose to not tailgate"); optional
mods looked up on every scene load; friendly fire (stays on for now).

**Withdrawn audit findings** (checked and wrong, don't raise again): the Yeti escaping while a guest is on a catch-up tow (the exit
barricades stop the host finishing mid-fight, and `Escape()` does nothing once cleared); room results lost on a scene unload (neither
the game nor the Multiplayer mod loads scenes additively).

## Open multiplayer work

From the last room playtest, in [PLAN.md](PLAN.md#multiplayer-playtest-follow-up): add focused `Debug.VerboseLog` events for the
front-pass freeze and the Yeti's snow and ice effects on both machines, close the late-cue release gap (`ReadRoom`/`FollowTick`
only release a late barrel cue, so a late snow cloud, slick, frost bolt or ice wall can warn and never land), then run the
[two-human checks](TESTING.md#multiplayer-barrels-and-freeze).
