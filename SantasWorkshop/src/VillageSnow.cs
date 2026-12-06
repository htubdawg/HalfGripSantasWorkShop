using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Sculpted snowdrifts and partly buried baubles give the Village roadside the same shape visually and physically.</summary>
	internal static class VillageSnow
	{
		internal static readonly Color[] Palette =
		{
			new Color(0.78f, 0.87f, 0.95f), new Color(0.8f, 0.12f, 0.19f), new Color(0.06f, 0.56f, 0.47f),
			new Color(0.85f, 0.47f, 0.12f), new Color(0.36f, 0.30f, 0.71f), new Color(0.90f, 0.72f, 0.34f),
		};
		private static readonly (float Offset, float Rise)[] DriftProfile =
		{
			(0f, 0f), (0.35f, 0.39f), (1.35f, 0.77f), (3.45f, 1f), (5.8f, 0.78f), (8f, 0.29f), (10f, 0f),
		};

		internal static void Place(Transform course, Shader shader, List<Object> assets, PhysicsMaterial glide)
		{
			var root = new GameObject("Village snow gardens");
			root.transform.SetParent(course, false);
			var (surfaces, baubles) = Build();
			var materials = new Material[Palette.Length];
			for (int i = 0; i < materials.Length; i++)
			{
				materials[i] = new Material(shader) { color = Palette[i], hideFlags = HideFlags.HideAndDontSave };
				materials[i].SetFloat("_Smoothness", i == 0 ? 0.12f : 0.48f);
				if (i != 0)
				{
					materials[i].EnableKeyword("_EMISSION");
					materials[i].SetColor("_EmissionColor", Palette[i] * 0.12f);
				}
				assets.Add(materials[i]);
			}
			Mesh appearance = CourseWalls.MeshFor("Village snow gardens", surfaces, smooth: true);
			assets.Add(appearance);
			root.AddComponent<MeshFilter>().sharedMesh = appearance;
			root.AddComponent<MeshRenderer>().sharedMaterials = materials;
			Mesh snow = CourseWalls.MeshFor("Village snowdrift contact", new[] { surfaces[0] });
			assets.Add(snow);
			var drift = root.AddComponent<MeshCollider>();
			drift.sharedMaterial = glide;
			drift.sharedMesh = snow;
			foreach (var (center, radius) in baubles)
			{
				var ornament = root.AddComponent<SphereCollider>();
				ornament.center = center;
				ornament.radius = radius;
				ornament.sharedMaterial = glide;
			}
		}

		internal static (TestRoute.Surface[] Surfaces, List<(Vector3 Center, float Radius)> Baubles) Build()
		{
			var surfaces = new TestRoute.Surface[Palette.Length];
			for (int i = 0; i < surfaces.Length; i++)
			{
				surfaces[i] = new TestRoute.Surface();
			}
			var baubles = new List<(Vector3, float)>();
			var segments = CourseWallPlan.Build(lake: false);
			var joins = new Dictionary<(int, int), (Vector3 Point, Vector3 Out)>();
			foreach (var segment in segments)
			{
				AddJoin(segment.A, segment.OutA);
				AddJoin(segment.B, segment.OutB);
			}

			float spacing = 0f;
			int group = 0;
			foreach (var segment in segments)
			{
				var a = joins[Key(segment.A)];
				var b = joins[Key(segment.B)];
				float ha = Height(a.Point) * segment.HeightA / 5.8f;
				float hb = Height(b.Point) * segment.HeightB / 5.8f;
				Vector3 outA = a.Out.normalized, outB = b.Out.normalized;
				Vector3 toeA = a.Point + outA * Setback(a.Point);
				Vector3 toeB = b.Point + outB * Setback(b.Point);
				bool flip = Vector3.Dot(Vector3.Cross(Vector3.up, b.Point - a.Point), outA + outB) > 0f;
				for (int i = 1; i < DriftProfile.Length; i++)
				{
					var (inner, low) = DriftProfile[i - 1];
					var (outer, high) = DriftProfile[i];
					Vector3 p = toeA + outA * inner + Vector3.up * (ha * low);
					Vector3 q = toeB + outB * inner + Vector3.up * (hb * low);
					Vector3 r = toeA + outA * outer + Vector3.up * (ha * high);
					Vector3 s = toeB + outB * outer + Vector3.up * (hb * high);
					if (flip) surfaces[0].Quad(q, p, s, r);
					else surfaces[0].Quad(p, q, r, s);
				}

				float length = (b.Point - a.Point).magnitude;
				spacing += length;
				if (spacing >= 26f + group % 5 * 5f && length >= 2.5f && ha >= 3.5f && hb >= 3.5f)
				{
					spacing = 0f;
					Vector3 outward = (outA + outB).normalized;
					Vector3 middle = (toeA + toeB) * 0.5f;
					float height = (ha + hb) * 0.5f;
					float radius = 2.6f + group % 4 * 0.24f;
					Vector3 center = middle + outward * 4.3f + Vector3.up * (height - radius * 0.35f);
					Bauble(surfaces[1 + group % 4], surfaces[5], center, radius);
					baubles.Add((center, radius));
					group++;
				}
			}
			return (surfaces, baubles);

			void AddJoin(System.Numerics.Vector2 point, System.Numerics.Vector2 outward)
			{
				var key = Key(point);
				var normal = new Vector3(outward.X, 0f, outward.Y);
				joins[key] = joins.TryGetValue(key, out var join)
					? (join.Point, join.Out + normal) : (new Vector3(point.X, -0.14f, point.Y), normal);
			}
		}

		private static (int, int) Key(System.Numerics.Vector2 point) =>
			(Mathf.RoundToInt(point.X * 25f), Mathf.RoundToInt(point.Y * 25f));

		private static float Height(Vector3 point) => 5.9f +
			1.65f * Mathf.Sin(point.x * 0.098f + point.z * 0.041f) * Mathf.Sin(point.z * 0.064f - point.x * 0.019f) +
			0.75f * Mathf.Sin(point.x * 0.031f - point.z * 0.033f);

		private static float Setback(Vector3 point) => 2.1f +
			1.4f * Mathf.Sin(point.x * 0.071f + point.z * 0.045f) + 0.6f * Mathf.Sin(point.z * 0.086f - point.x * 0.037f);

		private static void Bauble(TestRoute.Surface shell, TestRoute.Surface cap, Vector3 center, float radius)
		{
			const int sides = 16, rings = 10;
			for (int side = 0; side < sides; side++)
			{
				Vector3 a = Around(side), b = Around(side + 1);
				for (int ring = 0; ring < rings; ring++)
				{
					shell.Quad(Globe(a, ring), Globe(b, ring), Globe(a, ring + 1), Globe(b, ring + 1));
				}
				cap.Quad(Crown(a, 0.94f), Crown(b, 0.94f), Crown(a, 1.13f), Crown(b, 1.13f));
				Vector3 top = center + Vector3.up * (radius * 1.13f);
				cap.Quad(Crown(a, 1.13f), Crown(b, 1.13f), top, top);
			}

			Vector3 Around(int side)
			{
				float angle = side % sides * (2f * Mathf.PI / sides);
				return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
			}

			Vector3 Globe(Vector3 facing, int ring)
			{
				float angle = (ring / (float)rings - 0.5f) * Mathf.PI;
				return center + radius * (facing * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle));
			}

			Vector3 Crown(Vector3 facing, float height) => center + radius * (facing * 0.24f + Vector3.up * height);
		}
	}
}
