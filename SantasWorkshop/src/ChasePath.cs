using System.Collections.Generic;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Unity view of the driven course: signed, unrolled distance from the start stripe along the loops and roads.</summary>
	internal sealed class ChasePath
	{
		private readonly List<Vector3> nominal;
		internal LoopCourse Course { get; }

		/// <summary>The hint for projections that have no history of their own: set to the truck each tick.</summary>
		internal float Reference { get; set; }

		/// <summary>Distance of the finish stripe, infinity until the last exit is taken.</summary>
		internal float Finish => Course.Finish;

		internal ChasePath(LoopCourse course, List<Vector3> nominalSamples)
		{
			Course = course;
			nominal = nominalSamples;
		}

		internal bool UsesSamples(List<Vector3> points) => ReferenceEquals(nominal, points);

		internal (Vector3 Point, Vector3 Forward) Sample(float distance, float lane = 0f)
		{
			var (x, z, fx, fz) = Course.Sample(distance);
			Vector3 forward = new Vector3(fx, 0f, fz);
			return (new Vector3(x, 0f, z) + Vector3.Cross(Vector3.up, forward) * lane, forward);
		}

		/// <summary>Fly directly from the pickup with a road-aligned approach to each driver's landing spot.</summary>
		internal Vector3 SampleTowFlight(Vector3 pickup, Vector3 velocity, float age, float grid, int slot, float across)
		{
			var spot = TowRules.TransferSlot(TowRules.AirApproach(grid), slot);
			var (road, forward) = Sample(spot.Distance, spot.Lane);
			float span = Vector3.Distance(pickup, road);
			float t = TowRules.AirCurveParameter(across);
			Vector3 first = Vector3.Lerp(pickup, road, 0.28f);
			Vector3 last = road - forward * Mathf.Min(105f, span * 0.24f);
			Vector3 a = Vector3.Lerp(pickup, first, t);
			Vector3 b = Vector3.Lerp(first, last, t);
			Vector3 c = Vector3.Lerp(last, road, t);
			Vector3 point = Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);

			// Retain the driver's momentum as the team takes over, including a slide or a jump at pickup.
			const float coastDuration = 0.4f;
			float coastAge = Mathf.Min(age, coastDuration);
			float drift = coastAge * (1f - 0.5f * coastAge / coastDuration)
				* (1f - Mathf.SmoothStep(0f, 1f, across / 0.32f));
			float lift = Mathf.SmoothStep(0f, 1f, age / 0.39f);
			float land = Mathf.SmoothStep(0f, 1f, (across - 0.82f) / 0.18f);
			float cruise = Mathf.Lerp(TowRules.CruiseHeight, TowRules.AirClearance, Mathf.Clamp01(span / 450f));
			point += velocity * drift;
			float poleX = point.x - DressingPlan.NorthPoleX;
			float poleZ = point.z - DressingPlan.NorthPoleZ;
			float poleDistance = Mathf.Sqrt(poleX * poleX + poleZ * poleZ);
			// The monument is taller than the usual crossing. Add clearance only as the flight passes over it.
			float poleLift = 11f * Mathf.SmoothStep(0f, 1f, (95f - poleDistance) / 65f);
			point.y = Mathf.Lerp(Mathf.Lerp(pickup.y, cruise + poleLift, lift), TowRules.ReleaseHeight, land) + velocity.y * drift;
			return point;
		}

		internal float Project(Vector3 position) => Course.Project(position.x, position.z, Reference);

		internal float Project(Vector3 position, float near) => Course.Project(position.x, position.z, near);

		/// <summary>A fixed spot on one leg, as the distance nearest a hint, or NaN until that leg is on the drive.</summary>
		internal float Unrolled(int leg, float local, float near) => Course.Unrolled(leg, local, near);

		internal static (Vector3 Point, Vector3 Forward) OnLeg(int leg, float local, float lane = 0f)
		{
			CourseLeg road = CourseLayout.Legs[leg];
			var (x, z) = road.Point(local);
			var (ax, az) = road.Point(local - 3f);
			var (bx, bz) = road.Point(local + 3f);
			Vector3 forward = new Vector3(bx - ax, 0f, bz - az).normalized;
			return (new Vector3(x, 0f, z) + Vector3.Cross(Vector3.up, forward) * lane, forward);
		}
	}
}
