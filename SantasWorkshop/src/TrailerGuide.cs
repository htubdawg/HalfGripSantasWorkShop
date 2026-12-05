using System;

namespace HalfGripSantasWorkshop
{
	/// <summary>Bound the fifth-wheel correction so an impact can still move the trailer.</summary>
	internal static class TrailerGuide
	{
		private const float Spring = 34f, Damping = 11f;
		private const float MaxGuideRate = 1.4f, MaxAcceleration = 9f;
		private const float RoadSwing = 18f * (float)(Math.PI / 180d);

		internal static float LimitError(float error) => Math.Clamp(error, -RoadSwing, RoadSwing);

		internal static float LimitRate(float error, float limited, float trailerRate, float guideRate)
		{
			float target = Math.Clamp(guideRate, -MaxGuideRate, MaxGuideRate);
			return (error - limited) * (trailerRate - target) > 0f ? target : trailerRate;
		}

		/// <summary>Use radians and world-space yaw rates so the damper follows a turning guide.</summary>
		internal static float YawAcceleration(float error, float trailerRate, float guideRate)
		{
			float relativeRate = trailerRate - Math.Clamp(guideRate, -MaxGuideRate, MaxGuideRate);
			return Math.Clamp(-Spring * error - Damping * relativeRate, -MaxAcceleration, MaxAcceleration);
		}
	}
}
