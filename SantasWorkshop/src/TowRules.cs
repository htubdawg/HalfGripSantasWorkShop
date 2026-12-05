using System;
using System.Collections.Generic;

namespace HalfGripSantasWorkshop
{
	/// <summary>Coordinates the tow and leaves the final stripe for the driver to cross.</summary>
	internal static class TowRules
	{
		internal const float MinimumTime = 1.25f;

		/// <summary>Cars within this distance behind the leader are the pack (about 75 m): a straggler further back isn't its tail.</summary>
		internal const float PackSpan = 250f;

		/// <summary>A common countdown gives all machines time to receive the release before it happens.</summary>
		internal const float ReleaseLead = 0.9f;
		internal const float TransferRolloutSpeed = 50f;
		internal const int TransferSlots = 6;
		internal const float TruckReadyGap = 105f;
		private const float TractorGap = 85f, RearGap = 30f, RowSpacing = 34f;
		private const float Joined = 0.76f, FinalApproach = 0.90f;
		private const float LiftTime = 0.7f, CarryTime = 1f;
		private const float ApproachSpeed = 44f;
		private const float JoinBehind = 72f;
		private const float ReleaseHeight = 1.2f;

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

		internal static float FlightAltitude(int slot) => 10f + 7f * slot;

		internal readonly struct Pickup
		{
			internal readonly float Distance, Lane, Height;
			internal readonly float ForwardSpeed, SideSpeed, UpSpeed;
			internal readonly float Progress, ProgressRate;

			internal Pickup((float Distance, float Lane, float Height) position, (float Forward, float Side, float Up) velocity,
				float progress, float progressRate)
			{
				(Distance, Lane, Height) = position;
				(ForwardSpeed, SideSpeed, UpSpeed) = velocity;
				Progress = progress;
				ProgressRate = progressRate;
			}
		}

		/// <summary>Carry the car's motion into the lift, then converge on the two-wide grid at separate heights.</summary>
		internal static (float Distance, float Lane, float Height) TransferPose(
			Pickup pickup, float goal, float goalLane, int slot, float progress, float age,
			float frontLimit = float.PositiveInfinity)
		{
			float altitude = FlightAltitude(slot);
			float join = goal - JoinBehind;
			if (progress <= Joined)
			{
				float span = Math.Max(0.01f, Joined - pickup.Progress);
				float fly = Math.Clamp((progress - pickup.Progress) / span, 0f, 1f);
				float lift = PickupBlend(age);
				float coast = CoastTime(age, CarryTime) * (1f - Blend(0f, 1f, fly));
				// Start at the car's measured speed and taper the difference from the shared path's speed.
				float cruise = (join - pickup.Distance) * pickup.ProgressRate / span;
				float distance = pickup.Distance + (join - pickup.Distance) * fly + (pickup.ForwardSpeed - cruise) * coast;
				float drift = CoastTime(age, LiftTime);
				float lane = Blend(pickup.Lane + pickup.SideSpeed * drift, goalLane, fly * lift);
				float height = pickup.Height + (altitude - pickup.Height) * lift + pickup.UpSpeed * drift * (1f - lift);
				return (LimitTransferDistance(distance, frontLimit, slot, Math.Max(lift, fly)), lane, height);
			}

			float approach = goal - ApproachSpeed * ReleaseLead;
			if (progress <= FinalApproach)
			{
				float settle = (progress - Joined) / (FinalApproach - Joined);
				float distance = join + (approach - join) * settle;
				return (LimitTransferDistance(distance, frontLimit, slot), goalLane, Blend(altitude, 2.4f, settle));
			}

			float land = (progress - FinalApproach) / (1f - FinalApproach);
			float rollout = approach + (goal - approach) * land;
			return (LimitTransferDistance(rollout, frontLimit, slot), goalLane, Blend(2.4f, ReleaseHeight, land));
		}

		private static float Blend(float from, float to, float t) => from + (to - from) * t * t * (3f - 2f * t);

		internal static float PickupBlend(float age) => Blend(0f, 1f, Math.Clamp(age / LiftTime, 0f, 1f));

		private static float CoastTime(float age, float duration)
		{
			float time = Math.Min(age, duration);
			return time * (1f - 0.5f * time / duration);
		}

		/// <summary>Use the starting rate of the shared path to blend into it without a speed jump at pickup.</summary>
		internal static float TransferProgressRate(float truckStart, float truckReady, float speed, bool reward) =>
			FinalApproach * (reward ? 1f / TruckFinaleRules.RewardTowFlight
				: Math.Min(speed / Math.Max(1f, truckReady - truckStart), 1f / MinimumTime));

		/// <summary>Each team covers its own distance over the same truck progress and final countdown.</summary>
		internal static float TransferProgress(float truckStart, float truckReady, float truck, float release, float clock, float begin)
		{
			return release > 0f
				? FinalApproach + (1f - FinalApproach) * Math.Clamp(1f - (release - clock) / ReleaseLead, 0f, 1f)
				: FinalApproach * Math.Clamp(Math.Min((clock - begin) / MinimumTime,
					(truck - truckStart) / Math.Max(1f, truckReady - truckStart)), 0f, 1f);
		}

		/// <summary>After the truck is destroyed the Arctic tow uses only the host clock.</summary>
		internal static float RewardProgress(float begin, float release, float clock) => clock < release - ReleaseLead
			? FinalApproach * Math.Clamp((clock - begin) / TruckFinaleRules.RewardTowFlight, 0f, 1f)
			: TransferProgress(0f, 1f, 1f, release, clock, begin);
	}
}
