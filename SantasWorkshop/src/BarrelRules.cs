using System;

namespace HalfGripSantasWorkshop
{
	/// <summary>Pickup limits shared by the chase and its offline simulation.</summary>
	internal static class BarrelRules
	{
		internal const float LaneWidth = 11f;
		internal const float BlastRadius = LaneWidth * 1.5f * 0.5f;

		internal static bool CanClaimAmmo(float carDistance, float rolloutDistance)
		{
			float offset = carDistance - rolloutDistance;
			return offset >= -85f && offset <= 20f;
		}

		internal static int AmmoThatFits(int magazines, int entitiesPerMagazine, int room)
		{
			long requested = (long)Math.Max(0, magazines) * Math.Max(1, entitiesPerMagazine);
			return (int)Math.Min(requested, Math.Max(0, room));
		}
	}
}
