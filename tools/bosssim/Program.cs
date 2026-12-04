using System;
using HalfGripSantasWorkshop;

const float Tick = 0.02f;
const float Route = 20725f;

Check(BossBrain.Throw.Overhand, BossBrain.OverhandRelease, BossBrain.OverhandDuration);
Check(BossBrain.Throw.Underhand, BossBrain.UnderhandRelease, BossBrain.UnderhandDuration);

BossBrain chase = new BossBrain(Route);
Require(!chase.Hit(1000f), "The shut door accepted a shot at the grid.");
float player = -84f;
for (int i = 0; i < 375; i++)
{
	float speed = Math.Min(105f, i * Tick * 22f);
	player += speed * Tick;
	chase.Tick(Tick, player + 160f, player, player, speed);
}
Require(chase.Distance - player is > 80f and < 205f, "Pack median put the boss beyond the human's reach.");
Require(!chase.Hit(float.NaN) && !chase.Hit(-1f), "Invalid damage was accepted.");
Require(chase.Hit(10f) && chase.Health == 90f, "An exposed hit did not decrease health.");
Require(chase.Hit(500f) && chase.Phase == BossBrain.State.Sprinting && chase.Health == 80f,
	"The P1 health gate did not start the sprint or stop overkill.");
Require(chase.Attack == BossBrain.Throw.None && !chase.CanDamage && !chase.Hit(1f), "Gate did not cancel combat.");
float sprintStart = chase.Distance;
float pole = chase.ZoneStart(BossBrain.Zone.NorthPole);
var threeCars = new float[] { pole - 1f, pole - 1f, pole, pole, pole };
float threeArrived = BossBrain.PackMajority(threeCars, 6);
Require(threeArrived < pole && float.IsNegativeInfinity(BossBrain.PackMajority(new float[] { pole, pole, pole }, 6)),
	"A tie or a half field of surviving cars was counted as a majority.");
for (int i = 0; i < 1500; i++)
{
	Require(chase.Tick(Tick, pole, threeArrived, pole, 0f) == BossBrain.Throw.None, "A throw fired during a sprint or regroup.");
}
Require(chase.Phase == BossBrain.State.Regrouping && chase.Door == 0f && chase.Distance - sprintStart >= 220f,
	"The truck did not sprint and wait for the pack with the door closed.");
float fourArrived = BossBrain.PackMajority(new float[] { pole - 1f, pole, pole, pole, pole }, 6);
chase.Tick(Tick, pole, fourArrived, pole, 0f);
Require(chase.CurrentZone == BossBrain.Zone.NorthPole && chase.Phase == BossBrain.State.Chasing && !chase.CanDamage,
	"The chase did not reopen in P2 after four cars arrived.");

BossBrain late = new BossBrain(Route);
player = -84f;
float lateTarget = late.ZoneStart(BossBrain.Zone.NorthPole) + 100f;
while (late.Distance < lateTarget)
{
	player += 105f * Tick;
	late.Tick(Tick, player, player, player, 105f);
}
Require(late.CurrentZone == BossBrain.Zone.ArcticStart && late.Hit(100f),
	"Driving past the next gate skipped the old combat phase.");
sprintStart = late.Distance;
while (late.CurrentZone == BossBrain.Zone.ArcticStart && late.Elapsed < BossBrain.TimeLimit)
{
	player += 105f * Tick;
	late.Tick(Tick, player, player, player, 105f);
}
Require(late.CurrentZone == BossBrain.Zone.NorthPole && late.Distance - sprintStart >= 220f,
	"A late clear failed to sprint forward and reopen the next phase.");

foreach (float speed in new[] { 85f, 100f, 115f })
{
	CheckCompleteRun(speed);
}

BossBrain braking = new BossBrain(Route);
player = -84f;
for (int i = 0; i < 700; i++)
{
	float speed = i < 400 ? 110f : 0f;
	player += speed * Tick;
	braking.Tick(Tick, player, player, player, speed);
}
Console.WriteLine($"Stopped-pack gap {braking.Distance - player:0.0}, truck speed {braking.Speed:0.0}.");
Require(braking.Speed < 3f && braking.Distance - player < 175f,
	"The truck continued to pull away from a stopped pack.");

BossBrain timeout = new BossBrain(Route);
for (int i = 0; i < 15200; i++)
{
	timeout.Tick(Tick, -80f, -80f, -80f, 0f);
}
Require(timeout.Phase == BossBrain.State.Escaped && timeout.Health == BossBrain.MaxHealth && !timeout.CanDamage,
	"The timer did not close the encounter with health remaining.");

BossBrain end = new BossBrain(Route);
player = -84f;
for (int i = 0; i < 15000 && end.Phase == BossBrain.State.Chasing; i++)
{
	player += 140f * Tick;
	end.Tick(Tick, player, player, player, 140f);
}
Require(end.Phase == BossBrain.State.Escaped && end.Elapsed < BossBrain.TimeLimit, "The finish approach did not trigger escape.");
Require(end.CurrentZone == BossBrain.Zone.ArcticStart, "The truck changed combat phases without a health gate.");
Console.WriteLine("Throw timing, pack gap, health gates, majority, workshop, victory, timeout and exit passed.");

static void CheckCompleteRun(float speed)
{
	BossBrain boss = new BossBrain(Route);
	float player = -84f;
	float nextHit = 15f;
	int zonesSeen = 1;
	var previous = BossBrain.Zone.ArcticStart;
	for (int i = 0; player < Route; i++)
	{
		player += speed * Tick;
		float majority = player - 20f;
		float lastDistance = boss.Distance;
		BossBrain.Throw release = boss.Tick(Tick, player + 20f, majority, player, speed);
		Require(boss.Distance >= lastDistance, "The truck reversed at a late gate.");
		if (boss.CurrentZone != previous)
		{
			Require((int)boss.CurrentZone == (int)previous + 1, "A transition skipped a zone.");
			if (boss.CurrentZone != BossBrain.Zone.ArcticExit)
			{
				Require(majority >= boss.ZoneStart(boss.CurrentZone), "A phase started before the pack arrived.");
			}
			zonesSeen++;
			previous = boss.CurrentZone;
		}
		if (boss.CurrentZone == BossBrain.Zone.Workshop)
		{
			Require(boss.Phase == BossBrain.State.Workshop && boss.Health == 30f && release == BossBrain.Throw.None && !boss.Hit(10f),
				"The workshop allowed combat or consumed health.");
		}

		float gap = boss.Distance - player;
		if (boss.CanDamage && gap is >= 65f and <= 220f && boss.Elapsed >= nextHit)
		{
			boss.Hit(5f);
			nextHit = boss.Elapsed + 2f;
		}
		Require(boss.Phase != BossBrain.State.Escaped, "The simulated pack failed to clear the fight.");
		Require(i < 15500, "The simulated run did not finish.");
	}
	Require(zonesSeen == 6 && boss.Health == 0f && boss.Phase == BossBrain.State.Cleared && boss.TruckGone,
		"The finale did not end in a quiet Arctic exit.");
	Require(boss.Elapsed is >= 180f and <= 300f, "The prototype run took longer or shorter than expected.");
	boss.Escape();
	Require(boss.Phase == BossBrain.State.Cleared, "Finishing the lap overwrote a win.");
	Console.WriteLine($"Pack at {speed:0} units/s: finished all six zones in {boss.Elapsed:0.0}s.");
}

static void Check(BossBrain.Throw expected, float at, float duration)
{
	BossBrain boss = new BossBrain(Route);
	BossBrain.Throw previous = BossBrain.Throw.None;
	float started = -1f;
	int releases = 0;
	for (int i = 0; i < 600; i++)
	{
		BossBrain.Throw released = boss.Tick(Tick, -84f, -84f, -84f, 0f);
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
