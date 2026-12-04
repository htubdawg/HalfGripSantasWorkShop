using System;
using System.Collections.Generic;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>An undressed loop for testing the six-zone chase before its scenery goes in. Dimensions are in game units.</summary>
	internal static class TestRoute
	{
		internal const float StartZ = -370f;
		internal const float HalfWidth = 22f;
		internal const float SnowHeight = -0.15f;
		internal const int GridSize = 6;
		private const float WaypointSpacing = 40f;

		// Corner anchors in driving order. The first and last straight share the start/finish line.
		private static readonly (float X, float Z, float Setback)[] Bends =
		{
			(1710f, StartZ, 420f), (2570f, 410f, 420f),
			(4370f, 410f, 410f), (5130f, 1410f, 410f), (5130f, 3120f, 410f),
			(4370f, 4020f, 360f), (3470f, 4020f, 285f), (3040f, 3310f, 285f),
			(950f, 3310f, 455f), (95f, 4070f, 455f), (-1520f, 4070f, 425f),
			(-2760f, 3120f, 315f), (-3330f, 1880f, 345f),
			(-3230f, 550f, 315f), (-2280f, StartZ, 400f)
		};

		internal static IEnumerable<Vector3> ControlPoints()
		{
			Vector3 start = new Vector3(0f, 0f, StartZ);
			Vector3 straightStart = start;
			Vector3 previous = start;
			for (int i = 0; i < Bends.Length; i++)
			{
				var (x, z, setback) = Bends[i];
				Vector3 corner = new Vector3(x, 0f, z);
				Vector3 next = i + 1 == Bends.Length ? start : new Vector3(Bends[i + 1].X, 0f, Bends[i + 1].Z);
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
			foreach (Vector3 point in Straight(straightStart, start))
			{
				yield return point;
			}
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
			float z = StartZ + (index % 2 == 0 ? 8f : -8f);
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
				Vector3 tangent = centers[(i + 1) % across.Length] - centers[(i + across.Length - 1) % across.Length];
				across[i] = Vector3.Cross(Vector3.up, tangent).normalized;
			}
			for (int i = 0; i < centers.Count; i++)
			{
				int next = (i + 1) % centers.Count;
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

			// The game counts the lap when the nearest sample wraps from the last point to the first.
			float finish = (centers[centers.Count - 1].x + centers[0].x) * 0.5f;
			for (int row = 0; row < 2; row++)
			{
				for (int tile = row; tile < 20; tile += 2)
				{
					float x = finish + (row - 1) * 2f;
					float z = StartZ + (10 - tile) * width / 10f;
					paint.Quad(new Vector3(x, 0.04f, z), new Vector3(x, 0.04f, z - width / 10f),
						new Vector3(x + 2f, 0.04f, z), new Vector3(x + 2f, 0.04f, z - width / 10f));
				}
			}

			return (road, paint, field);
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
