using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Snow-capped masonry in town and layered ice at the lake, backed by a smooth road-facing collision surface.</summary>
	internal static class CourseWalls
	{
		internal static void Place(Transform course, Shader shader, List<Object> assets)
		{
			var glide = new PhysicsMaterial("Workshop course wall")
			{
				staticFriction = 0f, dynamicFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum,
				bounciness = 0f, bounceCombine = PhysicsMaterialCombine.Minimum,
			};
			assets.Add(glide);
			PlaceZone(course, shader, assets, glide, lake: false);
			PlaceZone(course, shader, assets, glide, lake: true);
		}

		private static void PlaceZone(Transform course, Shader shader, List<Object> assets, PhysicsMaterial glide, bool lake)
		{
			Color[] colors = lake
				? new[] { new Color(0.19f, 0.34f, 0.47f), new Color(0.32f, 0.55f, 0.69f),
					new Color(0.36f, 0.60f, 0.72f), new Color(0.43f, 0.66f, 0.77f), new Color(0.74f, 0.87f, 0.95f) }
				: new[] { new Color(0.25f, 0.22f, 0.22f), new Color(0.42f, 0.32f, 0.30f),
					new Color(0.49f, 0.39f, 0.35f), new Color(0.36f, 0.30f, 0.29f), new Color(0.77f, 0.86f, 0.92f) };
			var materials = new Material[colors.Length];
			var surfaces = new TestRoute.Surface[colors.Length];
			for (int i = 0; i < colors.Length; i++)
			{
				materials[i] = new Material(shader) { color = colors[i], hideFlags = HideFlags.HideAndDontSave };
				materials[i].SetFloat("_Smoothness", lake && i < 4 ? 0.24f : 0.04f);
				assets.Add(materials[i]);
				surfaces[i] = new TestRoute.Surface();
			}

			var collision = new TestRoute.Surface();
			int index = 0;
			foreach (CourseWallPlan.Segment segment in CourseWallPlan.Build(lake))
			{
				var a = new Vector3(segment.A.X, -0.3f, segment.A.Y);
				var b = new Vector3(segment.B.X, -0.3f, segment.B.Y);
				var outA = new Vector3(segment.OutA.X, 0f, segment.OutA.Y);
				var outB = new Vector3(segment.OutB.X, 0f, segment.OutB.Y);
				Vector3 tallA = Vector3.up * (segment.HeightA + 0.3f);
				Vector3 tallB = Vector3.up * (segment.HeightB + 0.3f);
				bool flip = Vector3.Dot(Vector3.Cross(Vector3.up, b - a), outA + outB) > 0f;
				Face(collision, a, b, a + tallA, b + tallB, flip);
				Band(0, 0f, 0.23f);
				Band(1 + (index / 2) % 3, 0.23f, 0.55f);
				Band(0, 0.55f, 0.575f);
				Band(1 + ((index + 3) / 2) % 3, 0.575f, 0.87f);
				Band(4, 0.87f, 1f);
				Vector3 backA = a + outA * 2.6f, backB = b + outB * 2.6f;
				Face(surfaces[4], a + tallA, b + tallB, backA + tallA, backB + tallB, flip);
				Face(surfaces[1], backA, backB, backA + tallA, backB + tallB, !flip);
				index++;

				void Band(int material, float bottom, float top) =>
					Face(surfaces[material], a + tallA * bottom, b + tallB * bottom, a + tallA * top, b + tallB * top, flip);
			}

			string name = lake ? "Frozen Lake ice banks" : "Village snow-capped walls";
			var wall = new GameObject(name);
			wall.transform.SetParent(course, false);
			Mesh appearance = MeshFor(name, surfaces);
			assets.Add(appearance);
			wall.AddComponent<MeshFilter>().sharedMesh = appearance;
			wall.AddComponent<MeshRenderer>().sharedMaterials = materials;
			Mesh shell = MeshFor(name + " collision", new[] { collision });
			assets.Add(shell);
			var collider = wall.AddComponent<MeshCollider>();
			collider.sharedMaterial = glide;
			collider.sharedMesh = shell;
		}

		private static void Face(TestRoute.Surface surface, Vector3 bottomA, Vector3 bottomB, Vector3 topA, Vector3 topB, bool flip)
		{
			if (flip) surface.Quad(bottomB, bottomA, topB, topA);
			else surface.Quad(bottomA, bottomB, topA, topB);
		}

		private static Mesh MeshFor(string name, TestRoute.Surface[] surfaces)
		{
			var vertices = new List<Vector3>();
			foreach (TestRoute.Surface surface in surfaces)
			{
				vertices.AddRange(surface.Vertices);
			}
			var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, subMeshCount = surfaces.Length };
			mesh.SetVertices(vertices);
			int start = 0;
			for (int i = 0; i < surfaces.Length; i++)
			{
				mesh.SetTriangles(surfaces[i].Triangles, i, false, start);
				start += surfaces[i].Vertices.Count;
			}
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}
	}
}
