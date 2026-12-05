using System;
using System.Collections.Generic;

namespace HalfGripSantasWorkshop
{
	/// <summary>Coordinates the tow and leaves the final stripe for the driver to cross.</summary>
	internal static class TowRules
	{
		internal const float MinimumTime = 2.2f;

		/// <summary>Cars within this distance behind the leader are the pack (about 75 m): a straggler further back isn't its tail.</summary>
		internal const float PackSpan = 250f;

		/// <summary>A common countdown gives all machines time to receive the release before it happens.</summary>
		internal const float ReleaseLead = 0.9f;
		internal const float AirReleaseLead = 2.8f;
		internal const float AirPickupEnd = 0.20f, AirLandingStart = 0.90f;
		internal const float AirClearance = 140f;
		private const float MinimumAirTime = 4f;
		private const float AirClimb = 0.18f;
		internal const float TransferRolloutSpeed = 50f;
		internal const int TransferSlots = 6;
		internal const float TruckReadyGap = 105f;
		private const float TractorGap = 85f, RearGap = 30f, RowSpacing = 34f;
		private const float FinalApproach = 0.90f;
		private const float LiftTime = 0.5f, MergeEnd = 1.55f, CarryTime = 1.4f;
		private const float ApproachSpeed = 44f, RewardApproachSpeed = 38f;
		internal const float CruiseHeight = 2.8f;
		private const float ReleaseHeight = 1.2f, LiftSpacing = 7f;

		internal static float Destination(float tail, float wreck, float finish, float frontLimit = float.PositiveInfinity)
		{
			// If every driver is out, tow forward from the wreck instead of waiting for a pack.
			float goal = float.IsPositiveInfinity(tail) ? wreck + 50f : tail - 25f;
			return Math.Min(frontLimit, Math.Clamp(goal, -120f, finish - 32f));
		}

		/// <summary>Keep clearance from the physical trailer and use a cab-relative floor through turns and room corrections.</summary>
		internal static float TrailingLimit(float tractor, float rear) => Math.Min(tractor - TractorGap, rear - RearGap);

		internal static float LimitTransferDistance(float distance, float frontLimit, int slot, float spacing = 1f) =>
			Math.Min(distance, frontLimit - RowSpacing * (slot / 2) * spacing);

		internal static float Speed(float rearSpeed) => Math.Max(55f, rearSpeed + 38f);

		internal static float ReleaseSpeed(float rearSpeed) => Math.Clamp(rearSpeed, 24f, 100f);

		/// <summary>
		/// The index of the pack's last car: the rearmost within <see cref="PackSpan"/> of the furthest along, ties to the lowest
		/// index; -1 with no cars.
		/// </summary>
		internal static int PackTail(IReadOnlyList<float> distances)
		{
			int leader = -1;
			for (int i = 0; i < distances.Count; i++)
			{
				if (leader < 0 || distances[i] > distances[leader])
				{
					leader = i;
				}
			}
			int last = leader;
			for (int i = 0; i < distances.Count; i++)
			{
				if (distances[i] >= distances[leader] - PackSpan && distances[i] < distances[last])
				{
					last = i;
				}
			}
			return last;
		}

		/// <summary>The grid has two lanes and enough room for the reindeer ahead of each row.</summary>
		internal static (float Distance, float Lane) TransferSlot(float start, int slot) =>
			(start - RowSpacing * (slot / 2), slot % 2 == 0 ? -11f : 11f);

		internal static float RewardApproach(float grid) => grid - RewardApproachSpeed * ReleaseLead;

		internal readonly struct Pickup
		{
			internal readonly float Distance, Lane, Height;
			internal readonly float ForwardSpeed, SideSpeed, UpSpeed;

			internal Pickup((float Distance, float Lane, float Height) position, (float Forward, float Side, float Up) velocity)
			{
				(Distance, Lane, Height) = position;
				(ForwardSpeed, SideSpeed, UpSpeed) = velocity;
			}
		}

		/// <summary>Assign different heights only to cars whose paths can overlap while merging.</summary>
		internal static int FormationLifts((float Distance, float Lane, float Speed, float SideSpeed)?[] starts)
		{
			int lifts = 0;
			for (int slot = 0; slot < starts.Length; slot++)
			{
				if (!starts[slot].HasValue)
				{
					continue;
				}
				var a = starts[slot].Value;
				var goal = TransferSlot(0f, slot);
				float coast = CoastTime(CarryTime, CarryTime), drift = CoastTime(LiftTime, LiftTime);
				int used = 0;
				for (int other = 0; other < slot; other++)
				{
					if (!starts[other].HasValue)
					{
						continue;
					}
					var b = starts[other].Value;
					var end = TransferSlot(0f, other);
					float distance = a.Distance - b.Distance;
					float lane = a.Lane - b.Lane;
					float endDistance = goal.Distance - end.Distance;
					float endLane = goal.Lane - end.Lane;
					if (Crossing(distance, lane, endDistance, endLane) ||
						Crossing(distance + (a.Speed - b.Speed) * coast, lane + (a.SideSpeed - b.SideSpeed) * drift,
							endDistance, endLane))
					{
						used |= 1 << LiftLevel(lifts, other);
					}
				}
				int level = 0;
				while ((used & (1 << level)) != 0)
				{
					level++;
				}
				lifts |= level << (3 * slot);
			}
			return lifts;
		}

		internal static int LiftLevel(int lifts, int slot) => (lifts >> (3 * slot)) & 7;

		private static bool Crossing(float distance, float lane, float endDistance, float endLane)
		{
			float enter = 0f, exit = 1f;
			return Clip(distance, endDistance, 22f, ref enter, ref exit) && Clip(lane, endLane, 12f, ref enter, ref exit);
		}

		private static bool Clip(float from, float to, float halfWidth, ref float enter, ref float exit)
		{
			float delta = to - from;
			if (Math.Abs(delta) < 0.001f)
			{
				return Math.Abs(from) <= halfWidth;
			}
			float a = (-halfWidth - from) / delta, b = (halfWidth - from) / delta;
			enter = Math.Max(enter, Math.Min(a, b));
			exit = Math.Min(exit, Math.Max(a, b));
			return enter <= exit;
		}

		/// <summary>The two-wide formation moves as one using the host's progress and release clock.</summary>
		internal static float RewardFormationFront(float packStart, float grid, float progress)
		{
			float approach = RewardApproach(grid);
			return progress <= FinalApproach ? Mix(packStart, approach, progress / FinalApproach)
				: Mix(approach, grid, (progress - FinalApproach) / (1f - FinalApproach));
		}

		/// <summary>Carry momentum at pickup, briefly raise crossing cars, then fly at one common height.</summary>
		internal static (float Distance, float Lane, float Height) TransferPose(
			Pickup pickup, float formationFront, int slot, int liftLevel, float progress, float age,
			float frontLimit = float.PositiveInfinity, float pickupTime = MinimumTime)
		{
			float mergeAge = progress >= 1f ? MinimumTime : age * MinimumTime / pickupTime;
			var goal = TransferSlot(formationFront, slot);
			float lift = progress >= 1f ? 1f : PickupBlend(age);
			float merge = Ease((mergeAge - LiftTime) / (MergeEnd - LiftTime));
			float lower = Ease((mergeAge - MergeEnd) / (MinimumTime - MergeEnd));
			float land = Ease((progress - FinalApproach) / (1f - FinalApproach));
			float drift = CoastTime(age, LiftTime);
			float distance = Mix(pickup.Distance + pickup.ForwardSpeed * CoastTime(age, CarryTime), goal.Distance, merge);
			float lane = Mix(pickup.Lane + pickup.SideSpeed * drift, goal.Lane, merge);
			float commonHeight = Mix(CruiseHeight, ReleaseHeight, land);
			float height = Mix(pickup.Height + pickup.UpSpeed * drift, commonHeight, lift) + LiftSpacing * liftLevel * (lift - lower);
			return (LimitTransferDistance(distance, frontLimit, slot, Math.Max(lift, merge)), lane, height);
		}

		private static float Mix(float from, float to, float t) => from + (to - from) * t;

		private static float Ease(float t)
		{
			t = Math.Clamp(t, 0f, 1f);
			return t * t * (3f - 2f * t);
		}

		internal static float PickupBlend(float age) => Ease(age / LiftTime);

		private static float CoastTime(float age, float duration)
		{
			float time = Math.Min(age, duration);
			return time * (1f - 0.5f * time / duration);
		}

		/// <summary>Schedule the merge using the longest drive from a pickup to its assigned row.</summary>
		internal static float AirPickupTime(float longestPickup) => Math.Max(MinimumTime, longestPickup / 85f);

		/// <summary>Leave time for climbing and crossing even if the truck's road to the next grid is short.</summary>
		internal static float AirCruiseTime(float flightSpan) => Math.Max(MinimumAirTime, 1.8f + flightSpan / 165f);

		/// <summary>Allow time to assemble and climb even when the truck starts close to the next grid.</summary>
		internal static float AirProgress(float truckStart, float truckReady, float truck, float release, float clock, float begin,
			float pickupTime = MinimumTime, float cruiseTime = MinimumAirTime)
		{
			if (release > 0f)
			{
				return Mix(AirLandingStart, 1f, Math.Clamp(1f - (release - clock) / AirReleaseLead, 0f, 1f));
			}
			float age = Math.Max(0f, clock - begin);
			if (age < pickupTime)
			{
				return AirPickupEnd * age / pickupTime;
			}
			float across = Math.Clamp(Math.Min((age - pickupTime) / cruiseTime,
				(truck - truckStart) / Math.Max(1f, truckReady - truckStart)), 0f, 1f);
			return Mix(AirPickupEnd, AirLandingStart, across);
		}

		internal static float AirApproach(float grid) => grid - ApproachSpeed * AirReleaseLead;

		internal static float AirFormationFront(float departure, float grid, float progress)
		{
			if (progress < AirLandingStart)
			{
				return Mix(departure - 60f, departure, Ease(progress / AirPickupEnd));
			}
			// Start the descent at the end-of-flight speed and accelerate to the same speed used at handoff.
			float time = AirReleaseLead * Math.Clamp((progress - AirLandingStart) / (1f - AirLandingStart), 0f, 1f);
			float ramp = 2f * AirReleaseLead * (1f - ApproachSpeed / TransferRolloutSpeed);
			float distance = time < ramp ? 0.5f * TransferRolloutSpeed * time * time / ramp
				: TransferRolloutSpeed * (time - ramp * 0.5f);
			return AirApproach(grid) + distance;
		}

		/// <summary>Climb at the pickup before crossing the map, and descend over the destination road.</summary>
		internal static (float Across, float Height) AirFlight(float progress)
		{
			float flight = (progress - AirPickupEnd) / (AirLandingStart - AirPickupEnd);
			float land = Ease((progress - AirLandingStart) / (1f - AirLandingStart));
			float height = Mix(CruiseHeight, AirClearance, Ease(flight / AirClimb));
			return (Ease((flight - AirClimb) / (1f - AirClimb)), Mix(height, ReleaseHeight, land));
		}

		/// <summary>After the truck is destroyed the Arctic tow uses only the host clock.</summary>
		internal static float RewardProgress(float begin, float release, float clock) => clock < release - ReleaseLead
			? FinalApproach * Math.Clamp((clock - begin) / TruckFinaleRules.RewardTowFlight, 0f, 1f)
			: Mix(FinalApproach, 1f, Math.Clamp(1f - (release - clock) / ReleaseLead, 0f, 1f));
	}
}
