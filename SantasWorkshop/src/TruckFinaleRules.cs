using System;

namespace HalfGripSantasWorkshop
{
	/// <summary>The truck phase's common flight, drop and pickup timing.</summary>
	internal static class TruckFinaleRules
	{
		internal const int GiftCount = 9;
		internal const float FlightTime = 7.8f;
		internal const float GiftFallTime = 0.95f;
		internal const float GiftLife = 26f;
		internal const float IceLife = 2.8f, IceHalfWidth = 4.4f;
		internal const float RewardTowFlight = 3.4f;

		internal static float FlightDistance(float start, float age) => start - 112f + age * 138f;

		internal static float FlightHeight(float age)
		{
			float fromDropHeight = Math.Clamp(Math.Max(2f - age, age - 5.8f) / 2f, 0f, 1f);
			return 19f + 32f * fromDropHeight * fromDropHeight;
		}

		internal static (float Distance, float Lane, float Drop, float Land) Gift(float start, int index)
		{
			int wave = index / 3;
			float drop = 1.4f + 1.85f * wave;
			return (FlightDistance(start, drop) + 70f, (index % 3 - 1) * 11f, drop, drop + GiftFallTime);
		}
	}
}
