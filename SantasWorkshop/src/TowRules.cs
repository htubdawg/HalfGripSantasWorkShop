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
		private const float Lifted = 0.10f, Joined = 0.76f, FinalApproach = 0.90f;
		private const float ApproachSpeed = 44f;
		private const float JoinBehind = 72f;
		private const float ReleaseHeight = 1.2f;

		internal static float Destination(float tail, float wreck, float finish)
		{
			// If every driver is out, tow forward from the wreck instead of waiting for a pack.
			float goal = float.IsPositiveInfinity(tail) ? wreck + 50f : tail - 25f;
			return Math.Clamp(goal, -120f, finish - 32f);
		}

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
			(start - 34f * (slot / 2), slot % 2 == 0 ? -11f : 11f);

		/// <summary>Lift in place, fly in one layer per slot, then descend only after the pack has its grid spacing.</summary>
		internal static (float Distance, float Lane, float Height) TransferPose(
			float from, float fromLane, float fromHeight, float goal, float goalLane, int slot, float progress)
		{
			float altitude = 10f + 7f * slot;
			if (progress <= Lifted)
			{
				return (from, fromLane, Blend(fromHeight, altitude, progress / Lifted));
			}

			float join = goal - JoinBehind;
			if (progress <= Joined)
			{
				float fly = (progress - Lifted) / (Joined - Lifted);
				return (Blend(from, join, fly), Blend(fromLane, goalLane, fly), altitude);
			}

			float approach = goal - ApproachSpeed * ReleaseLead;
			if (progress <= FinalApproach)
			{
				float settle = (progress - Joined) / (FinalApproach - Joined);
				return (Blend(join, approach, settle), goalLane, Blend(altitude, 2.4f, settle));
			}

			float land = (progress - FinalApproach) / (1f - FinalApproach);
			return (approach + (goal - approach) * land, goalLane, Blend(2.4f, ReleaseHeight, land));
		}

		private static float Blend(float from, float to, float t) => from + (to - from) * t * t * (3f - 2f * t);

		/// <summary>Each team covers its own distance over the same truck progress and final countdown.</summary>
		internal static float TransferProgress(float truckStart, float truckReady, float truck, float release, float clock)
		{
			return release > 0f
				? FinalApproach + (1f - FinalApproach) * Math.Clamp(1f - (release - clock) / ReleaseLead, 0f, 1f)
				: FinalApproach * Math.Clamp((truck - truckStart) / Math.Max(1f, truckReady - truckStart), 0f, 1f);
		}

		/// <summary>After the truck is destroyed the Arctic tow uses only the host clock.</summary>
		internal static float RewardProgress(float begin, float release, float clock) => clock < release - ReleaseLead
			? FinalApproach * Math.Clamp((clock - begin) / TruckFinaleRules.RewardTowFlight, 0f, 1f)
			: TransferProgress(0f, 1f, 1f, release, clock);
	}
}
