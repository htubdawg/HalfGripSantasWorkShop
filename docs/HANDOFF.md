# Handoff

Overwrite this file when you stop. The old running log is in [archive/handoff-log.md](archive/handoff-log.md).

## Where things stand (2026-12-18, 0.0.111)

- The build is **0.0.111** (release candidate), room protocol **40** (no message changed). It has the whole run: six zones, two Yetis, the final truck
  fight with Santa's drops, the Arctic exit with the train, and results.
- The owner plans to **release it unfinished** and reports that their testing looks fine (2026-12-18). No release tag exists yet.
- Checked for 0.0.111: 0.419 compile with the stand-in HalfGripTools (0 warnings, 0 errors), `tools/bosssim` and `tools/routecheck`
  passed. Nothing run in game.
- Still unconfirmed on a guest: the truck's front-pass freeze and the Yeti's snow and ice effects. The work branch is the one the
  owner names in the chat. History is in [archive/](archive/).

## Release audit (0.0.111-dev, 2026-12-18)

Checked: every patch target named by string against the 0.419 decompile (all exist, none overloaded) and against the Multiplayer
mod 1.1.1 at `47d3bab` (still its latest) and the RPG mod; every asset the code loads ships; no program files in `SantasWorkshop/`;
patches that run in every race return early outside the Workshop; no per-frame allocations in the chase's hot paths.

Fixed:
1. **Factory front collision.** `PackedMesh.ReadMesh` drops a mesh's CPU copy after upload, and the factory front's `MeshCollider`
   was given that mesh afterwards. Unity can't build collision from it, so the building most likely had none. `VillageAssets.Add`
   now takes `keepReadable`, which `RouteDressing` sets for the factory front only. [Live check](TESTING.md#factory-front-collision).
2. **Late attack cues on a guest.** A cue accepted after its release time now releases at once for every kind, not only barrels,
   with the guest's own lane (`BossChase.LocalLane`). A late snow cloud, slick, frost bolt or ice wall used to warn and never land.
   [Live check](TESTING.md#late-attacks-on-a-guest-00111-dev).

Owner's answers (2026-12-18): **multiplayer only** for this release (solo untested; `TestMode` stays a development switch, and the
README now says so); `[Truck] CruiseSpeed` keeps no upper limit; the two small unused images stay; the README's "Development build"
note is now an "Early release" note. **Release version 0.0.111** (owner: keep the number), set in `mod.json` and the README. A pull request to
`main` is open; once the owner merges it, start `release.yml` on `main` and check that `v0.0.111` and its zip exist. The jMods
pull request htubdawg/jMods#9 adds this repo to the pack's sync and README; it should be merged after that release exists.

## Tows (0.0.110-dev)

- **Jitter for guests.** A towed car's body is kinematic and moved by the tow. The Multiplayer mod sends each car's `rb.linearVelocity`
  20 times a second and the stand-ins extrapolate from it, so a wrong velocity makes towed stand-ins (and their reindeer) lurch.
  `RoomTowVelocity` patches `RaceSync.SendState` and `SendAi` by name (a transpiler swapping the velocity read for
  `WorkshopRescue.SentVelocity`). Whether Unity 6 reports zero for a kinematic body moved by `MovePosition` wasn't checked; the
  tow's own velocity is right either way. Compiled only; [live check](TESTING.md#smooth-tows-for-guests-00110-dev).
- **Slow final tow: left as it is (owner, 2026-12-16).** The reward tow follows the rest of the current lap to the Arctic exit at
  170 units/s (`TowRules.RewardCruiseTime`, at least 4 s), so a truck destroyed just past the exit turnoff means about 29 s. The
  options offered were a faster tow along the road (about 10 s at most) or a flight across the frozen lake. Don't change it unless
  the owner raises it again.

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

Next: the owner merges the pull request, then the release workflow, then the [live checks](TESTING.md#audit-fixes-00109-dev).

**Dropped by the owner:** ammo starvation when tailgating in the Arctic ("the player can just choose to not tailgate"); optional
mods looked up on every scene load; friendly fire (stays on for now).

**Withdrawn audit findings** (checked and wrong, don't raise again): the Yeti escaping while a guest is on a catch-up tow (the exit
barricades stop the host finishing mid-fight, and `Escape()` does nothing once cleared); room results lost on a scene unload (neither
the game nor the Multiplayer mod loads scenes additively).

## Open multiplayer work

From the last room playtest, in [PLAN.md](PLAN.md#multiplayer-playtest-follow-up): add focused `Debug.VerboseLog` events for the
front-pass freeze and the Yeti's snow and ice effects on both machines, then run the
[two-human checks](TESTING.md#multiplayer-barrels-and-freeze).
