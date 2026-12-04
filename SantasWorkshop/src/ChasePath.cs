using System;
using System.Collections.Generic;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Measures signed progress from the start stripe along the open chase road.</summary>
	internal sealed class ChasePath
	{
		private readonly PathManager line;
		private readonly float[] arc;
		internal float Length { get; }

		internal ChasePath(PathManager line)
		{
			this.line = line;
			arc = new float[line.sampledPoints.Count];
			for (int i = 0; i < arc.Length; i++)
			{
				arc[i] = line.segmentLengths[i] - TestRoute.Staging;
			}
			Length = arc[arc.Length - 1] - TestRoute.Runoff;
		}

		internal bool UsesSamples(List<Vector3> points) => ReferenceEquals(line.sampledPoints, points);

		internal (Vector3 Point, Vector3 Forward) Sample(float distance, float lane = 0f)
		{
			distance = Mathf.Clamp(distance, arc[0], arc[arc.Length - 1]);
			Vector3 point = At(distance);
			Vector3 forward = (At(distance + 3f) - At(distance - 3f)).normalized;
			return (point + Vector3.Cross(Vector3.up, forward) * lane, forward);
		}

		internal float Project(Vector3 position)
		{
			int index = line.GetClosestPointIndex(position);
			int lastSegment = arc.Length - 2;
			var previous = ProjectSegment(position, Math.Max(index - 1, 0));
			var next = ProjectSegment(position, Math.Min(index, lastSegment));
			return previous.Error <= next.Error ? previous.Distance : next.Distance;
		}

		private (float Distance, float Error) ProjectSegment(Vector3 position, int start)
		{
			int next = start + 1;
			Vector3 from = line.sampledPoints[start];
			Vector3 span = line.sampledPoints[next] - from;
			float t = Mathf.Clamp01(Vector3.Dot(position - from, span) / span.sqrMagnitude);
			return (arc[start] + t * span.magnitude, (position - from - span * t).sqrMagnitude);
		}

		private Vector3 At(float distance)
		{
			float along = Mathf.Clamp(distance, arc[0], arc[arc.Length - 1]);
			int index = Array.BinarySearch(arc, along);
			if (index >= 0)
			{
				return line.sampledPoints[index];
			}
			int next = ~index;
			int start = next - 1;
			return Vector3.LerpUnclamped(line.sampledPoints[start], line.sampledPoints[next],
				(along - arc[start]) / (arc[next] - arc[start]));
		}
	}
}
