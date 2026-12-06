using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Builds the Frozen Lake banks and shares their glide material with the Village decorations.</summary>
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
			VillageSnow.Place(course, shader, assets, glide);
			PlaceLake(course, shader, assets, glide);
		}

		private static void PlaceLake(Transform course, Shader shader, List<Object> assets, PhysicsMaterial glide)
		{
			Color[] colors = { new Color(0.19f, 0.34f, 0.47f), new Color(0.32f, 0.55f, 0.69f),
				new Color(0.36f, 0.60f, 0.72f), new Color(0.43f, 0.66f, 0.77f), new Color(0.74f, 0.87f, 0.95f) };
			var materials = new Material[colors.Length];
			var surfaces = new TestRoute.Surface[colors.Length];
			for (int i = 0; i < colors.Length; i++)
			{
				materials[i] = new Material(shader) { color = colors[i], hideFlags = HideFlags.HideAndDontSave };
				materials[i].SetFloat("_Smoothness", i < 4 ? 0.24f : 0.04f);
				assets.Add(materials[i]);
				surfaces[i] = new TestRoute.Surface();
			}

			var collision = new TestRoute.Surface();
			int index = 0;
			foreach (CourseWallPlan.Segment segment in CourseWallPlan.Build(lake: true))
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

			const string name = "Frozen Lake ice banks";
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

		internal static Mesh MeshFor(string name, TestRoute.Surface[] surfaces, bool smooth = false)
		{
			var vertices = new List<Vector3>();
			var indices = new List<int>[surfaces.Length];
			Dictionary<Vector3, int> shared = smooth ? new Dictionary<Vector3, int>() : null;
			for (int i = 0; i < surfaces.Length; i++)
			{
				TestRoute.Surface surface = surfaces[i];
				var remap = new int[surface.Vertices.Count];
				for (int v = 0; v < remap.Length; v++)
				{
					Vector3 point = surface.Vertices[v];
					if (shared == null || !shared.TryGetValue(point, out remap[v]))
					{
						remap[v] = vertices.Count;
						vertices.Add(point);
						shared?.Add(point, remap[v]);
					}
				}
				indices[i] = new List<int>(surface.Triangles.Count);
				foreach (int index in surface.Triangles)
				{
					indices[i].Add(remap[index]);
				}
			}
			var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, subMeshCount = surfaces.Length };
			mesh.SetVertices(vertices);
			for (int i = 0; i < indices.Length; i++)
			{
				mesh.SetTriangles(indices[i], i, false);
			}
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}
	}
}
