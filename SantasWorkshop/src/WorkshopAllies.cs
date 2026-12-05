using System.Collections.Generic;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Gives Stadium's stock drivers a formation behind the truck and a shared rate of fire.</summary>
	internal sealed class WorkshopAllies
	{
		private const float ShotRange = 105f;
		private const float ShotSpacing = 2.4f;
		private const float ShotDamage = 3f;
		private const float FollowingSpace = 22f;
		private const float LaunchPace = 44f;
		private const float FinishCruise = 90f;
		private const int AmmoCapacity = 7;
		private const int LowAmmo = 2;
		private static readonly float[] Lanes = { -2.2f, -BarrelRules.LaneWidth, BarrelRules.LaneWidth };
		private readonly List<Driver> drivers = new List<Driver>(TestRoute.GridSize - 1);
		private readonly RaycastHit[] sight = new RaycastHit[24];
		private readonly ChasePath path;
		private readonly BossBrain brain;
		private readonly BossTruck truck;
		private readonly ChaseBarrel barrel;
		private readonly ChaseEffects effects;
		private float rearDistance, nextShot;
		private int firingSlot;
		private Driver collector;
		private Traffic player;

		private struct Traffic
		{
			internal float Distance, Lane, Speed;
		}

		private sealed class Driver
		{
			internal EnemyController Enemy;
			internal EnemyGun Gun;
			internal Traffic Position;
			internal float HoldUntil;
			internal float GridLane;
			internal int Ammo = AmmoCapacity;
		}

		internal WorkshopAllies(ChasePath path, BossBrain brain, BossTruck truck, ChaseBarrel barrel, ChaseEffects effects)
		{
			this.path = path;
			this.brain = brain;
			this.truck = truck;
			this.barrel = barrel;
			this.effects = effects;
		}

		/// <summary>Measures this machine's own AI drivers (<paramref name="cars"/>: never another player's stand-in) into the pack.</summary>
		internal void Sample(List<EnemyController> cars, CarControllerNew playerCar, float playerDistance, bool playerDriving, List<float> pack)
		{
			player = Measure(playerCar, playerDistance);
			if (!playerDriving)
			{
				player.Distance = float.NegativeInfinity;
			}

			// Keep the original slot when a driver is wrecked. Other cars keep their lane assignments.
			foreach (EnemyController enemy in cars)
			{
				if (enemy == null || !enemy.alive)
				{
					continue;
				}
				int index = DriverIndex(enemy);
				float distance = index >= 0 ? path.Project(enemy.transform.position, drivers[index].Position.Distance) : path.Project(enemy.transform.position);
				Traffic position = Measure(enemy.carController, distance);
				if (index < 0)
				{
					index = drivers.Count;
				drivers.Add(new Driver { Enemy = enemy, Gun = enemy.GetComponent<EnemyGun>(), GridLane = Mathf.Sign(position.Lane) * TestRoute.GridLaneOffset });
				}
				drivers[index].Position = position;
				pack.Add(distance);
			}
		}

		private int DriverIndex(EnemyController enemy)
		{
			for (int i = 0; i < drivers.Count; i++)
			{
				if (drivers[i].Enemy == enemy)
				{
					return i;
				}
			}
			return -1;
		}

		internal bool Holding(EnemyController enemy)
		{
			int index = DriverIndex(enemy);
			return index >= 0 && Time.fixedTime < drivers[index].HoldUntil && enemy.transform.up.y > 0.75f &&
				brain.Phase is not (BossBrain.State.Cleared or BossBrain.State.Escaped);
		}

		private Traffic Measure(CarControllerNew car, float distance)
		{
			var (point, forward) = path.Sample(distance);
			return new Traffic
			{
				Distance = distance,
				Lane = Vector3.Dot(car.transform.position - point, Vector3.Cross(Vector3.up, forward)),
				Speed = car.rb == null ? 0f : Vector3.Dot(car.rb.linearVelocity, forward),
			};
		}

		internal bool Drive(EnemyController enemy)
		{
			int index = DriverIndex(enemy);
			if (index < 0)
			{
				return false;
			}

			Driver teammate = drivers[index];
			Traffic car = teammate.Position;
			float lookAhead = 26f + Mathf.Max(0f, car.Speed) * 0.27f;
			if (brain.Phase is BossBrain.State.Cleared or BossBrain.State.Escaped)
			{
				// Stock driving follows the racing line, which only reads one way on the final exit road. Until then the
				// teammates drive the loops' exits themselves, behind the truck or, once it has gone, at a cruise.
				if (car.Distance >= brain.ZoneStart(BossBrain.Zone.ArcticExit) + 60f)
				{
					return false;
				}
				float cruise = brain.TruckGone ? FinishCruise : Mathf.Max(0f, brain.Speed + (rearDistance - 67f - car.Distance) * 0.9f);
				DriveAt(teammate, Lanes[index % Lanes.Length], lookAhead, cruise);
				return true;
			}
			if (brain.Launching)
			{
				// Start driving with the green light, leaving the center lane open for the truck.
				DriveAt(teammate, teammate.GridLane, lookAhead, LaunchPace);
				return true;
			}
			bool exposed = brain.CanDamage;
			float standOff = (exposed ? 36f : 67f) + 25f * (index / Lanes.Length);
			float lane = Lanes[index % Lanes.Length];
			bool collecting = barrel.AmmoPickup(out float pickup, out float pickupLane, out _) && collector == teammate;
			if (collecting)
			{
				lane = pickupLane;
				standOff = Mathf.Min(standOff, rearDistance - pickup - 5f);
				// Enter the pickup lane before accelerating through the barrel.
				if (Mathf.Abs(car.Lane - lane) > 4f)
				{
					lookAhead = Mathf.Min(lookAhead, Mathf.Max(12f, (pickup - car.Distance) * 0.65f));
				}
			}
			else if (barrel.WarnsLane(car.Distance - 10f, car.Distance + lookAhead + 20f, lane))
			{
				lane = OpenLane(car.Distance - 10f, car.Distance + lookAhead + 20f, lane);
			}
			if (car.Distance > rearDistance - 15f)
			{
				// An overshoot stays alongside the truck in a passing lane while the truck pulls away.
				lane = car.Lane > 0f ? BarrelRules.LaneWidth : -BarrelRules.LaneWidth;
			}

			float target = Mathf.Max(0f, brain.Speed + (rearDistance - standOff - car.Distance) * 0.9f);
			DriveAt(teammate, lane, lookAhead, target);
			return true;
		}

		private void DriveAt(Driver teammate, float lane, float lookAhead, float target)
		{
			Traffic car = teammate.Position;
			EnemyController enemy = teammate.Enemy;
			target = TrafficLimit(target, car, player, lane);
			foreach (Driver driver in drivers)
			{
				if (driver.Enemy != null && driver.Enemy != enemy && driver.Enemy.alive)
				{
					target = TrafficLimit(target, car, driver.Position, lane);
				}
			}
			Vector3 aim = path.Sample(car.Distance + lookAhead, lane).Point - enemy.transform.position;
			float angle = Vector3.SignedAngle(enemy.transform.forward, aim, Vector3.up);
			bool holding = target < 4f && Mathf.Abs(angle) < 35f && Mathf.Abs(car.Lane) < TestRoute.HalfWidth - 3f;
			teammate.HoldUntil = holding ? Time.fixedTime + 2f * Time.fixedDeltaTime : 0f;
			enemy.carController.steeringAngleDeg = Mathf.Clamp(angle, -45f, 45f);
			// The stock throttle coasts between 80% and 90% of its input target.
			enemy.DriveTowardsSpeed(Mathf.Min(target / 0.85f, enemy.GetIdealSpeedHere()));
		}

		private float OpenLane(float start, float end, float preferred)
		{
			float best = preferred;
			float closest = float.PositiveInfinity;
			foreach (float lane in Lanes)
			{
				float change = Mathf.Abs(lane - preferred);
				if (change < closest && !barrel.WarnsLane(start, end, lane))
				{
					best = lane;
					closest = change;
				}
			}
			return best;
		}

		/// <param name="humans">
		/// The other players' cars in a room (distance, lane, speed): they get first chance too. The host's AI taking the barrel
		/// clears it on every machine, so an AI must not beat a human the host can't see reaching for it on their own screen.
		/// </param>
		internal void CollectAmmo(IReadOnlyList<(float Distance, float Lane, float Speed)> humans = null)
		{
			collector = null;
			if (!barrel.AmmoPickup(out float distance, out float lane, out float timeLeft))
			{
				return;
			}

			float earliest = BarrelRules.ApproachTime(player.Distance, player.Lane, player.Speed, distance, lane);
			if (humans != null)
			{
				foreach (var (at, carLane, speed) in humans)
				{
					earliest = Mathf.Min(earliest, BarrelRules.ApproachTime(at, carLane, speed, distance, lane));
				}
			}
			if (earliest > 0.7f)
			{
				earliest = timeLeft - 0.35f;
				foreach (Driver driver in drivers)
				{
					if (driver.Ammo > LowAmmo || driver.Enemy == null || !driver.Enemy.alive || !driver.Enemy.canMove)
					{
						continue;
					}
					Traffic car = driver.Position;
					float arrival = BarrelRules.ApproachTime(car.Distance, car.Lane, car.Speed, distance, lane);
					if (arrival < earliest)
					{
						collector = driver;
						earliest = arrival;
					}
				}
			}
			if (collector != null && barrel.TryAllyPickup(collector.Enemy.carController, collector.Position.Distance))
			{
				collector.Ammo = AmmoCapacity;
				collector = null;
				Mod.Info("A Workshop AI teammate collected an ammo barrel.");
			}
		}

		private static float TrafficLimit(float target, Traffic car, Traffic lead, float lane)
		{
			float gap = lead.Distance - car.Distance;
			if (gap <= 0f || gap > 50f ||
				(Mathf.Abs(car.Lane - lead.Lane) > 7f && Mathf.Abs(lane - lead.Lane) > 7f))
			{
				return target;
			}
			return Mathf.Min(target, Mathf.Max(0f, lead.Speed + (gap - FollowingSpace) * 1.2f));
		}

		internal float Attack()
		{
			rearDistance = path.Project(truck.RearPoint, brain.Distance);
			if (!brain.CanDamage || brain.Elapsed < nextShot)
			{
				return 0f;
			}

			for (int offset = 0; offset < drivers.Count; offset++)
			{
				int index = (firingSlot + offset) % drivers.Count;
				Driver driver = drivers[index];
				EnemyController enemy = driver.Enemy;
				float gap = rearDistance - driver.Position.Distance;
				if (driver.Ammo == 0 || enemy == null || !enemy.alive || !enemy.canMove || gap <= 12f || gap > ShotRange)
				{
					continue;
				}
				EnemyGun gun = driver.Gun;
				Vector3 origin = gun != null && gun.gunMount != null ? gun.gunMount.position :
					enemy.transform.TransformPoint(0f, 2.3f, 4.5f);
				Vector3 direction = (truck.AimPoint - origin).normalized;
				if (Vector3.Dot(enemy.transform.forward, direction) < 0.80f ||
					!truck.Shot(new Ray(origin, direction), ShotRange, brain.Door, out Vector3 hit, out bool exposed) ||
					!exposed || !ClearShot(enemy, origin, direction, Vector3.Distance(origin, hit)))
				{
					continue;
				}
				driver.Ammo--;
				firingSlot = (index + 1) % drivers.Count;
				nextShot = brain.Elapsed + ShotSpacing;
				effects.AllyShot(origin, hit);
				if (gun != null && gun.shootSounds?.Length > 0)
				{
					SoundController.PlayRandomSoundAtPosition(gun.shootSounds, origin, gun.shootSoundVolume, 25f, 500f);
				}
				return ShotDamage;
			}
			return 0f;
		}

		private bool ClearShot(EnemyController shooter, Vector3 origin, Vector3 direction, float distance)
		{
			int count = Physics.RaycastNonAlloc(origin, direction, sight, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < count; i++)
			{
				if (!sight[i].collider.transform.IsChildOf(shooter.transform))
				{
					return false;
				}
			}
			return count < sight.Length;
		}
	}
}
