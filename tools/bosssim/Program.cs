using System;
using System.Collections.Generic;
using System.Linq;
using HalfGripSantasWorkshop;

const float Tick = 0.02f;
const float Route = 22620f; // An arbitrary finish distance for the tow rules.

Check(BossBrain.Throw.AmmoRoll);
Check(BossBrain.Throw.Underhand);
CheckRollSequence();
CheckAmmoPickup();
CheckDebrisStun();
CheckGiftSpillState();
CheckZoneAttacks();
CheckTruckFinale();
CheckArcticRewardPickups();
CheckHealthScale();
CheckReindeerTow();
CheckCatchupTow();
CheckTowsBehindTruck();
CheckBarrelPlayback();
CheckLaunch();
CheckWheelRam();
CheckFrontRam();
CheckCutoff();
CheckTrailerGuide();
CheckRoomReplay();
CheckAllyPace();
CheckRoadCruise();
CheckThreat();
CheckTailgate();
CheckNorthPoleAmmoCadence();
CheckRoomRam();
CheckResults();

void CheckGiftSpillState()
{
	var state = new BossSnapshot
	{
		Clock = 23f,
		Gifts = new[] { new GiftSpill(1, 20.5f, 0b1000_0010), new GiftSpill(4, 4f, byte.MaxValue) },
	};
	byte[] packet = BossRoom.Write(state);
	Require(BossRoom.Read(packet, out BossSnapshot follower) && follower.Gifts.Length == 2 &&
		follower.Gifts[0].Index == 1 && follower.Gifts[0].Start == 20.5f && follower.Gifts[0].Cleared == 0b1000_0010 &&
		follower.Gifts[1].Index == 4 && follower.Gifts[1].Cleared == byte.MaxValue,
		"A room snapshot lost the gift spill time or which pieces to remove.");
	Require(!BossRoom.Read(packet[..^1], out BossSnapshot _), "A truncated gift spill snapshot was accepted.");
	state.Gifts = new[] { new GiftSpill(1, 20f, 0), new GiftSpill(1, 21f, 0) };
	Require(!BossRoom.Read(BossRoom.Write(state), out BossSnapshot _), "A duplicate gift spill was accepted.");
	state.Gifts = new[] { new GiftSpill(0, 24f, 0) };
	Require(!BossRoom.Read(BossRoom.Write(state), out BossSnapshot _), "A gift spill scheduled after the snapshot was accepted.");
	Console.WriteLine("Gift spill trigger and per-piece clear state survived room replay.");
}

void CheckLaunch()
{
	BossBrain truck = new BossBrain(new LoopCourse(), 42);
	Require(truck.Distance < -84f && truck.Speed > 0f && truck.Launching, "The truck did not start rolling behind the last row.");
	while (truck.Launching && truck.Elapsed < 4f)
	{
		float before = truck.Distance;
		Require(!truck.BeginFrontPass(), "A front ram started during the grid launch.");
		Require(truck.Tick(Tick, -84f, -84f, 0f) == BossBrain.Throw.None && truck.Distance > before,
			"The truck waited for a blocked player or attacked while passing the grid.");
	}
	Require(!truck.Launching && truck.Distance > 60f, "The launch failed to clear the grid before entering combat.");
	Console.WriteLine("Rolling launch cleared the stationary grid without waiting for the player.");
}

static void CheckArcticRewardPickups()
{
	var course = new LoopCourse();
	for (int zone = 0; zone < 3; zone++)
	{
		Require(course.Decide(true), "The reward pickup test could not reach Frozen Lake.");
	}
	float lap = course.Legs[CourseLayout.LakeLoop].Length;
	float connector = course.ZoneStart(BossBrain.Zone.Finale);
	float firstFork = course.NextFork;
	// The connector merges late in the first traversal. Pick up on its actual stretch of Lake road.
	float earlyPickup = firstFork - (lap - CourseLayout.Merge(3)) * 0.5f;
	Require(course.RewardTowFrom(earlyPickup).PickupDistance == earlyPickup, "The tow reindexed Frozen Lake before the exit opened.");
	Require(course.Decide(false) && course.Decide(false) && course.Decide(true), "Could not open the Arctic exit after two extra laps.");
	float exit = course.ZoneStart(BossBrain.Zone.ArcticExit);
	float truckJustBeforeFork = firstFork - 20f;
	float driverNextLap = firstFork + 20f;
	Require(Math.Abs(course.FrontPassLead(truckJustBeforeFork, driverNextLap) - 40f) < 0.02f &&
		Math.Abs(course.FrontPassLead(truckJustBeforeFork, driverNextLap + lap) - 40f) < 0.02f &&
		Math.Abs(course.FrontPassLead(driverNextLap + lap, truckJustBeforeFork) + 40f) < 0.02f &&
		course.FrontPassLead(truckJustBeforeFork, connector) == connector - truckJustBeforeFork,
		"The physical front-pass gap crossed a lap seam incorrectly or wrapped across a different road.");
	float beforeExit = exit - (firstFork - earlyPickup);
	var original = course.Sample(earlyPickup);
	var lifted = course.Sample(course.RewardTowFrom(earlyPickup).PickupDistance);
	Require(Math.Abs(course.RewardTowFrom(earlyPickup).PickupDistance - beforeExit) < 0.02f &&
		Math.Abs(course.RewardTowFrom(earlyPickup + lap).PickupDistance - beforeExit) < 0.02f &&
		Math.Abs(course.RewardTowFrom(beforeExit).PickupDistance - beforeExit) < 0.02f &&
		Math.Abs(original.X - lifted.X) < 0.02f && Math.Abs(original.Z - lifted.Z) < 0.02f,
		"The final tow moved an already-lapped car at pickup or planned an extra lap.");
	Require(course.RewardTowFrom(exit + 100f).PickupDistance == exit + 100f, "The tow reindexed a driver already on the exit road.");

	var direct = new LoopCourse();
	for (int zone = 0; zone < 4; zone++)
	{
		Require(direct.Decide(true), "The reference run could not reach the Arctic exit without extra laps.");
	}
	const float Tolerance = 0.02f;
	float directExit = direct.ZoneStart(BossBrain.Zone.ArcticExit);
	var approach = course.RewardTowFrom(connector);
	float connectorRemaining = course.Legs[CourseLayout.VillageToLake].Length - course.Locate(connector).Local;
	Require(Math.Abs(exit - approach.PickupDistance - (directExit - connector)) < Tolerance,
		"A tow coming from Toy Works included an extra Lake lap.");
	for (float travel = 0f; travel < directExit - connector; travel += 10f)
	{
		CheckApproach(travel);
	}
	foreach (float offset in new[] { -3f, -1f, 0f, 1f, 3f })
	{
		CheckApproach(connectorRemaining + offset);
	}

	void CheckApproach(float travel)
	{
		var expected = direct.Sample(connector + travel);
		var actual = course.Sample(approach.PickupDistance + travel, approach);
		Require(Math.Abs(expected.X - actual.X) < Tolerance && Math.Abs(expected.Z - actual.Z) < Tolerance &&
			expected.Fx * actual.Fx + expected.Fz * actual.Fz > 0.9999f,
			"The tow from Toy Works left the direct route or changed heading at the merge.");
	}

	var host = new BossBrain(course, 42);
	var guest = new BossBrain(new LoopCourse(), 7);
	Require(BossRoom.Read(BossRoom.Write(host.Capture(0f)), out BossSnapshot snapshot), "The guest did not receive the Arctic route.");
	guest.Follow(snapshot, 0.14f);
	float landing = TowRules.TransferSlot(exit, 2).Distance;
	var atLanding = course.Sample(landing);
	var guestApproach = guest.Course.RewardTowFrom(connector);
	Require(Math.Abs(guest.Course.RewardTowFrom(earlyPickup).PickupDistance - beforeExit) < Tolerance &&
		Math.Abs(guestApproach.PickupDistance - approach.PickupDistance) < Tolerance &&
		Math.Abs(guest.Course.Project(atLanding.X, atLanding.Z, landing) - landing) < 0.1f,
		"The follower put a lapped driver on an earlier lap after release.");
	Console.WriteLine("Arctic reward tow: lapped pickups and the Toy Works approach join the next exit without repeating Frozen Lake.");
}

void CheckWheelRam()
{
	BossBrain boss = new BossBrain(new LoopCourse(), 42);
	Require(!boss.Hit(10f, wheelRam: true), "A wheel ram scored during the grid launch.");
	FinishLaunch(boss);
	Require(boss.BeginFrontPass() && !boss.CanDamage, "The wheel test needs a protected bay.");
	Require(!boss.Hit(10f) && !boss.Hit(BossBrain.MaxWheelRamDamage + 1f, wheelRam: true),
		"A gun hit or oversized wheel ram bypassed the damage rules.");
	Require(boss.Hit(10f, wheelRam: true) && boss.Health == 90f, "A wheel ram did not score with the Yeti protected.");
	Require(boss.Hit(22f, wheelRam: true) && boss.Health == 80f && boss.Phase == BossBrain.State.Sprinting &&
		!boss.Hit(10f, wheelRam: true), "A wheel ram skipped the gate or scored during the tow.");
	Require(BossRoom.ReadWheelRam(BossRoom.WheelRam(BossBrain.Zone.NorthPole, 22f), out var zone, out float damage, out bool truck) &&
		zone == BossBrain.Zone.NorthPole && damage == 22f && !truck, "The wheel ram claim did not read back.");
	Require(!BossRoom.ReadWheelRam(BossRoom.WheelRam(BossBrain.Zone.Workshop, 22f), out _, out _, out _) &&
		!BossRoom.ReadWheelRam(BossRoom.WheelRam(zone, float.NaN), out _, out _, out _) &&
		!BossRoom.ReadWheelRam(BossRoom.Hit(22f), out _, out _, out _), "An invalid wheel ram claim was accepted.");
	Console.WriteLine("Wheel rams scored with the bay protected, stopped at a gate, and used their own room claim.");
}

void CheckFrontRam()
{
	Require(!BossBrain.FrontPassWindow(20f) && BossBrain.FrontPassWindow(40f) && !BossBrain.FrontPassWindow(90f),
		"The front ram targeted a car beside the cab or too far ahead.");
	var truck = new BossBrain(new LoopCourse(), 42);
	FinishLaunch(truck);
	Require(truck.BeginFrontPass() && truck.FrontRamActive && !truck.BeginFrontPass(), "The truck did not start one front ram.");
	float driverSpeed = 100f;
	float driver = truck.Distance + 40f;
	bool heldAlongside = false;
	for (int i = 0; i < 365 && truck.FrontRamActive; i++)
	{
		float ice = BossBrain.FrontFreeze(truck.FrontRamAge);
		if (truck.FrontRamAge < BossBrain.FrontRamWarning)
			Require(ice == 0f, "The warning consumed the driver's braking grace.");
		driverSpeed = Math.Max(0f, driverSpeed - BossBrain.FrontIceBraking * ice * ice * Tick);
		driver += driverSpeed * Tick;
		truck.Tick(Tick, driver, driver, driverSpeed);
		float lead = driver - truck.Distance;
		if (lead < -10f && lead > -55f)
			heldAlongside |= truck.FrontRamActive && driverSpeed == 0f;
	}
	Require(heldAlongside && !truck.FrontRamActive && BossBrain.FrontPassCleared(driver - truck.Distance),
		"The freeze did not hold until the trailer cleared the driver.");

	truck = new BossBrain(new LoopCourse(), 42);
	FinishLaunch(truck);
	Require(truck.BeginFrontPass(), "The brake-out test could not start a front ram.");
	driver = truck.Distance + 40f;
	while (truck.FrontRamActive)
	{
		Require(BossBrain.FrontFreeze(truck.FrontRamAge) == 0f, "A driver who braked during the warning was frozen.");
		driver += 60f * Tick;
		truck.Tick(Tick, driver, driver, 60f);
	}
	Require(driver < truck.Distance + 26f && BossBrain.FrontFreeze(BossBrain.FrontRamWarning + 0.7f) is > 0f and < 1f,
		"The front-pass warning did not allow braking out or build ice progressively.");
	truck = new BossBrain(new LoopCourse(), 42);
	FinishLaunch(truck);
	Require(truck.BeginFrontPass(), "The fast-driver test could not start a front ram.");
	const float FastDriver = 130f;
	driver = truck.Distance + 40f;
	for (int i = 0; i < 240 && truck.FrontRamActive; i++)
	{
		driver += FastDriver * Tick;
		truck.Tick(Tick, driver, driver, FastDriver);
	}
	Require(!truck.FrontRamActive && driver - truck.Distance > 40f, "The truck did not give up after the faster driver got away.");
	truck.Escape();
	Require(!truck.FrontRamActive && !truck.BeginFrontPass(), "A front ram stayed available after combat.");
	Console.WriteLine("Front pass: braking out, gradual ice, trailer clearance and a driver escaping the warning passed.");
}

static void FinishLaunch(BossBrain truck)
{
	while (truck.Launching && truck.Elapsed < 4f)
	{
		truck.Tick(Tick, -84f, -84f, 0f);
	}
}

BossBrain chase = new BossBrain(new LoopCourse(), 42);
Require(!chase.Hit(1000f), "The shut door accepted a shot at the grid.");
float player = -84f;
for (int i = 0; i < 375; i++)
{
	float speed = Math.Min(chase.Distance - player < 100f && !chase.Launching ? 58f : 105f, i * Tick * 22f);
	player += speed * Tick;
	chase.Tick(Tick, player, player, speed);
}
Require(chase.Distance - player is > 65f and < 205f, "Pack median put the boss beyond the human's reach.");
Require(!chase.Hit(float.NaN) && !chase.Hit(-1f), "Invalid damage was accepted.");
Require(chase.Hit(10f) && chase.Health == 90f, "An exposed hit did not decrease health.");
Require(chase.ApplyDamage(500f) == 10f && chase.Phase == BossBrain.State.Sprinting && chase.Health == 80f,
	"The P1 health gate did not start the sprint or stop overkill.");
Require(chase.Attack == BossBrain.Throw.None && !chase.CanDamage && !chase.Hit(1f), "Gate did not cancel combat.");
Require(BossBrain.PackLeader(new float[] { 10f, 20f, 30f }) == 30f && float.IsNegativeInfinity(BossBrain.PackLeader(Array.Empty<float>())),
	"The lead car was misread, or a fully wrecked pack counted as arriving.");
Require(float.IsPositiveInfinity(chase.ZoneStart(BossBrain.Zone.NorthPole)), "The Pole loop was committed before the truck reached the fork.");
// Owner (2026-12-05): between loops the truck never waits. It drives on at its own pace while the first car stops for 20 s,
// reaches the Pole loop first and laps it; the fight reopens when that car arrives.
float follower = player;
float slowest = float.PositiveInfinity;
float transferStart = chase.Elapsed;
while (chase.CurrentZone == BossBrain.Zone.ArcticStart && chase.Elapsed < transferStart + 200f)
{
	float followerSpeed = chase.Elapsed < transferStart + 20f ? 0f : 100f;
	follower += followerSpeed * Tick;
	Require(chase.Tick(Tick, follower, follower, followerSpeed) == BossBrain.Throw.None, "A throw fired while the truck led the pack out.");
	if (chase.Elapsed > transferStart + 3f)
	{
		slowest = Math.Min(slowest, chase.Speed);
		Require(chase.Door == 0f, "The truck opened its door while leading out.");
	}
}
Require(chase.CurrentZone == BossBrain.Zone.NorthPole && chase.Phase == BossBrain.State.Chasing && !chase.CanDamage &&
	follower >= chase.ZoneStart(BossBrain.Zone.NorthPole) && chase.Course.Decisions.Count(exit => exit) == 1,
	"The truck did not take the first exit, lap the Pole loop and reopen the fight there when the first car arrived.");
Require(slowest > 60f, $"The truck slowed to {slowest:0} units/s between loops while the first car stood still.");

// Cars faster than the default cruise can overtake the truck.
foreach (float overtakingSpeed in new[] { 95f, 100f, 130f })
{
	BossBrain pass = new BossBrain(new LoopCourse(), 42);
	FinishLaunch(pass);
	player = -84f;
	for (int i = 0; i < 4000 && player <= pass.Distance + 14f; i++)
	{
		player += overtakingSpeed * Tick;
		pass.Tick(Tick, player, player, overtakingSpeed);
	}
	Require(player > pass.Distance + 14f, "The combat truck could not be overtaken.");
}

BossBrain late = new BossBrain(new LoopCourse(), 42);
player = -84f;
while (late.Course.LapsCommitted < 2 && late.Elapsed < 200f)
{
	float speed = late.Distance - player > 120f ? 105f : 65f;
	player += speed * Tick;
	late.Tick(Tick, player, player, speed);
}
Require(late.CurrentZone == BossBrain.Zone.ArcticStart && late.Course.LapsCommitted == 2 && !late.Launching &&
	float.IsPositiveInfinity(late.ZoneStart(BossBrain.Zone.NorthPole)), "The Arctic loop let the truck leave before its gate.");
while (!late.Hit(100f) && late.Elapsed < 220f)
{
	player += 65f * Tick;
	late.Tick(Tick, player, player, 65f);
}
while (late.CurrentZone == BossBrain.Zone.ArcticStart && late.Elapsed < BossBrain.TimeLimit)
{
	player += 105f * Tick;
	late.Tick(Tick, player, player, 105f);
}
Require(late.CurrentZone == BossBrain.Zone.NorthPole && late.Course.LapsCommitted <= 3,
	$"A clear after two laps failed to leave at the next fork and reopen the fight ({late.CurrentZone}, {late.Elapsed:0.0}s).");

// A pack faster than the truck's cruise can close the lead it pulls before the Workshop.
foreach (float speed in new[] { 95f, 100f, 115f })
{
	CheckCompleteRun(speed);
}
CheckSixCarRun();

// Owner (2026-12-05): a stopped pack doesn't stop the truck. It drives on at its own pace and the pack catches up later.
BossBrain braking = new BossBrain(new LoopCourse(), 42);
player = -84f;
float stoppedSlowest = float.PositiveInfinity;
for (int i = 0; i < 1400; i++)
{
	float approachSpeed = !braking.Launching && braking.Distance - player < 105f ? 52f : 110f;
	float speed = i < 400 ? approachSpeed : 0f;
	player += speed * Tick;
	braking.Tick(Tick, player, player, speed);
	if (i > 450 && !braking.FrontRamActive)
	{
		stoppedSlowest = Math.Min(stoppedSlowest, braking.Speed);
	}
}
Console.WriteLine($"Stopped-pack gap {braking.Distance - player:0.0}, truck's slowest {stoppedSlowest:0.0} units/s.");
Require(stoppedSlowest > 60f && braking.Distance - player > 1500f, "The truck waited for a stopped pack.");

BossBrain timeout = new BossBrain(new LoopCourse(), 42);
Require(timeout.TimeLeft == 390f, "The chase did not start with 6:30 of combat.");
for (int i = 0; i < (int)(364f / Tick) && timeout.CombatTime < 360f && timeout.Phase != BossBrain.State.Escaped; i++)
{
	timeout.Tick(Tick, -80f, -80f, 0f);
}
Require(timeout.Fighting && Math.Abs(timeout.TimeLeft - 30f) <= Tick,
	"The truck should still have 30 seconds left after six minutes of combat.");
for (int i = 0; i < (int)(64f / Tick) && timeout.Phase != BossBrain.State.Escaped; i++)
{
	timeout.Tick(Tick, -80f, -80f, 0f);
}
Require(timeout.Phase == BossBrain.State.Escaped && timeout.Health == BossBrain.MaxHealth && !timeout.CanDamage,
	"The timer did not close the encounter with health remaining.");
Require(timeout.TimeLeft == 0f && timeout.CombatTime < 390f + Tick,
	"The truck did not escape on the first step at the 6:30 limit.");
float homeward = -80f;
for (int i = 0; i < 40000 && !(homeward > timeout.Course.Finish); i++)
{
	homeward += 120f * Tick;
	timeout.Tick(Tick, homeward, homeward, 120f);
}
Require(timeout.TruckGone && homeward > timeout.Course.Finish,
	"After an escape the pack could not drive out through the remaining loops to the finish.");

BossBrain end = new BossBrain(new LoopCourse(), 42);
player = -84f;
for (int i = 0; i < 14000 && end.Phase == BossBrain.State.Chasing; i++)
{
	player += 140f * Tick;
	end.Tick(Tick, player, player, 140f);
}
Require(end.Phase == BossBrain.State.Chasing && end.Course.LapsCommitted >= 3, "The loop ran out or the Yeti escaped before the clock.");
Require(end.CurrentZone == BossBrain.Zone.ArcticStart, "The truck changed combat phases without a health gate.");
Console.WriteLine("Throw timing, pack gap, health gates, first arrival, workshop, victory, timeout and exit passed.");

static void CheckTruckFinale()
{
	var boss = new BossBrain(new LoopCourse(), 42);
	FinishLaunch(boss);
	for (int i = 0; i < 25000 && !boss.RoofExposed; i++)
	{
		if (boss.CanRamWheels)
		{
			boss.Hit(66f, wheelRam: true);
		}
		boss.Tick(Tick, boss.Distance, boss.Distance - 100f, 90f);
	}
	Require(boss.RoofExposed && boss.ApplyDamage(800f) == 15f && boss.FormingRoofCover && boss.ApplyDamage(2.25f) == 0f,
		"The roof Yeti skipped the barrier cast on the way to the truck phase.");
	while (boss.FormingRoofCover)
	{
		boss.Tick(Tick, boss.Distance, boss.Distance - 100f, 90f);
	}
	Require(boss.ApplyDamage(800f) == 15f && boss.TruckTarget && boss.RoofDefeated && !boss.RoofExposed &&
		!boss.BayExposed && boss.Door == 0f && boss.Health == BossBrain.MaxHealth && !boss.TruckGone,
		"Roof damage did not seal the bay and hand off to a fresh truck target.");
	float start = boss.FinaleDistance;
	float close = BossBrain.BrakeCheckScore(22f, 2f, 0f);
	Require(float.IsFinite(close) && BossBrain.BrakeCheckScore(30f, 0f, 14f) < close &&
		!float.IsFinite(BossBrain.BrakeCheckScore(60f, 0f, 20f)) &&
		!float.IsFinite(BossBrain.BrakeCheckScore(18f, 11f, 0f)) &&
		!float.IsFinite(BossBrain.BrakeCheckScore(18f, 0f, -20f)) &&
		!float.IsFinite(BossBrain.BrakeCheckScore(10f, 0f, 20f)),
		"The brake check accepted a far, offset, falling-back or already-passing car, or ignored closing speed.");
	var brakeCue = new AttackCue { Kind = BossBrain.Throw.BrakeCheck, Truck = true, Seq = 15, TargetPeer = 99UL, Start = boss.Elapsed };
	byte[] brakePacket = BossRoom.Write(brakeCue);
	Require(BossRoom.Read(brakePacket, out AttackCue copiedBrake) && copiedBrake.TargetPeer == brakeCue.TargetPeer &&
		copiedBrake.Kind == brakeCue.Kind && copiedBrake.Start == brakeCue.Start &&
		!BossRoom.Read(brakePacket[..^1], out AttackCue _), "The room lost the brake check's chosen driver or clock.");
	int rams = 0;
	for (int i = 0; i < 600; i++)
	{
		float distant = boss.CutoffScore(-100f, 11f, 10f, 0f, out _);
		Require(!boss.TryCutoff(distant) && boss.Attack != BossBrain.Throw.Cutoff, "The finale swiped with no car nearby.");
		if (i >= 160)
		{
			boss.TryBrakeCheck(close);
		}
		float before = boss.Speed;
		var release = boss.Tick(Tick, boss.Distance - 100f, boss.Distance - 100f, 90f);
		Require(release == BossBrain.Throw.None || BossBrain.IsTruckAttack(release), "A Yeti attack leaked into the truck fight.");
		Require(i >= 160 || boss.Attack == BossBrain.Throw.None, "The final truck checked its brakes with nobody lined up.");
		if (release == BossBrain.Throw.BrakeCheck)
		{
			Require(BossBrain.Braking(boss.AttackTime) && boss.Speed < before,
				"The brake lights' wind-up ended without the truck braking.");
		}
		rams += BossBrain.IsTruckAttack(release) ? 1 : 0;
	}
	Require(rams >= 2 && boss.Health == 100f, "The truck failed to attack on its own or lost health as it drove.");
	float lap = boss.Course.Legs[CourseLayout.LakeLoop].Length;
	float lakeEntry = boss.ZoneStart(BossBrain.Zone.Finale) + boss.Course.Legs[CourseLayout.VillageToLake].Length -
		CourseLayout.HallLocal - WorkshopStageLayout.Exit;
	float resupplyStart = Math.Max(start, lakeEntry);
	Require(boss.ResupplyWaves.Count == 0, "Santa dropped a wave before the first quarter-lap mark.");
	for (int wave = 0; wave < 6; wave++)
	{
		float expected = resupplyStart + lap * (wave / 2 + (wave % 2 == 0 ? 0.25f : 0.75f));
		Require(Math.Abs(boss.GiftMark(wave) - expected) < 0.01f, "Santa's drops moved off the quarter and three-quarter marks.");
		int firstGift = wave * TruckFinaleRules.GiftsPerWave;
		while (boss.Distance < expected && boss.TruckTarget)
		{
			Require(!boss.TryGiftWave(firstGift, out _), "Santa dropped ammo early.");
			boss.Tick(Tick, boss.Distance - 100f, boss.Distance - 100f, 90f);
		}
		Require(boss.TryGiftWave(firstGift, out ResupplyWave spawned) && spawned.DroppedAt == boss.FinaleAge && spawned.Taken == 0,
			"Santa missed a repeat drop or carried a claim over from an earlier wave.");
		for (int lane = 0; lane < TruckFinaleRules.GiftsPerWave; lane++)
		{
			int gift = firstGift + lane;
			Require(TruckFinaleRules.GiftLane(gift) == (lane - 1) * 11f &&
				BossRoom.ReadResupply(BossRoom.Resupply(gift), out int copy) && copy == gift,
				"Santa did not drop one uniquely identified present per lane.");
		}
		boss.CollectGift(firstGift);
	}
	Require(!boss.TryGiftWave(0, out _) && !BossRoom.ReadResupply(BossRoom.Resupply(-1), out _),
		"An expired or invalid gift was still claimable.");
	int latestGift = 5 * TruckFinaleRules.GiftsPerWave;
	var snapshot = boss.Capture(boss.Elapsed);
	snapshot.TruckIce = new[] { new TruckIcePoint(snapshot.Clock - 0.1f, 100f, 400f, 1f, 0f, TruckFinaleRules.IceHalfWidth(30f)) };
	Require(BossRoom.Read(BossRoom.Write(snapshot), out BossSnapshot received) && received.FinaleDistance == start &&
		received.FinaleAge == snapshot.FinaleAge && received.ResupplyWaves.SequenceEqual(snapshot.ResupplyWaves) &&
		received.TruckIce.SequenceEqual(snapshot.TruckIce), "The follower received different resupply timing, claims or ice width.");
	var follower = new BossBrain(new LoopCourse(), 19);
	follower.Follow(received, 0.2f);
	Require(follower.TruckTarget && follower.RoofDefeated && follower.FinaleAge > snapshot.FinaleAge &&
		follower.TryGiftWave(latestGift, out ResupplyWave followed) && followed.GiftTaken(latestGift),
		"A late-loading follower did not receive the current wave and its claims.");
	follower.CollectGift(latestGift + 1);
	follower.Follow(received, 0.2f);
	Require(follower.TryGiftWave(latestGift, out followed) && followed.GiftTaken(latestGift + 1),
		"A snapshot predating a pickup receipt made a claimed gift available again.");

	var passingTruck = new BossBrain(new LoopCourse(), 42);
	passingTruck.Follow(snapshot, 0f);
	Require(passingTruck.BeginFrontPass(), "The truck could not start a front-pass freeze in the final fight.");
	while (passingTruck.FrontRamAge <= BossBrain.FrontRamWarning + 0.25f)
	{
		passingTruck.Tick(Tick, passingTruck.Distance + 48f, passingTruck.Distance + 48f, passingTruck.Speed);
		Require(passingTruck.FrontRamActive, "The front-pass freeze ended during the final fight warning.");
	}
	Require(BossBrain.FrontFreeze(passingTruck.FrontRamAge) > 0f, "The final fight never built ice on the passing car.");
	passingTruck.Tick(Tick, passingTruck.Distance - 100f, passingTruck.Distance - 100f, passingTruck.Speed);
	Require(!passingTruck.FrontRamActive, "The final fight freeze stayed active after the trailer cleared the car.");

	Require(BossRoom.ReadShot(BossRoom.Shot(5, BossBrain.Zone.Finale, BossBrain.State.TruckFight, 8f),
		out int shot, out var zone, out var phase, out float damage) && shot == 5 && zone == BossBrain.Zone.Finale &&
		phase == BossBrain.State.TruckFight && damage == 8f, "The gun claim lost its truck target.");
	Require(boss.TryBrakeCheck(close), "The truck could not brake for the wreck test.");
	float cruise = boss.Speed;
	while (boss.AttackTime < BossBrain.BrakeRelease + 0.30f)
	{
		boss.Tick(Tick, boss.Distance - 100f, boss.Distance - 100f, 90f);
	}
	float impactSpeed = boss.Speed;
	float impactDistance = boss.Distance;
	Require(impactSpeed < 0.7f * cruise,
		"The brake check must slow sharply without activating a scripted ram.");
	const float PreviousTruckDurability = 24f;
	Require(boss.ApplyDamage(PreviousTruckDurability) == PreviousTruckDurability && boss.TruckTarget &&
		Math.Abs(boss.Health - 100f / 3f) < 0.001f,
		"The old durability should leave the final truck with one-third of its new health.");
	Require(boss.Hit(BossBrain.TruckDurability - PreviousTruckDurability - 1f) && boss.TruckTarget && boss.Health > 0f &&
		Math.Abs(boss.ApplyDamage(1.01f) - 1f) < 0.001f &&
		boss.Phase == BossBrain.State.TruckCrash && !boss.Hit(1f) && boss.Health == 0f && boss.ResupplyWaves.Count == 0,
		"The shared truck bar failed to trigger exactly one crash.");
	var wreckState = boss.Capture(boss.Elapsed);
	wreckState.Wreck = new TruckWreck(25f, 0f, 11f, 35f, 6f, 14f);
	Require(BossRoom.Read(BossRoom.Write(wreckState), out BossSnapshot replay) && replay.Wreck.Equals(wreckState.Wreck),
		"The room lost the wreck's starting pose or momentum.");
	Require(Math.Abs(TruckFinaleRules.WreckTravel(Tick) / Tick - 1f) < 0.01f &&
		TruckFinaleRules.WreckTravel(BossBrain.CrashDuration) == TruckFinaleRules.WreckTravel(TruckFinaleRules.WreckSlideTime),
		"The wreck should carry its initial velocity before slowing to a stop.");
	for (float age = 0f; age < BossBrain.CrashDuration + Tick; age += Tick)
	{
		boss.Tick(Tick, boss.Distance, boss.Distance, 90f);
	}
	Require(Math.Abs(boss.Distance - impactDistance - impactSpeed * TruckFinaleRules.WreckTravel(BossBrain.CrashDuration)) < 0.02f,
		"A wreck during a brake check should coast from the reduced speed at impact.");
	Require(boss.TruckGone && boss.Phase == BossBrain.State.Cleared && boss.CurrentZone == BossBrain.Zone.ArcticExit &&
		float.IsFinite(boss.ZoneStart(BossBrain.Zone.ArcticExit)), "The crash did not open the Arctic reward road.");
	const float begin = 50f;
	Require(TowRules.RewardCruiseTime(300f) == 4f && Math.Abs(TowRules.RewardCruiseTime(1700f) - 10f) < 0.01f,
		"A short Arctic tow took too long or a long tow exceeded its cruise speed.");
	float rewardRelease = begin + TowRules.RewardCruiseTime(0f) + TowRules.ReleaseLead;
	Require(TowRules.RewardProgress(begin, rewardRelease, begin) == 0f &&
		TowRules.RewardProgress(begin, rewardRelease, rewardRelease - Tick) < 1f &&
		TowRules.RewardProgress(begin, rewardRelease, rewardRelease) == 1f,
		"The reward tow did not complete on its own clock after the truck stopped.");
	float exit = boss.ZoneStart(BossBrain.Zone.ArcticExit);
	Require(TowRules.RewardCruiseTime(4500f) > 3f * TowRules.RewardCruiseTime(500f),
		"A long Arctic tow should get more cruise time than a short hop.");
	float rewardLandingSpeed = (exit - TowRules.RewardApproach(exit)) / TowRules.ReleaseLead;
	float phaseLandingSpeed = (exit - TowRules.AirApproach(exit)) / TowRules.AirReleaseLead;
	Require(Math.Abs(rewardLandingSpeed - TowRules.RewardApproachSpeed) < 0.01f &&
		rewardLandingSpeed <= 0.75f * phaseLandingSpeed,
		"The Arctic landing should be slower than a regular phase landing and match its rollout speed.");
	var rewardTow = new PhaseTow
	{
		Destination = BossBrain.Zone.ArcticExit, Begin = begin, Release = rewardRelease, PackStart = boss.Distance,
		TruckStart = boss.Distance, TruckReady = Math.Max(boss.Distance + 1f, exit + TowRules.TruckReadyGap),
		Drivers = new ulong[] { 10, 20 },
	};
	snapshot = boss.Capture(boss.Elapsed);
	snapshot.Tow = rewardTow;
	Require(BossRoom.Read(BossRoom.Write(snapshot), out received) && received.Tow.Release == rewardRelease &&
		TowRules.RewardProgress(received.Tow.Begin, received.Tow.Release, rewardRelease) == 1f,
		"The follower did not receive the shared Arctic handoff.");
	Console.WriteLine("Truck finale passed: separate HP, held bay, ram-only attacks, Santa gifts, crash and Arctic release.");
}

static void CheckHealthScale()
{
	foreach (float scale in new[] { 0.25f, 1f, 2f, 4f })
	{
		BossBrain boss = new BossBrain(new LoopCourse(), 42, scale);
		while (!boss.CanDamage && boss.Elapsed < 4f)
		{
			boss.Tick(Tick, -20f, -20f, 0f);
		}
		Require(boss.Health == 100f && boss.Hit(4f) && boss.Health == 100f - 4f / scale,
			$"Health scale {scale} did not change the damage needed per percent.");
		Require(boss.Hit(1000f) && boss.Health == 80f && boss.Phase == BossBrain.State.Sprinting,
			$"Health scale {scale} moved the first gate or let damage spill into the next phase.");
	}
	foreach ((int cars, float expected) in new[] { (1, 1f), (2, 1.6f), (4, 2.8f), (6, 4f) })
	{
		BossBrain field = new BossBrain(new LoopCourse(), 42);
		field.SetFieldCars(cars);
		field.SetFieldCars(1);
		Require(Math.Abs(field.HealthScale - expected) < 1e-5f && field.FieldCars == cars,
			$"{cars} cars gave health scale {field.HealthScale}, not {expected}, or the field shrank.");
	}
	BossBrain doubled = new BossBrain(new LoopCourse(), 42, 2f);
	doubled.SetFieldCars(6);
	Require(Math.Abs(doubled.HealthScale - 8f) < 1e-5f, "The CFG scale did not multiply the car scale.");
	Require(new BossBrain(new LoopCourse(), 42, float.NaN).HealthScale == 1f &&
		new BossBrain(new LoopCourse(), 42, float.PositiveInfinity).HealthScale == 1f &&
		new BossBrain(new LoopCourse(), 42, 0f).HealthScale == 0.25f &&
		new BossBrain(new LoopCourse(), 42, 100f).HealthScale == 4f, "Invalid health scales escaped validation.");
	Console.WriteLine("Health scale changes damage per percent and preserves phase gates.");
}

static (float Leader, bool Ready) SimulateAirTow(BossBrain boss, ref PhaseTow tow, ref float player)
{
	if (boss.Phase != BossBrain.State.Sprinting)
	{
		return (player - 20f, true);
	}

	var destination = boss.CurrentZone + 1;
	if (tow.Destination != destination)
	{
		if (float.IsPositiveInfinity(boss.ZoneStart(destination)))
		{
			boss.Course.Decide(true);
		}
		tow = new PhaseTow
		{
			Destination = destination, Drivers = new[] { 42UL, 99UL }, Begin = boss.Elapsed, TruckStart = boss.Distance,
			TruckReady = Math.Max(boss.Distance + 1f, boss.ZoneStart(destination) +
				(destination == BossBrain.Zone.Workshop ? 130f : TowRules.TruckReadyGap)),
			PackStart = player,
		};
	}
	float grid = boss.ZoneStart(destination);
	tow.ScheduleLanding(boss.Distance, boss.Elapsed, grid <= TowRules.TrailingLimit(boss.Distance, boss.Distance - BossBrain.TrailerClearance));
	if (tow.Active(boss.Elapsed))
	{
		return (float.NegativeInfinity, false);
	}
	player = grid;
	return (grid, true);
}

static void CheckCompleteRun(float speed)
{
	BossBrain boss = new BossBrain(new LoopCourse(), 42);
	float player = -84f;
	float nextHit = 15f;
	PhaseTow tow = default;
	int zonesSeen = 1;
	var previous = BossBrain.Zone.ArcticStart;
	for (int i = 0; player < boss.Course.Finish; i++)
	{
		// Close behind the truck the pack eases off to shoot in combat and tags along out of it: it doesn't pass the truck.
		float drivingSpeed = boss.Distance - player >= 105f || boss.TruckGone ? speed
			: boss.Fighting ? 52f : Math.Min(speed, boss.Speed);
		player += drivingSpeed * Tick;
		var (leader, ready) = SimulateAirTow(boss, ref tow, ref player);
		float lastDistance = boss.Distance;
		float sceneBefore = boss.WorkshopScene;
		BossBrain.Throw release = boss.Tick(Tick, leader, player, drivingSpeed, transferReady: ready);
		float scene = boss.WorkshopScene;
		if (sceneBefore < 0f && scene >= 0f || sceneBefore < WorkshopStageLayout.SceneDuration && scene >= WorkshopStageLayout.SceneDuration)
		{
			// Owner (2026-12-05): the truck pulls a lead before the Workshop and crawls while the Yeti boards in front of the cars.
			bool starts = scene < 1f;
			Require(boss.Speed >= WorkshopStageLayout.BoardSpeed - 0.5f && boss.Speed <= WorkshopStageLayout.BoardSpeed + 5f,
				$"The truck reached the Workshop scene at {boss.Speed:0} units/s instead of crawling.");
			Require(!starts || boss.Distance - player > 400f, $"The truck had only {boss.Distance - player:0} units on the car as the Yeti grabbed.");
			Require(starts || boss.Distance >= boss.BoardPoint - 0.5f && boss.Distance - player > 60f, "The Yeti landed before the bay arrived, or a car caught the truck.");
			Console.WriteLine($"  {speed}: Workshop scene {(starts ? "starts" : "lands")} at {boss.Elapsed:0.0}s, truck {boss.Speed:0} units/s, {boss.Distance - player:0} ahead of the car.");
		}
		Require(boss.Distance >= lastDistance && boss.Distance - lastDistance <= (BossBrain.SprintSpeed + BossBrain.TransferBoostSpeed) * Tick + 0.06f,
			"The truck reversed or jumped at a phase boundary.");
		Require(!boss.TruckGone || boss.Phase == BossBrain.State.Cleared, "The truck disappeared before the chase ended.");
		if (boss.CurrentZone != previous)
		{
			Require((int)boss.CurrentZone == (int)previous + 1, "A transition skipped a zone.");
			if (boss.CurrentZone != BossBrain.Zone.ArcticExit)
			{
				Require(leader >= boss.ZoneStart(boss.CurrentZone), "A phase started before the pack arrived.");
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
		Require(i < 30000, "The simulated run did not finish.");
	}
	Require(zonesSeen == 6 && boss.Health == 0f && boss.Phase == BossBrain.State.Cleared && boss.TruckGone,
		"The finale did not end in a quiet Arctic exit.");
	// The loops make the run as long as the fight: the drive to the finish follows the clear.
	Require(boss.Elapsed is >= 150f and <= 400f, $"The prototype run took {boss.Elapsed:0}s with {boss.Course.LapsCommitted} extra laps.");
	boss.Escape();
	Require(boss.Phase == BossBrain.State.Cleared, "Crossing the finish overwrote a win.");
	Console.WriteLine($"Pack at {speed:0} units/s: finished all six zones in {boss.Elapsed:0.0}s, {boss.Course.LapsCommitted} extra laps, finish at {boss.Course.Finish:0} units.");
}

// Owner (2026-12-05): with six cars (4.0x health) the escape clock ran out at the Frozen Lake. Only combat counts now, so a
// six-car pack doing modest damage clears every zone, and the drives between loops leave the clock alone.
// A room: the host's brain decides, a follower's brain is fed its states and attacks through BossRoom's messages, late and with
// some states lost, and sends its hits back. Both must agree on the road, the phase, the health and the attacks.
static void CheckRoomReplay()
{
	var host = new BossBrain(new LoopCourse(), 42);
	var follower = new BossBrain(new LoopCourse(), 7);
	host.SetFieldCars(4);
	var toFollower = new List<(float At, byte[] Data)>();
	var toHost = new List<(float At, byte[] Data)>();
	float player = -84f, nextState = 0f, mismatch = 0f, worstMismatch = 0f, worstGap = 0f, worstSprintGap = 0f;
	int sent = 0, hostReleases = 0, followerReleases = 0, claims = 0;
	BossBrain.Throw hostAttack = BossBrain.Throw.None;
	BossBrain.State sentPhase = host.Phase;
	BossBrain.Zone sentZone = host.CurrentZone;
	int sentForks = 0;
	PhaseTow tow = default;
	float sentRelease = 0f, newestState = 0f;
	float worstStep = 0f;
	for (int i = 0; player < host.Course.Finish; i++)
	{
		float clock = host.Elapsed;
		// The network: 60 to 180 ms one way, every seventh state lost (they are unreliable).
		float delay = 0.06f + 0.12f * ((i * 37) % 11) / 10f;
		float speed = host.Fighting && host.Distance - player < 105f ? 52f : 100f;
		player += speed * Tick;
		var (leader, ready) = SimulateAirTow(host, ref tow, ref player);
		host.Tick(Tick, leader, player, speed, transferReady: ready);
		if (host.Attack != BossBrain.Throw.None && hostAttack == BossBrain.Throw.None)
		{
			hostReleases++;
			var cue = new AttackCue { Seq = hostReleases, Kind = host.Attack, Truck = host.TruckTarget,
				Start = host.Elapsed - host.AttackTime, TargetDistance = player };
			toFollower.Add((host.Elapsed + delay, BossRoom.Write(cue)));
		}
		hostAttack = host.Attack;
		if (host.Elapsed >= nextState)
		{
			nextState = host.Elapsed + (host.Phase == BossBrain.State.Sprinting ? BossRoom.SprintStateInterval : BossRoom.StateInterval);
			// As in the game, a state that carries a new phase, zone or fork goes reliably.
			bool changed = host.Phase != sentPhase || host.CurrentZone != sentZone || host.Course.Decisions.Count != sentForks ||
				tow.Release != sentRelease;
			sentRelease = tow.Release;
			sentPhase = host.Phase;
			sentZone = host.CurrentZone;
			sentForks = host.Course.Decisions.Count;
			if (++sent % 7 != 0 || changed)
			{
				var snapshot = host.Capture(host.Elapsed);
				snapshot.Tow = tow;
				toFollower.Add((host.Elapsed + delay, BossRoom.Write(snapshot)));
			}
		}
		// The follower, on the same shared race clock.
		float now = host.Elapsed;
		for (int m = 0; m < toFollower.Count; m++)
		{
			if (toFollower[m].At > now)
			{
				continue;
			}
			byte[] data = toFollower[m].Data;
			toFollower.RemoveAt(m--);
			if (BossRoom.Read(data, out BossSnapshot snapshot))
			{
				if (snapshot.Clock >= newestState)
				{
					newestState = snapshot.Clock;
					follower.Follow(snapshot, now - snapshot.Clock);
				}
			}
			else if (BossRoom.Read(data, out AttackCue cue) && cue.Truck == follower.TruckTarget && follower.BeginAttack(cue.Kind, now - cue.Start))
			{
				followerReleases++;
			}
			else
			{
				Require(BossRoom.Kind(data) == BossRoom.Msg.Attack, "A host message did not read back.");
			}
		}
		float before = follower.Distance;
		follower.FollowTick(Tick);
		if (i > 50 && !follower.TruckGone)
		{
			worstStep = Math.Max(worstStep, Math.Abs(follower.Distance - before - follower.Speed * Tick));
		}
		// The follower's driver lands half the team's hits; they reach the host as claims.
		float gap = host.Distance - player;
		if (follower.CanDamage && gap is >= 65f and <= 220f && i % 2 == 0)
		{
			toHost.Add((now + delay, BossRoom.Hit(5f * Tick * 2f)));
		}
		if (host.CanDamage && gap is >= 65f and <= 220f && i % 2 == 1)
		{
			host.Hit(5f * Tick * 2f);
		}
		for (int m = 0; m < toHost.Count; m++)
		{
			if (toHost[m].At <= now)
			{
				Require(BossRoom.ReadHit(toHost[m].Data, out float damage), "A hit claim did not read back.");
				claims += host.Hit(damage) ? 1 : 0;
				toHost.RemoveAt(m--);
			}
		}
		bool agree = host.Phase == follower.Phase && host.CurrentZone == follower.CurrentZone;
		mismatch = agree ? 0f : mismatch + Tick;
		worstMismatch = Math.Max(worstMismatch, mismatch);
		if (agree && i > 50 && !host.TruckGone)
		{
			float error = Math.Abs(host.Distance - follower.Distance);
			if (host.Phase == BossBrain.State.Sprinting)
			{
				worstSprintGap = Math.Max(worstSprintGap, error);
			}
			else
			{
				worstGap = Math.Max(worstGap, error);
			}
		}
		Require(i < 80000, "The room run did not finish.");
	}
	Require(host.Phase == BossBrain.State.Cleared && follower.Phase == BossBrain.State.Cleared, "Host and follower did not both clear the chase.");
	Require(host.Course.Decisions.SequenceEqual(follower.Course.Decisions) && follower.Course.Finish == host.Course.Finish,
		"The follower unrolled a different road from the host's.");
	Require(Math.Abs(host.Health - follower.Health) < 0.01f, "The follower showed different health at the end.");
	Require(worstMismatch <= 0.4f, $"The follower's phase or zone lagged the host's by {worstMismatch:0.00} s.");
	Require(worstGap <= 9f && worstSprintGap <= 12f,
		$"The follower's truck drifted {worstGap:0.0} units outside sprints and {worstSprintGap:0.0} during sprints.");
	Require(worstStep <= 0.6f, $"The follower's truck jumped {worstStep:0.00} units in one step beyond its speed.");
	Require(followerReleases >= hostReleases - 2 && claims > 100, $"The follower played {followerReleases} of the host's {hostReleases} attacks, or its hits ({claims}) were not counted.");
	Console.WriteLine($"Room replay: follower kept the host's road ({host.Course.Decisions.Count} forks), phase within {worstMismatch:0.00} s, " +
		$"truck within {worstGap:0.0} units or {worstSprintGap:0.0} at sprint speed (steps within {worstStep:0.00} of its speed), {followerReleases}/{hostReleases} attacks, {claims} hit claims settled.");
}

static void CheckAllyPace()
{
	Require(CarPace.PlayerFollowingLimit(24f, 0f) == 0f && CarPace.PlayerFollowingLimit(100f, 0f) < 65f &&
		CarPace.PlayerFollowingLimit(60f, 80f) == 80f && CarPace.PlayerFollowingLimit(130f, 80f) > 80f,
		"Allies did not leave braking distance for a stopped or moving human driver.");
	Require(BarrelRules.Sweeps(0, -11, 0, 1, 4.5, 2.6, 0, 240, 0.02, 0, 0, 0, 0, 1, 2.25, 5.25) &&
		!BarrelRules.Sweeps(11, -11, 0, 1, 4.5, 2.6, 0, 240, 0.02, 0, 0, 0, 0, 1, 2.25, 5.25),
		"A high-speed pass missed the ice wall or hit a block from the next lane.");
	float[] torque = new float[21];
	for (int i = 0; i <= 20; i++)
	{
		// The game's default torque curve: 0.7 at rest, 1.0 at 90% of the redline, 0.7 at the redline (straight lines between).
		float x = i / 20f;
		torque[i] = x <= 0.9f ? 0.7f + 0.3f * x / 0.9f : 1f - 3f * (x - 0.9f);
	}
	float[] gears = { 3.2f, 2.3f, 1.75f, 1.35f, 1f };
	CarPace stock = CarPace.From(100f, 5f, gears, torque, 20f, 0f, 1f, 1f);
	CarPace slow = CarPace.From(85f, 4f, gears, torque, 16f, 0f, 1f, 1f);
	Require(Math.Abs(stock.TopSpeed - 100f) < 2f && Math.Abs(stock.Grip - 40f) < 0.01f, $"The stock car's figures came out wrong (top {stock.TopSpeed}).");
	var course = new LoopCourse();
	float approach = 0f, tightest = float.PositiveInfinity;
	for (float at = 120f; at < 4500f; at += 6f)
	{
		float radius = course.CornerRadius(at);
		if (radius < tightest)
		{
			approach = at;
			tightest = radius;
		}
	}
	CarPace icy = slow;
	icy.Grip *= 0.65f;
	float center = icy.AllySpeedLimit(course, approach, 0f, 9.81f, 12f);
	float flank = icy.AllySpeedLimit(course, approach, 15f, 9.81f, 12f);
	Require(float.IsFinite(tightest) && flank < center && center < icy.TopSpeed &&
		icy.AllySpeedLimit(course, approach - 24f, 15f, 9.81f, 12f) <= MathF.Sqrt(flank * flank + 2f * 12f * 24f) + 0.01f,
		"An ally didn't account for its lane or lower its speed before the corner.");
	Console.WriteLine($"Ally corner approach: {icy.TopSpeed:0} on a straight, {center:0} at the bend center, {flank:0} in the tighter lane.");
}

static void CheckRoadCruise()
{
	foreach (int dashboardSpeed in new[] { 158, 126, 189 })
	{
		var host = new BossBrain(new LoopCourse(), 42, dashboardSpeed: dashboardSpeed);
		float expected = dashboardSpeed / 1.8f;
		FinishLaunch(host);
		while (!host.CanDamage && host.Elapsed < 30f)
		{
			host.Tick(Tick, host.Distance - 500f, host.Distance - 500f, 0f);
		}
		Require(host.Hit(1000f) && host.Course.Decide(true), "The cruise check could not take the North Pole exit.");
		float grid = host.ZoneStart(BossBrain.Zone.NorthPole);
		for (int i = 0; i < 5000 && host.CurrentZone != BossBrain.Zone.NorthPole; i++)
		{
			host.Tick(Tick, grid, grid - 100f, 0f);
		}
		Require(host.CurrentZone == BossBrain.Zone.NorthPole, "The cruise check never reached the tight bends.");

		float lowest = expected;
		bool brakedOnApproach = false, recovered = false;
		for (int i = 0; i < 3500; i++)
		{
			float radius = host.Course.CornerRadius(host.Distance);
			float playerDistance = host.Distance - (i % 2 == 0 ? 100f : 900f);
			host.Tick(Tick, playerDistance, playerDistance, i % 2 == 0 ? 140f : 0f);
			Require(host.CombatTargetSpeed == host.CombatRoadSpeed && host.CombatRoadSpeed <= expected + 0.01f,
				"The combat pace ignored the configured ceiling or changed with the drivers.");
			lowest = Math.Min(lowest, host.Speed);
			brakedOnApproach |= radius > 220f && host.CombatRoadSpeed < expected - 1f;
			recovered |= lowest < expected - 3f && host.Speed >= expected - 0.01f;
		}
		Require(dashboardSpeed == 126 || recovered, "The truck did not slow for a bend and accelerate back to cruise.");
		Require(dashboardSpeed != 158 || brakedOnApproach && lowest is >= 70f and <= 79f,
			$"The default truck missed the approach braking or the tight-bend speed band (lowest {lowest:0.0} units/s).");

		var follower = new BossBrain(new LoopCourse(), 55, dashboardSpeed: 90);
		follower.Follow(host.Capture(host.Elapsed), 0f);
		Require(Math.Abs(follower.Speed - host.Speed) < 0.001f, "A follower used its own cruise setting over the host's speed.");
		Console.WriteLine($"Road cruise at dashboard {dashboardSpeed}: {lowest:0.0}–{expected:0.0} units/s at the North Pole.");
	}
}

static void CheckSixCarRun()
{
	foreach (float dps in new[] { 4f, 6f })
	{
		var boss = new BossBrain(new LoopCourse(), 42);
		boss.SetFieldCars(6);
		float player = -84f;
		PhaseTow tow = default;
		for (int i = 0; player < boss.Course.Finish; i++)
		{
			float drivingSpeed = boss.Fighting && boss.Distance - player < 105f ? 52f : 100f;
			player += drivingSpeed * Tick;
			float combat = boss.CombatTime;
			bool fighting = boss.Fighting;
			var (leader, ready) = SimulateAirTow(boss, ref tow, ref player);
			boss.Tick(Tick, leader, player, drivingSpeed, transferReady: ready);
			Require(fighting || boss.CombatTime == combat, "The escape clock ran outside combat.");
			float gap = boss.Distance - player;
			if (boss.CanDamage && gap is >= 65f and <= 220f)
			{
				boss.Hit(dps * Tick);
			}
			Require(boss.Phase != BossBrain.State.Escaped, $"A six-car pack at {dps} damage/s ran out of time in {boss.CurrentZone}.");
			Require(i < 80000, "The six-car run did not finish.");
		}
		Require(boss.Phase == BossBrain.State.Cleared && boss.CombatTime < boss.Elapsed - 30f,
			"The six-car run didn't clear, or the drives between loops counted as combat.");
		Console.WriteLine($"Six cars at {dps} damage/s: cleared with {boss.CombatTime:0}s of combat in a {boss.Elapsed:0}s run.");
	}
}

static void CheckTrailerGuide()
{
	const float wheelbase = 42.867f, cabPinZ = -2.145f;
	const float rearAxleOffset = 2.013f, outerTyreEdge = 4.422f, roadHalfWidth = 22f;
	var course = new LoopCourse();
	for (int loop = 0; loop < LoopCourse.Loops.Length; loop++)
	{
		course.Decide(false);
		course.Decide(true);
	}

	float widest = 0f, largestYaw = 0f;
	foreach (float lane in new[] { -11f, 0f, 11f })
	{
		for (float distance = BossBrain.StartDistance; distance < course.Finish; distance += 7.5f)
		{
			var (cabX, cabZ, fx, fz) = course.Sample(distance);
			var (beforeX, beforeZ, _, _) = course.Sample(distance - 9f);
			var (aheadX, aheadZ, _, _) = course.Sample(distance + 9f);
			float cabHeading = MathF.Atan2(aheadX - beforeX, aheadZ - beforeZ);
			float pinX = cabX + fz * lane + MathF.Sin(cabHeading) * cabPinZ;
			float pinZ = cabZ - fx * lane + MathF.Cos(cabHeading) * cabPinZ;
			var (axleX, axleZ) = TrailerGuide.RoadAxle(course, distance, pinX, pinZ, wheelbase, lane);
			float dx = pinX - axleX, dz = pinZ - axleZ;
			float length = MathF.Sqrt(dx * dx + dz * dz);
			Require(Math.Abs(length - wheelbase) < 0.025f, "The road guide stretched the trailer wheelbase.");
			float yaw = MathF.Atan2(dx, dz) - cabHeading;
			yaw = MathF.Abs(MathF.Atan2(MathF.Sin(yaw), MathF.Cos(yaw)));
			largestYaw = Math.Max(largestYaw, yaw);
			Require(yaw < MathF.PI / 4f, $"The trailer turned broadside at {distance:0}.");

			float x = dx / length, z = dz / length;
			foreach (float side in new[] { -1f, 1f })
			{
				float tyreX = axleX - x * rearAxleOffset + side * z * outerTyreEdge;
				float tyreZ = axleZ - z * rearAxleOffset - side * x * outerTyreEdge;
				float onRoad = course.Project(tyreX, tyreZ, distance - wheelbase);
				var (roadX, roadZ, _, _) = course.Sample(onRoad);
				float edge = MathF.Sqrt((tyreX - roadX) * (tyreX - roadX) + (tyreZ - roadZ) * (tyreZ - roadZ));
				widest = Math.Max(widest, edge);
				Require(edge < roadHalfWidth, $"A rear tyre went off the road at {distance:0}, lane {lane:0}.");
			}
		}
	}
	float maxLift = (wheelbase + rearAxleOffset) * MathF.Sin(0.5f * MathF.PI / 180f) +
		outerTyreEdge * MathF.Sin(8f * MathF.PI / 180f) + 0.35f;
	Require(maxLift < TrailerGuide.GroundProbe, "A tandem tire can leave its road probe at the allowed tilt.");
	foreach (float roll in new[] { -8f, 8f })
	{
		float tilt = roll * MathF.PI / 180f, velocity = MathF.Sign(roll) * 0.5f;
		for (int i = 0; i < 100; i++)
		{
			velocity += Tick * TrailerGuide.RestoringAcceleration(tilt, velocity);
			tilt += Tick * velocity;
		}
		Require(Math.Abs(tilt * 180f / MathF.PI) < 0.2f, "The trailer tilt correction did not settle after a turn.");
	}
	Console.WriteLine($"Trailer guide: both rear tyre edges stayed within {widest:0.0} of the road center (road half-width {roadHalfWidth:0}), yaw ≤ {largestYaw * 180f / MathF.PI:0.0}°.");
}

static void CheckCutoff()
{
	BossBrain host = new BossBrain(new LoopCourse(), 42);
	Require(!TryCutoff(-26f, 11f, 8f), "The truck swiped during the grid launch.");
	FinishLaunch(host);
	Require(!TryCutoff(-70f, 11f, 8f) && !TryCutoff(-45f, 0f, 8f) &&
		!TryCutoff(-45f, 11f, 8f, 14f) && !TryCutoff(0f, 11f, 18f),
		"The truck swiped at a driver who would miss the rig during the maneuver.");
	float near = host.CutoffScore(-27f, 14f, 0f, 0f, out float sweep);
	float far = host.CutoffScore(-47f, 11f, 0f, 0f, out _);
	Require(host.CurrentZone == BossBrain.Zone.ArcticStart && float.IsFinite(host.CutoffScore(-29f, 10f, 0f, 0f, out _)),
		"A driver matching the trailer's speed alongside stage one never qualified for a swipe.");
	var peak = BossBrain.CutoffSteering(BossBrain.CutoffPeak, sweep);
	Require(float.IsFinite(near) && float.IsFinite(far) && near < far && sweep == 12f &&
		BossBrain.CutoffSteering(BossBrain.CutoffRelease, sweep) == (0f, 0f) &&
		Math.Abs(peak.Cab + peak.Trailer - sweep) < 0.01f &&
		BossBrain.CutoffSteering(BossBrain.CutoffDuration, sweep) == (0f, 0f),
		"The swipe did not prioritize overlap, reach the target, or return to line.");
	var rolls = new BossBrain(new LoopCourse(), 42);
	int accepted = Enumerable.Range(0, 1000).Count(_ => rolls.RollCutoff());
	Require(accepted is >= 455 and <= 545, $"Expected approximately half the encounters to allow a swipe. Got {accepted}/1000.");
	foreach (float side in new[] { -1f, 1f })
	{
		float signedSweep = sweep * side;
		var leadIn = BossBrain.CutoffSteering(BossBrain.CutoffRelease + 0.1f, signedSweep);
		Require(leadIn.Cab * side > 0f && leadIn.Trailer == 0f,
			"The cab did not begin the lane change before the trailer swung.");
		for (float time = 0f; time <= BossBrain.CutoffDuration; time += Tick)
		{
			var (cab, trailer) = BossBrain.CutoffSteering(time, signedSweep);
			Require(cab * side >= 0f && Math.Abs(cab) <= 6.8f && trailer * side >= 0f,
				"The cab or trailer moved away from the selected lane.");
		}
	}
	foreach (float roadYaw in new[] { -11f, 0f, 11f })
	{
		foreach (float side in new[] { -1f, 1f })
		{
			const float wheelbase = 42.867f;
			float yaw = TrailerGuide.SwipeYaw(roadYaw, sweep * side, wheelbase);
			float axleTravel = wheelbase * (MathF.Sin(roadYaw * MathF.PI / 180f) - MathF.Sin(yaw * MathF.PI / 180f));
			Require(axleTravel * side > 11f && TrailerGuide.SwipeYaw(roadYaw, 0f, wheelbase) == roadYaw,
				"The trailer did not sweep to the requested side of the road-guided axle and return.");
		}
	}
	Require(TryCutoff(-47f, -11f, 0f) && !TryCutoff(-47f, 11f, 0f), "A nearby driver failed to trigger one cutoff.");
	var cue = new AttackCue { Seq = 1, Kind = host.Attack, Start = host.Elapsed, TargetDistance = host.Distance - 26f, TargetLateral = -7f, TargetPeer = 99UL };
	Require(BossRoom.Read(BossRoom.Write(cue), out AttackCue received) && received.Kind == BossBrain.Throw.Cutoff &&
		received.Start == cue.Start && received.TargetLateral == -7f && received.TargetPeer == 99UL, "The room lost the cutoff's timing or side.");
	var wall = new AttackCue { Seq = 2, Kind = BossBrain.Throw.IceWall, Start = host.Elapsed,
		TargetDistance = host.Distance - 120f, TargetLateral = -11f, WallDistance = host.Distance - 20f };
	byte[] wallPacket = BossRoom.Write(wall);
	Require(BossRoom.Read(wallPacket, out AttackCue receivedWall) && receivedWall.Seq == wall.Seq &&
		receivedWall.WallDistance == wall.WallDistance && receivedWall.TargetLateral == wall.TargetLateral &&
		!BossRoom.Read(wallPacket[..^1], out AttackCue _), "The room did not preserve the host's ice wall placement.");
	BossBrain follower = new BossBrain(new LoopCourse(), 42);
	follower.Follow(host.Capture(cue.Start), 0f);
	Require(follower.BeginAttack(received.Kind, 0f), "The follower didn't start the host's cutoff.");
	int strikes = 0;
	float startingSpeed = host.Speed;
	for (int i = 1; i <= 130; i++)
	{
		float before = host.Distance;
		var release = host.Tick(Tick, host.Distance - 26f, host.Distance - 26f, host.Speed + 8f);
		Require(release == follower.FollowTick(Tick), "The host and follower released the cutoff on different ticks.");
		Require(host.Distance > before, "The cab stopped advancing down the road during the swipe.");
		if (release == BossBrain.Throw.Cutoff)
		{
			Require(i * Tick >= BossBrain.CutoffRelease - 0.001f && i * Tick <= BossBrain.CutoffRelease + Tick + 0.001f, "The strike missed its cue.");
			Require(host.Speed >= startingSpeed - 0.1f, "The truck slowed on a straight during the swipe.");
			strikes++;
		}
	}
	Require(strikes == 1 && host.Attack == BossBrain.Throw.None && !TryCutoff(-47f, -11f, 0f),
		"The cutoff repeated before it cooled down.");
	for (int i = 0; i < 285; i++)
	{
		host.Tick(Tick, host.Distance - 26f, host.Distance - 26f, host.Speed + 8f);
	}
	Require(TryCutoff(-47f, 11f, 0f), "The truck couldn't respond to another pass after cooldown.");
	Console.WriteLine("Truck cutoff: stage-one overlap, 50% roll, combined lane change, maintained speed, and room timing passed.");

	bool TryCutoff(float lead, float lateral, float closing, float lateralSpeed = 0f) =>
		host.TryCutoff(host.CutoffScore(lead, lateral, closing, lateralSpeed, out _));
}

static void CheckRoomRam()
{
	// The host sends the truck maneuver and the follower follows its speed.
	BossBrain host = new BossBrain(new LoopCourse(), 5);
	FinishLaunch(host);
	BossSnapshot sent = host.Capture(12.5f);
	sent.RamSeq = 7; sent.RamTarget = 0xABCDEF0123UL; sent.RamActive = true; sent.RamLane = -11f;
	sent.RamAge = BossBrain.FrontRamWarning + 0.7f;
	sent.HitchPitch = -0.4f;
	sent.HitchYaw = 42f;
	sent.HitchRoll = 1.8f;
	Require(BossRoom.Read(BossRoom.Write(sent), out BossSnapshot got) && got.RamSeq == 7 && got.RamTarget == sent.RamTarget && got.RamActive &&
		got.RamLane == -11f && got.RamAge == sent.RamAge && got.Distance == sent.Distance, "The state lost the ram's fields.");
	Require(got.HitchPitch == sent.HitchPitch && got.HitchYaw == sent.HitchYaw && got.HitchRoll == sent.HitchRoll,
		"The state lost the host trailer's hitch angles.");
	sent.HitchYaw = float.NaN;
	Require(!BossRoom.Read(BossRoom.Write(sent), out BossSnapshot _), "A non-finite trailer orientation made it through the wire.");
	Require(BossRoom.ReadBurst(BossRoom.Burst(70001, 3, BossRoom.BurstKind.Slick, 1f, 2f, 3f),
		out int burstSeq, out int burstTake, out var kind, out float x, out float y, out float z) &&
		burstSeq == (70001 & 0xFFFF) && burstTake == 3 && kind == BossRoom.BurstKind.Slick && x == 1f && y == 2f && z == 3f,
		"Burst didn't preserve the barrel, take, kind and position over the wire.");

	BossBrain follower = new BossBrain(new LoopCourse(), 5);
	follower.Follow(got, 0f);
	follower.FollowTick(Tick);
	Require(!follower.FrontRamActive && Math.Abs(follower.Speed - got.Speed) < 0.25f,
		"The follower failed to play back the host truck's motion.");
	Console.WriteLine("Room ram: the host's target, lane and motion reached the follower.");
}

static void CheckCatchupTow()
{
	var course = new LoopCourse();
	int leg = CourseLayout.ArcticLoop;
	float length = course.Legs[leg].Length;
	float driver = course.Unrolled(leg, CourseLayout.Merge(0) + 20f, 0f);
	course.Decide(false);
	course.Decide(false);
	float threshold = driver + 0.5f * length;
	Require(!course.NeedsCatchup(threshold - 1f, driver) && course.NeedsCatchup(threshold + 1f, driver),
		"Catch-up did not trigger at half of the current loop.");
	var before = course.Sample(driver);
	var after = course.Sample(driver + length);
	Require(Math.Abs(before.X - after.X) < 0.1f && Math.Abs(before.Z - after.Z) < 0.1f &&
		course.NeedsCatchup(driver + length, driver) && !course.NeedsCatchup(driver, driver + length),
		"Coincident positions on separate copies of a loop collapsed the lap gap.");
	Require(!course.NeedsCatchup(20f, -200f), "A catch-up tow triggered on the staging road.");
	Require(BossRoom.ReadCatchup(BossRoom.Catchup(BossRoom.CatchupStarted), out float start) && start == BossRoom.CatchupStarted &&
		BossRoom.ReadCatchup(BossRoom.Catchup(driver + length), out float arrival) && arrival == driver + length &&
		!BossRoom.ReadCatchup(BossRoom.Catchup(float.NaN), out _), "Catch-up room messages lost the pickup or release lap.");
	Console.WriteLine("Catch-up tow: half-lap trigger, coincident positions on different laps, and room handoff passed.");
}

static void CheckTailgate()
{
	// A car sitting 60 units behind the tractor (just off the trailer's rear) used to get no attacks at all.
	BossBrain boss = new BossBrain(new LoopCourse(), 21);
	FinishLaunch(boss);
	var arctic = Close(boss, 60f, 24f);
	Require(arctic.Count >= 4 && arctic.All(a => a == BossBrain.Throw.Underhand), $"A tailgater in the Arctic got {arctic.Count} close attacks ({string.Join(",", arctic)}).");

	BossBrain alongside = new BossBrain(new LoopCourse(), 21);
	FinishLaunch(alongside);
	Require(Close(alongside, 30f, 24f).Count == 0, "A car alongside the trailer got a tailgating attack.");
	BossBrain far = new BossBrain(new LoopCourse(), 21);
	FinishLaunch(far);
	Require(Close(far, 130f, 24f).Count == 0, "A car at the ordinary range got a tailgating attack.");
	BossBrain trailing = new BossBrain(new LoopCourse(), 21);
	FinishLaunch(trailing);
	Require(Close(trailing, 115f, 24f).Count >= 4, "A car four car lengths off the rear got no close attacks.");

	// The Village can add a brake check when a car is centered behind its trailer.
	Require(boss.Hit(30f), "Could not open the tailgate test's phase.");
	Arrive(boss, BossBrain.Zone.NorthPole);
	var pole = Close(boss, 60f, 16f);
	Require(pole.Contains(BossBrain.Throw.Underhand) && pole.Contains(BossBrain.Throw.AmmoRoll) && pole.All(BossBrain.IsBarrel),
		"The North Pole's close attacks should include both heavy and ammo drops.");
	Require(boss.Hit(50f), "Could not reach the tailgate test's village.");
	Arrive(boss, BossBrain.Zone.Village);
	var village = Close(boss, 60f, 24f);
	Require(village.Contains(BossBrain.Throw.BrakeCheck) && village.Contains(BossBrain.Throw.Underhand), $"The Village's close attacks were {string.Join(",", village)}.");
	var kinds = new HashSet<BossBrain.Throw>();
	int same = 0, mixed = 0;
	float until = boss.Elapsed + 205f;
	var follower = new BossBrain(new LoopCourse(), 111);
	while (boss.Elapsed < until)
	{
		var before = boss.Attack;
		float playerDistance = boss.Distance - 130f;
		boss.Tick(Tick, playerDistance, playerDistance, boss.Speed);
		if (before != BossBrain.Throw.None || boss.Attack == BossBrain.Throw.None) continue;
		if (!BossBrain.IsBarrel(boss.Attack))
		{
			Require(boss.SecondBarrel == BossBrain.Throw.None, "A non-barrel Village attack gained a barrel.");
			continue;
		}
		Require(BossBrain.IsBarrel(boss.SecondBarrel), "A Village throw had no second barrel.");
		kinds.Add(boss.SecondBarrel);
		if (boss.Attack == boss.SecondBarrel) same++;
		else mixed++;
		var cue = new AttackCue { Seq = same + mixed, Kind = boss.Attack, SecondBarrel = boss.SecondBarrel, Start = boss.Elapsed };
		Require(BossRoom.Read(BossRoom.Write(cue), out AttackCue copy) && copy.SecondBarrel == cue.SecondBarrel && copy.Kind == cue.Kind,
			"The room lost the second barrel's type.");
		var firstHold = new BossRoom.BarrelHold();
		var secondHold = new BossRoom.BarrelHold();
		firstHold.Begin(copy.Seq, 10UL);
		secondHold.Begin(copy.Seq | BossRoom.SecondBarrelBit, 10UL);
		Require(secondHold.Settle(secondHold.Seq, 0, 11UL) && firstHold.Holder == 10UL &&
			!firstHold.TryBurst(secondHold.Seq, secondHold.Takes, 11UL), "The second barrel's ownership affected the first.");
		follower.Follow(boss.Capture(boss.Elapsed), 0f);
		Require(follower.BeginAttack(copy.Kind, 0f), "The guest rejected the paired throw.");
		BossBrain.Throw released = BossBrain.Throw.None;
		for (int j = 0; j < 100 && released == BossBrain.Throw.None; j++) released = follower.FollowTick(Tick);
		Require(released == copy.Kind && follower.AttackTime >= BossBrain.ReleaseTime(copy.SecondBarrel),
			"The shared release did not apply to both barrel types.");
		float firstLane = BarrelRules.TargetLane(copy.Kind, 0f);
		float secondLane = BarrelRules.PairedLane(copy.SecondBarrel, firstLane, 0f);
		Require(firstLane != secondLane, "The paired barrels targeted the same lane.");
	}
	Require(kinds.Count == 4 && same > 0 && mixed > same,
		$"The Village's independent choice produced {kinds.Count} kinds, {same} matching pairs and {mixed} mixed pairs.");
	Console.WriteLine($"Village barrel pairs: {mixed} mixed, {same} same-kind; both use the same release clock.");
	Console.WriteLine($"Tailgating: {arctic.Count} drops in 24 s in the Arctic, {village.Count} drops and brake-checks in the Village, none alongside or at range.");

	// Close attacks seen while a car holds `gap` behind the tractor for `seconds`.
	static List<BossBrain.Throw> Close(BossBrain boss, float gap, float seconds)
	{
		var list = new List<BossBrain.Throw>();
		float end = boss.Elapsed + seconds;
		while (boss.Elapsed < end)
		{
			BossBrain.Throw before = boss.Attack;
			float player = boss.Distance - gap;
			boss.TryBrakeCheck(BossBrain.BrakeCheckScore(gap - 50.5f, 0f, 0f));
			boss.Tick(Tick, player, player, boss.Speed);
			if (before == BossBrain.Throw.None && boss.Attack == BossBrain.Throw.BrakeCheck)
			{
				list.Add(boss.Attack);
			}
			if (before == BossBrain.Throw.None && boss.Attack != BossBrain.Throw.None && boss.CloseAttack)
			{
				Require(Math.Abs(boss.CloseTarget - (boss.Distance - gap)) < 5f, "The close attack lost its tailgater.");
				Require(BossBrain.IsBarrel(boss.SecondBarrel) == (boss.CurrentZone == BossBrain.Zone.Village),
					"Close attacks paired barrels in the wrong phase.");
				list.Add(boss.Attack);
			}
		}
		return list;
	}

	static void Arrive(BossBrain boss, BossBrain.Zone next)
	{
		float deadline = boss.Elapsed + 80f;
		while (boss.CurrentZone != next && boss.Elapsed < deadline)
		{
			float regroup = boss.ZoneStart(next) + 30f;
			boss.Tick(Tick, regroup, boss.Distance - 130f, 0f);
		}
		Require(boss.CurrentZone == next, "The tailgate test's truck didn't arrive.");
	}
}

static void CheckResults()
{
	// The results table: rows by key, humans first with this machine's on top, medals by time only when the Yeti was beaten.
	var stats = new RunStats();
	var me = stats.Get(42UL, true, "Host");
	var elf = stats.Get(RunStats.AiKey | 7UL, false);
	var other = stats.Get(99UL, true, "Guest");
	Require(elf.Name == "AI 1" && stats.Get(elf.Key, false, "UnclePecos") == elf && elf.Name == "UnclePecos" &&
		stats.Get(RunStats.AiKey | 8UL, false, "Plague").Name == "Plague", "AI rows lost their assigned names.");
	Require(BossRoom.ReadResult(BossRoom.Result(1532, RunStats.Outcome.Won, elf), out _, out _, out var copiedAi) &&
		copiedAi.Name == "UnclePecos" && !copiedAi.Human, "The host's assigned AI name did not survive the room packet.");
	var order = stats.Ordered(99UL);
	Require(order[0] == other && order[1] == me && !order[2].Human && order.Count == 4, "The results weren't humans first, this machine on top.");
	Require(RunStats.MedalFor(300f, true) == RunStats.Medal.Gold && RunStats.MedalFor(400f, true) == RunStats.Medal.Silver &&
		RunStats.MedalFor(500f, true) == RunStats.Medal.Bronze && RunStats.MedalFor(300f, false) == RunStats.Medal.None &&
		RunStats.MedalFor(float.NaN, true) == RunStats.Medal.None, "The medals don't follow the time and the outcome.");
	Require(RunStats.Clock(293.46f) == "4:53.4" && RunStats.Clock(float.NaN) == "-", $"The clock reads {RunStats.Clock(293.46f)}.");

	// Through the room message and back, and junk refused.
	me.Damage = 412.5f;
	me.Dodges = 6;
	me.Respawns = 1;
	me.Time = 351.25f;
	const int race = 1532;
	Require(BossRoom.ReadResult(BossRoom.Result(race, RunStats.Outcome.Won, me), out int copyRace, out var outcome, out var copy) &&
		copyRace == race && outcome == RunStats.Outcome.Won && copy.Key == 42UL && copy.Human && copy.Name == "Host" &&
		copy.Damage == 412.5f && copy.Dodges == 6 && copy.Respawns == 1 && copy.Time == 351.25f, "A results row didn't survive the message.");
	var driving = new RunStats.Row { Key = 5UL, Human = true, Name = new string('x', 40) };
	Require(BossRoom.ReadResult(BossRoom.Result(race, RunStats.Outcome.Incomplete, driving), out _, out _, out var still) &&
		float.IsNaN(still.Time) && still.Name.Length == 24 && !still.Finished,
		"A row still driving or with a long name didn't come through.");
	var bad = new RunStats.Row { Key = 5UL, Human = true, Damage = float.NaN };
	Require(!BossRoom.ReadResult(BossRoom.Result(race, RunStats.Outcome.Won, bad), out _, out _, out _) &&
		!BossRoom.ReadResult(BossRoom.Hit(3f), out _, out _, out _), "A broken results row was accepted.");
	var other2 = new RunStats();
	Require(!other2.TakeRoomRow(race - 1, race, 42UL, 42UL, 99UL, outcome, copy) &&
		!other2.TakeRoomRow(race, race, 5UL, 42UL, 99UL, outcome, copy) &&
		!other2.TakeRoomRow(race, race, 5UL, 42UL, 99UL, outcome, elf), "A stale or misattributed row was accepted.");
	Require(other2.TakeRoomRow(race, race, 5UL, 42UL, 99UL, outcome, still) && other2.Result == RunStats.Outcome.Incomplete &&
		other2.TakeRoomRow(race, race, 42UL, 42UL, 99UL, outcome, copy) && other2.Result == RunStats.Outcome.Won &&
		other2.TakeRoomRow(race, race, 42UL, 42UL, 99UL, RunStats.Outcome.Incomplete, elf) && other2.Result == RunStats.Outcome.Won &&
		other2.Find(42UL)?.Damage == 412.5f && other2.Find(42UL)?.Name == "Host" &&
		other2.Find(elf.Key)?.Damage == elf.Damage, "A valid row or host outcome was not retained.");
	BossRoom.Received(42UL, BossRoom.Result(race, outcome, copy));
	BossRoom.Received(42UL, BossRoom.Hello());
	BossRoom.Reset();
	Require(BossRoom.Take() == null && BossRoom.TakeResults()?.Count == 1, "The results packet was lost with the departing track scene.");
	Console.WriteLine("Results: rows, order, medals, clock and the room message passed.");
}

static void CheckZoneAttacks()
{
	BossBrain boss = new BossBrain(new LoopCourse(), 77);
	FinishLaunch(boss);
	// Clear just after the first fork is committed to another lap, the longest case for this transfer.
	float firstFork = boss.Course.NextFork;
	while (boss.Course.LapsCommitted == 0 || !boss.CanDamage)
	{
		float player = boss.Distance - 130f;
		boss.Tick(Tick, player, player, 0f);
		Require(boss.Distance < firstFork + 400f, "The first gate could not be cleared near the committed fork.");
	}
	Require(boss.Hit(30f), "Could not open the phase test.");
	MoveTo(BossBrain.Zone.NorthPole);
	CheckAttacks(BossBrain.Throw.Explosive, BossBrain.Throw.IceBarrel);
	Require(boss.Hit(50f), "Could not advance the phase test to the village.");
	MoveTo(BossBrain.Zone.Village);
	CheckAttacks(BossBrain.Throw.Snow, BossBrain.Throw.Ice);
	Require(boss.Hit(50f), "Could not advance the phase test to the workshop.");
	MoveTo(BossBrain.Zone.Workshop);
	float hallExit = boss.HallAnchor + WorkshopStageLayout.Exit;
	Require(boss.ZoneStart(BossBrain.Zone.Finale) == hallExit, "The finale is not anchored to the Workshop exit.");
	while (boss.Distance < boss.BoardPoint)
	{
		boss.Tick(Tick, hallExit - 1f, boss.Distance - 100f, 0f);
	}
	Require(boss.Phase == BossBrain.State.Workshop, "The finale started while the pack was still inside.");
	boss.Tick(Tick, hallExit, boss.Distance - 100f, 0f);
	Require(boss.TwoYeti && boss.RoofExposed && !boss.BayExposed, "The first driver out of the hall did not start the two-Yeti fight.");
	var follower = new BossBrain(new LoopCourse(), 77);
	follower.Follow(boss.Capture(boss.Elapsed), 0f);
	Require(follower.TwoYeti && follower.RoofExposed && !follower.BayExposed && follower.ZoneStart(BossBrain.Zone.Finale) == hallExit,
		"The follower did not get the finale at the Workshop exit.");
	boss.Tick(Tick, hallExit, boss.Distance - 100f, 0f);
	Require(boss.Attack == BossBrain.Throw.FrostBolt, "The roof Yeti did not wind up as soon as a driver was in range.");
	// Owner (2026-12-05): two Yetis. The roof Yeti's frost bolts and ice walls, the truck's rams, and the bay Yeti's barrels at a
	// slower rate through a door only ajar; only the roof Yeti can be hurt.
	CheckAttacks(BossBrain.Throw.FrostBolt, BossBrain.Throw.IceWall,
		BossBrain.Throw.AmmoRoll, BossBrain.Throw.Explosive);
	CheckTwoYeti();
	Require(!boss.RoofCover, "Roof cover appeared above half health.");
	float toHalf = (boss.Health - 15f) * boss.HealthScale;
	Require(boss.Hit(toHalf - boss.HealthScale) && !boss.RoofCover, "Roof cover appeared at 16% of the chase bar.");
	Require(boss.Hit(20f * boss.HealthScale) && boss.Health == 15f && boss.FormingRoofCover && !boss.RoofCover,
		"A large hit should start the barrier cast at half health before revealing the ice.");
	Require(!boss.Hit(boss.HealthScale) && !boss.Hit(boss.HealthScale, wheelRam: true),
		"The roof Yeti took damage during the barrier cast.");
	Require(BossRoom.Read(BossRoom.Write(boss.Capture(boss.Elapsed)), out BossSnapshot forming),
		"The room could not read the barrier cast's start.");
	follower.Follow(forming, 0f);
	Require(follower.FormingRoofCover && !follower.RoofCover && !follower.CanDamage,
		"The follower did not start the same protected barrier cast.");
	while (boss.RoofCoverAge < BossBrain.UnderhandDuration)
	{
		boss.Tick(Tick, hallExit, boss.Distance - 100f, 0f);
		follower.FollowTick(Tick);
		Require(follower.RoofCover == boss.RoofCover && follower.FormingRoofCover == boss.FormingRoofCover,
			"The host and follower disagreed about the barrier or its cast.");
		if (boss.FormingRoofCover)
		{
			Require(!boss.Hit(boss.HealthScale), "The roof Yeti took damage before the barrier cast ended.");
		}
	}
	Require(boss.RoofCover && boss.CanDamage, "The barrier did not stay up after the Yeti became vulnerable.");
	Require(BossRoom.ReadBurst(BossRoom.Burst(11, 0, BossRoom.BurstKind.Ammo, 1f, 2f, 3f),
		out int ammoSeq, out int ammoTake, out var ammoKind, out float ammoX, out float ammoY, out float ammoZ) &&
		ammoSeq == 11 && ammoTake == 0 && ammoKind == BossRoom.BurstKind.Ammo && ammoX == 1f && ammoY == 2f && ammoZ == 3f,
		"The room did not receive the confirmed ammo blast position.");
	float iceAtStart = TruckFinaleRules.IceHalfWidth(0f), iceAtMinute = TruckFinaleRules.IceHalfWidth(60f);
	Require(iceAtStart == 2.2f && Math.Abs(iceAtMinute * 3f - CourseLayout.RoadHalfWidth * 2f) < 0.001f &&
		Math.Abs(TruckFinaleRules.IceHalfWidth(30f) - (iceAtStart + iceAtMinute) * 0.5f) < 0.001f &&
		TruckFinaleRules.IceHalfWidth(120f) == iceAtMinute,
		"The final ice trail did not grow from half the original width to two-thirds of the road after one minute.");
	Require(boss.Hit(20f * boss.HealthScale) && !boss.RoofCover && boss.TruckTarget,
		"Roof cover remained after the Yeti fell.");
	Require(BarrelRules.RedBlastRadius == 22f && Math.Abs(BarrelRules.AmmoBlastRadius - 18.7f) < 0.001f,
		"The red or ammo barrel damage circle has the wrong width.");
	foreach (float target in new[] { -11f, -1f, 0f, 1f, 11f })
	{
		float rounded = MathF.Round(target / BarrelRules.LaneWidth) * BarrelRules.LaneWidth;
		float lane = BarrelRules.RedBlastLane(rounded, target);
		Require(new[] { -19f, 19f }.Any(candidate => MathF.Abs(candidate - lane) > BarrelRules.RedBlastRadius + 3f),
			"The red blast left no escape space at either road edge.");
	}
	Require(IceSpill.Contains(0f, 0f) && IceSpill.Contains(5f, 1f) &&
		!IceSpill.Contains(5f, -3f) && !IceSpill.Contains(-11f, 0f),
		"Spill grip did not follow its irregular outline or left no adjacent lane.");
	foreach (var (x, z) in IceSpill.Rim)
	{
		Require(IceSpill.Contains(x, z) && IceSpill.Contains(x * 0.9f, z * 0.9f) &&
			!IceSpill.Contains(x * 1.1f, z * 1.1f), "The ice vertices and grip boundary disagree.");
	}
	Console.WriteLine("Phase attack sets, ram immunity, continuous transfers and blast width passed.");

	void MoveTo(BossBrain.Zone next)
	{
		Require(boss.Course.Decide(true), "The phase tow could not reserve the next exit.");
		float grid = boss.ZoneStart(next), begin = boss.Elapsed, truckStart = boss.Distance;
		float truckReady = grid + (next == BossBrain.Zone.Workshop ? 130f : TowRules.TruckReadyGap);
		float flightTime = boss.TowArrivalTime(truckReady, Tick) + 0.45f;
		float releaseAt = 0f;
		float reachedGrid = float.PositiveInfinity;
		float previousProgress = 0f;
		while (boss.CurrentZone != next && boss.Elapsed < begin + 35f)
		{
			float now = boss.Elapsed + Tick;
			if (boss.Distance >= truckReady)
			{
				reachedGrid = Math.Min(reachedGrid, boss.Elapsed);
			}
			float progress = TowRules.AirProgress(releaseAt, now, begin, flightTime);
			Require(progress >= previousProgress, "The air tow moved backwards.");
			if (releaseAt == 0f && boss.Distance >= truckReady && progress >= TowRules.AirLandingStart)
			{
				Require(boss.Distance >= truckReady && now - begin >= TowRules.AirCruiseTime(0f),
					"The cars reached the landing before the truck cleared the grid.");
				releaseAt = now + TowRules.AirReleaseLead;
			}

			float previous = boss.Distance;
			float player = progress >= 1f ? grid : truckStart - 130f;
			Require(boss.Tick(Tick, player, player, 0f, transferReady: progress >= 1f) == BossBrain.Throw.None,
				"An attack released during a phase transfer.");
			Require(!boss.TruckGone && boss.Distance - previous is >= 0f and <= (BossBrain.SprintSpeed + BossBrain.TransferBoostSpeed) * Tick + 0.06f,
				"The truck vanished or skipped forward during a phase transfer.");
			previousProgress = progress;
		}
		Require(Math.Abs(reachedGrid - begin - (flightTime - 0.45f)) < 0.75f,
			$"The flight forecast into {next} was {flightTime - 0.45f:0.00}s, arrival was {reachedGrid - begin:0.00}s.");
		Require(boss.CurrentZone == next && previousProgress == 1f,
			$"The tow did not release the pack into {next} within 35 seconds.");
		Require(boss.Elapsed - begin < (truckReady - truckStart) / boss.CruiseSpeed,
			$"The tow into {next} took longer than driving the road at combat pace.");
		Console.WriteLine($"  Air tow to {next}: {boss.Elapsed - begin:0.0}s over {truckReady - truckStart:0} road units.");
	}

	void CheckTwoYeti()
	{
		int attacks = 0, barrels = 0;
		float deadline = boss.Elapsed + 90f;
		while (boss.Elapsed < deadline && boss.Phase == BossBrain.State.Chasing)
		{
			float player = boss.Distance - 95f;
			BossBrain.Throw before = boss.Attack;
			float beforeDoor = boss.Door;
			BossBrain.Throw released = boss.Tick(Tick, player, player, 0f);
			if (before == BossBrain.Throw.None && boss.Attack != BossBrain.Throw.None)
			{
				attacks++;
				barrels += BossBrain.IsBarrel(boss.Attack) ? 1 : 0;
			}
			Require(boss.TwoYeti && !boss.BayExposed, "The bay Yeti could be hurt in the two-Yeti finale.");
			Require(boss.Door <= BossBrain.DoorAjar + 1e-4f, $"The finale's doors opened past ajar ({boss.Door:0.00}).");
			if (BossBrain.IsBarrel(released))
			{
				Require(beforeDoor == BossBrain.DoorAjar && boss.Door < beforeDoor, "The bay door did not start closing on the drop.");
			}
			if (boss.AttackTime > BossBrain.UnderhandRelease + 0.2f)
			{
				Require(boss.Door == 0f, "The bay door stayed ajar after a barrel drop.");
			}
			Require(boss.RoofExposed, "The roof Yeti wasn't open to fire in the finale.");
		}
		Require(attacks >= 12 && Math.Abs(barrels * 7 - attacks * 2) <= 7,
			$"The finale's bay Yeti dropped {barrels} barrels in {attacks} attacks (two of seven scheduled attacks wanted).");
		Require(boss.BeginFrontPass() && boss.RoofExposed && !boss.BayExposed, "A truck ram changed which Yeti could be hit.");
		Console.WriteLine($"Two Yetis: {attacks} finale attacks in 90 s, {barrels} barrels through the ajar door, the bay never exposed.");
	}

	void CheckAttacks(params BossBrain.Throw[] expected)
	{
		HashSet<BossBrain.Throw> seen = new HashSet<BossBrain.Throw>();
		float deadline = boss.Elapsed + 72f;
		while ((!expected.All(seen.Contains) || !boss.CanDamage) && boss.Elapsed < deadline)
		{
			float player = boss.Distance - 130f;
			BossBrain.Throw attack = boss.Tick(Tick, player, player, 0f);
			if (attack != BossBrain.Throw.None)
			{
				seen.Add(attack);
			}
			if (BossBrain.IsTruckAttack(boss.Attack))
			{
				Require(!boss.BayExposed, "The bay Yeti accepted damage while the truck set up a ram.");
			}
		}
		Require(expected.All(seen.Contains) && boss.CanDamage, "The phase did not release its planned attacks.");
	}
}

static void CheckNorthPoleAmmoCadence()
{
	foreach (float gap in new[] { 60f, 100f, 160f })
	{
		var boss = new BossBrain(new LoopCourse(), 21);
		FinishLaunch(boss);
		while (!boss.CanDamage)
		{
			float player = boss.Distance - gap;
			boss.Tick(Tick, player, player, boss.Speed);
		}
		Require(boss.Hit(30f), "Could not clear the Arctic for the North Pole ammo check.");
		float deadline = boss.Elapsed + 110f;
		while (boss.CurrentZone != BossBrain.Zone.NorthPole && boss.Elapsed < deadline)
		{
			boss.Tick(Tick, boss.ZoneStart(BossBrain.Zone.NorthPole) + 30f, boss.Distance - gap, boss.Speed);
		}
		Require(boss.CurrentZone == BossBrain.Zone.NorthPole, "The North Pole ammo check did not reach the second phase.");
		float start = boss.Elapsed, lastAmmo = start, longestGap = 0f;
		int ammo = 0, hazards = 0, consecutiveHazards = 0;
		while (boss.Elapsed - start < 65f)
		{
			float player = boss.Distance - gap;
			BossBrain.Throw released = boss.Tick(Tick, player, player, boss.Speed);
			if (released == BossBrain.Throw.AmmoRoll)
			{
				longestGap = Math.Max(longestGap, boss.Elapsed - lastAmmo);
				lastAmmo = boss.Elapsed;
				ammo++;
				consecutiveHazards = 0;
			}
			else if (released != BossBrain.Throw.None)
			{
				hazards++;
				Require(++consecutiveHazards <= 2, $"North Pole at {gap} units behind released three hazards before ammo.");
			}
		}
		longestGap = Math.Max(longestGap, boss.Elapsed - lastAmmo);
		Require(longestGap <= 17f && hazards > 0,
			$"North Pole at {gap} units behind: {ammo} ammo releases, {hazards} hazards, up to {longestGap:0.0}s without ammo.");
		Console.WriteLine($"North Pole at {gap:0} units behind: {ammo} ammo releases, {hazards} hazards, longest dry spell {longestGap:0.0}s.");
	}
}

static void CheckAmmoPickup()
{
	const float Rollout = 1000f;
	const float NearbyCar = 952f;
	Require(BarrelRules.CanClaimAmmo(NearbyCar, Rollout), "A car approaching the rollout cannot claim the ammo.");
	Require(BarrelRules.CanClaimAmmo(Rollout - 7f, Rollout), "A car touching the settled barrel cannot claim ammo.");
	Require(!BarrelRules.CanClaimAmmo(Rollout - 90f, Rollout) && !BarrelRules.CanClaimAmmo(Rollout + 25f, Rollout),
		"The rollout accepts a shot from a trailing car or a car ahead of the pickup area.");

	Require(BarrelRules.AmmoThatFits(2, 1, 1) == 1 && BarrelRules.AmmoThatFits(2, 1, 2) == 2,
		"A partially or fully depleted clip rack did not fit the expected number of clips.");
	Require(BarrelRules.AmmoThatFits(2, 2, 1) == 1 && BarrelRules.AmmoThatFits(2, 2, 3) == 3 &&
		BarrelRules.AmmoThatFits(2, 2, 10) == 4, "A pump shotgun rack refused a partial refill or exceeded the reward.");
	Require(BarrelRules.AmmoThatFits(2, 2, 0) == 0 && BarrelRules.AmmoThatFits(0, 1, 3) == 0,
		"The ammo offer exceeded rack capacity or ignored a zero pickup stat.");
	float inLane = BarrelRules.ApproachTime(NearbyCar, 0f, 100f, Rollout, 0f);
	float laneChange = BarrelRules.ApproachTime(NearbyCar, BarrelRules.LaneWidth, 100f, Rollout, 0f);
	Require(inLane < 0.7f && laneChange > inLane, "Ally pickup timing ignored the extra time to change lanes.");
	Require(BarrelRules.ReserveAmmoForHuman(inLane, 0.7f) && BarrelRules.ReserveAmmoForHuman(laneChange, 0.3f),
		"An ally can claim ammo before a human reaches it or while a room update is in flight.");
	Require(!BarrelRules.ReserveAmmoForHuman(laneChange, 0.1f) && !BarrelRules.ReserveAmmoForHuman(float.PositiveInfinity, 1f),
		"An unreachable human can prevent an ally from taking ammo.");
	Require(float.IsPositiveInfinity(BarrelRules.ApproachTime(Rollout + 10f, 0f, 80f, Rollout, 0f)) &&
		float.IsPositiveInfinity(BarrelRules.ApproachTime(Rollout - 8f, -BarrelRules.LaneWidth, 80f, Rollout, BarrelRules.LaneWidth)),
		"An ally tried to reach a barrel that it already passed or could no longer line up with.");
	Console.WriteLine("Ammo rollout reach, partial refills and ally approach estimates passed.");
}

static void CheckDebrisStun()
{
	var boss = new BossBrain(new LoopCourse(), 42);
	FinishLaunch(boss);
	void Advance(float seconds)
	{
		for (int i = 0; i < (int)Math.Round(seconds / Tick); i++)
		{
			float pack = boss.Distance - 145f;
			boss.Tick(Tick, pack, pack, 110f);
		}
	}

	Advance(2.5f);
	Require(boss.Speed > 80f && boss.StunFromDebris(), "Debris did not interrupt a moving combat truck.");
	Advance(0.6f);
	Require(boss.Speed <= 35.1f && boss.Health == BossBrain.MaxHealth, "Debris failed to slow the truck or dealt damage.");
	Require(boss.CombatTargetSpeed == 35f, "The selected speed lost the debris cap.");
	Advance(2.6f);
	Require(boss.Speed > 80f, "The truck did not resume its normal pace after hitting debris.");
	Require(boss.Hit(1000f) && !boss.StunFromDebris(), "Roadside debris interrupted a phase transfer.");
	Advance(Tick);
	Require(boss.CombatTargetSpeed == null, "A transfer tick retained a stale combat pace sample.");
	Console.WriteLine("Gift debris braking, recovery and phase transfer passed.");
}

static void CheckThreat()
{
	// Alone: every attack at the one driver; nobody in reach: no pick.
	Threat solo = new Threat(7);
	Require(solo.Pick(new List<ulong>(), 0f) == -1, "The threat picked a target with nobody in reach.");
	for (int i = 0; i < 20; i++)
	{
		Require(solo.Pick(new List<ulong> { 0UL }, i) == 0, "A lone driver was not the target.");
	}

	// Three humans; 11 deals all the damage. About half the attacks go to the top dealer, never one driver twice running, the
	// others still get attacked, and the same seed picks the same.
	var room = new List<ulong> { 11UL, 22UL, 33UL };
	List<ulong> Run(ulong seed, int attacks, out int top, out int[] counts)
	{
		Threat threat = new Threat(seed);
		var picks = new List<ulong>();
		top = 0;
		counts = new int[3];
		float time = 0f;
		for (int i = 0; i < attacks; i++)
		{
			time += 2.5f;
			threat.Record(11UL, time - 1f, 4f);
			threat.Record(22UL, time - 1f, 1f);
			int pick = threat.Pick(room, time);
			counts[pick]++;
			top += room[pick] == 11UL ? 1 : 0;
			picks.Add(room[pick]);
		}
		return picks;
	}
	var first = Run(5, 400, out int topHits, out int[] split);
	Require(first.SequenceEqual(Run(5, 400, out _, out _)), "The threat seed did not repeat its picks.");
	for (int i = 1; i < first.Count; i++)
	{
		Require(first[i] != first[i - 1], "The same driver was attacked twice running with others in reach.");
	}
	// Never twice running caps the top dealer at half; the 50% roll lands most of that.
	float share = topHits / 400f;
	Require(share > 0.38f && share <= 0.5f, $"The top damage dealer got {share:P0} of the attacks.");
	Require(split[1] > 60 && split[2] > 60, $"The others weren't spread evenly enough ({split[1]}, {split[2]}).");

	// Memory: damage older than 20 s is forgotten, so a former top dealer is no longer favoured.
	Threat fading = new Threat(9);
	fading.Record(11UL, 0f, 500f);
	Require(fading.Recent(11UL, 19f) == 500f && fading.Recent(11UL, 21f) == 0f, "The threat's 20 s memory is off.");
	int toEleven = 0;
	for (int i = 0; i < 300; i++)
	{
		float now = 30f + i;
		fading.Record(33UL, now - 0.5f, 1f);
		toEleven += room[fading.Pick(room, now)] == 11UL ? 1 : 0;
	}
	Require(toEleven < 300 * 0.35f, $"Forgotten damage still drew {toEleven} of 300 attacks.");

	// Two humans: strict alternation.
	Threat pair = new Threat(3);
	var two = new List<ulong> { 1UL, 2UL };
	int previous = -1;
	for (int i = 0; i < 50; i++)
	{
		pair.Record(1UL, i, 9f);
		int pick = pair.Pick(two, i + 0.5f);
		Require(pick != previous, "Two humans did not alternate.");
		previous = pick;
	}
	Console.WriteLine($"Threat: top dealer {share:P0} of 400 attacks, others {split[1]} and {split[2]}; never twice running; 20 s memory.");
}

static void CheckRollSequence()
{
	var first = Rolls(42);
	Require(first.SequenceEqual(Rolls(42)), "The chase seed did not reproduce the roll order.");
	Require(!first.SequenceEqual(Rolls(81)), "Different seeds produced the same roll order.");
	int damageStreak = 0;
	foreach (var roll in first)
	{
		damageStreak = roll == BossBrain.Throw.AmmoRoll ? 0 : damageStreak + 1;
		Require(damageStreak <= 2, "Too many hazards appeared without a chance for ammo.");
	}
}

static List<BossBrain.Throw> Rolls(ulong seed)
{
	BossBrain boss = new BossBrain(new LoopCourse(), seed);
	List<BossBrain.Throw> rolls = new List<BossBrain.Throw>();
	for (int i = 0; rolls.Count < 20 && i < 6000; i++)
	{
		BossBrain.Throw roll = Escorted(boss);
		if (roll != BossBrain.Throw.None)
		{
			rolls.Add(roll);
		}
	}
	Require(rolls.Count == 20, "The sim did not see enough rolls to check the order.");
	return rolls;
}

static void Check(BossBrain.Throw expected)
{
	BossBrain boss = new BossBrain(new LoopCourse(), 42);
	BossBrain.Throw previous = BossBrain.Throw.None;
	float started = -1f;
	int releases = 0;
	for (int i = 0; i < 2400; i++)
	{
		BossBrain.Throw released = Escorted(boss);
		if (boss.Attack == expected && previous == BossBrain.Throw.None)
		{
			started = boss.Elapsed;
		}
		if (released == expected)
		{
			releases++;
			Require(boss.Elapsed - started >= BossBrain.UnderhandRelease - 0.001f && boss.Elapsed - started <= BossBrain.UnderhandRelease + Tick + 0.001f,
				"The projectile did not release at the animation marker.");
		}
		if (previous == expected && boss.Attack == BossBrain.Throw.None)
		{
			Require(Math.Abs(boss.Elapsed - started - BossBrain.UnderhandDuration) <= Tick + 0.001f, "The animation did not return to guard.");
			Require(releases == 1, "The attack released the wrong number of barrels.");
			return;
		}
		previous = boss.Attack;
	}
	throw new Exception("The scheduled attack never completed.");
}

/// <summary>A tick with the pack keeping up 130 units behind the truck: the truck no longer waits for anyone (owner, 2026-12-05).</summary>
static BossBrain.Throw Escorted(BossBrain boss)
{
	float player = boss.Launching ? -84f : boss.Distance - 130f;
	return boss.Tick(Tick, player, player, boss.Launching ? 0f : boss.Speed);
}

static void Require(bool condition, string reason)
{
	if (!condition)
	{
		throw new Exception(reason);
	}
}

// The room's barrel: the host's body rolling back and slowing (the rollout), its states sent 15 a second through the real messages,
// 40-160 ms late, every fifth lost, and played back on a follower: the copy never strays far from the host's body (a little behind it)
// and never jumps between steps.
static void CheckBarrelPlayback()
{
	var playback = new BodyPlayback();
	var rng = new Random(7);
	var inFlight = new List<(double Arrive, byte[] Data)>();
	double nextSend = 0.0;
	float x = 0f, v = -32f, worst = 0f, step = 0f;
	float? last = null;
	int sent = 0, came = 0;
	const double Dt = 1.0 / 50.0;
	for (double t = 0.0; t < 3.0; t += Dt)
	{
		v -= v * (2f / 0.9f) * (float)Dt;
		x += v * (float)Dt;
		if (t >= nextSend)
		{
			nextSend = t + BossRoom.BarrelInterval;
			var state = new BodyState { X = x, Y = 4f, Z = 0f, Qw = 1f, Vx = v, Stamp = t };
			if (++sent % 5 != 0)
			{
				inFlight.Add((t + 0.04 + rng.NextDouble() * 0.12, BossRoom.Write(9, state)));
			}
		}
		for (int i = inFlight.Count - 1; i >= 0; i--)
		{
			if (inFlight[i].Arrive <= t)
			{
				Require(BossRoom.Read(inFlight[i].Data, out int seq, out BodyState got) && seq == 9, "A barrel state didn't read back.");
				playback.Add(got, t + 100.0); // the follower's own real clock, nowhere near the host's
				came++;
				inFlight.RemoveAt(i);
			}
		}
		if (playback.Sample(t + 100.0, out BodyState at))
		{
			if (t > 0.5)
			{
				worst = Math.Max(worst, Math.Abs(at.X - x));
			}
			if (last is float before)
			{
				step = Math.Max(step, Math.Abs(at.X - before));
			}
			last = at.X;
		}
	}
	Require(came > sent * 7 / 10 && worst < 8f && step < 1.5f,
		$"({came} of {sent} states) The follower's barrel strayed {worst:0.0} units from the host's (or stepped {step:0.00} in one physics step).");
	// Takes: two machines claim the same take at once; the host settles the first, the second gets the holder back and follows it.
	const ulong HostId = 1, A = 2, B = 3;
	var host = new BossRoom.BarrelHold();
	var onA = new BossRoom.BarrelHold();
	var onB = new BossRoom.BarrelHold();
	host.Begin(9, HostId);
	onA.Begin(9, HostId);
	onB.Begin(9, HostId);
	int claimA = onA.Takes, claimB = onB.Takes;
	onA.Holder = A; // each takes it at once, provisionally
	onB.Holder = B;
	Require(BossRoom.ReadTake(BossRoom.Take(9, claimA), out int ts, out int tn) && ts == 9 && tn == claimA, "A take claim didn't read back.");
	Require(host.Settle(9, claimA, A) && !host.Settle(9, claimB, B), "The host didn't settle a take race first come.");
	Require(BossRoom.ReadHolder(BossRoom.Holder(9, host.Takes, host.Holder), out int hs, out int hn, out ulong who) && hs == 9 && who == A,
		"A holder message didn't read back.");
	onA.Apply(hs, hn, who);
	onB.Apply(hs, hn, who);
	// An ammo claim names no winner; the host's answer names the machine whose car got the barrel, so only that one refills.
	Require(BossRoom.ReadAmmo(BossRoom.Ammo(9 | BossRoom.SecondBarrelBit, 0UL), out int ammoSeq, out ulong claimWinner) &&
		ammoSeq == (9 | BossRoom.SecondBarrelBit) && claimWinner == 0UL, "An ammo claim didn't read back.");
	Require(BossRoom.ReadAmmo(BossRoom.Ammo(9, B), out ammoSeq, out ulong ammoWinner) && ammoSeq == 9 && ammoWinner == B &&
		ammoWinner != A, "The host's ammo answer didn't name its winner.");
	Require(!BossRoom.ReadAmmo(new byte[] { 0, 0, 0, 9, 0 }, out _, out _), "A short or foreign ammo message was read.");
	Require(BarrelRules.PairStagger > 0.3f && BarrelRules.PairStagger < 0.8f, "The Village barrel pair isn't staggered by about half a second.");
	Require(onA.Holder == A && onB.Holder == A && onB.Takes == host.Takes, "A machine that lost a take race didn't follow the winner.");
	Require(host.Settle(9, onB.Takes, B) && host.Holder == B && !host.Settle(8, host.Takes, A), "A later take, or another barrel's, was settled wrong.");
	byte[] contact = BossRoom.Burst(9, host.Takes, BossRoom.BurstKind.Blast, 20f, 2f, -11f);
	Require(BossRoom.ReadBurst(contact, out int contactSeq, out int contactTake, out _, out _, out _, out _),
		"The holder's contact didn't read back.");
	Require(!host.TryBurst(contactSeq - 1, contactTake, B) && !host.TryBurst(contactSeq, contactTake - 1, A) &&
		!host.TryBurst(contactSeq, contactTake, A),
		"A stale burst or a burst from a previous holder could resolve the active barrel.");
	Require(host.TryBurst(contactSeq, contactTake, B) && !host.TryBurst(contactSeq, contactTake, B) && !host.Settle(contactSeq, contactTake, A),
		"A holder's contact could be replayed or followed by a second take.");
	host.Begin(10, HostId);
	Require(host.TryBurst(10, 0, HostId) && !host.Settle(10, 0, A) && !host.TryBurst(10, 0, A) && !host.TryBurst(10, 0, HostId),
		"The host's fuse didn't settle once before a simultaneous take, contact or retry.");
	// The touch: a car 20 units behind a barrel at 30 units/s closing meets it within the sweep; one in the next lane, or slow, doesn't.
	Require(BarrelRules.Sweeps(0, 0, 1, 0, BarrelRules.CarHalfLength, BarrelRules.CarHalfWidth, 30, 0, BarrelRules.TouchAhead, BarrelRules.TouchExtra,
		20, 0, 0, 1, 2.4, 2.0, BarrelRules.TouchMargin), "A car about to hit a barrel wasn't swept into it.");
	Require(!BarrelRules.Sweeps(0, 0, 1, 0, BarrelRules.CarHalfLength, BarrelRules.CarHalfWidth, 30, 0, BarrelRules.TouchAhead, BarrelRules.TouchExtra,
		20, 11, 0, 1, 2.4, 2.0, BarrelRules.TouchMargin), "A car in the next lane was swept into the barrel.");
	Require(!BarrelRules.Sweeps(0, 0, 1, 0, BarrelRules.CarHalfLength, BarrelRules.CarHalfWidth, 5, 0, BarrelRules.TouchAhead, BarrelRules.TouchExtra,
		30, 0, 0, 1, 2.4, 2.0, BarrelRules.TouchMargin), "A slow car 30 units back took the barrel.");
	Console.WriteLine("Barrel takes: a race of two claims settled first come and followed by the loser; touch sweeps in, beside and short.");
	Console.WriteLine($"Barrel playback: {came} of {sent} states came, the follower's copy within {worst:0.0} units of the host's body, steps within {step:0.00}.");
}

static void CheckTowsBehindTruck()
{
	const float grid = 5000f;
	const float firstTruckDistance = 1200f;
	Require(TowRules.TrailingLimit(grid + 60f, grid + 8f) < grid &&
		TowRules.TrailingLimit(grid + TowRules.TruckReadyGap, grid + TowRules.TruckReadyGap - 58f) >= grid,
		"The release grid was not clear of the trailer.");
	Require(TowRules.Destination(firstTruckDistance + 100f, firstTruckDistance + 50f, Route, 1100f) == 1100f &&
		TowRules.Destination(float.PositiveInfinity, firstTruckDistance + 50f, Route, 1100f) == 1100f,
		"Wreck recovery could follow the pack ahead of the truck.");

	for (int slot = 0; slot < TowRules.TransferSlots; slot++)
	{
		var goal = TowRules.TransferSlot(grid, slot);
		// Start with a fast driver who has already overtaken the tractor.
		const float overtaking = firstTruckDistance + 150f;
		float pickupLimit = TowRules.TrailingLimit(firstTruckDistance, firstTruckDistance - 55f);
		float start = TowRules.LimitTransferDistance(overtaking, pickupLimit, slot);
		var pickup = new TowRules.Pickup((start, goal.Lane, TowRules.CruiseHeight), (165f, 0f, 0f));
		for (int i = 0; i <= 100; i++)
		{
			float progress = i / 100f;
			float tractor = firstTruckDistance + (grid + 65f - firstTruckDistance) * progress;
			// The follower can see the trailer farther back around a bend or at the release clock.
			float rear = tractor - (i % 2 == 0 ? 60f : 48f);
			float limit = TowRules.TrailingLimit(tractor, rear);
			float front = TowRules.RewardFormationFront(pickupLimit, grid, progress);
			var pose = TowRules.TransferPose(pickup, front, slot, 0, progress, progress / 0.025f, limit);
			Require(pose.Distance <= limit && pose.Distance < rear, $"Tow slot {slot} passed the trailer at progress {progress:0.00}.");
			if (i == 100)
			{
				Require(pose.Distance == TowRules.TransferSlot(limit, slot).Distance && pose.Lane == goal.Lane,
					"A release behind a delayed trailer collapsed the grid or landed ahead of the trailer.");
			}
		}
		var reward = TowRules.TransferPose(pickup, grid, slot, 0, 1f, 5f);
		Require(reward.Distance == goal.Distance, "The destroyed truck blocked the Arctic reward tow.");
	}
	Console.WriteLine("Tow clearance passed: overtaking pickups, full flight, delayed release, wrecks and the Arctic reward.");
}

static void CheckReindeerTow()
{
	float wheel = TowRules.FreeWheelSpeed(0f, 60f, 1f, 0f, 0.5f);
	Require(wheel > 0f && wheel < 60f && TowRules.FreeWheelSpeed(wheel, 60f, 1f, 0f, 1f) == 60f &&
		TowRules.FreeWheelSpeed(wheel, -35f, 1f, 0f, 2f) == -35f &&
		TowRules.FreeWheelSpeed(wheel, 60f, 1f, 80f, 0.25f) < TowRules.FreeWheelSpeed(wheel, 0f, 0f, 0f, 0.25f),
		"Free wheels did not accelerate in gear, turn in reverse, coast in neutral or brake.");

	Require(TowRules.Destination(float.PositiveInfinity, 500f, Route) == 550f,
		"A simultaneous wreck left the reindeer waiting for a live driver.");
	Require(TowRules.Destination(Route + 200f, Route, Route) == Route - 32f &&
		TowRules.Destination(float.PositiveInfinity, Route, Route) == Route - 32f,
		"A tow could carry a wreck past the finish stripe.");
	Require(TowRules.Destination(-200f, -220f, Route) == -120f,
		"An early rescue could tow the car behind the staging area.");

	foreach (float speed in new[] { 0f, 40f, 95f, 150f })
	{
		float tail = 1500f;
		float tow = tail - 310f;
		float elapsed = 0f;
		while (tow < TowRules.Destination(tail, 1100f, Route) && elapsed < 10f)
		{
			tail += speed * Tick;
			float goal = TowRules.Destination(tail, 1100f, Route);
			tow = Math.Min(tow + TowRules.Speed(speed) * Tick, goal);
			elapsed += Tick;
		}
		Require(elapsed < 10f && Math.Abs(tail - tow - 25f) < 0.1f &&
			TowRules.ReleaseSpeed(speed) is >= 24f and <= 100f,
			$"The reindeer failed to catch a pack moving at {speed:0} units/s.");
	}
	// The pack's tail is the rearmost car still with the leader: a straggler far back is not the pack.
	Require(TowRules.PackTail(new List<float>()) == -1, "An empty field had a pack tail.");
	Require(TowRules.PackTail(new List<float> { 900f, 1000f, 1100f, 300f }) == 0,
		"A straggler 800 units back was taken for the pack's tail.");
	Require(TowRules.PackTail(new List<float> { 1000f, 1000f }) == 0, "A tie in the pack's tail wasn't broken by index.");
	Require(TowRules.PackTail(new List<float> { 600f }) == 0, "A lone car wasn't its own pack.");

	var boss = new BossBrain(new LoopCourse(), 77);
	FinishLaunch(boss);
	while (!boss.CanDamage)
	{
		boss.Tick(Tick, boss.Distance - 130f, boss.Distance - 130f, 0f);
	}
	Require(boss.Hit(50f), "Couldn't clear the Arctic to start the phase tow.");
	boss.Course.Decide(true);
	float start = boss.ZoneStart(BossBrain.Zone.NorthPole);
	var plan = new PhaseTow
	{
		Destination = BossBrain.Zone.NorthPole, Drivers = new[] { 42UL, 99UL },
		TruckStart = boss.Distance, TruckReady = start + TowRules.TruckReadyGap,
		PackStart = boss.Distance - 150f, Lifts = 8,
		CruiseTime = TowRules.AirCruiseTime(1700f),
	};
	plan.Pickups = new TowRules.FlightPickup?[TowRules.TransferSlots];
	plan.Pickups[0] = new TowRules.FlightPickup(1280f, 1.2f, -370f, 1f, 0f, 74f);
	Require(boss.TransferBoost(plan.TruckStart) == 1f, "The transfer did not start with a boost.");
	while (boss.Distance < plan.TruckReady)
	{
		boss.Tick(Tick, start + 300f, start, 0f, transferReady: false);
		Require(boss.Phase == BossBrain.State.Sprinting, "The boss started fighting while the pack was in tow.");
	}
	plan.Release = boss.Elapsed + TowRules.AirReleaseLead;
	Require(boss.TransferBoost(plan.TruckStart) == 0f, "The truck was still boosting at the release grid.");
	var snapshot = boss.Capture(boss.Elapsed);
	snapshot.Tow = plan;
	Require(BossRoom.Read(BossRoom.Write(snapshot), out BossSnapshot replay) && replay.Tow.Destination == plan.Destination &&
		replay.Tow.Drivers.SequenceEqual(plan.Drivers) && replay.Tow.TruckStart == plan.TruckStart &&
		replay.Tow.TruckReady == plan.TruckReady && replay.Tow.Release == plan.Release &&
		replay.Tow.PackStart == plan.PackStart && replay.Tow.Lifts == plan.Lifts &&
		replay.Tow.CruiseTime == plan.CruiseTime && replay.Tow.Pickups.SequenceEqual(plan.Pickups),
		"The host's grid and shared release did not survive the room message.");
	var grid = new HashSet<(float Distance, float Lane)>();
	for (int slot = 0; slot < TowRules.TransferSlots; slot++)
	{
		var spot = TowRules.TransferSlot(start, slot);
		Require(grid.Add(spot) && Math.Abs(spot.Lane) == 11f, "The tow grid has an occupied spot or a car off the road.");
		float beforeRelease = plan.AirProgress(plan.Release - Tick);
		var moving = TowRules.TransferSlot(TowRules.AirLandingFront(start, beforeRelease), slot);
		var released = TowRules.TransferSlot(TowRules.AirLandingFront(start, 1f), slot);
		float approachSpeed = (released.Distance - moving.Distance) / Tick;
		Require(Math.Abs(released.Distance - spot.Distance) < 0.01f && released.Lane == spot.Lane &&
			Math.Abs(approachSpeed - TowRules.TransferRolloutSpeed) < 0.3f,
			"A car missed its spot or stopped moving before the launch.");
		Require(beforeRelease < 1f &&
			replay.Tow.AirProgress(plan.Release) == 1f &&
			!replay.Tow.Active(plan.Release), "A driver missed the shared release time.");
	}
	foreach (float speed in new[] { -12f, 0f, 55f, 100f, 145f })
	{
		const float progress = 0.035f, startDistance = 1600f, pickupDistance = 100f;
		var pickup = new TowRules.Pickup((pickupDistance, -6f, 0.4f), (speed, -7f, 3f));
		var first = TowRules.TransferPose(pickup, startDistance, 1, 1, progress, 0f);
		var next = TowRules.TransferPose(pickup, startDistance, 1, 1, progress + Tick / 35f, Tick);
		var merging = TowRules.TransferPose(pickup, startDistance, 1, 1, progress + 1f / 35f, 1f);
		Require(first.Distance == pickup.Distance && first.Lane == pickup.Lane && first.Height == pickup.Height,
			"A follower arriving after the tow began snapped away from the pickup pose.");
		Require(Math.Abs((next.Distance - first.Distance) / Tick - speed) < 2f &&
			Math.Abs((next.Lane - first.Lane) / Tick - pickup.SideSpeed) < 1f &&
			merging.Height > 9f && merging.Distance > first.Distance,
			$"A pickup at {speed:0} units/s lost its incoming momentum or waited for the truck before lifting.");
	}
	Require(TowRules.ClearOfRear(10f, -50f, 0f, 1f) &&
		!TowRules.ClearOfRear(0f, 50f, 0f, 1f) && !TowRules.ClearOfRear(44f, 0f, 0f, 1f),
		"World-space landing clearance accepted a spot in front of or alongside the trailer.");
	float cruise = TowRules.AirCruiseTime(1450f);
	Require(cruise > TowRules.AirCruiseTime(60f), "The transfer clock ignored the length of the flight.");
	var shortTow = new PhaseTow { TruckStart = 100f, TruckReady = 101f, Begin = 8f, CruiseTime = cruise };
	Require(shortTow.AirProgress(8.1f) is > 0f and < 0.05f,
		"A truck at the grid cut short the pickup, or the flight waited for a formation.");
	shortTow.ScheduleLanding(100f, 8.1f, true);
	Require(shortTow.Release == 0f, "The landing was scheduled before the truck cleared the grid.");
	var earlyClearance = shortTow;
	earlyClearance.ScheduleLanding(105f, 8.2f, true);
	Require(Math.Abs(earlyClearance.Release - (8f + cruise + TowRules.AirReleaseLead)) < 0.001f &&
		earlyClearance.AirProgress(8.2f) < TowRules.AirLandingStart,
		"Early truck clearance changed the flight pacing or cut short the turn.");
	shortTow.ScheduleLanding(105f, 8f + cruise + Tick, false);
	Require(shortTow.Release == 0f, "The landing was scheduled without room behind the trailer.");
	shortTow.ScheduleLanding(105f, 8f + cruise + Tick, true);
	Require(Math.Abs(shortTow.Release - (8f + cruise + Tick) - 1.1f) < 0.001f,
		"The tow did not release promptly once the flight and truck were both ready.");
	float earlyDescent = (TowRules.AirLandingFront(2700f, TowRules.AirLandingStart + 0.0001f) -
		TowRules.AirApproach(2700f)) / (TowRules.AirReleaseLead * 0.001f);
	Require(earlyDescent < 1f, "Landing introduced a jump in horizontal speed.");

	var arranged = new (float Distance, float Lane, float Speed, float SideSpeed)?[TowRules.TransferSlots];
	for (int slot = 0; slot < arranged.Length; slot++)
	{
		var spot = TowRules.TransferSlot(500f, slot);
		arranged[slot] = (spot.Distance, spot.Lane, 80f, 0f);
	}
	Require(TowRules.FormationLifts(arranged) == 0, "An already formed pack climbed into different flight levels.");
	arranged[0] = (500f, -11f, 80f, 60f);
	Require(TowRules.LiftLevel(TowRules.FormationLifts(arranged), 1) > 0,
		"Cars changing lanes at pickup were treated as an already formed row.");
	foreach (float packSpread in new[] { 18f, 400f })
	{
		var starts = new (float Distance, float Lane, float Speed, float SideSpeed)?[TowRules.TransferSlots];
		for (int slot = 0; slot < starts.Length; slot++)
		{
			starts[slot] = (start - 180f - (5 - slot) * packSpread, -TowRules.TransferSlot(0f, slot).Lane, 80f - slot * 3f, 0f);
		}
		int lifts = TowRules.FormationLifts(starts);
		Require(lifts != 0, "Cars crossing to swap slots were sent through one another.");
		for (int sample = 0; sample <= 1000; sample++)
		{
			float age = sample * Tick;
			float progress = age / 20f;
			float front = TowRules.RewardFormationFront(starts[^1].Value.Distance, start, progress);
			var poses = Enumerable.Range(0, TowRules.TransferSlots).Select(slot =>
			{
				var from = starts[slot].Value;
				var pickup = new TowRules.Pickup((from.Distance, from.Lane, 0.2f), (from.Speed, from.SideSpeed, 0f));
				return TowRules.TransferPose(pickup, front, slot, TowRules.LiftLevel(lifts, slot), progress, age);
			}).ToArray();
			if (age > TowRules.MinimumTime && progress < 0.9f)
			{
				Require(poses.All(p => Math.Abs(p.Height - TowRules.CruiseHeight) < 0.001f),
					"Cars stayed stacked vertically after reaching formation.");
			}
			for (int i = 0; i < poses.Length; i++)
			{
				for (int j = i + 1; j < poses.Length; j++)
				{
					Require(Math.Abs(poses[i].Distance - poses[j].Distance) >= 16f || Math.Abs(poses[i].Lane - poses[j].Lane) >= 8f ||
						Math.Abs(poses[i].Height - poses[j].Height) >= 6f, "Two cars overlapped while swapping formation slots.");
				}
			}
		}
	}
	while (plan.Active(boss.Elapsed + Tick))
	{
		boss.Tick(Tick, start, start, 0f, transferReady: false);
	}
	boss.Tick(Tick, start, start, TowRules.TransferRolloutSpeed);
	Require(boss.CurrentZone == BossBrain.Zone.NorthPole && boss.Phase == BossBrain.State.Chasing,
		"The next phase did not start as the tow released.");
	Console.WriteLine("Reindeer tows passed: momentum at pickup, brief crossing lifts, level cruise, shared release and wreck recovery.");
}
