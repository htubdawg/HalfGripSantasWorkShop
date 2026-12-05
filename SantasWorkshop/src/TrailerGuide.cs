namespace HalfGripSantasWorkshop
{
	/// <summary>Finds the road point under the tandem while keeping the trailer's wheelbase fixed.</summary>
	internal static class TrailerGuide
	{
		internal static (float X, float Z) RoadAxle(LoopCourse course, float distance, float pinX, float pinZ,
			float wheelbase, float lane)
		{
			float low = 0f, high = wheelbase * 1.5f;
			float wheelbaseSquared = wheelbase * wheelbase;
			for (int i = 0; i < 12; i++)
			{
				float behind = (low + high) * 0.5f;
				var (x, z) = RoadPoint(course, distance - behind, lane);
				float dx = pinX - x, dz = pinZ - z;
				if (dx * dx + dz * dz < wheelbaseSquared)
				{
					low = behind;
				}
				else
				{
					high = behind;
				}
			}
			return RoadPoint(course, distance - (low + high) * 0.5f, lane);
		}

		private static (float X, float Z) RoadPoint(LoopCourse course, float distance, float lane)
		{
			var (x, z, fx, fz) = course.Sample(distance);
			return (x + fz * lane, z - fx * lane);
		}
	}
}
