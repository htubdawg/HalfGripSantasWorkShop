using System;

namespace HalfGripSantasWorkshop
{
	/// <summary>Bound the fifth-wheel correction so an impact can still move the trailer.</summary>
	internal static class TrailerGuide
	{
		private const float Spring = 34f, Damping = 11f;
		private const float MaxGuideRate = 1.4f, MaxAcceleration = 9f;
		private const float SoftStop = 10f * (float)(Math.PI / 180d), StopSpring = 18f;

		/// <summary>Use radians and world-space yaw rates so the damper follows a turning guide.</summary>
		internal static float YawAcceleration(float error, float trailerRate, float guideRate)
		{
			float relativeRate = trailerRate - Math.Clamp(guideRate, -MaxGuideRate, MaxGuideRate);
			float excess = error - Math.Clamp(error, -SoftStop, SoftStop);
			return Math.Clamp(-Spring * error - StopSpring * excess - Damping * relativeRate, -MaxAcceleration, MaxAcceleration);
		}
	}
}
