using System;

namespace HalfGripSantasWorkshop
{
	/// <summary>Track the trailer's free-rolling heading and bound its correction so an impact can still move it.</summary>
	internal static class TrailerGuide
	{
		private const float Spring = 34f, Damping = 11f;
		private const float MaxGuideRate = 1.4f, MaxAcceleration = 9f;
		private const float SoftStop = 10f * (float)(Math.PI / 180d), StopSpring = 18f;

		/// <summary>Advance a single-axle trailer by the pin's planar displacement, using the tandem center as the axle.</summary>
		internal static (float X, float Z) FollowPin(float x, float z, float dx, float dz, float wheelbase)
		{
			// A free-rolling axle has no sideways velocity. Its heading changes with the pin's displacement across that heading.
			// Use the midpoint heading for the sideways component so the result stays consistent at sprint speed.
			float halfTurn = (z * dx - x * dz) / (2f * wheelbase);
			float midX = x + z * halfTurn;
			float midZ = z - x * halfTurn;
			float midLength = (float)Math.Sqrt(midX * midX + midZ * midZ);
			float turn = (midZ * dx - midX * dz) / (midLength * wheelbase);
			float nextX = x + midZ / midLength * turn;
			float nextZ = z - midX / midLength * turn;
			float length = (float)Math.Sqrt(nextX * nextX + nextZ * nextZ);
			return (nextX / length, nextZ / length);
		}

		/// <summary>Use radians and world-space yaw rates so the damper follows a turning guide.</summary>
		internal static float YawAcceleration(float error, float trailerRate, float guideRate)
		{
			float relativeRate = trailerRate - Math.Clamp(guideRate, -MaxGuideRate, MaxGuideRate);
			float excess = error - Math.Clamp(error, -SoftStop, SoftStop);
			return Math.Clamp(-Spring * error - StopSpring * excess - Damping * relativeRate, -MaxAcceleration, MaxAcceleration);
		}
	}
}
