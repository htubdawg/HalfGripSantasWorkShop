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

		/// <summary>A driver more than this behind the pack's tail when a phase ends is fetched (about 120 m, five seconds of driving).</summary>
		internal const float CatchUpGap = 400f;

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

		/// <summary>Is a driver at <paramref name="car"/> far enough behind the pack's tail to be fetched, with room before the finish?</summary>
		internal static bool NeedsCatchUp(float car, float tail, float finish) =>
			!float.IsInfinity(tail) && tail - car > CatchUpGap && Destination(tail, car, finish) - car > CatchUpGap * 0.5f;
	}
}
