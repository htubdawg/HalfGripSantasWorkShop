using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Shows the selected lane from wind-up through impact, and resolves one barrel at a time.</summary>
	internal sealed class ChaseBarrel : MonoBehaviour
	{
		internal const float FlightTime = 0.95f;
		private const float RollEntryTime = 0.36f;
		private const float RollSpeed = 44f;
		private const float RollDuration = 2.8f;
		private const float Height = 1.24f;
		private const float LaneWidth = 11f;

		private ChasePath path;
		private Material wood, hoops, paint;
		private Mesh model, strip;
		private Transform barrel, marker;
		private BossBrain.Throw attack;
		private float lane, target, rollStart, elapsed;
		private Vector3 origin, previous;
		private bool airborne;

		internal void Build(ChasePath route, Shader shader)
		{
			path = route;
			wood = Material(shader, new Color(0.63f, 0.24f, 0.08f));
			hoops = Material(shader, new Color(0.18f, 0.23f, 0.29f));
			paint = Material(shader, new Color(1f, 0.59f, 0.04f));
			paint.EnableKeyword("_EMISSION");
			paint.SetColor("_EmissionColor", new Color(0.8f, 0.29f, 0.01f));

			model = BarrelMesh();
			barrel = Display("Barrel", model, new[] { wood, hoops });
			strip = new Mesh { name = "Lane warning" };
			marker = Display("Lane warning", strip, new[] { paint });
		}

		internal void Warn(BossBrain.Throw kind, float playerDistance, float playerSpeed, float lateral, float truckDistance, float truckSpeed)
		{
			attack = kind;
			lane = Mathf.Clamp(Mathf.Round(lateral / LaneWidth), -1f, 1f) * LaneWidth;
			float windup = BossBrain.ReleaseTime(kind);
			if (kind == BossBrain.Throw.Overhand)
			{
				float predicted = playerDistance + Mathf.Max(0f, playerSpeed) * (windup + FlightTime);
				// Bound the truck's wind-up travel using its maximum braking so the marker stays put.
				float brakeTime = Mathf.Min(windup, truckSpeed / BossBrain.ChaseBraking);
				float minimumTravel = truckSpeed * brakeTime - 0.5f * BossBrain.ChaseBraking * brakeTime * brakeTime;
				target = Mathf.Min(predicted, truckDistance + minimumTravel - 69f);
				Mark(target - 10f, target + 10f);
			}
			else
			{
				float rearAtRelease = truckDistance + truckSpeed * windup - 60f;
				float playerAtRelease = playerDistance + playerSpeed * windup;
				float untilCrossing = Mathf.Clamp((rearAtRelease - playerAtRelease) / (RollSpeed + Mathf.Max(playerSpeed, 0f)), 0.4f, 1.8f);
				target = rearAtRelease - RollSpeed * untilCrossing;
				Mark(target - 20f, target + 20f);
			}
		}

		internal void Launch(Vector3 release, float truckDistance)
		{
			rollStart = truckDistance - 65f;
			origin = previous = release;
			barrel.position = release;
			barrel.gameObject.SetActive(true);
			airborne = true;
			elapsed = 0f;
		}

		internal void Tick(float dt, CarControllerNew player, CarLink link)
		{
			if (!airborne)
			{
				return;
			}

			elapsed += dt;
			Vector3 position;
			if (attack == BossBrain.Throw.Overhand)
			{
				var spot = path.Sample(target, lane);
				Vector3 landing = spot.Point + Vector3.up * Height;
				float t = Mathf.Clamp01(elapsed / FlightTime);
				position = Vector3.Lerp(origin, landing, t) + Vector3.up * (56f * t * (1f - t));
				barrel.SetPositionAndRotation(position, Quaternion.Euler(680f * elapsed, 135f * elapsed, 30f));
				if (elapsed >= FlightTime)
				{
					Vector3 right = Vector3.Cross(Vector3.up, spot.Forward);
					Vector3 delta = player.transform.position - landing;
					if (Mathf.Abs(Vector3.Dot(delta, right)) < 6f)
					{
						Impact(player, link, position, position, 10f, 24f);
					}
					Clear();
				}
			}
			else
			{
				var track = path.Sample(rollStart - Mathf.Max(0f, elapsed - RollEntryTime) * RollSpeed, lane);
				Vector3 rolling = track.Point + Vector3.up * Height;
				float t = Mathf.Clamp01(elapsed / RollEntryTime);
				position = Vector3.Lerp(origin, rolling, t) + Vector3.up * (4f * t * (1f - t));
				// The barrel lies with its axis across the lane. Rotate around that axis as it rolls.
				barrel.SetPositionAndRotation(position, Quaternion.LookRotation(track.Forward) *
					Quaternion.Euler(-elapsed * RollSpeed / Height * Mathf.Rad2Deg, 0f, 90f));
				if (Impact(player, link, previous, position, 1.7f, 16f) || elapsed >= RollDuration)
				{
					Clear();
				}
			}
			previous = position;
		}

		private static bool Impact(CarControllerNew player, CarLink link, Vector3 a, Vector3 b, float radius, float damage)
		{
			Rigidbody body = player.rb;
			if (body == null || link == null || link.hp <= 0f)
			{
				return false;
			}
			Vector3 center = body.worldCenterOfMass;
			Vector3 axle = player.transform.forward * 4.5f;
			// Compare to the car's longitudinal segment so the same lane is hittable at the nose and tail.
			Vector3 contact = center + axle * Mathf.Clamp(Vector3.Dot((a + b) * 0.5f - center, axle) / axle.sqrMagnitude, -1f, 1f);
			Vector3 span = b - a;
			float t = span.sqrMagnitude > 0.001f ? Mathf.Clamp01(Vector3.Dot(contact - a, span) / span.sqrMagnitude) : 0f;
			Vector3 delta = contact - (a + t * span);
			if (Mathf.Abs(delta.y) > 3.2f || new Vector2(delta.x, delta.z).sqrMagnitude > (radius + 2f) * (radius + 2f))
			{
				return false;
			}
			Vector3 push = delta;
			push.y = 0f;
			body.AddForce(10f * push.normalized + Vector3.up * 5f, ForceMode.VelocityChange);
			link.TakeCrashDamage(damage);
			return true;
		}

		internal void Clear()
		{
			airborne = false;
			barrel.gameObject.SetActive(false);
			marker.gameObject.SetActive(false);
		}

		private void Mark(float start, float end)
		{
			TestRoute.Surface outline = new TestRoute.Surface();
			for (int i = 0; i < 8; i++)
			{
				float a = Mathf.Lerp(start, end, i / 8f);
				float b = Mathf.Lerp(start, end, (i + 1) / 8f);
				Stripe(outline, a, b, lane - 4.8f, lane - 3.95f);
				Stripe(outline, a, b, lane + 3.95f, lane + 4.8f);
			}
			Stripe(outline, start, start + 0.9f, lane - 4.8f, lane + 4.8f);
			Stripe(outline, end - 0.9f, end, lane - 4.8f, lane + 4.8f);
			strip.Clear();
			strip.SetVertices(outline.Vertices);
			strip.SetTriangles(outline.Triangles, 0);
			strip.RecalculateNormals();
			marker.gameObject.SetActive(true);
		}

		private void Stripe(TestRoute.Surface surface, float a, float b, float left, float right)
		{
			// Surface.Quad expects its first edge to go from the right side to the left.
			Vector3 lift = Vector3.up * 0.09f;
			surface.Quad(path.Sample(a, left).Point + lift, path.Sample(a, right).Point + lift,
				path.Sample(b, left).Point + lift, path.Sample(b, right).Point + lift);
		}

		private Transform Display(string name, Mesh mesh, Material[] materials)
		{
			GameObject display = new GameObject(name);
			display.transform.SetParent(transform, false);
			display.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = display.AddComponent<MeshRenderer>();
			renderer.sharedMaterials = materials;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			display.SetActive(false);
			return display.transform;
		}

		private static Material Material(Shader shader, Color color)
		{
			Material material = new Material(shader) { color = color };
			material.SetFloat("_Smoothness", 0.08f);
			return material;
		}

		// Twelve staves with a rounded profile, recessed dark bands and flat lids.
		private static Mesh BarrelMesh()
		{
			const int sides = 12;
			float[] heights = { -1.5f, -1.38f, -1.10f, -0.96f, 0f, 0.96f, 1.10f, 1.38f, 1.5f };
			float[] radii = { 1f, 1.06f, 1.19f, 1.19f, Height, 1.19f, 1.19f, 1.06f, 1f };
			var vertices = new List<Vector3>();
			var staves = new List<int>();
			var bands = new List<int>();
			Vector3 Ring(int ring, int side)
			{
				float angle = Mathf.PI * 2f * side / sides;
				return new Vector3(Mathf.Cos(angle) * radii[ring], heights[ring], Mathf.Sin(angle) * radii[ring]);
			}
			for (int i = 0; i < sides; i++)
			{
				for (int j = 0; j < heights.Length - 1; j++)
				{
					int v = vertices.Count;
					vertices.Add(Ring(j, i));
					vertices.Add(Ring(j + 1, i));
					vertices.Add(Ring(j, i + 1));
					vertices.Add(Ring(j + 1, i + 1));
					var triangles = j == 2 || j == 5 ? bands : staves;
					triangles.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
				}
				int cap = vertices.Count;
				int top = heights.Length - 1;
				vertices.Add(new Vector3(0f, heights[0], 0f));
				vertices.Add(Ring(0, i));
				vertices.Add(Ring(0, i + 1));
				vertices.Add(new Vector3(0f, heights[top], 0f));
				vertices.Add(Ring(top, i + 1));
				vertices.Add(Ring(top, i));
				staves.AddRange(new[] { cap, cap + 1, cap + 2, cap + 3, cap + 4, cap + 5 });
			}

			Mesh mesh = new Mesh { name = "Yeti barrel", subMeshCount = 2 };
			mesh.SetVertices(vertices);
			mesh.SetTriangles(staves, 0);
			mesh.SetTriangles(bands, 1);
			mesh.RecalculateNormals();
			return mesh;
		}

		private void OnDestroy()
		{
			Object.Destroy(model);
			Object.Destroy(strip);
			Object.Destroy(wood);
			Object.Destroy(hoops);
			Object.Destroy(paint);
		}
	}
}
