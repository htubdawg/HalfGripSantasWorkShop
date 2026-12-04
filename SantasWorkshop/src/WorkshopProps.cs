using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Lets drivers knock roadside presents into the truck's path during combat.</summary>
	internal sealed class WorkshopProps : MonoBehaviour
	{
		private const float Shoulder = TestRoute.HalfWidth + 3f;
		private const float SlideTime = 0.40f;
		private const float DebrisLifetime = 6f;
		private static readonly (Vector3 Center, Vector3 Size)[] Gifts =
		{
			(new Vector3(-0.45f, 1.05f, 0f), new Vector3(3.4f, 2.1f, 3.2f)),
			(new Vector3(-0.7f, 2.85f, 0.25f), new Vector3(2.15f, 1.5f, 2.2f)),
			(new Vector3(1.95f, 0.78f, 0.65f), new Vector3(1.4f, 1.56f, 1.6f)),
		};
		// Fixed spots on the loops (leg, distance from its fork, side). The truck can meet each stack on any lap.
		private static readonly (int Leg, float Local, float Side)[] Locations =
		{
			(CourseLayout.PoleLoop, 760f, -1f),
			(CourseLayout.PoleLoop, 2650f, 1f),
			(CourseLayout.VillageLoop, 1150f, 1f),
			(CourseLayout.VillageLoop, 3700f, -1f),
			(CourseLayout.LakeLoop, 600f, -1f),
			(CourseLayout.LakeLoop, 3500f, 1f),
		};
		private ChasePath path;

		private sealed class Stack
		{
			internal Transform Stand;
			internal readonly Transform[] Boxes = new Transform[Gifts.Length];
			internal Vector3 Inside;
			internal int Leg;
			internal float Local;
			internal float Side;
			internal float Age;
			internal bool Broken;
			internal bool Spent;
		}

		private readonly List<Stack> stacks = new List<Stack>(Locations.Length);
		private readonly List<Material> paint = new List<Material>();
		private Mesh cube;

		internal void Build(ChasePath path, Shader shader)
		{
			Material red = Paint(shader, new Color(0.68f, 0.05f, 0.12f));
			Material green = Paint(shader, new Color(0.06f, 0.54f, 0.3f));
			Material blue = Paint(shader, new Color(0.12f, 0.38f, 0.71f));
			Material gold = Paint(shader, new Color(1f, 0.73f, 0.22f));
			Material snow = Paint(shader, new Color(0.83f, 0.97f, 1f));
			Material[] wraps = { red, green, blue };
			Material[] ribbons = { gold, snow, gold };
			cube = UnitCube();
			this.path = path;
			foreach (var (leg, local, side) in Locations)
			{
				var shoulder = ChasePath.OnLeg(leg, local, Shoulder * side);
				Transform stand = new GameObject("Breakable gift stack").transform;
				stand.SetParent(transform, false);
				stand.SetPositionAndRotation(shoulder.Point, Quaternion.LookRotation(shoulder.Forward));
				var stack = new Stack
				{
					Stand = stand,
					Inside = stand.InverseTransformPoint(ChasePath.OnLeg(leg, local + 10f, 1.4f * side).Point),
					Leg = leg,
					Local = local + 10f,
					Side = side,
				};
				stacks.Add(stack);
				for (int i = 0; i < Gifts.Length; i++)
				{
					var (center, size) = Gifts[i];
					Transform gift = Cube(stand, cube, wraps[i], center, size);
					// The bands sit on a unit cube so the ribbon follows each box as it tumbles.
					Cube(gift, cube, ribbons[i], Vector3.zero, new Vector3(0.16f, 1.025f, 1.025f));
					Cube(gift, cube, ribbons[i], Vector3.zero, new Vector3(1.025f, 1.025f, 0.16f));
					stack.Boxes[i] = gift;
				}
			}
		}

		internal int Aim(Ray ray, ref float reach)
		{
			int target = -1;
			for (int i = 0; i < stacks.Count; i++)
			{
				Stack stack = stacks[i];
				if (stack.Broken)
				{
					continue;
				}
				Ray local = new Ray(stack.Stand.InverseTransformPoint(ray.origin), stack.Stand.InverseTransformDirection(ray.direction));
				foreach (var (center, size) in Gifts)
				{
					if (new Bounds(center, size * 1.025f).IntersectRay(local, out float distance) && distance < reach)
					{
						reach = distance;
						target = i;
					}
				}
			}
			return target;
		}

		internal void Break(int target) => stacks[target].Broken = true;

		internal void Tick(float dt, float truckBefore, BossBrain brain)
		{
			foreach (Stack stack in stacks)
			{
				if (!stack.Broken || stack.Age >= DebrisLifetime)
				{
					continue;
				}
				stack.Age += dt;
				if (stack.Age >= DebrisLifetime)
				{
					stack.Stand.gameObject.SetActive(false);
					continue;
				}
				if (stack.Age <= SlideTime + dt)
				{
					Tumble(stack);
				}
				float distance = stack.Spent || stack.Age < SlideTime ? float.NaN : path.Unrolled(stack.Leg, stack.Local, brain.Distance);
				if (!float.IsNaN(distance) && truckBefore <= distance && brain.Distance >= distance && brain.StunFromDebris())
				{
					stack.Spent = true;
					Mod.Info($"Workshop truck struck gift debris at {distance:0} units.");
				}
			}
		}

		private static void Tumble(Stack stack)
		{
			float t = Mathf.Clamp01(stack.Age / SlideTime);
			float slide = t * (2f - t);
			for (int i = 0; i < stack.Boxes.Length; i++)
			{
				var (center, size) = Gifts[i];
				Vector3 end = stack.Inside + new Vector3(stack.Side * (0.5f + i * 1.6f), size.x * 0.5f, (i - 1) * 3f);
				Transform box = stack.Boxes[i];
				box.localPosition = Vector3.LerpUnclamped(center, end, slide) + Vector3.up * (6f * t * (1f - t));
				box.localRotation = Quaternion.Euler(180f * t, i * 36f * t, stack.Side * 90f * t);
			}
		}

		internal static Transform Cube(Transform parent, Mesh mesh, Material material, Vector3 center, Vector3 size)
		{
			GameObject box = new GameObject("Gift");
			box.transform.SetParent(parent, false);
			box.transform.localPosition = center;
			box.transform.localScale = size;
			box.AddComponent<MeshFilter>().sharedMesh = mesh;
			box.AddComponent<MeshRenderer>().sharedMaterial = material;
			return box.transform;
		}

		internal static Mesh UnitCube()
		{
			var surface = new TestRoute.Surface();
			foreach (Vector3 normal in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
			{
				Vector3 a = (normal.y == 0f ? Vector3.up : Vector3.right) * 0.5f;
				Vector3 b = Vector3.Cross(normal, a);
				Vector3 center = normal * 0.5f;
				surface.Quad(center - a - b, center - a + b, center + a - b, center + a + b);
			}
			var mesh = new Mesh { name = "Workshop gift cube" };
			mesh.SetVertices(surface.Vertices);
			mesh.SetTriangles(surface.Triangles, 0);
			mesh.RecalculateNormals();
			return mesh;
		}

		private Material Paint(Shader shader, Color color)
		{
			Material material = new Material(shader) { color = color };
			material.SetFloat("_Smoothness", 0f);
			material.EnableKeyword("_EMISSION");
			material.SetColor("_EmissionColor", color * 0.17f);
			paint.Add(material);
			return material;
		}

		private void OnDestroy()
		{
			Object.Destroy(cube);
			foreach (Material material in paint)
			{
				Object.Destroy(material);
			}
		}
	}
}
