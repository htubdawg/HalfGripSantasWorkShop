using System;
using System.Collections.Generic;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>The open six-zone chase route, including space behind the start and beyond the finish.</summary>
	internal static class TestRoute
	{
		internal const float StartZ = -370f;
		internal const float Staging = 240f;
		internal const float FinishX = 16750f;
		internal const float FinishZ = 700f;
		internal const float Runoff = 700f;
		internal const float HalfWidth = 22f;
		internal const float GridLaneOffset = 11f;
		internal const float SnowHeight = -0.15f;
		internal const int GridSize = 6;
		private const float WaypointSpacing = 40f;

		// Corner anchors from the Arctic grid to the separate Arctic exit.
		private static readonly (float X, float Z, float Setback)[] Bends =
		{
			(1710f, StartZ, 420f), (2570f, 410f, 420f),
			(4370f, 410f, 410f), (5130f, 1410f, 410f), (5130f, 3340f, 410f),
			(6050f, 4450f, 360f), (7300f, 4450f, 340f), (8400f, 3350f, 340f),
			(10700f, 3350f, 455f), (11850f, 4450f, 455f), (13600f, 4450f, 425f),
			(14600f, 3510f, 390f), (14900f, 1760f, 390f), (16050f, FinishZ, 400f)
		};

		internal static IEnumerable<Vector3> ControlPoints()
		{
			Vector3 start = new Vector3(-Staging, 0f, StartZ);
			Vector3 end = new Vector3(FinishX + Runoff, 0f, FinishZ);
			Vector3 straightStart = start;
			Vector3 previous = start;
			for (int i = 0; i < Bends.Length; i++)
			{
				var (x, z, setback) = Bends[i];
				Vector3 corner = new Vector3(x, 0f, z);
				Vector3 next = i + 1 == Bends.Length ? end : new Vector3(Bends[i + 1].X, 0f, Bends[i + 1].Z);
				Vector3 incoming = (corner - previous).normalized;
				Vector3 outgoing = (next - corner).normalized;
				Vector3 entry = corner - incoming * setback;
				Vector3 exit = corner + outgoing * setback;
				foreach (Vector3 point in Straight(straightStart, entry))
				{
					yield return point;
				}

				// A cubic approximation to a circular fillet. The entry and exit are tangent to the straights.
				float cosHalf = (float)Math.Sqrt((1f + Vector3.Dot(incoming, outgoing)) * 0.5f);
				float handle = (4f / 3f) * setback * cosHalf / (1f + cosHalf);
				Vector3 nearEntry = entry + incoming * handle;
				Vector3 nearExit = exit - outgoing * handle;
				int steps = (int)Math.Ceiling(2f * setback / WaypointSpacing);
				for (int step = 0; step < steps; step++)
				{
					float t = (float)step / steps;
					float s = 1f - t;
					yield return s * s * s * entry + 3f * s * s * t * nearEntry +
						3f * s * t * t * nearExit + t * t * t * exit;
				}
				straightStart = exit;
				previous = corner;
			}
			foreach (Vector3 point in Straight(straightStart, end))
			{
				yield return point;
			}
			yield return end;
		}

		/// <summary>Keep the same interpolation as Half Grip's sampler, with extrapolated end tangents.</summary>
		internal static List<Vector3> SampleOpen(IReadOnlyList<Vector3> controls, int steps)
		{
			var samples = new List<Vector3>((controls.Count - 1) * steps + 1);
			for (int i = 0; i + 1 < controls.Count; i++)
			{
				Vector3 b = controls[i], c = controls[i + 1];
				Vector3 a = i == 0 ? 2f * b - c : controls[i - 1];
				Vector3 d = i + 2 == controls.Count ? 2f * c - b : controls[i + 2];
				for (int j = 0; j < steps; j++)
				{
					float t = (float)j / steps;
					float tt = t * t;
					samples.Add(0.5f * (2f * b + (-a + c) * t + (2f * a - 5f * b + 4f * c - d) * tt +
						(-a + 3f * b - 3f * c + d) * tt * t));
				}
			}
			samples.Add(controls[controls.Count - 1]);
			return samples;
		}

		internal static bool CrossedFinish(Vector3 before, Vector3 after)
		{
			if (before.x >= FinishX || after.x < FinishX)
			{
				return false;
			}
			float atLine = (FinishX - before.x) / (after.x - before.x);
			float z = before.z + atLine * (after.z - before.z);
			return Math.Abs(z - FinishZ) <= HalfWidth;
		}

		private static IEnumerable<Vector3> Straight(Vector3 from, Vector3 to)
		{
			int steps = (int)Math.Ceiling((to - from).magnitude / WaypointSpacing);
			for (int i = 0; i < steps; i++)
			{
				yield return from + (to - from) * ((float)i / steps);
			}
		}

		internal static Vector3 GridSlot(int index)
		{
			float x = -30f - 27f * (index / 2);
			float z = StartZ + (index % 2 == 0 ? GridLaneOffset : -GridLaneOffset);
			return new Vector3(x, 0f, z);
		}

		internal static (Surface Road, Surface Paint, Surface Snow) BuildSurfaces(IReadOnlyList<Vector3> centers)
		{
			Surface road = new Surface();
			Surface paint = new Surface();
			Surface field = new Surface();
			float width = HalfWidth;
			float minX = centers[0].x, maxX = minX;
			float minZ = centers[0].z, maxZ = minZ;
			foreach (Vector3 center in centers)
			{
				minX = Math.Min(minX, center.x);
				maxX = Math.Max(maxX, center.x);
				minZ = Math.Min(minZ, center.z);
				maxZ = Math.Max(maxZ, center.z);
			}
			const float margin = 1500f;
			field.Quad(new Vector3(minX - margin, SnowHeight, maxZ + margin), new Vector3(minX - margin, SnowHeight, minZ - margin),
				new Vector3(maxX + margin, SnowHeight, maxZ + margin), new Vector3(maxX + margin, SnowHeight, minZ - margin));

			Vector3[] across = new Vector3[centers.Count];
			for (int i = 0; i < across.Length; i++)
			{
				Vector3 tangent = centers[Math.Min(i + 1, across.Length - 1)] - centers[Math.Max(i - 1, 0)];
				across[i] = Vector3.Cross(Vector3.up, tangent).normalized;
			}
			for (int i = 0; i + 1 < centers.Count; i++)
			{
				int next = i + 1;
				Vector3 a = centers[i];
				Vector3 b = centers[next];
				Vector3 sideA = across[i];
				Vector3 sideB = across[next];
				road.Quad(a - sideA * width, a + sideA * width, b - sideB * width, b + sideB * width);

				a.y = b.y = 0.04f;
				paint.Quad(a + sideA * (-width + 1.3f), a + sideA * (-width + 2f),
					b + sideB * (-width + 1.3f), b + sideB * (-width + 2f));
				paint.Quad(a + sideA * (width - 2f), a + sideA * (width - 1.3f),
					b + sideB * (width - 2f), b + sideB * (width - 1.3f));
			}

			PaintLine(paint, 0f, StartZ);
			PaintLine(paint, FinishX, FinishZ);
			return (road, paint, field);
		}

		private static void PaintLine(Surface paint, float lineX, float lineZ)
		{
			float tileWidth = HalfWidth / 10f;
			for (int row = 0; row < 2; row++)
			{
				for (int tile = row; tile < 20; tile += 2)
				{
					float x = lineX + (row - 1) * 2f;
					float z = lineZ + (10 - tile) * tileWidth;
					paint.Quad(new Vector3(x, 0.04f, z), new Vector3(x, 0.04f, z - tileWidth),
						new Vector3(x + 2f, 0.04f, z), new Vector3(x + 2f, 0.04f, z - tileWidth));
				}
			}
		}

		internal sealed class Surface
		{
			internal readonly List<Vector3> Vertices = new List<Vector3>();
			internal readonly List<int> Triangles = new List<int>();

			internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
			{
				int index = Vertices.Count;
				Vertices.Add(a);
				Vertices.Add(b);
				Vertices.Add(c);
				Vertices.Add(d);
				Triangles.Add(index);
				Triangles.Add(index + 2);
				Triangles.Add(index + 1);
				Triangles.Add(index + 1);
				Triangles.Add(index + 2);
				Triangles.Add(index + 3);
			}
		}
	}
}
