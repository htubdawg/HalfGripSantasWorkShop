using System;

namespace HalfGripSantasWorkshop
{
	/// <summary>Owns the chase clock, attack windows and P1 outcome independently of the scene.</summary>
	internal sealed class BossBrain
	{
		internal enum State { Chasing, Sprinting, Cleared, Escaped }
		internal enum Throw { None, Overhand, Underhand }

		internal const float MaxHealth = 100f;
		internal const float TimeLimit = 65f;
		internal const float OverhandRelease = 24f / 24f;
		internal const float UnderhandRelease = 23f / 24f;
		internal const float OverhandDuration = 46f / 24f;
		internal const float UnderhandDuration = 45f / 24f;
		private const float FirstAttack = 3f;
		private const float AttackInterval = 4.8f;
		private const float WantedGap = 130f;
		private const float ChaseAcceleration = 85f;
		internal const float ChaseBraking = 180f;

		internal float Distance { get; private set; } = 62f;
		internal float Speed { get; private set; }
		internal float Health { get; private set; } = MaxHealth;
		internal float Elapsed { get; private set; }
		internal State Phase { get; private set; }
		internal Throw Attack { get; private set; }
		internal float AttackTime { get; private set; }
		internal float Door { get; private set; }
		internal bool TruckGone { get; private set; }
		internal bool CanDamage => Phase == State.Chasing && Door >= 1f;
		private float nextAttack = FirstAttack;
		private float hitSurge;
		private float sprintGoal;
		private bool overhand = true;

		internal static float ReleaseTime(Throw attack) => attack == Throw.Overhand ? OverhandRelease : UnderhandRelease;

		/// <summary>Return the attack released during this tick exactly once.</summary>
		internal Throw Tick(float dt, float medianDistance, float playerDistance, float playerSpeed, float exit)
		{
			Elapsed += dt;
			if (Phase != State.Chasing)
			{
				if (!TruckGone)
				{
					Door = Math.Max(0f, Door - 3f * dt);
					Speed = MoveToward(Speed, 275f, 110f * dt);
					Distance = Math.Min(sprintGoal, Distance + Speed * dt);
					if (Distance >= sprintGoal)
					{
						TruckGone = true;
						Speed = 0f;
						if (Phase == State.Sprinting)
						{
							Phase = State.Cleared;
						}
					}
				}
				return Throw.None;
			}
			if (Elapsed >= TimeLimit || Distance >= exit)
			{
				Escape();
				return Throw.None;
			}

			// Bias toward the pack's middle within reach of the human on this one-player build.
			float anchor = Math.Clamp(medianDistance, playerDistance - 32f, playerDistance + 52f);
			float targetSpeed = Math.Clamp(playerSpeed + (anchor + WantedGap - Distance) * 1.15f + hitSurge, 0f, 230f);
			Speed = MoveToward(Speed, targetSpeed, (targetSpeed < Speed ? ChaseBraking : ChaseAcceleration) * dt);
			Distance += Speed * dt;
			hitSurge = Math.Max(0f, hitSurge - 16f * dt);
			Door = Math.Clamp(Elapsed - 1f, 0f, 1f);

			if (Attack != Throw.None)
			{
				float previous = AttackTime;
				AttackTime += dt;
				Throw released = previous < ReleaseTime(Attack) && AttackTime >= ReleaseTime(Attack) ? Attack : Throw.None;
				if (AttackTime >= (Attack == Throw.Overhand ? OverhandDuration : UnderhandDuration))
				{
					Attack = Throw.None;
				}
				return released;
			}

			float gap = Distance - playerDistance;
			if (Elapsed >= nextAttack && gap >= 58f && gap <= 240f)
			{
				Attack = overhand ? Throw.Overhand : Throw.Underhand;
				overhand = !overhand;
				AttackTime = 0f;
				nextAttack = Elapsed + AttackInterval;
			}
			return Throw.None;
		}

		internal bool Hit(float damage, float exit)
		{
			if (!CanDamage || !(damage > 0f) || float.IsInfinity(damage))
			{
				return false;
			}
			Health = Math.Max(0f, Health - damage);
			hitSurge = Math.Min(24f, hitSurge + damage * 0.6f);
			if (Health == 0f)
			{
				Phase = State.Sprinting;
				Attack = Throw.None;
				// A full lap can wrap past the stripe during a late gate. Make room for a visible sprint.
				sprintGoal = Math.Min(Distance + 530f, Math.Max(Distance + 220f, exit));
			}
			return true;
		}

		internal void Escape()
		{
			if (Phase == State.Chasing)
			{
				Phase = State.Escaped;
				Attack = Throw.None;
				sprintGoal = Distance + 410f;
			}
		}

		private static float MoveToward(float from, float to, float step) => from + Math.Clamp(to - from, -step, step);
	}
}
