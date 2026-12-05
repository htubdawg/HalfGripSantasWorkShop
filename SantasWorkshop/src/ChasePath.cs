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

		/// <summary>Use each row's road pose at both ends so its flight tangent leads smoothly into the landing.</summary>
		internal (Vector3 Point, Vector3 Forward) SampleTowFlight(float departure, float grid, int slot, float progress)
		{
			var (across, height) = TowRules.AirFlight(progress);
			float approach = TowRules.AirApproach(grid);
			if (progress >= TowRules.AirLandingStart)
			{
				return SampleTowSlot(TowRules.AirFormationFront(departure, grid, progress), slot, height);
			}
			// If the pack is already on the approach, keep its rows over the road during the short hop.
			if (approach - departure < 100f)
			{
				return SampleTowSlot(Mathf.Lerp(departure, approach, across), slot, height);
			}

			var (from, fromForward) = Sample(departure);
			var (to, toForward) = Sample(approach);
			float handle = Mathf.Min(120f, Vector3.Distance(from, to) / 3f);
			Vector3 fromControl = from + fromForward * handle;
			Vector3 toControl = to - toForward * handle;
			var row = TowRules.TransferSlot(0f, slot);
			var start = Sample(departure + row.Distance, row.Lane);
			var end = Sample(approach + row.Distance, row.Lane);
			Vector3 startCorrection = start.Point - from - SlotOffset(fromForward, row);
			Vector3 endCorrection = end.Point - to - SlotOffset(toForward, row);

			// Keep the formation together as it turns, then derive the facing from the individual slot's motion.
			Vector3 SlotPoint(float t)
			{
				var (center, _) = TowCurve(from, fromControl, toControl, to, t);
				float turn = Mathf.SmoothStep(0f, 1f, t);
				var (_, tangent) = TowCurve(from, fromControl, toControl, to, turn);
				Vector3 axis = tangent.sqrMagnitude > 0.000001f ? tangent.normalized : fromForward;
				// The curve's endpoint tangents are already road-aligned. Ease in the lane corrections near the road.
				float leaveRoad = Mathf.SmoothStep(0f, 1f, t * 5f);
				float reachRoad = Mathf.SmoothStep(0f, 1f, (t - 0.8f) * 5f);
				return center + SlotOffset(axis, row) + (1f - leaveRoad) * startCorrection + reachRoad * endCorrection;
			}

			Vector3 point = SlotPoint(across);
			Vector3 travel = SlotPoint(Mathf.Clamp01(across + 0.0005f)) - SlotPoint(Mathf.Clamp01(across - 0.0005f));
			Vector3 forward = across >= 0.9999f ? end.Forward : travel.normalized;
			if (across <= 0.0001f || travel.sqrMagnitude < 0.000001f)
			{
				forward = across < 0.5f ? start.Forward : end.Forward;
			}
			return (point + Vector3.up * height, forward);
		}

		private (Vector3 Point, Vector3 Forward) SampleTowSlot(float front, int slot, float height)
		{
			var spot = TowRules.TransferSlot(front, slot);
			var road = Sample(spot.Distance, spot.Lane);
			return (road.Point + Vector3.up * height, road.Forward);
		}

		private static Vector3 SlotOffset(Vector3 forward, (float Distance, float Lane) row) =>
			forward * row.Distance + Vector3.Cross(Vector3.up, forward) * row.Lane;

		private static (Vector3 Point, Vector3 Tangent) TowCurve(Vector3 from, Vector3 fromControl, Vector3 toControl, Vector3 to, float t)
		{
			Vector3 a = Vector3.Lerp(from, fromControl, t);
			Vector3 b = Vector3.Lerp(fromControl, toControl, t);
			Vector3 c = Vector3.Lerp(toControl, to, t);
			Vector3 left = Vector3.Lerp(a, b, t), right = Vector3.Lerp(b, c, t);
			return (Vector3.Lerp(left, right, t), right - left);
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
