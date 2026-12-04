using System;
using HalfGripSantasWorkshop;

const float Tick = 0.02f;
const float Exit = 3020f;

Check(BossBrain.Throw.Overhand, BossBrain.OverhandRelease, BossBrain.OverhandDuration);
Check(BossBrain.Throw.Underhand, BossBrain.UnderhandRelease, BossBrain.UnderhandDuration);

BossBrain chase = new BossBrain();
Require(!chase.Hit(1000f, Exit), "The shut door accepted a shot at the grid.");
float player = -84f;
for (int i = 0; i < 375; i++)
{
	float speed = Math.Min(105f, i * Tick * 22f);
	player += speed * Tick;
	chase.Tick(Tick, player + 160f, player, speed, Exit);
}
Require(chase.Distance - player is > 80f and < 205f, "Pack median put the boss beyond the human's reach.");
Require(!chase.Hit(float.NaN, Exit) && !chase.Hit(-1f, Exit), "Invalid damage was accepted.");
Require(chase.Hit(25f, Exit) && chase.Health == 75f, "An exposed hit did not decrease health.");
Require(chase.Hit(75f, Exit) && chase.Phase == BossBrain.State.Sprinting, "The health gate did not start the sprint.");
Require(chase.Attack == BossBrain.Throw.None && !chase.CanDamage && !chase.Hit(1f, Exit), "Gate did not cancel combat.");
float sprintStart = chase.Distance;
for (int i = 0; i < 500 && chase.Phase == BossBrain.State.Sprinting; i++)
{
	Require(chase.Tick(Tick, player, player, 0f, Exit) == BossBrain.Throw.None, "A throw fired during a sprint.");
}
Require(chase.Phase == BossBrain.State.Cleared && chase.Door == 0f && chase.Distance - sprintStart >= 220f,
	"The cleared truck did not finish its sprint with the door closed.");

BossBrain braking = new BossBrain();
player = -84f;
for (int i = 0; i < 700; i++)
{
	float speed = i < 400 ? 110f : 0f;
	player += speed * Tick;
	braking.Tick(Tick, player, player, speed, Exit);
}
Console.WriteLine($"Stopped-pack gap {braking.Distance - player:0.0}, truck speed {braking.Speed:0.0}.");
Require(braking.Speed < 3f && braking.Distance - player < 175f,
	"The truck continued to pull away from a stopped pack.");

BossBrain timeout = new BossBrain();
for (int i = 0; i < 3400; i++)
{
	timeout.Tick(Tick, -80f, -80f, 0f, Exit);
}
Require(timeout.Phase == BossBrain.State.Escaped && timeout.Health == BossBrain.MaxHealth && !timeout.CanDamage,
	"The timer did not close the encounter with health remaining.");

BossBrain end = new BossBrain();
player = -84f;
for (int i = 0; i < 2000 && end.Phase == BossBrain.State.Chasing; i++)
{
	player += 140f * Tick;
	end.Tick(Tick, player, player, 140f, Exit);
}
Require(end.Phase == BossBrain.State.Escaped && end.Elapsed < BossBrain.TimeLimit, "The finish approach did not trigger escape.");
Console.WriteLine("P1 attack timing, pack gap, hit validation, phase sprint, timeout and exit passed.");

static void Check(BossBrain.Throw expected, float at, float duration)
{
	BossBrain boss = new BossBrain();
	BossBrain.Throw previous = BossBrain.Throw.None;
	float started = -1f;
	int releases = 0;
	for (int i = 0; i < 600; i++)
	{
		BossBrain.Throw released = boss.Tick(Tick, -84f, -84f, 0f, Exit);
		if (boss.Attack == expected && previous == BossBrain.Throw.None)
		{
			started = boss.Elapsed;
		}
		if (released == expected)
		{
			releases++;
			Require(boss.Elapsed - started >= at - 0.001f && boss.Elapsed - started <= at + Tick + 0.001f,
				"The projectile did not release at the animation marker.");
		}
		if (previous == expected && boss.Attack == BossBrain.Throw.None)
		{
			Require(Math.Abs(boss.Elapsed - started - duration) <= Tick + 0.001f, "The animation did not return to guard.");
			Require(releases == 1, "The attack released the wrong number of barrels.");
			return;
		}
		previous = boss.Attack;
	}
	throw new Exception("The scheduled attack never completed.");
}

static void Require(bool condition, string reason)
{
	if (!condition)
	{
		throw new Exception(reason);
	}
}
