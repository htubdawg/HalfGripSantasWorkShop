using System.Collections.Generic;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>A flat loop for checking the grid, AI and finish before the six-zone route goes in. Dimensions are in game units.</summary>
	internal static class TestRoute
	{
		private const float HalfStraight = 530f;
		internal const float Radius = 160f;
		internal const float HalfWidth = 22f;
		internal const float SnowHeight = -0.15f;
		internal const int GridSize = 6;
		private const int HalfStraightSteps = 12;
		private const int TurnSteps = 16;

		internal static IEnumerable<Vector3> ControlPoints()
		{
			// Start and finish share the midpoint of the south straight. The curve closes behind the grid.
			for (int i = 0; i < HalfStraightSteps; i++)
			{
				yield return new Vector3(HalfStraight * i / HalfStraightSteps, 0f, -Radius);
			}
			foreach (Vector3 p in Turn(HalfStraight, 1f))
			{
				yield return p;
			}
			for (int i = 0; i < 2 * HalfStraightSteps; i++)
			{
				yield return new Vector3(HalfStraight - HalfStraight * i / HalfStraightSteps, 0f, Radius);
			}
			foreach (Vector3 p in Turn(-HalfStraight, -1f))
			{
				yield return p;
			}
			for (int i = 0; i < HalfStraightSteps; i++)
			{
				yield return new Vector3(-HalfStraight + HalfStraight * i / HalfStraightSteps, 0f, -Radius);
			}
		}

		private static IEnumerable<Vector3> Turn(float center, float side)
		{
			// Rotate by a fixed 1/16 of a half-turn using precomputed constants on every machine.
			const double sinStep = 0.19509032201612825;
			const double cosStep = 0.98078528040323043;
			double x = 0.0;
			double z = -1.0;
			for (int i = 0; i < TurnSteps; i++)
			{
				yield return new Vector3(center + side * Radius * (float)x, 0f, side * Radius * (float)z);
				(x, z) = (x * cosStep - z * sinStep, x * sinStep + z * cosStep);
			}
		}

		internal static Vector3 GridSlot(int index)
		{
			float x = -30f - 27f * (index / 2);
			float z = -Radius + (index % 2 == 0 ? 8f : -8f);
			return new Vector3(x, 0f, z);
		}

		internal static (Surface Road, Surface Paint, Surface Snow) BuildSurfaces(IReadOnlyList<Vector3> centers)
		{
			Surface road = new Surface();
			Surface paint = new Surface();
			Surface field = new Surface();
			float width = HalfWidth;
			float fieldX = HalfStraight + 2000f;
			float fieldZ = Radius + 1500f;
			field.Quad(new Vector3(-fieldX, SnowHeight, fieldZ), new Vector3(-fieldX, SnowHeight, -fieldZ),
				new Vector3(fieldX, SnowHeight, fieldZ), new Vector3(fieldX, SnowHeight, -fieldZ));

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
					float z = -Radius + (10 - tile) * width / 10f;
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
