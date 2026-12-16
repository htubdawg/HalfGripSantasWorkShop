# Boss sim

Runs the fight's rules without Unity or the game: `BossBrain`, `LoopCourse`, `BossRoom` and the other `src/` files with no Unity
types, compiled straight from `SantasWorkshop/src/` (see `BossSim.csproj`). Pretend packs (fast, slow, a lone player with AI, six cars,
host and follower machines with late and lost messages) drive the whole run.

```bash
dotnet run --project tools/bosssim -c Release
```

It checks run and phase timing, health gates and the escape clock, attack schedules and targets, tailgate attacks, the two-Yeti
phase, the final truck fight and Santa's drops, phase and catch-up tows, barrel holding and playback in a room, room message round
trips and results. Each check prints a line; the first failure throws and stops the run. Add a check here when a rule changes.
