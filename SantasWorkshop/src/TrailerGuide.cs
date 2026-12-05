using System;

namespace HalfGripSantasWorkshop
{
	/// <summary>Bound the fifth-wheel correction so an impact can still move the trailer.</summary>
	internal static class TrailerGuide
	{
		private const float Spring = 30f, Damping = 10f;
		private const float MaxGuideRate = 1.4f, MaxAcceleration = 9f;

		/// <summary>Use radians and world-space yaw rates so the damper follows a turning guide.</summary>
		internal static float YawAcceleration(float error, float trailerRate, float guideRate)
		{
			float relativeRate = trailerRate - Math.Clamp(guideRate, -MaxGuideRate, MaxGuideRate);
			return Math.Clamp(-Spring * error - Damping * relativeRate, -MaxAcceleration, MaxAcceleration);
		}
	}
}
