using System;
using System.Collections.Generic;

namespace HalfGripSantasWorkshop
{
	/// <summary>Owns the chase clock, shared health and zone gates independently of the scene.</summary>
	internal sealed class BossBrain
	{
		internal enum State { Chasing, Sprinting, Regrouping, Workshop, Cleared, Escaped }
		internal enum Zone { ArcticStart, NorthPole, Village, Workshop, Finale, ArcticExit }
		internal enum Throw { None, AmmoRoll, Underhand, Explosive, Sap, Snow, Ice, BrakeCheck, Pit }

		internal const float MaxHealth = 100f;
		internal const float MinHealthScale = 0.25f;
		internal const float MaxHealthScale = 4f;
		internal const float TimeLimit = 300f;
		internal const float UnderhandRelease = 23f / 24f;
		internal const float UnderhandDuration = 45f / 24f;
		private const float FirstAttack = 3f;
		private const float AttackInterval = 4.8f;
		private const float FinaleAttackInterval = 4.15f;
		private const float WantedGap = 130f;
		private const float CombatSpeedLimit = 105f;
		private const float PassingHeadroom = 20f;
		private const float ClosePace = 55f;
		private const float LaunchSpeed = 96f;
		private const float LaunchEnd = 103f;
		private const float TrailerClearance = 60f; // Distance behind the tractor for the trailer and car to clear.
		private const float FrontRamWindup = 0.25f;
		private const float FrontRamSpeed = 65f;
		private const float FrontPassSpeed = 55f;
		private const float ChaseAcceleration = 85f;
		private const float ChaseBraking = 180f;
		internal const float TransferSpeed = 165f;
		private const float TransferAcceleration = 72f;
		private const float TransferBraking = 96f;
		private const float TransferGap = 220f;
		private const float SprintMinimum = 220f;
		private const int MaxAttackBarrelsWithoutAmmo = 2;

		// The workshop is a breather. Its health floor matches the preceding combat zone.
		private static readonly float[] HealthFloors = { 80f, 55f, 30f, 30f, 0f };
		private static readonly float[] ZoneStarts = { 0f, 45f, 95f, 145f, 190f, 230f };
		private static readonly Throw[] NorthPoleAttacks = { Throw.Explosive, Throw.Sap, Throw.Underhand };
		private static readonly Throw[] WinterAttacks = { Throw.Snow, Throw.Ice, Throw.BrakeCheck, Throw.Pit,
			Throw.Explosive, Throw.Sap, Throw.Underhand };
		private readonly float routeLength;
		private readonly Rng rng;
		/// <summary>The host's CFG scale, read once when the chase starts.</summary>
		internal float ConfigScale { get; }
		/// <summary>Cars in the field, AI included. Grows as the stock grid spawns after the scene callback.</summary>
		internal int FieldCars { get; private set; } = 1;
		/// <summary>Owner (2026-12-04): each car past the first adds 60% health, so six cars face 4.0x.</summary>
		internal float HealthScale => ConfigScale * FieldScale(FieldCars);
		internal const float HealthPerExtraCar = 0.6f;
		internal static float FieldScale(int cars) => 1f + HealthPerExtraCar * Math.Max(0, cars - 1);

		internal float Distance { get; private set; } = -168f;
		internal float Speed { get; private set; } = LaunchSpeed;
		// Store health as a percentage so gate positions are identical at every scale.
		internal float Health { get; private set; } = MaxHealth;
		internal float Elapsed { get; private set; }
		internal State Phase { get; private set; }
		internal Zone CurrentZone { get; private set; }
		internal Throw Attack { get; private set; }
		internal float AttackTime { get; private set; }
		internal float Door { get; private set; }
		internal bool TruckGone { get; private set; }
		internal bool Launching => Phase == State.Chasing && Distance < LaunchEnd;
		internal bool FrontIceActive => Phase == State.Chasing && frontIceAt >= 0f;
		internal bool FrontRamActive => FrontIceActive && !frontRamSpent;
		internal bool FrontRamLunging => FrontRamActive && frontRamLunging;
		internal bool FrontImpactSliding => Elapsed < frontImpactUntil;
		internal bool CanDamage => Phase == State.Chasing && Door >= 1f && !FrontIceActive && !IsTruckAttack(Attack);
		internal static bool IsTruckAttack(Throw kind) => kind is Throw.BrakeCheck or Throw.Pit;
		internal static bool IsBarrel(Throw kind) => kind is Throw.AmmoRoll or Throw.Underhand or Throw.Explosive or Throw.Sap;
		private float nextAttack = FirstAttack;
		private float doorReadyAt = 1f;
		private float hitSurge;
		private float debrisSlowUntil;
		private float frontIceAt = -1f;
		private float frontImpactUntil;
		private bool frontRamLunging, frontRamSpent;
		private bool frontPassUsed;
		private float sprintGoal;
		private int rollsWithoutAmmo;
		private int specialIndex;

		internal BossBrain(float routeLength, ulong seed, float healthScale = 1f)
		{
			this.routeLength = routeLength;
			rng = new Rng(seed);
			ConfigScale = float.IsNaN(healthScale) || float.IsInfinity(healthScale)
				? 1f : Math.Clamp(healthScale, MinHealthScale, MaxHealthScale);
		}

		internal float ZoneStart(Zone zone) => ZoneStart(zone, routeLength);

		internal static float ZoneStart(Zone zone, float length) => length * (ZoneStarts[(int)zone] / 255f);

		internal static bool IsHealthGate(int health) => health > 0 && Array.IndexOf(HealthFloors, (float)health) >= 0;

		/// <summary>Health is kept as a percentage, so raising the field size only changes later damage.</summary>
		internal void SetFieldCars(int cars)
		{
			FieldCars = Math.Max(FieldCars, cars);
		}

		/// <summary>Owner (2026-12-04): combat resumes when the first car arrives. Wrecked cars are absent.</summary>
		internal static float PackLeader(IReadOnlyList<float> sortedActiveDistances)
		{
			return sortedActiveDistances.Count > 0 ? sortedActiveDistances[sortedActiveDistances.Count - 1] : float.NegativeInfinity;
		}

		/// <summary>Commit to one lunge until the player has fallen behind the entire rig again.</summary>
		internal bool TryFrontPass(float lead, bool targetable)
		{
			if (lead <= -TrailerClearance)
			{
				frontPassUsed = false;
				CancelFrontIce();
			}
			if (!targetable || Phase != State.Chasing || Launching || frontPassUsed || lead < 34f || lead > 70f)
			{
				return false;
			}
			frontPassUsed = true;
			frontIceAt = Elapsed;
			frontRamSpent = frontRamLunging = false;
			return true;
		}

		internal void EndFrontRam(bool hit = false)
		{
			frontRamSpent = true;
			if (hit)
			{
				frontImpactUntil = Elapsed + 0.3f;
			}
		}

		internal void CancelFrontIce()
		{
			frontIceAt = -1f;
			frontImpactUntil = 0f;
		}

		/// <summary>Return the attack released during this tick exactly once.</summary>
		internal Throw Tick(float dt, float medianDistance, float leaderDistance, float playerDistance, float playerSpeed)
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
				AdvanceZone(dt, leaderDistance);
				return Throw.None;
			}
			if (Launching)
			{
				Distance += Speed * dt;
				return Throw.None;
			}

			// Bias the gap toward the human while the stock drivers fill the rest of the pack.
			float anchor = Math.Clamp(medianDistance, playerDistance - 32f, playerDistance + 52f);
			float gap = Distance - playerDistance;
			// Leave closing speed after the rolling start as well as when the player is already close.
			float passingPace = Math.Max(ClosePace, playerSpeed - PassingHeadroom);
			float limit = Math.Min(CombatSpeedLimit, passingPace);
			float targetSpeed = Math.Clamp(playerSpeed + (anchor + WantedGap - Distance) * 1.15f + hitSurge, 0f, limit);
			if (FrontIceActive)
			{
				if (FrontRamActive && gap >= -17f)
				{
					EndFrontRam();
				}
				if (FrontRamActive && Elapsed >= frontIceAt + FrontRamWindup && Math.Abs(playerSpeed) <= 1f)
				{
					frontRamLunging = true;
				}
				targetSpeed = FrontRamActive
					? (FrontRamLunging ? FrontRamSpeed : Math.Clamp(playerSpeed, 0f, FrontRamSpeed))
					: FrontPassSpeed;
			}
			else if (Attack == Throw.BrakeCheck && AttackTime >= UnderhandRelease - dt)
			{
				targetSpeed = Math.Min(targetSpeed, 26f);
			}
			if (Elapsed < debrisSlowUntil)
			{
				targetSpeed = Math.Min(targetSpeed, 35f);
			}
			Speed = MoveToward(Speed, targetSpeed, (targetSpeed < Speed ? ChaseBraking : ChaseAcceleration) * dt);
			Distance = Math.Min(exit, Distance + Speed * dt);
			if (Distance >= exit)
			{
				Escape();
				return Throw.None;
			}
			hitSurge = Math.Max(0f, hitSurge - 16f * dt);
			float goalDoor = FrontIceActive || IsTruckAttack(Attack) ? 0f : Math.Clamp(Elapsed - doorReadyAt, 0f, 1f);
			Door = MoveToward(Door, goalDoor, 3f * dt);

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

			if (!FrontIceActive && Elapsed >= nextAttack && gap >= 72f && gap <= 240f)
			{
				bool ammoRoll = (rng.Next() & 1UL) == 0UL || rollsWithoutAmmo >= MaxAttackBarrelsWithoutAmmo;
				Attack = ammoRoll ? Throw.AmmoRoll : NextSpecial();
				rollsWithoutAmmo = ammoRoll ? 0 : rollsWithoutAmmo + 1;
				AttackTime = 0f;
				nextAttack = Elapsed + (CurrentZone == Zone.Finale ? FinaleAttackInterval : AttackInterval);
			}
			return Throw.None;
		}

		private Throw NextSpecial()
		{
			if (CurrentZone == Zone.ArcticStart)
			{
				return Throw.Underhand;
			}

			Throw[] attacks = CurrentZone == Zone.NorthPole ? NorthPoleAttacks : WinterAttacks;
			return attacks[specialIndex++ % attacks.Length];
		}

		private void AdvanceZone(float dt, float leaderDistance)
		{
			Zone nextZone = CurrentZone + 1;
			bool arrived = DriveTransfer(dt);
			if (arrived && Phase == State.Sprinting)
			{
				Phase = State.Regrouping;
			}
			if (!arrived || leaderDistance < ZoneStart(nextZone))
			{
				return;
			}

			CurrentZone = nextZone;
			specialIndex = nextZone == Zone.Finale ? 3 : 0;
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
			Health = Math.Max(floor, Health - damage / HealthScale);
			hitSurge = Math.Min(24f, hitSurge + damage * 0.6f);
			if (Health == floor)
			{
				Attack = Throw.None;
				CancelFrontIce();
				debrisSlowUntil = 0f;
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

		internal bool StunFromDebris()
		{
			if (Phase != State.Chasing)
			{
				return false;
			}
			debrisSlowUntil = Elapsed + 1.1f;
			return true;
		}

		internal void Escape()
		{
			if (Phase != State.Cleared && Phase != State.Escaped)
			{
				Phase = State.Escaped;
				Attack = Throw.None;
				CancelFrontIce();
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
			float remaining = Math.Max(0f, sprintGoal - Distance);
			float targetSpeed = Math.Min(TransferSpeed, (float)Math.Sqrt(2f * TransferBraking * remaining));
			float change = (Speed > targetSpeed ? TransferBraking : TransferAcceleration) * dt;
			Speed = MoveToward(Speed, targetSpeed, change);
			// Snap only the final fraction of a physics step so a slow approach cannot stall short of the mark.
			Distance = remaining <= Math.Max(Speed * dt, 0.05f) ? sprintGoal : Distance + Speed * dt;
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
