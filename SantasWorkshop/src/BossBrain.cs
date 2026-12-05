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
		/// <summary>
		/// Owner (2026-12-05): the Yeti escapes after five minutes of fighting. Only combat counts, not the leads between loops, the
		/// Workshop road or extra laps, so the six-car 4.0x health can still be cleared.
		/// </summary>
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
		internal const float LaunchSpeed = 96f;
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
		// Between phases the truck leads the first car out of the loop and on to the next one, without stopping on the road.
		internal const float LeadGap = 230f;
		private const float LeadGain = 1.4f;
		private const float LeadCrawl = 40f;
		private const float ExitDistance = 120f;
		private const int MaxAttackBarrelsWithoutAmmo = 2;

		// The workshop is a breather. Its health floor matches the preceding combat zone.
		private static readonly float[] HealthFloors = { 80f, 55f, 30f, 30f, 0f };
		private static readonly Throw[] NorthPoleAttacks = { Throw.Explosive, Throw.Sap, Throw.Underhand };
		private static readonly Throw[] WinterAttacks = { Throw.Snow, Throw.Ice, Throw.BrakeCheck, Throw.Pit,
			Throw.Explosive, Throw.Sap, Throw.Underhand };
		private readonly LoopCourse course;
		private readonly Rng rng;
		/// <summary>The host's CFG scale, read once when the chase starts.</summary>
		internal float ConfigScale { get; private set; }
		/// <summary>Cars in the field, AI included. Grows as the stock grid spawns after the scene callback.</summary>
		internal int FieldCars { get; private set; } = 1;
		/// <summary>Owner (2026-12-04): each car past the first adds 60% health, so six cars face 4.0x.</summary>
		internal float HealthScale => ConfigScale * FieldScale(FieldCars);
		internal const float HealthPerExtraCar = 0.6f;
		internal static float FieldScale(int cars) => 1f + HealthPerExtraCar * Math.Max(0, cars - 1);

		/// <summary>Where the tractor waits at the start, behind the Arctic ice wall it bursts through at green.</summary>
		internal const float StartDistance = -168f;
		/// <summary>The tractor's front bumper ahead of its pivot (5.66 m), shared with the scene's collision box.</summary>
		internal const float TractorBumper = 5.66f * 3.3f;
		internal float Distance { get; private set; } = StartDistance;
		internal float Speed { get; private set; } = LaunchSpeed;
		// Store health as a percentage so gate positions are identical at every scale.
		internal float Health { get; private set; } = MaxHealth;
		internal float Elapsed { get; private set; }
		/// <summary>Seconds spent fighting (<see cref="State.Chasing"/>), the only time the escape clock counts.</summary>
		internal float CombatTime { get; private set; }
		internal float TimeLeft => Math.Max(0f, TimeLimit - CombatTime);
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
		private bool sprintGoalSet;
		private int rollsWithoutAmmo;
		private int specialIndex;

		internal BossBrain(LoopCourse course, ulong seed, float healthScale = 1f)
		{
			this.course = course;
			rng = new Rng(seed);
			ConfigScale = float.IsNaN(healthScale) || float.IsInfinity(healthScale)
				? 1f : Math.Clamp(healthScale, MinHealthScale, MaxHealthScale);
		}

		internal LoopCourse Course => course;

		/// <summary>
		/// The field's cars, for the truck's combat pace (owner, 2026-12-05: a little worse than the slowest car on this track).
		/// Without any (the offline checks' old runs) the truck keeps the earlier pace: the player's speed less a passing margin.
		/// </summary>
		internal TruckPace Pace { get; set; }

		/// <summary>The distance where a zone's loop is entered, or infinity until the road to it is committed.</summary>
		internal float ZoneStart(Zone zone) => course.ZoneStart(zone);

		/// <summary>After a gate, every remaining fork is an exit, so the truck and the pack leave the loop they are on.</summary>
		private bool WantsExit => Phase is State.Sprinting or State.Regrouping or State.Cleared or State.Escaped;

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
			// The truck decides each fork; after it has gone, the lead car does, so the pack can still drive out to the finish.
			course.Commit(TruckGone ? Math.Max(Distance, leaderDistance) : Distance, WantsExit);
			if (Phase == State.Cleared || Phase == State.Escaped)
			{
				if (TruckGone)
				{
					return Throw.None;
				}
				if (Phase == State.Cleared && !(Distance >= ZoneStart(Zone.ArcticExit) + ExitDistance))
				{
					DriveLead(dt, leaderDistance);
					return Throw.None;
				}
				if (!sprintGoalSet)
				{
					sprintGoalSet = true;
					sprintGoal = Math.Min(Distance + (Phase == State.Cleared ? 530f : 410f), course.End - 60f);
				}
				if (DriveTransfer(dt))
				{
					TruckGone = true;
				}
				return Throw.None;
			}

			if (Phase == State.Chasing)
			{
				CombatTime += dt;
			}
			if (CombatTime >= TimeLimit)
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
				if (Pace != null && Pace.Cars > 0)
				{
					// Through the ice wall and past the grid no faster than the field allows either.
					Speed = MoveToward(Speed, Math.Min(LaunchSpeed, Pace.Limit(course, Distance)), ChaseBraking * dt);
				}
				Distance += Speed * dt;
				return Throw.None;
			}

			// Bias the gap toward the human while the stock drivers fill the rest of the pack.
			float anchor = Math.Clamp(medianDistance, playerDistance - 32f, playerDistance + 52f);
			float gap = Distance - playerDistance;
			// Leave closing speed after the rolling start as well as when the player is already close.
			bool paced = Pace != null && Pace.Cars > 0;
			float limit = paced ? Pace.Limit(course, Distance)
				: Math.Min(CombatSpeedLimit, Math.Max(ClosePace, playerSpeed - PassingHeadroom));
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
			float accel = paced && !FrontIceActive ? Math.Min(ChaseAcceleration, Pace.Accel(Speed)) : ChaseAcceleration;
			Speed = MoveToward(Speed, targetSpeed, (targetSpeed < Speed ? ChaseBraking : accel) * dt);
			Distance += Speed * dt;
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

		// ---- a room: the host sends, the other machines follow (BossRoom) -------------------------------------------

		/// <summary>The host's state as it sends it, its race clock attached.</summary>
		internal BossSnapshot Capture(float clock)
		{
			var decisions = course.Decisions;
			bool[] forks = new bool[decisions.Count];
			for (int i = 0; i < forks.Length; i++)
			{
				forks[i] = decisions[i];
			}
			return new BossSnapshot
			{
				Clock = clock, Distance = Distance, Speed = Speed, Health = Health, CombatTime = CombatTime, Door = Door,
				ConfigScale = ConfigScale, Phase = Phase, Zone = CurrentZone, FieldCars = FieldCars, TruckGone = TruckGone,
				Decisions = forks,
			};
		}

		/// <summary>
		/// A follower takes the host's state, <paramref name="age"/> seconds old by the shared race clock. The road's forks are
		/// replayed first, so the truck's distance means the same road here. Small differences in the truck's place are eased out
		/// over a few ticks; a big one (the first state, a stall) is taken at once.
		/// </summary>
		internal void Follow(BossSnapshot s, float age)
		{
			if (s.Decisions != null)
			{
				for (int i = course.Decisions.Count; i < s.Decisions.Length; i++)
				{
					course.Decide(s.Decisions[i]);
				}
			}
			age = Math.Clamp(age, 0f, 0.5f);
			// The states carry speed only: the truck's acceleration is read from two in a row, so a hard brake or launch on the
			// host is carried through the gap between states instead of showing up as a lag of several units.
			float span = s.Clock - stateClock;
			if (following && span > 0.02f && span < 0.6f && !s.TruckGone)
			{
				followAccel = Math.Clamp((s.Speed - stateSpeed) / span, -MaxFollowAccel, MaxFollowAccel);
			}
			else if (!following || span >= 0.6f || s.TruckGone)
			{
				followAccel = 0f;
			}
			if (span > 0f || !following)
			{
				stateClock = s.Clock;
				stateSpeed = s.Speed;
			}
			float speedNow = Math.Max(0f, s.Speed + followAccel * age);
			float target = s.Distance + (s.TruckGone ? 0f : (s.Speed + speedNow) * 0.5f * age);
			float error = target - Distance;
			if (Math.Abs(error) > 40f || !following)
			{
				Distance = target;
				correction = 0f;
			}
			else
			{
				// Spread over the next steps (FollowTick), so the truck never jumps between states.
				correction = error;
			}
			following = true;
			Speed = speedNow;
			accelAge = age;
			Health = s.Health;
			CombatTime = s.CombatTime + (s.Phase == State.Chasing ? age : 0f);
			Door = s.Door;
			if (s.Phase != State.Chasing)
			{
				Attack = Throw.None;
				CancelFrontIce();
			}
			if (s.Phase != Phase && s.Phase == State.Chasing)
			{
				frontPassUsed = false;
			}
			Phase = s.Phase;
			CurrentZone = s.Zone;
			FieldCars = Math.Max(FieldCars, s.FieldCars);
			ConfigScale = Math.Clamp(s.ConfigScale, MinHealthScale, MaxHealthScale);
			TruckGone = s.TruckGone;
		}

		private bool following;
		private float correction;

		/// <summary>The newest state's clock and speed, for the truck's acceleration between states.</summary>
		private float stateClock = float.NegativeInfinity, stateSpeed;
		private float followAccel;

		/// <summary>No truck brakes or pulls harder than this (units/s²): a bigger reading is a hiccup in the states.</summary>
		private const float MaxFollowAccel = 120f;

		/// <summary>How long a follower carries the last acceleration on without a new state (s): then it holds its speed.</summary>
		private const float FollowAccelHold = 0.3f;
		private float accelAge;

		/// <summary>A follower starts the host's attack, <paramref name="since"/> seconds into it by the shared clock.</summary>
		internal bool BeginAttack(Throw kind, float since)
		{
			if (Phase != State.Chasing || since >= UnderhandDuration)
			{
				return false;
			}
			Attack = kind;
			AttackTime = Math.Max(0f, since);
			return true;
		}

		/// <summary>
		/// A follower's step between the host's states: the truck carries on at the host's speed and the attack plays on the
		/// shared clock. Returns the attack released during this step exactly once, as <see cref="Tick"/> does on the host.
		/// </summary>
		internal Throw FollowTick(float dt)
		{
			Elapsed += dt;
			if (TruckGone)
			{
				return Throw.None;
			}
			float ease = correction * Math.Min(1f, 6f * dt);
			correction -= ease;
			float before = Speed;
			if (accelAge < FollowAccelHold)
			{
				Speed = Math.Max(0f, Speed + followAccel * dt);
			}
			accelAge += dt;
			Distance += (before + Speed) * 0.5f * dt + ease;
			if (Phase != State.Chasing)
			{
				return Throw.None;
			}
			CombatTime += dt;
			// A follower's driver who passes gets the frost and brakes, but no ram (the host's truck rams the host's driver):
			// the frost lifts as the rig goes by (TryFrontPass).
			frontRamSpent = true;
			if (Attack == Throw.None)
			{
				return Throw.None;
			}
			float previous = AttackTime;
			AttackTime += dt;
			Throw released = previous < UnderhandRelease && AttackTime >= UnderhandRelease ? Attack : Throw.None;
			if (AttackTime >= UnderhandDuration)
			{
				Attack = Throw.None;
			}
			return released;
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
			DriveLead(dt, leaderDistance);
			float start = ZoneStart(nextZone);
			if (float.IsInfinity(start) || Distance < start || leaderDistance < start)
			{
				return;
			}

			CurrentZone = nextZone;
			specialIndex = nextZone == Zone.Finale ? 3 : 0;
			if (CurrentZone == Zone.Workshop)
			{
				Phase = State.Workshop;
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
				}
				else
				{
					Phase = State.Sprinting;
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
			}
		}

		/// <summary>Hold a lead over the first car with the doors shut. The truck only slows to a crawl if every car stops.</summary>
		private void DriveLead(float dt, float leaderDistance)
		{
			Door = Math.Max(0f, Door - 3f * dt);
			float targetSpeed = float.IsNegativeInfinity(leaderDistance)
				? LeadCrawl
				: Math.Clamp((leaderDistance + LeadGap - Distance) * LeadGain, 0f, TransferSpeed);
			float change = (Speed > targetSpeed ? TransferBraking : TransferAcceleration) * dt;
			Speed = MoveToward(Speed, targetSpeed, change);
			Distance += Speed * dt;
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
