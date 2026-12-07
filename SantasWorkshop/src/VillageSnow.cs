using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Joins snowdrifts, picket fences, parcels and shopfronts along the Village's roadside.</summary>
	internal static class VillageSnow
	{
		internal static readonly Color[] Palette =
		{
			new Color(0.78f, 0.87f, 0.95f), new Color(0.8f, 0.12f, 0.19f), new Color(0.06f, 0.56f, 0.47f),
			new Color(0.85f, 0.47f, 0.12f), new Color(0.36f, 0.30f, 0.71f), new Color(0.90f, 0.72f, 0.34f),
			new Color(0.82f, 0.73f, 0.56f), new Color(0.22f, 0.11f, 0.09f), new Color(1f, 0.74f, 0.39f),
		};
		private static readonly (float Offset, float Rise)[] DriftProfile =
		{
			(0f, 0f), (0.35f, 0.39f), (1.35f, 0.77f), (3.45f, 1f), (5.8f, 0.78f), (8f, 0.29f), (10f, 0f),
		};
		private static readonly Vector2[] ParcelCorners =
		{
			new Vector2(1f, 0.82f), new Vector2(0.82f, 1f), new Vector2(-0.82f, 1f), new Vector2(-1f, 0.82f),
			new Vector2(-1f, -0.82f), new Vector2(-0.82f, -1f), new Vector2(0.82f, -1f), new Vector2(1f, -0.82f),
		};

		internal static void Place(Transform course, Shader shader, List<Object> assets, PhysicsMaterial glide)
		{
			var root = new GameObject("Village snow gardens");
			root.transform.SetParent(course, false);
			var (surfaces, contact, baubles) = Build();
			var materials = new Material[Palette.Length];
			for (int i = 0; i < materials.Length; i++)
			{
				materials[i] = new Material(shader) { color = Palette[i], hideFlags = HideFlags.HideAndDontSave };
				materials[i].SetFloat("_Smoothness", i == 0 ? 0.12f : 0.48f);
				if (i != 0)
				{
					materials[i].EnableKeyword("_EMISSION");
					materials[i].SetColor("_EmissionColor", Palette[i] * (i == 8 ? 0.85f : 0.12f));
				}
				assets.Add(materials[i]);
			}
			Mesh appearance = CourseWalls.MeshFor("Village snow gardens", surfaces, smooth: true);
			assets.Add(appearance);
			root.AddComponent<MeshFilter>().sharedMesh = appearance;
			root.AddComponent<MeshRenderer>().sharedMaterials = materials;
			Mesh snow = CourseWalls.MeshFor("Village snowdrift contact", new[] { contact });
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

		internal static (TestRoute.Surface[] Surfaces, TestRoute.Surface Contact, List<(Vector3 Center, float Radius)> Baubles) Build()
		{
			var surfaces = new TestRoute.Surface[Palette.Length];
			for (int i = 0; i < surfaces.Length; i++)
			{
				surfaces[i] = new TestRoute.Surface();
			}
			var contact = new TestRoute.Surface();
			var baubles = new List<(Vector3, float)>();
			var segments = CourseWallPlan.Build(lake: false);
			var joins = new Dictionary<(int, int), (Vector3 Point, Vector3 Out)>();
			foreach (var segment in segments)
			{
				AddJoin(segment.A, segment.OutA);
				AddJoin(segment.B, segment.OutB);
			}

			float spacing = 0f, parcelSpacing = 0f;
			int group = 0;
			foreach (var segment in segments)
			{
				var a = joins[Key(segment.A)];
				var b = joins[Key(segment.B)];
				var styleA = BorderStyle(a.Point);
				var styleB = BorderStyle(b.Point);
				var (style, blend) = BorderStyle((a.Point + b.Point) * 0.5f);
				float ha = Height(a.Point) * segment.HeightA / 5.8f;
				float hb = Height(b.Point) * segment.HeightB / 5.8f;
				Vector3 outA = a.Out.normalized, outB = b.Out.normalized;
				Vector3 toeA = a.Point + outA * Setback(a.Point);
				Vector3 toeB = b.Point + outB * Setback(b.Point);
				bool flip = Vector3.Dot(Vector3.Cross(Vector3.up, b.Point - a.Point), outA + outB) > 0f;
				for (int i = 1; i < DriftProfile.Length; i++)
				{
					Vector3 p = Profile(toeA, outA, ha, i - 1, styleA), q = Profile(toeB, outB, hb, i - 1, styleB);
					Vector3 r = Profile(toeA, outA, ha, i, styleA), s = Profile(toeB, outB, hb, i, styleB);
					Face(contact, p, q, r, s, flip);
					// Taper the walls into snow at the ends. Warm windows and trim belong to the façade itself.
					int material = style == 3 && blend > 0.42f ? i switch { 1 => 7, 2 => 1, 3 => 6, _ => 0 } : 0;
					Face(surfaces[material], p, q, r, s, flip);
					if (style == 3 && blend > 0.69f && i == 2)
					{
						Vector3 facing = -(outA + outB).normalized * 0.025f;
						Window(0.18f, 0.47f);
						Window(0.53f, 0.82f);

						void Window(float left, float right)
						{
							Vector3 low = Vector3.Lerp(p, q, left), high = Vector3.Lerp(r, s, left);
							Vector3 lowRight = Vector3.Lerp(p, q, right), highRight = Vector3.Lerp(r, s, right);
							Face(surfaces[8], Vector3.Lerp(low, high, 0.21f) + facing, Vector3.Lerp(lowRight, highRight, 0.21f) + facing,
								Vector3.Lerp(low, high, 0.86f) + facing, Vector3.Lerp(lowRight, highRight, 0.86f) + facing, flip);
						}
					}
				}

				float length = (b.Point - a.Point).magnitude;
				spacing += length;
				parcelSpacing += length;
				if (style == 1 && blend > 0.57f && length >= 2.5f && ha > 3.2f && hb > 3.2f)
				{
					Vector3 footA = Profile(toeA, outA, ha, 3, styleA);
					Vector3 footB = Profile(toeB, outB, hb, 3, styleB);
					Face(surfaces[7], footA + Vector3.up * 0.55f, footB + Vector3.up * 0.55f,
						footA + Vector3.up * 0.79f, footB + Vector3.up * 0.79f, flip);
					Face(surfaces[6], footA + Vector3.up * 1.28f, footB + Vector3.up * 1.28f,
						footA + Vector3.up * 1.58f, footB + Vector3.up * 1.58f, flip);
					Vector3 postA = Vector3.Lerp(footA, footB, 0.38f) - outA * 0.08f;
					Vector3 postB = Vector3.Lerp(footA, footB, 0.61f) - outB * 0.08f;
					Face(surfaces[6], postA, postB, postA + Vector3.up * 2.15f, postB + Vector3.up * 2.15f, flip);
				}
				if (style == 2 && blend > 0.48f && parcelSpacing >= 8f && length >= 2.5f && ha > 3.5f && hb > 3.5f)
				{
					parcelSpacing = 0f;
					Vector3 outward = (outA + outB).normalized;
					Vector3 center = (toeA + toeB) * 0.5f + outward * 3.5f;
					float size = 2.3f + (group++ % 3) * 0.32f;
					Gift(surfaces[1 + group % 4], surfaces[5], contact, center, outward, size, (ha + hb) * 0.24f);
				}
				if (style == 0 && spacing >= 26f + group % 5 * 5f && length >= 2.5f && ha >= 3.5f && hb >= 3.5f)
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
			return (surfaces, contact, baubles);

			void AddJoin(System.Numerics.Vector2 point, System.Numerics.Vector2 outward)
			{
				var key = Key(point);
				var normal = new Vector3(outward.X, 0f, outward.Y);
				joins[key] = joins.TryGetValue(key, out var join)
					? (join.Point, join.Out + normal) : (new Vector3(point.X, -0.14f, point.Y), normal);
			}
		}

		private static (int Kind, float Blend) BorderStyle(Vector3 at)
		{
			float run = Mathf.Repeat(at.x * 0.0085f + at.z * 0.0047f, 5f);
			int section = Mathf.FloorToInt(run);
			float blend = Mathf.SmoothStep(0f, 1f, Mathf.Min(run - section, section + 1f - run) * 4f);
			if (section == 3)
			{
				float bay = Mathf.Repeat(at.x * 0.025f + at.z * 0.014f, 1f);
				blend *= Mathf.SmoothStep(0f, 1f, (Mathf.Min(bay, 1f - bay) - 0.075f) * 6.8f);
			}
			return section == 4 ? (0, 0f) : (section, blend);
		}

		private static Vector3 Profile(Vector3 toe, Vector3 outward, float height, int row, (int Kind, float Blend) style)
		{
			var (offset, rise) = DriftProfile[row];
			if (style.Kind == 3)
			{
				if (row < 4) offset = Mathf.Lerp(offset, offset * 0.13f, style.Blend);
				height *= 1f + style.Blend * 0.53f;
			}
			else if (style.Kind == 1)
			{
				height *= 1f - style.Blend * 0.43f;
			}
			else if (style.Kind == 2)
			{
				height *= 1f - style.Blend * 0.37f;
			}
			return toe + outward * offset + Vector3.up * (height * rise);
		}

		private static void Face(TestRoute.Surface surface, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool flip)
		{
			if (flip) surface.Quad(b, a, d, c);
			else surface.Quad(a, b, c, d);
		}

		private static void Gift(TestRoute.Surface paper, TestRoute.Surface ribbon, TestRoute.Surface contact,
			Vector3 center, Vector3 outward, float size, float baseHeight)
		{
			Vector3 right = Vector3.Cross(Vector3.up, outward);
			center += Vector3.up * baseHeight;
			Vector3 up = Vector3.up * (size * 1.43f);
			var corners = new Vector3[8];
			for (int i = 0; i < corners.Length; i++)
			{
				Vector2 corner = ParcelCorners[i];
				corners[i] = center + size * (right * corner.x + outward * corner.y);
			}
			for (int i = 0; i < corners.Length; i++)
			{
				Vector3 a = corners[i], b = corners[(i + 1) % corners.Length];
				paper.Quad(a, b, a + up, b + up);
				contact.Quad(a, b, a + up, b + up);
				if ((i & 1) != 0)
				{
					Vector3 lit = ((a + b) * 0.5f - center).normalized * 0.025f;
					Vector3 left = Vector3.Lerp(a, b, 0.37f) + lit, rightEdge = Vector3.Lerp(a, b, 0.63f) + lit;
					ribbon.Quad(left, rightEdge, left + up, rightEdge + up);
				}
				paper.Quad(a + up, b + up, center + up, center + up);
				contact.Quad(a + up, b + up, center + up, center + up);
			}
			Vector3 top = center + up + Vector3.up * 0.025f;
			Vector3 span = outward * (size * 0.92f), width = right * (size * 0.21f);
			ribbon.Quad(top - span - width, top - span + width, top + span - width, top + span + width);
			span = right * size;
			width = outward * (size * 0.21f);
			ribbon.Quad(top - span + width, top - span - width, top + span + width, top + span - width);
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
