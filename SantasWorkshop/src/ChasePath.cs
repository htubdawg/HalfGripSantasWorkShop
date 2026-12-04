using System;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Uses the same closed centerline as the game's grid, lanes and finish.</summary>
	internal sealed class ChasePath
	{
		private readonly PathManager line;
		private readonly float[] arc;
		internal float Length => line.trackLength;

		internal ChasePath(PathManager line)
		{
			this.line = line;
			arc = new float[line.sampledPoints.Count];
			for (int i = 0; i < arc.Length; i++)
			{
				arc[i] = line.segmentLengths[i];
			}
		}

		internal (Vector3 Point, Vector3 Forward) Sample(float distance, float lane = 0f)
		{
			Vector3 point = At(distance);
			Vector3 forward = (At(distance + 3f) - At(distance - 3f)).normalized;
			return (point + Vector3.Cross(Vector3.up, forward) * lane, forward);
		}

		internal float Project(Vector3 position, float near)
		{
			int index = line.GetClosestPointIndex(position);
			int count = line.sampledPoints.Count;
			var previous = ProjectSegment(position, (index + count - 1) % count);
			var next = ProjectSegment(position, index);
			float distance = previous.Error <= next.Error ? previous.Distance : next.Distance;
			return distance + Length * Mathf.Round((near - distance) / Length);
		}

		private (float Distance, float Error) ProjectSegment(Vector3 position, int start)
		{
			int next = (start + 1) % line.sampledPoints.Count;
			Vector3 from = line.sampledPoints[start];
			Vector3 span = line.sampledPoints[next] - from;
			float t = Mathf.Clamp01(Vector3.Dot(position - from, span) / span.sqrMagnitude);
			return (arc[start] + t * span.magnitude, (position - from - span * t).sqrMagnitude);
		}

		private Vector3 At(float distance)
		{
			float along = Mathf.Repeat(distance, Length);
			int index = Array.BinarySearch(arc, along);
			if (index >= 0)
			{
				return line.sampledPoints[index];
			}
			int next = ~index;
			int start = next - 1;
			float end = next < line.sampledPoints.Count ? arc[next] : Length;
			return Vector3.LerpUnclamped(line.sampledPoints[start], line.sampledPoints[next % line.sampledPoints.Count],
				(along - arc[start]) / (end - arc[start]));
		}
	}
}
