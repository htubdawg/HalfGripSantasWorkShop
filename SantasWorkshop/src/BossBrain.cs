using System;
using System.Collections.Generic;

namespace HalfGripSantasWorkshop
{
	/// <summary>Owns the chase clock, shared health and zone gates independently of the scene.</summary>
	internal sealed class BossBrain
	{
		internal enum State { Chasing, Sprinting, Regrouping, Workshop, Cleared, Escaped }
		internal enum Zone { ArcticStart, NorthPole, Village, Workshop, Finale, ArcticExit }
		internal enum Throw { None, AmmoRoll, Underhand }

		internal const float MaxHealth = 100f;
		internal const float TimeLimit = 300f;
		internal const float UnderhandRelease = 23f / 24f;
		internal const float UnderhandDuration = 45f / 24f;
		private const float FirstAttack = 3f;
		private const float AttackInterval = 4.8f;
		private const float WantedGap = 130f;
		private const float CombatSpeedLimit = 105f;
		private const float PassingHeadroom = 20f;
		private const float ClosePace = 55f;
		private const float ChaseAcceleration = 85f;
		private const float ChaseBraking = 180f;
		private const float TransferGap = 270f;
		private const float SprintMinimum = 220f;
		private const int MaxAttackBarrelsWithoutAmmo = 2;

		// The workshop is a breather. Its health floor matches the preceding combat zone.
		private static readonly float[] HealthFloors = { 80f, 55f, 30f, 30f, 0f };
		private static readonly float[] ZoneStarts = { 0f, 45f, 95f, 145f, 190f, 230f };
		private readonly float routeLength;
		private readonly Rng rng;

		internal float Distance { get; private set; } = 62f;
		internal float Speed { get; private set; }
		internal float Health { get; private set; } = MaxHealth;
		internal float Elapsed { get; private set; }
		internal State Phase { get; private set; }
		internal Zone CurrentZone { get; private set; }
		internal Throw Attack { get; private set; }
		internal float AttackTime { get; private set; }
		internal float Door { get; private set; }
		internal bool TruckGone { get; private set; }
		internal bool CanDamage => Phase == State.Chasing && Door >= 1f;
		private float nextAttack = FirstAttack;
		private float doorReadyAt = 1f;
		private float hitSurge;
		private float sprintGoal;
		private int rollsWithoutAmmo;

		internal BossBrain(float routeLength, ulong seed)
		{
			this.routeLength = routeLength;
			rng = new Rng(seed);
		}

		internal bool InAmmoReach(float playerDistance)
		{
			float gap = Distance - playerDistance;
			// Distance is measured from the tractor. The trailer's rear is about 60 units behind it.
			return Phase == State.Chasing && gap >= 51f && gap <= 135f;
		}

		internal float ZoneStart(Zone zone) => routeLength * (ZoneStarts[(int)zone] / 255f);

		internal static bool IsHealthGate(int health) => health > 0 && Array.IndexOf(HealthFloors, (float)health) >= 0;

		/// <summary>The furthest distance crossed by a strict majority, counting wrecked cars as absent.</summary>
		internal static float PackMajority(IReadOnlyList<float> sortedActiveDistances, int registered)
		{
			int required = registered / 2 + 1;
			int index = sortedActiveDistances.Count - required;
			return index >= 0 ? sortedActiveDistances[index] : float.NegativeInfinity;
		}

		/// <summary>Return the attack released during this tick exactly once.</summary>
		internal Throw Tick(float dt, float medianDistance, float majorityDistance, float playerDistance, float playerSpeed)
		{
			Elapsed += dt;
			if (Phase == State.Cleared || Phase == State.Escaped)
			{
				if (!TruckGone && DriveTransfer(dt))
				{
					TruckGone = true;
				}
				return Throw.None;
			}

			float exit = ZoneStart(Zone.ArcticExit);
			if (Elapsed >= TimeLimit || Distance >= exit)
			{
				Escape();
				return Throw.None;
			}

			if (Phase != State.Chasing)
			{
				AdvanceZone(dt, majorityDistance);
				return Throw.None;
			}

			// Bias the gap toward the human while the stock drivers fill the rest of the pack.
			float anchor = Math.Clamp(medianDistance, playerDistance - 32f, playerDistance + 52f);
			float gap = Distance - playerDistance;
			// Ease off within approach range, leaving closing speed for a ram or a pass even after a hit.
			float passingPace = Math.Max(ClosePace, playerSpeed - PassingHeadroom + Math.Max(0f, gap - 150f));
			float limit = Math.Min(CombatSpeedLimit, passingPace);
			float targetSpeed = Math.Clamp(playerSpeed + (anchor + WantedGap - Distance) * 1.15f + hitSurge, 0f, limit);
			Speed = MoveToward(Speed, targetSpeed, (targetSpeed < Speed ? ChaseBraking : ChaseAcceleration) * dt);
			Distance = Math.Min(exit, Distance + Speed * dt);
			if (Distance >= exit)
			{
				Escape();
				return Throw.None;
			}
			hitSurge = Math.Max(0f, hitSurge - 16f * dt);
			Door = Math.Clamp(Elapsed - doorReadyAt, 0f, 1f);

			if (Attack != Throw.None)
			{
				float previous = AttackTime;
				AttackTime += dt;
				Throw released = previous < UnderhandRelease && AttackTime >= UnderhandRelease ? Attack : Throw.None;
				if (AttackTime >= UnderhandDuration)
				{
					Attack = Throw.None;
				}
				return released;
			}

			if (Elapsed >= nextAttack && gap >= 72f && gap <= 240f)
			{
				bool ammoRoll = (rng.Next() & 1UL) == 0UL || rollsWithoutAmmo >= MaxAttackBarrelsWithoutAmmo;
				Attack = ammoRoll ? Throw.AmmoRoll : Throw.Underhand;
				rollsWithoutAmmo = ammoRoll ? 0 : rollsWithoutAmmo + 1;
				AttackTime = 0f;
				nextAttack = Elapsed + AttackInterval;
			}
			return Throw.None;
		}

		private void AdvanceZone(float dt, float majorityDistance)
		{
			Zone nextZone = CurrentZone + 1;
			bool arrived = DriveTransfer(dt);
			if (arrived && Phase == State.Sprinting)
			{
				Phase = State.Regrouping;
			}
			if (!arrived || majorityDistance < ZoneStart(nextZone))
			{
				return;
			}

			CurrentZone = nextZone;
			if (CurrentZone == Zone.Workshop)
			{
				Phase = State.Workshop;
				sprintGoal = TransferGoal(Zone.Finale);
				return;
			}

			Phase = State.Chasing;
			doorReadyAt = Elapsed;
			nextAttack = Elapsed + FirstAttack;
			hitSurge = 0f;
		}

		internal bool Hit(float damage)
		{
			if (!CanDamage || !(damage > 0f) || float.IsInfinity(damage))
			{
				return false;
			}

			float floor = HealthFloors[(int)CurrentZone];
			Health = Math.Max(floor, Health - damage);
			hitSurge = Math.Min(24f, hitSurge + damage * 0.6f);
			if (Health == floor)
			{
				Attack = Throw.None;
				if (CurrentZone == Zone.Finale)
				{
					Phase = State.Cleared;
					CurrentZone = Zone.ArcticExit;
					sprintGoal = Math.Min(Math.Max(Distance + 530f, ZoneStart(Zone.ArcticExit)), routeLength - 60f);
				}
				else
				{
					Phase = State.Sprinting;
					sprintGoal = TransferGoal(CurrentZone + 1);
				}
			}
			return true;
		}

		internal void Escape()
		{
			if (Phase != State.Cleared && Phase != State.Escaped)
			{
				Phase = State.Escaped;
				Attack = Throw.None;
				sprintGoal = Math.Min(Distance + 410f, routeLength - 60f);
			}
		}

		private float TransferGoal(Zone nextZone)
		{
			// Late clears advance the truck from its current position, even if it already drove through the zone marker.
			// Leave room to resume fighting before the village exit.
			float approach = ZoneStart(Zone.ArcticExit) - 105f;
			return Math.Max(Distance, Math.Min(approach, Math.Max(Distance + SprintMinimum, ZoneStart(nextZone) + TransferGap)));
		}

		private bool DriveTransfer(float dt)
		{
			Door = Math.Max(0f, Door - 3f * dt);
			Speed = MoveToward(Speed, 275f, 110f * dt);
			Distance = Math.Min(sprintGoal, Distance + Speed * dt);
			if (Distance < sprintGoal)
			{
				return false;
			}
			Speed = 0f;
			return Door == 0f;
		}

		private static float MoveToward(float from, float to, float step) => from + Math.Clamp(to - from, -step, step);
	}
}
