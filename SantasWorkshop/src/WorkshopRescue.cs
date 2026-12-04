using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Returns wrecked drivers to the tail of the pack without ending the stage or replacing the cars.</summary>
	internal sealed class WorkshopRescue : MonoBehaviour
	{
		private const float WreckPause = 1.2f;
		private const float MaximumTowDistance = 310f;
		private const float DepartureTime = 2.2f;
		private static readonly float[] TowLanes = { -BarrelRules.LaneWidth, BarrelRules.LaneWidth, 0f };
		private static WorkshopRescue current;

		private readonly List<Rescue> rescues = new List<Rescue>(TestRoute.GridSize);
		private readonly List<ReindeerTeam.Flight> flights = new List<ReindeerTeam.Flight>();
		private TrackManager manager;
		private ChasePath path;
		private ReindeerTeam reindeer;

		private sealed class Rescue
		{
			internal CarControllerNew Car;
			internal EnemyController Ally;
			internal ReindeerTeam.Flight Team;
			internal float Wait, WreckDistance, Distance, Lane, Stride;
			internal bool HadCollisions;
			internal CollisionDetectionMode CollisionMode;
		}

		internal void Setup(TrackManager track, ChasePath route, Shader shader)
		{
			reindeer = new ReindeerTeam(shader);
			manager = track;
			path = route;
			current = this;
		}

		private bool Running => isActiveAndEnabled && manager != null && manager.raceStarted &&
			!RaceTracker.Ended && !GameManager.raceOver && BossChase.SupportsLocalFight;

		internal bool PlayerInTow => IsTowed(manager.playerCarController);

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
			if (manager.playerCarlink != null && manager.playerCarlink.hp <= 0f)
			{
				Watch(manager.playerCarController, null);
			}
			foreach (EnemyController enemy in manager.Enemies)
			{
				if (enemy != null && !enemy.alive)
				{
					Watch(enemy.carController, enemy);
				}
			}

			for (int i = 0; i < rescues.Count;)
			{
				Rescue rescue = rescues[i];
				if (rescue.Car == null || (rescue.Team == null && rescue.Ally == null && manager.playerCarlink.hp > 0f))
				{
					rescue.Team?.Destroy();
					rescues.RemoveAt(i);
				}
				else if (Advance(rescue, dt))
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
			float rear = float.PositiveInfinity;
			float rearSpeed = 0f;
			if (manager.playerCarlink != null && manager.playerCarlink.hp > 0f)
			{
				ReadTail(manager.playerCarController, rescue, ref rear, ref rearSpeed);
			}
			foreach (EnemyController enemy in manager.Enemies)
			{
				if (enemy != null && enemy.alive)
				{
					ReadTail(enemy.carController, rescue, ref rear, ref rearSpeed);
				}
			}

			float start = rescue.Team != null ? rescue.WreckDistance : path.Project(rescue.Car.transform.position);
			float goal = TowRules.Destination(rear, start, path.Length);
			if (rescue.Team == null)
			{
				rescue.Wait -= dt;
				if (rescue.Wait > 0f)
				{
					return false;
				}

				float distance = Mathf.Clamp(start, Mathf.Max(-TestRoute.Staging + 25f, goal - MaximumTowDistance), goal);
				rescue.WreckDistance = start;
				rescue.Distance = distance;
				rescue.Lane = OpenLane(rescue, distance, TowLanes[rescue.Ally == null ? 0 : 1]);
				BeginTow(rescue);
			}

			rescue.Stride += dt;
			float towSpeed = TowRules.Speed(rearSpeed);
			rescue.Distance = Mathf.MoveTowards(rescue.Distance, Mathf.Max(rescue.Distance, goal), towSpeed * dt);
			bool atTail = rescue.Distance >= goal - 0.1f;
			if (atTail)
			{
				rescue.Lane = Mathf.MoveTowards(rescue.Lane, OpenLane(rescue, rescue.Distance, rescue.Lane), 18f * dt);
			}
			var road = path.Sample(rescue.Distance, rescue.Lane);
			Vector3 position = road.Point + Vector3.up * 1.9f;
			Quaternion heading = Quaternion.LookRotation(road.Forward, Vector3.up);
			SetPose(rescue.Car.rb, position, heading);
			rescue.Team.Draw(position + Vector3.up * 1.1f, heading, rescue.Stride, true);

			if (!atTail || rescue.Stride < TowRules.MinimumTime || !LaneClear(rescue, rescue.Distance, rescue.Lane))
			{
				return false;
			}

			Release(rescue, road.Forward * TowRules.ReleaseSpeed(rearSpeed));
			flights.Add(rescue.Team);
			StartCoroutine(FlyAway(rescue.Team, position + Vector3.up * 1.1f, road.Forward, rescue.Stride));
			return true;
		}

		private void ReadTail(CarControllerNew car, Rescue rescue, ref float rear, ref float speed)
		{
			if (car == null || car == rescue.Car || IsTowed(car))
			{
				return;
			}
			float distance = path.Project(car.transform.position);
			if (distance < rear)
			{
				rear = distance;
				speed = car.rb == null ? 0f : Vector3.Dot(car.rb.linearVelocity, path.Sample(distance).Forward);
			}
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
			if (rescue.Ally == null && manager.playerCarlink != null)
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
				Vector3 velocity = forward * 45f + rise;
				team.Draw(start + time * (forward * 45f + Vector3.up * (2f + time * 5.5f)),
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
				if (rescue != null && rescue.Running && __instance.trackManager == rescue.manager &&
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

		[HarmonyPatch(typeof(PlayerResetLogic), nameof(PlayerResetLogic.ResetOnTrack))]
		private static class SuspendManualReset
		{
			private static bool Prefix(CarControllerNew ___player) => current == null || !current.IsTowed(___player);
		}
	}
}
