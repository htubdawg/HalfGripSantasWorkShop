namespace HalfGripSantasWorkshop
{
	/// <summary>Places the interior on the Workshop straight and reserves the full driver corridor.</summary>
	internal static class WorkshopStageLayout
	{
		internal const float Entrance = -48f;
		internal const float Exit = 350f;
		internal const float Partition = 24.5f;
		internal const float Roof = 16f;
		internal const float Pickup = 16f / 24f;
		internal const float GrabDuration = 27f / 24f;
		internal const float RunCycle = 20f / 24f;
		internal const float RunDuration = 4.05f;
		internal const float Trigger = -30f;
		internal const float LastTrigger = 120f;
		internal const float ActorStart = 116f;
		internal const float ActorExit = 260f;

		/// <summary>The hall stands on the Toy Works road's long straight.</summary>
		internal static int Leg => CourseLayout.VillageToLake;
		internal static float Local => CourseLayout.HallLocal;
	}
}
