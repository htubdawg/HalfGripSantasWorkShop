using System;

namespace HalfGripSantasWorkshop
{
	/// <summary>Coordinates the tow and leaves the final stripe for the driver to cross.</summary>
	internal static class TowRules
	{
		internal const float MinimumTime = 1.25f;

		internal static float Destination(float tail, float wreck, float finish)
		{
			// If every driver is out, tow forward from the wreck instead of waiting for a pack.
			float goal = float.IsPositiveInfinity(tail) ? wreck + 50f : tail - 25f;
			return Math.Clamp(goal, -120f, finish - 32f);
		}

		internal static float Speed(float rearSpeed) => Math.Max(55f, rearSpeed + 38f);

		internal static float ReleaseSpeed(float rearSpeed) => Math.Clamp(rearSpeed, 24f, 100f);
	}
}
