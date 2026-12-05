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
		internal const float TransferRolloutSpeed = 36f;
		internal const int TransferSlots = 6;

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

		/// <summary>Each team covers its own distance over the same truck progress and final countdown.</summary>
		internal static float TransferProgress(float truckStart, float truckReady, float truck, float release, float clock)
		{
			const float FinalApproach = 0.98f;
			return release > 0f
				? FinalApproach + (1f - FinalApproach) * Math.Clamp(1f - (release - clock) / ReleaseLead, 0f, 1f)
				: FinalApproach * Math.Clamp((truck - truckStart) / Math.Max(1f, truckReady - truckStart), 0f, 1f);
		}
	}
}
