using System;
using System.Collections;
using System.Collections.Generic;
using HalfGripTools;
using HarmonyLib;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>
	/// Returns wrecked drivers to the pack and pulls the whole field to the next start between phases. Each machine moves the
	/// cars it owns. Stand-ins keep their Multiplayer poses and get cosmetic reindeer.
	/// </summary>
	internal sealed class WorkshopRescue : MonoBehaviour
	{
		private const float WreckPause = 1.2f;
		private const float MaximumTowDistance = 310f;
		private const float DepartureTime = 2.2f;
		private const float DepartureSpeed = 52f;
		private static readonly float[] TowLanes = { -BarrelRules.LaneWidth, BarrelRules.LaneWidth, 0f };
		private static WorkshopRescue current;

		private readonly List<Rescue> rescues = new List<Rescue>(TestRoute.GridSize);
		private readonly List<ReindeerTeam.Flight> flights = new List<ReindeerTeam.Flight>();
		private TrackManager manager;
		private ChasePath path;
		private ReindeerTeam reindeer;
		private Func<float> towLimit;
		private Action<CarControllerNew, EnemyController, float> carReleased;
		private readonly List<float> tail = new List<float>(TestRoute.GridSize);
		private readonly List<float> tailSpeeds = new List<float>(TestRoute.GridSize);
		private readonly Dictionary<EnemyController, ReindeerTeam.Flight> remoteTeams = new Dictionary<EnemyController, ReindeerTeam.Flight>();

		private sealed class Rescue
		{
			internal CarControllerNew Car;
			internal EnemyController Ally;
			internal ReindeerTeam.Flight Team;
			internal float Wait, WreckDistance, Distance, Lane, Stride;
			internal bool Transfer;
			internal int Slot;
			internal float TransferAge;
			internal TowRules.Pickup Pickup;
			internal Vector3 TowVelocity;
			internal Quaternion PickupHeading;
			/// <summary>Wreck recovery repairs damage. A healthy car keeps its condition during a phase tow.</summary>
			internal bool Wrecked = true;
			internal bool HadCollisions;
			internal CollisionDetectionMode CollisionMode;
		}

		internal void Setup(TrackManager track, ChasePath route, Shader shader, Func<float> frontLimit, Action<CarControllerNew, EnemyController, float> onCarReleased)
		{
			reindeer = new ReindeerTeam(shader);
			manager = track;
			path = route;
			towLimit = frontLimit;
			carReleased = onCarReleased;
			current = this;
		}

		private bool Running => isActiveAndEnabled && manager != null && manager.raceStarted &&
			!RaceTracker.Ended && !GameManager.raceOver && BossChase.Running;

		internal bool PlayerInTow => IsTowed(manager.playerCarController);
		internal bool InTow(CarControllerNew car) => car != null && IsTowed(car);

		/// <summary>
		/// The reindeer take this machine's wrecked driver in place of the Multiplayer mod's own wreck flow (<see cref="RoomWrecks"/>):
		/// otherwise its respawn snaps the car back to the wreck spot mid-tow.
		/// </summary>
		internal static bool HandlesLocalWreck => current != null && current.Running && current.manager.playerCarController != null &&
			current.manager.playerCarController.rb != null;

		/// <summary>In a room only this machine's driver is towed here: stand-ins are their owners', the host's AI the room's.</summary>
		private static bool InRoom => Net.InRoom;

		private void FixedUpdate()
		{
			if (!Running)
			{
				if (rescues.Count != 0)
				{
					CancelRescues();
				}
				return;
			}

			try
			{
				Step(Time.fixedDeltaTime);
			}
			catch (Exception error)
			{
				Mod.Log.LogWarning("Workshop reindeer rescue stopped: " + error);
				enabled = false;
			}
		}

		private void Step(float dt)
		{
			// Without the room patch the Multiplayer mod respawns the car itself; a fetch brings it back to the pack afterwards.
			if (manager.playerCarlink != null && manager.playerCarlink.hp <= 0f && (!InRoom || RoomWrecks.Patched))
			{
				Watch(manager.playerCarController, null);
			}
			if (!InRoom)
			{
				foreach (EnemyController enemy in manager.Enemies)
				{
					if (enemy != null && !enemy.alive)
					{
						Watch(enemy.carController, enemy);
					}
				}
			}

			for (int i = 0; i < rescues.Count;)
			{
				Rescue rescue = rescues[i];
				if (rescue.Car == null || (rescue.Team == null && rescue.Ally == null && rescue.Wrecked && manager.playerCarlink.hp > 0f))
				{
					rescue.Team?.Destroy();
					rescues.RemoveAt(i);
				}
				else if (!rescue.Transfer && Advance(rescue, dt))
				{
					rescues.RemoveAt(i);
				}
				else
				{
					i++;
				}
			}
		}

		private void Watch(CarControllerNew car, EnemyController ally)
		{
			if (car != null && car.rb != null && FindRescue(car) == null)
			{
				rescues.Add(new Rescue { Car = car, Ally = ally, Wait = WreckPause });
			}
		}

		private Rescue FindRescue(CarControllerNew car)
		{
			foreach (Rescue rescue in rescues)
			{
				if (rescue.Car == car)
				{
					return rescue;
				}
			}
			return null;
		}

		private bool IsTowed(CarControllerNew car) => FindRescue(car)?.Team != null;

		private bool Advance(Rescue rescue, float dt)
		{
			var (rear, rearSpeed) = PackTail(rescue.Car);
			float start = rescue.Team != null ? rescue.WreckDistance : path.Project(rescue.Car.transform.position);
			float frontLimit = towLimit();
			float goal = TowRules.Destination(rear, start, path.Finish, frontLimit);
			if (rescue.Team == null)
			{
				rescue.Wait -= dt;
				if (rescue.Wait > 0f)
				{
					return false;
				}

				Hook(rescue, start, goal);
			}

			rescue.Stride += dt;
			float previousDistance = Mathf.Min(rescue.Distance, frontLimit), previousLane = rescue.Lane;
			float towSpeed = TowRules.Speed(rearSpeed);
			rescue.Distance = Mathf.MoveTowards(previousDistance, Mathf.Max(previousDistance, goal), towSpeed * dt);
			bool atTail = rescue.Distance >= goal - 0.1f;
			if (atTail)
			{
				rescue.Lane = Mathf.MoveTowards(rescue.Lane, OpenLane(rescue, rescue.Distance, rescue.Lane), 18f * dt);
			}
			var road = path.Sample(rescue.Distance, rescue.Lane);
			Vector3 position = road.Point + Vector3.up * 1.9f;
			Quaternion heading = Quaternion.LookRotation(road.Forward, Vector3.up);
			rescue.TowVelocity = (road.Point - path.Sample(previousDistance, previousLane).Point) / dt;
			SetPose(rescue.Car.rb, position, heading);
			rescue.Team.Draw(position + Vector3.up * 1.1f, heading, rescue.Stride, true);

			if (!atTail || rescue.Stride < TowRules.MinimumTime || !LaneClear(rescue, rescue.Distance, rescue.Lane))
			{
				return false;
			}

			Unhook(rescue, position, road.Forward, TowRules.ReleaseSpeed(rearSpeed), rescue.Distance);
			return true;
		}

		/// <summary>Picks the car up where it stands, no further back than the longest tow, and starts the team pulling.</summary>
		private void Hook(Rescue rescue, float start, float goal)
		{
			float lower = Mathf.Min(goal, Mathf.Max(-TestRoute.Staging + 25f, goal - MaximumTowDistance));
			float distance = Mathf.Clamp(start, lower, goal);
			rescue.WreckDistance = start;
			rescue.Distance = distance;
			rescue.Lane = OpenLane(rescue, distance, TowLanes[rescue.Ally == null ? 0 : 1]);
			BeginTow(rescue);
		}

		/// <summary>Pick up a car at its current position and reserve its grid spot for the common release.</summary>
		internal void BeginTransfer(CarControllerNew car, EnemyController ally, float distance, int slot, float frontLimit)
		{
			if (!Running || car == null || car.rb == null)
			{
				return;
			}
			Rescue rescue = FindRescue(car);
			if (rescue == null)
			{
				if (car.rb.isKinematic)
				{
					return;
				}
				bool wrecked = ally != null ? !ally.alive : manager.playerCarlink != null && manager.playerCarlink.hp <= 0f;
				rescue = new Rescue { Car = car, Ally = ally, Wrecked = wrecked };
				rescues.Add(rescue);
			}
			rescue.Transfer = true;
			rescue.Slot = slot;
			rescue.TransferAge = 0f;
			var road = path.Sample(distance);
			Vector3 offset = car.rb.position - road.Point;
			Vector3 right = Vector3.Cross(Vector3.up, road.Forward);
			Vector3 velocity = rescue.Team != null ? rescue.TowVelocity : car.rb.linearVelocity;
			float along = distance + Vector3.Dot(offset, road.Forward);
			bool ahead = along > frontLimit;
			float pickupDistance = ahead ? TowRules.LimitTransferDistance(along, frontLimit, slot) : along;
			// A driver who passed the truck is picked up directly into the assigned row behind it.
			float lane = ahead ? TowRules.TransferSlot(0f, slot).Lane : Vector3.Dot(offset, right);
			float height = ahead ? TowRules.CruiseHeight : offset.y;
			rescue.Pickup = new TowRules.Pickup(
				(pickupDistance, lane, height), (Vector3.Dot(velocity, road.Forward), ahead ? 0f : Vector3.Dot(velocity, right),
					ahead ? 0f : velocity.y));
			rescue.PickupHeading = ahead ? Quaternion.LookRotation(path.Sample(pickupDistance).Forward, Vector3.up) : car.rb.rotation;
			if (rescue.Team == null)
			{
				BeginTow(rescue);
			}
		}

		internal void MoveTransfer(float progress, float dt, float frontLimit, float formationFront, int lifts,
				PhaseTow? flight = null)
		{
			for (int i = rescues.Count - 1; i >= 0; i--)
			{
				Rescue rescue = rescues[i];
				if (!rescue.Transfer || rescue.Car == null)
				{
					continue;
				}
				var (distance, lane, height) = TowRules.TransferPose(rescue.Pickup, formationFront,
					rescue.Slot, TowRules.LiftLevel(lifts, rescue.Slot), progress, rescue.TransferAge, frontLimit);
				var road = path.Sample(distance, lane);
				Vector3 position = road.Point + Vector3.up * height;
				Quaternion heading = Quaternion.Slerp(rescue.PickupHeading, Quaternion.LookRotation(road.Forward, Vector3.up),
					TowRules.PickupBlend(rescue.TransferAge));
				if (flight.HasValue && progress >= TowRules.AirPickupEnd)
				{
					(position, heading) = AirPose(flight.Value.PackStart, path.Course.ZoneStart(flight.Value.Destination),
						rescue.Slot, progress);
					// A delayed plan still picks up the local car at its actual position before merging into the flight.
					float joined = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rescue.TransferAge / TowRules.MinimumTime));
					if (progress < 1f && joined < 1f)
					{
						position = Vector3.Lerp(road.Point + Vector3.up * height, position, joined);
						heading = Quaternion.Slerp(rescue.PickupHeading, heading, joined);
					}
				}
				rescue.Stride += Mathf.Clamp(Vector3.Distance(position, rescue.Car.rb.position) / 72f, dt * 0.6f, dt * 2.5f);
				rescue.TransferAge += dt;
				SetPose(rescue.Car.rb, position, heading);
				rescue.Team.Draw(position + Vector3.up * 1.1f, heading, rescue.Stride, true);
				if (progress >= 1f)
				{
					Unhook(rescue, position, road.Forward, TowRules.TransferRolloutSpeed, distance);
					rescues.RemoveAt(i);
				}
			}
		}

		/// <summary>Carry the two-wide formation over the terrain with road-aligned takeoff and landing.</summary>
		private (Vector3 Position, Quaternion Heading) AirPose(float departure, float grid, int slot, float progress)
		{
			var (across, height) = TowRules.AirFlight(progress);
			float approach = TowRules.AirApproach(grid);
			if (progress >= TowRules.AirLandingStart)
			{
				var spot = TowRules.TransferSlot(TowRules.AirFormationFront(departure, grid, progress), slot);
				var road = path.Sample(spot.Distance, spot.Lane);
				return (road.Point + Vector3.up * height, Quaternion.LookRotation(road.Forward));
			}

			var (from, fromForward) = path.Sample(departure);
			var (to, toForward) = path.Sample(approach);
			float handle = Mathf.Min(120f, Vector3.Distance(from, to) / 3f);
			Vector3 a = Vector3.Lerp(from, from + fromForward * handle, across);
			Vector3 b = Vector3.Lerp(from + fromForward * handle, to - toForward * handle, across);
			Vector3 c = Vector3.Lerp(to - toForward * handle, to, across);
			Vector3 left = Vector3.Lerp(a, b, across), right = Vector3.Lerp(b, c, across);
			Vector3 center = Vector3.Lerp(left, right, across);
			Quaternion takeoff = Quaternion.LookRotation(fromForward), landingHeading = Quaternion.LookRotation(toForward);
			Quaternion heading = Quaternion.Slerp(takeoff, landingHeading, across);
			Vector3 along = to - from;
			if (along.sqrMagnitude > 1f)
			{
				float turn = Mathf.SmoothStep(0f, 1f, Mathf.Min(across, 1f - across) * 5f);
				heading = Quaternion.Slerp(heading, Quaternion.LookRotation(along), turn);
			}
			var offset = TowRules.TransferSlot(0f, slot);
			var startSlot = path.Sample(departure + offset.Distance, offset.Lane);
			var endSlot = path.Sample(approach + offset.Distance, offset.Lane);
			Vector3 row = new Vector3(offset.Lane, 0f, offset.Distance);
			Vector3 adjustment = Vector3.Lerp(startSlot.Point - from - takeoff * row, endSlot.Point - to - landingHeading * row, across);
			Vector3 position = center + heading * row + adjustment + Vector3.up * height;
			Quaternion startHeading = Quaternion.LookRotation(startSlot.Forward), endHeading = Quaternion.LookRotation(endSlot.Forward);
			heading = Quaternion.Slerp(heading, startHeading, 1f - Mathf.Clamp01(across * 5f));
			heading = Quaternion.Slerp(heading, endHeading, 1f - Mathf.Clamp01((1f - across) * 5f));
			return (position, heading);
		}

		internal void ShowRemoteTeams(bool active, bool follower, float frontLimit)
		{
			if (!active)
			{
				foreach (var pair in remoteTeams)
				{
					if (pair.Key != null)
					{
						Transform car = pair.Key.transform;
						flights.Add(pair.Value);
						StartCoroutine(FlyAway(pair.Value, car.position + Vector3.up * 1.1f, car.forward, Time.time));
					}
					else
					{
						pair.Value.Destroy();
					}
				}
				remoteTeams.Clear();
				return;
			}

			foreach (EnemyController enemy in manager.Enemies)
			{
				if (enemy == null || (!follower && !BossChase.IsStandIn(enemy)))
				{
					continue;
				}
				if (!float.IsPositiveInfinity(frontLimit) && path.Project(enemy.transform.position) > frontLimit)
				{
					if (remoteTeams.TryGetValue(enemy, out var staleTeam))
					{
						staleTeam.Destroy();
						remoteTeams.Remove(enemy);
					}
					continue;
				}
				if (!remoteTeams.TryGetValue(enemy, out var team))
				{
					team = reindeer.Launch(transform);
					remoteTeams.Add(enemy, team);
				}
				Transform car = enemy.transform;
				team.Draw(car.position + Vector3.up * 1.1f, car.rotation, Time.time, true);
			}
		}

		private void Unhook(Rescue rescue, Vector3 position, Vector3 forward, float speed, float distance)
		{
			Release(rescue, forward * speed);
			carReleased(rescue.Car, rescue.Ally, distance);
			flights.Add(rescue.Team);
			StartCoroutine(FlyAway(rescue.Team, position + Vector3.up * 1.1f, forward, rescue.Stride));
		}

		/// <summary>
		/// The pack's last car and its speed along the road: the rearmost car still with the leader (<see cref="TowRules.PackTail"/>),
		/// so a straggler far back, wrecked or towed doesn't stand for the pack. Every other car on this machine counts, stand-ins too.
		/// </summary>
		private (float Distance, float Speed) PackTail(CarControllerNew towed)
		{
			tail.Clear();
			tailSpeeds.Clear();
			if (manager.playerCarlink != null && manager.playerCarlink.hp > 0f)
			{
				ReadCar(manager.playerCarController, towed);
			}
			foreach (EnemyController enemy in manager.Enemies)
			{
				if (enemy != null && enemy.alive)
				{
					ReadCar(enemy.carController, towed);
				}
			}
			int last = TowRules.PackTail(tail);
			if (last < 0)
			{
				return (float.PositiveInfinity, 0f);
			}
			return (tail[last], tailSpeeds[last]);
		}

		private void ReadCar(CarControllerNew car, CarControllerNew towed)
		{
			if (car == null || car == towed || IsTowed(car))
			{
				return;
			}
			float distance = path.Project(car.transform.position);
			tail.Add(distance);
			// A stand-in's body is kinematic: its velocity reads zero, so the tow paces it at the slowest tow speed.
			tailSpeeds.Add(car.rb == null ? 0f : Vector3.Dot(car.rb.linearVelocity, path.Sample(distance).Forward));
		}

		private float OpenLane(Rescue rescue, float distance, float preferred)
		{
			if (LaneClear(rescue, distance, preferred))
			{
				return preferred;
			}
			foreach (float lane in TowLanes)
			{
				if (LaneClear(rescue, distance, lane))
				{
					return lane;
				}
			}
			return preferred;
		}

		private bool LaneClear(Rescue rescue, float distance, float lane)
		{
			if (BlocksLane(manager.playerCarController, rescue, distance, lane))
			{
				return false;
			}
			foreach (EnemyController enemy in manager.Enemies)
			{
				if (enemy != null && BlocksLane(enemy.carController, rescue, distance, lane))
				{
					return false;
				}
			}
			return true;
		}

		private bool BlocksLane(CarControllerNew other, Rescue rescue, float distance, float lane)
		{
			if (other == null || other == rescue.Car || IsTowed(other))
			{
				return false;
			}

			Vector3 position = other.transform.position;
			float along = path.Project(position);
			if (Mathf.Abs(along - distance) >= 18f)
			{
				return false;
			}
			var road = path.Sample(along);
			Vector3 offset = position - road.Point;
			float lateral = Vector3.Dot(offset, Vector3.Cross(Vector3.up, road.Forward));
			return Mathf.Abs(offset.y) < 6f && Mathf.Abs(lateral - lane) < 8f;
		}

		private void BeginTow(Rescue rescue)
		{
			Rigidbody body = rescue.Car.rb;
			rescue.HadCollisions = body.detectCollisions;
			rescue.CollisionMode = body.collisionDetectionMode;
			rescue.Team = reindeer.Launch(transform);
			body.linearVelocity = Vector3.zero;
			body.angularVelocity = Vector3.zero;
			body.collisionDetectionMode = CollisionDetectionMode.Discrete;
			body.detectCollisions = false;
			body.isKinematic = true;
			if (rescue.Wrecked && rescue.Ally == null && manager.playerCarlink != null)
			{
				manager.playerCarlink.hp = Mathf.Max(1f, manager.playerCarlink.MaxHp);
			}
			Mod.Info("Workshop reindeer are towing " + rescue.Car.name + ".");
		}

		private static void SetPose(Rigidbody body, Vector3 position, Quaternion heading)
		{
			body.position = position;
			body.rotation = heading;
			body.transform.SetPositionAndRotation(position, heading);
		}

		private void Release(Rescue rescue, Vector3 velocity)
		{
			Rigidbody body = rescue.Car.rb;
			if (body != null)
			{
				body.isKinematic = false;
				body.collisionDetectionMode = rescue.CollisionMode;
				body.detectCollisions = rescue.HadCollisions;
				body.linearVelocity = velocity;
				body.angularVelocity = Vector3.zero;
			}
			if (!rescue.Wrecked)
			{
				return;
			}
			rescue.Car.GetComponent<CarDamageVisuals>()?.ClearDamage();
			if (rescue.Ally == null)
			{
				if (manager.playerCarlink != null)
				{
					manager.playerCarlink.hp = Mathf.Max(1f, manager.playerCarlink.MaxHp);
				}
				return;
			}
			EnemyController ally = rescue.Ally;
			EnemyHealth(ally) = EnemyStartingHealth(ally) > 0f ? EnemyStartingHealth(ally) : rescue.Car.carStats.health;
			ally.alive = true;
			ally.ChangeState(new InsideTrackState(ally));
			if (ally.effectsController != null)
			{
				ally.effectsController.StopFireEmission();
				SetEmission(ally.effectsController.smokeEffect, false);
				SetEmission(ally.effectsController.exhaustEffect, true);
			}
		}

		private static void SetEmission(ParticleSystem particles, bool enabled)
		{
			if (particles != null)
			{
				var emission = particles.emission;
				emission.enabled = enabled;
			}
		}

		private IEnumerator FlyAway(ReindeerTeam.Flight team, Vector3 start, Vector3 forward, float stride)
		{
			for (float time = 0f; time < DepartureTime; time += Time.deltaTime)
			{
				Vector3 rise = Vector3.up * (2f + time * 11f);
				Vector3 velocity = forward * DepartureSpeed + rise;
				team.Draw(start + time * (forward * DepartureSpeed + Vector3.up * (2f + time * 5.5f)),
					Quaternion.LookRotation(velocity), stride + time, false);
				yield return null;
			}
			team.Destroy();
			flights.Remove(team);
		}

		private void CancelRescues()
		{
			StopAllCoroutines();
			foreach (Rescue rescue in rescues)
			{
				if (rescue.Team != null)
				{
					if (rescue.Car != null)
					{
						Release(rescue, Vector3.zero);
					}
					rescue.Team.Destroy();
				}
			}
			rescues.Clear();
			foreach (ReindeerTeam.Flight team in flights)
			{
				team.Destroy();
			}
			flights.Clear();
			foreach (var team in remoteTeams.Values)
			{
				team.Destroy();
			}
			remoteTeams.Clear();
		}

		private void OnDisable()
		{
			if (current == this)
			{
				current = null;
			}
			CancelRescues();
		}

		private void OnDestroy() => reindeer?.Dispose();

		// Inspected against Half Grip 0.419. Retain the stock wreck effects and let the HP recovery stop the player's fire.
		private static readonly AccessTools.FieldRef<EnemyController, float> EnemyHealth =
			AccessTools.FieldRefAccess<EnemyController, float>("health");
		private static readonly AccessTools.FieldRef<EnemyController, float> EnemyStartingHealth =
			AccessTools.FieldRefAccess<EnemyController, float>("startingHealthOverride");

		[HarmonyPatch(typeof(TrackManager), "OnPlayerDestroyed")]
		private static class KeepStageRunning
		{
			private static bool Prefix(TrackManager __instance) =>
				current == null || current.manager != __instance || !current.Running ||
				__instance.playerCarController == null || __instance.playerCarController.rb == null;
		}

		[HarmonyPatch(typeof(EnemyController), "DestroyAfterDelay")]
		private static class KeepAllyCar
		{
			private static void Postfix(EnemyController __instance, ref IEnumerator __result)
			{
				WorkshopRescue rescue = current;
				// In a room the Multiplayer mod destroys and replaces wrecked cars itself (stand-ins, and the host's AI by its rule).
				if (rescue != null && rescue.Running && !InRoom && __instance.trackManager == rescue.manager &&
					__instance.carController != null && __instance.carController.rb != null)
				{
					__result = WaitForTow(rescue, __instance, __result);
				}
			}

			private static IEnumerator WaitForTow(WorkshopRescue rescue, EnemyController ally, IEnumerator stock)
			{
				while (rescue != null && rescue.Running && ally != null && !ally.alive)
				{
					yield return null;
				}
				if (ally != null && !ally.alive)
				{
					yield return stock;
				}
			}
		}

		[HarmonyPatch(typeof(CarControllerNew), "FixedUpdate")]
		private static class SuspendDriving
		{
			private static bool Prefix(CarControllerNew __instance) => current == null || !current.IsTowed(__instance);
		}

		[HarmonyPatch(typeof(CarLink), nameof(CarLink.TakeCrashDamage))]
		private static class ShieldTowedPlayer
		{
			private static bool Prefix(CarLink __instance) =>
				current == null || current.manager.playerCarlink != __instance || !current.PlayerInTow;
		}

	}
}
