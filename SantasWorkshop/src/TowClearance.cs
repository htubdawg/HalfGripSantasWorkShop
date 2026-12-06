using System;
using System.Collections.Generic;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Keeps the visible tow team clear of the moving cars it shares the screen with.</summary>
	internal static class TowClearance
	{
		private const float LookAhead = 0.45f;
		private const float Margin = 0.45f;
		private const float SettleSpeed = 14f;
		private const float StretchSpeed = 42f, RetractSpeed = 18f;
		private const float MaxExtraLead = 24f;
		internal const float TeamLead = 20f;

		internal readonly struct Box
		{
			internal readonly Vector3 Center, Right, Up, Forward;

			/// <param name="right">World direction and half extent of the box's right axis.</param>
			/// <param name="up">World direction and half extent of the box's up axis.</param>
			/// <param name="forward">World direction and half extent of the box's forward axis.</param>
			internal Box(Vector3 center, Vector3 right, Vector3 up, Vector3 forward)
			{
				Center = center;
				Right = right;
				Up = up;
				Forward = forward;
			}

			internal float Radius(Vector3 axis) => Mathf.Abs(Vector3.Dot(Right, axis)) + Mathf.Abs(Vector3.Dot(Up, axis)) +
				Mathf.Abs(Vector3.Dot(Forward, axis));
		}

		internal readonly struct Vehicle
		{
			internal readonly Box Body;
			internal readonly Vector3 Forward, Side, Velocity;

			internal Vehicle(Box body, Vector3 forward, Vector3 velocity)
			{
				Body = body;
				forward.y = 0f;
				Forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
				Side = Vector3.Cross(Vector3.up, Forward);
				Velocity = velocity;
			}
		}

		internal static Vector3 BuckOffset(int index) => new Vector3(index == 0 ? -2.65f : 2.65f, 0.15f + index * 0.24f, TeamLead + index * 0.4f);

		/// <summary>Enclose both gallop poses, including antlers, at the rig's 3.3 × 1.06 scale.</summary>
		internal static Box Buck(Vector3 root, Vector3 right, Vector3 up, Vector3 forward) =>
			new Box(root + up * 2.5f, right * 1.3f, up * 4f, forward * 4.2f);

		/// <summary>Move the pair forward when it improves the driver's sightline, then lift only as much as traffic needs.</summary>
		internal static (float Lead, float Lift) Place(ReadOnlySpan<(Box Bounds, Vector3 Velocity)> bucks,
			IReadOnlyList<Vehicle> vehicles, Vector3 forward, Vector3 forwardRate, (float Lead, float Lift) previous,
			float dt, bool attached, bool firstFrame = false)
		{
			float minimum = Mathf.Max(0f, previous.Lead - RetractSpeed * dt);
			float maximum = attached ? Mathf.Min(MaxExtraLead, firstFrame ? MaxExtraLead : previous.Lead + StretchSpeed * dt) : minimum;
			float lead = minimum;
			float lift = LiftAt(bucks, vehicles, forward, forwardRate, lead, previous.Lift, dt);
			if (lift <= 0f || maximum <= minimum)
			{
				return (lead, lift);
			}
			float best = Sightline(lead, lift);
			for (int i = 1; i <= 4; i++)
			{
				float candidate = Mathf.Lerp(minimum, maximum, i * 0.25f);
				float needed = LiftAt(bucks, vehicles, forward, forwardRate, candidate, previous.Lift, dt);
				float score = Sightline(candidate, needed);
				if (score < best)
				{
					(lead, lift, best) = (candidate, needed, score);
				}
			}
			return (lead, lift);
		}

		// Approximate the elevation of the buck's upper body from the cockpit. Prefer short traces when the view is clear.
		private static float Sightline(float lead, float lift) => (5f + lift) / (TeamLead + lead) + lead * 0.012f;

		private static float LiftAt(ReadOnlySpan<(Box Bounds, Vector3 Velocity)> bucks, IReadOnlyList<Vehicle> vehicles,
			Vector3 forward, Vector3 forwardRate, float lead, float previousLift, float dt)
		{
			Span<(Box Bounds, Vector3 Velocity)> shifted = stackalloc (Box, Vector3)[bucks.Length];
			for (int i = 0; i < bucks.Length; i++)
			{
				var (buck, velocity) = bucks[i];
				shifted[i] = (new Box(buck.Center + forward * lead, buck.Right, buck.Up, buck.Forward), velocity + forwardRate * lead);
			}
			return VerticalOffset(shifted, vehicles, previousLift, dt);
		}

		/// <summary>Give both bucks one lift, even when traffic is only in one buck's path.</summary>
		internal static float VerticalOffset(ReadOnlySpan<(Box Bounds, Vector3 Velocity)> bucks, IReadOnlyList<Vehicle> vehicles,
			float previous, float dt)
		{
			float settled = Mathf.Max(0f, previous - SettleSpeed * dt);
			float offset = settled;
			foreach (var (buck, velocity) in bucks)
			{
				for (int i = 0; i < vehicles.Count; i++)
				{
					Vehicle car = vehicles[i];
					Vector3 motion = velocity - car.Velocity;
					if (!ContactWindow(buck, car, motion, LookAhead, out float enter, out float exit))
					{
						continue;
					}
					var (below, above) = ClearanceInterval(buck, car);
					if (Clip(below - settled, above - settled, motion.y, ref enter, ref exit))
					{
						float weight = 1f - enter / LookAhead;
						offset = Mathf.Max(offset, (above - motion.y * enter) * weight * weight * (3f - 2f * weight));
					}
				}
			}
			// Lifting both bucks can bring either one into a higher car. Each pass clears at least one more overlap.
			for (int pass = 0; pass < bucks.Length * vehicles.Count; pass++)
			{
				float before = offset;
				foreach (var (buck, _) in bucks)
				{
					for (int i = 0; i < vehicles.Count; i++)
					{
						Vehicle car = vehicles[i];
						if (ContactWindow(buck, car, Vector3.zero, 0f, out _, out _))
						{
							var (below, above) = ClearanceInterval(buck, car);
							if (below < offset && offset < above)
							{
								offset = above;
							}
						}
					}
				}
				if (offset == before)
				{
					break;
				}
			}
			return offset;
		}

		private static (float Below, float Above) ClearanceInterval(Box buck, Vehicle car)
		{
			float centerGap = car.Body.Center.y - buck.Center.y;
			float reach = car.Body.Radius(Vector3.up) + buck.Radius(Vector3.up) + Margin;
			return (centerGap - reach, centerGap + reach);
		}

		private static bool ContactWindow(Box buck, Vehicle car, Vector3 motion, float horizon, out float enter, out float exit)
		{
			Vector3 offset = buck.Center - car.Body.Center;
			enter = 0f;
			exit = horizon;
			float length = buck.Radius(car.Forward) + car.Body.Radius(car.Forward) + Margin;
			float width = buck.Radius(car.Side) + car.Body.Radius(car.Side) + Margin;
			float along = Vector3.Dot(offset, car.Forward), across = Vector3.Dot(offset, car.Side);
			return Clip(-length - along, length - along, Vector3.Dot(motion, car.Forward), ref enter, ref exit) &&
				Clip(-width - across, width - across, Vector3.Dot(motion, car.Side), ref enter, ref exit);
		}

		private static bool Clip(float low, float high, float speed, ref float enter, ref float exit)
		{
			if (Mathf.Abs(speed) < 0.001f)
			{
				return low <= 0f && high >= 0f;
			}
			float first = low / speed, last = high / speed;
			enter = Mathf.Max(enter, Mathf.Min(first, last));
			exit = Mathf.Min(exit, Mathf.Max(first, last));
			return enter <= exit;
		}
	}
}
