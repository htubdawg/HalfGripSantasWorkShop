namespace HalfGripSantasWorkshop
{
	/// <summary>The ice mesh and grip check use the same triangle fan in road-local units.</summary>
	internal static class IceSpill
	{
		internal const float Grip = 0.14f;
		internal const float Life = 4f;
		internal const float RollTime = 1.26f;
		internal static readonly (float X, float Z)[] Rim =
		{
			(-2.5f, -17f), (-5.4f, -13f), (-4.2f, -8f), (-6.2f, -3f),
			(-5.4f, 4f), (-3.9f, 7f), (-5.7f, 13f), (-2.5f, 17f),
			(1.2f, 16f), (2.4f, 12f), (2.2f, 8f), (5.2f, 6f),
			(6.5f, 0.9f), (4.2f, -3f), (5.5f, -8f), (3.3f, -12f), (0.6f, -15f),
		};

		internal static bool Contains(float x, float z)
		{
			for (int i = 0; i < Rim.Length; i++)
			{
				var a = Rim[i];
				var b = Rim[(i + 1) % Rim.Length];
				if (Cross(a.X, a.Z, x, z) <= 0f && Cross(x, z, b.X, b.Z) <= 0f &&
					Cross(b.X - a.X, b.Z - a.Z, x - a.X, z - a.Z) <= 0f)
				{
					return true;
				}
			}
			return false;
		}

		private static float Cross(float ax, float az, float bx, float bz) => ax * bz - az * bx;
	}
}
