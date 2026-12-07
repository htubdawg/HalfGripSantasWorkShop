using System;

namespace HalfGripSantasWorkshop
{
	/// <summary>The truck phase's common flight, drop and pickup timing.</summary>
	internal static class TruckFinaleRules
	{
		internal const int GiftCount = 9;
		internal const int WaveCount = 3;
		internal const float FlightTime = 2.3f;
		internal const float GiftFallTime = 0.95f;
		internal const float GiftLife = 26f;
		internal const float GiftLead = 70f, SleighSpeed = 138f;
		internal const float IceLife = 2.8f;
		internal const float IceStartHalfWidth = 2.2f;
		internal const float IceMaxHalfWidth = CourseLayout.RoadHalfWidth * 2f / 3f;
		internal static float IceHalfWidth(float age) => age >= 60f ? IceMaxHalfWidth :
			IceStartHalfWidth + (IceMaxHalfWidth - IceStartHalfWidth) * Math.Max(0f, age / 60f);
		internal const float IceGrip = 0.16f;

		internal static float WaveDistance(float start, float lapLength, int wave) => start + lapLength * (wave + 1) / 4f;

		internal static float FlightDistance(float mark, float age) => mark - GiftLead + age * SleighSpeed;

		internal static float FlightHeight(float age)
		{
			float fromDropHeight = Math.Clamp(age / FlightTime, 0f, 1f);
			return 19f + 32f * fromDropHeight * fromDropHeight;
		}

		internal static float GiftLane(int index) => (index % 3 - 1) * 11f;

		internal const float WreckSlideTime = 2.8f;

		/// <summary>Seconds of travel at the starting velocity, integrating a steady deceleration to rest.</summary>
		internal static float WreckTravel(float age)
		{
			float time = Math.Clamp(age, 0f, WreckSlideTime);
			return time * (1f - time / (2f * WreckSlideTime));
		}
	}

	internal readonly struct TruckWreck
	{
		internal readonly float X, Y, Z, Yaw, VelocityX, VelocityZ;

		internal TruckWreck(float x, float y, float z, float yaw, float velocityX, float velocityZ) =>
			(X, Y, Z, Yaw, VelocityX, VelocityZ) = (x, y, z, yaw, velocityX, velocityZ);
	}
}
