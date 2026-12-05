using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>
	/// The roof Yeti's ice magic (owner, 2026-12-05): a frost bolt thrown at a lane (a car caught gets a frosted view and the ice grip)
	/// and short ice walls across one or two lanes behind the truck (a car that drives into one shatters it and is hurt and slowed).
	/// Each machine shows them from the host's attack cue and settles them for its own cars, as the snow cloud and ice slick are.
	/// </summary>
	internal sealed class RoofMagic : MonoBehaviour
	{
		internal const float BoltFlight = 0.65f;
		internal const float BoltWidth = 12f, BoltDepth = 38f;
		private const float BoltSize = 2.2f;
		private const float FrostSeconds = 3f;
		/// <summary>A wall block: most of a lane wide, a car's roof high and a car's width deep (game units).</summary>
		internal const float BlockWidth = 10.5f, BlockDepth = 4.5f;
		private const float BlockHeight = 9f;
		private const float WallRise = 0.25f, WallLife = 6f, WallSink = 0.5f;
		private const float WallDamage = 10f * BossBrain.AttackDamageScale;

		private readonly List<Object> assets = new List<Object>();
		private readonly List<Block> blocks = new List<Block>(4);
		private ChaseEffects effects;
		private ChasePath path;
		private Transform bolt;
		private Vector3 boltFrom, boltTo, boltForward;
		private float boltAge = -1f;
		internal bool BoltInFlight => boltAge >= 0f;
		private Mesh slab;
		private Material ice;

		private sealed class Block
		{
			internal Transform Shape;
			internal Vector3 Center, Forward;
			internal float Distance, Lane, Age;
			internal bool Broken;
		}

		internal void Build(Shader shader, ChaseEffects chaseEffects, ChasePath route)
		{
			effects = chaseEffects;
			path = route;
			ice = effects.Paint(shader, new Color(0.62f, 0.86f, 0.98f), 0.35f);
			Material glow = effects.Paint(shader, new Color(0.55f, 0.92f, 1f), 2.2f);
			slab = Box();
			bolt = Shape("Frost bolt", slab, glow);
			bolt.localScale = Vector3.one * BoltSize;
			bolt.gameObject.SetActive(false);
		}

		/// <summary>The bolt flies to the marked lane, where the driver's position is checked on impact.</summary>
		internal void Bolt(Vector3 from, float distance, float lane)
		{
			boltFrom = from;
			var target = path.Sample(distance, lane);
			boltTo = target.Point + Vector3.up * 2f;
			boltForward = target.Forward;
			boltAge = 0f;
			bolt.position = from;
			bolt.gameObject.SetActive(true);
		}

		/// <summary>Ice walls rise across <paramref name="lanes"/> at <paramref name="distance"/> along the road.</summary>
		internal void Wall(float distance, IReadOnlyList<float> lanes)
		{
			foreach (float lane in lanes)
			{
				var at = path.Sample(distance, lane);
				Block block = new Block
				{
					Shape = Shape("Ice wall", slab, ice), Center = at.Point, Forward = at.Forward, Distance = distance, Lane = lane,
				};
				block.Shape.localScale = new Vector3(BlockWidth, 0.01f, BlockDepth);
				block.Shape.SetPositionAndRotation(at.Point, Quaternion.LookRotation(at.Forward));
				blocks.Add(block);
			}
		}

		/// <summary>Is a stretch of a lane blocked by a standing wall? (The AI steer round it as round a marked lane.)</summary>
		internal bool Blocks(float start, float end, float lane)
		{
			foreach (Block block in blocks)
			{
				if (!block.Broken && block.Distance >= start - BlockDepth && block.Distance <= end + BlockDepth &&
					Mathf.Abs(block.Lane - lane) <= BlockWidth * 0.5f + 3.9f)
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>Moves the bolt and walls; cars driven on this machine that meet a wall shatter it.</summary>
		internal void Tick(float dt, CarControllerNew player, CarLink link, IReadOnlyList<EnemyController> ais)
		{
			if (BoltInFlight)
			{
				boltAge += dt;
				float s = Mathf.Clamp01(boltAge / BoltFlight);
				bolt.position = Vector3.Lerp(boltFrom, boltTo, s) + Vector3.up * (4f * s * (1f - s) * 3f);
				bolt.Rotate(400f * dt, 650f * dt, 0f, Space.Self);
				if (s >= 1f)
				{
					boltAge = -1f;
					bolt.gameObject.SetActive(false);
					effects.IcePound(boltTo);
					if (player != null && link != null && link.hp > 0f && player.rb != null && !player.rb.isKinematic)
					{
						Vector3 driver = player.rb.worldCenterOfMass;
						Vector3 offset = driver - boltTo;
						Vector3 right = Vector3.Cross(Vector3.up, boltForward);
						if (Mathf.Abs(Vector3.Dot(offset, boltForward)) <= BoltDepth * 0.5f &&
							Mathf.Abs(Vector3.Dot(offset, right)) <= BoltWidth * 0.5f && Mathf.Abs(offset.y) <= 4f)
						{
							effects.FrostHit(driver, FrostSeconds);
							TextController.EnqueueRandomText(0.7f, "FROZEN!");
						}
					}
				}
			}
			for (int i = blocks.Count - 1; i >= 0; i--)
			{
				Block block = blocks[i];
				block.Age += dt;
				if (block.Age >= WallLife + WallSink)
				{
					Object.Destroy(block.Shape.gameObject);
					blocks.RemoveAt(i);
					continue;
				}
				if (block.Broken)
				{
					continue;
				}
				float rise = Mathf.Clamp01(block.Age / WallRise) * (1f - Mathf.Clamp01((block.Age - WallLife) / WallSink));
				block.Shape.localScale = new Vector3(BlockWidth, Mathf.Max(0.01f, BlockHeight * rise), BlockDepth);
				if (rise < 0.5f)
				{
					continue;
				}
				if (player != null && link != null && link.hp > 0f && Meets(block, player, 4.5f, 2.6f))
				{
					Break(block, player, link, null);
					continue;
				}
				if (ais == null)
				{
					continue;
				}
				foreach (EnemyController ai in ais)
				{
					CarControllerNew car = ai != null && ai.alive ? ai.carController : null;
					// The AI's cars are drawn half as big again as the player's.
					if (car != null && Meets(block, car, 7f, 3.9f))
					{
						Break(block, car, null, ai);
						break;
					}
				}
			}
		}

		private static bool Meets(Block block, CarControllerNew car, float halfLength, float halfWidth)
		{
			if (car.rb == null || car.rb.isKinematic)
			{
				return false;
			}
			Vector3 offset = car.rb.worldCenterOfMass - block.Center;
			if (offset.y < -2f || offset.y > BlockHeight + 2f)
			{
				return false;
			}
			Vector3 right = Vector3.Cross(Vector3.up, block.Forward);
			// The car's footprint along and across the road, whatever its heading, against the block's.
			Vector3 forward = car.transform.forward;
			float along = Mathf.Abs(Vector3.Dot(forward, block.Forward)) * halfLength + Mathf.Abs(Vector3.Dot(forward, right)) * halfWidth;
			float across = Mathf.Abs(Vector3.Dot(forward, right)) * halfLength + Mathf.Abs(Vector3.Dot(forward, block.Forward)) * halfWidth;
			return Mathf.Abs(Vector3.Dot(offset, block.Forward)) <= BlockDepth * 0.5f + along &&
				Mathf.Abs(Vector3.Dot(offset, right)) <= BlockWidth * 0.5f + across;
		}

		private void Break(Block block, CarControllerNew car, CarLink link, EnemyController ai)
		{
			block.Broken = true;
			block.Age = Mathf.Max(block.Age, WallLife + WallSink - 0.05f);
			block.Shape.gameObject.SetActive(false);
			effects.Shatter(block.Center + Vector3.up * (BlockHeight * 0.5f));
			if (link != null)
			{
				link.TakeCrashDamage(WallDamage);
				TextController.EnqueueRandomText(0.6f, "ICE WALL!");
			}
			else
			{
				ai.TakeDamage(WallDamage, block.Center, -block.Forward, DamageMarkKind.Impact, -1f, null, true);
			}
			Vector3 velocity = car.rb.linearVelocity;
			Vector3 flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
			car.rb.linearVelocity = velocity - flat * 0.4f;
		}

		internal void Clear()
		{
			boltAge = -1f;
			if (bolt != null)
			{
				bolt.gameObject.SetActive(false);
			}
			foreach (Block block in blocks)
			{
				Object.Destroy(block.Shape.gameObject);
			}
			blocks.Clear();
		}

		private Transform Shape(string name, Mesh mesh, Material material)
		{
			GameObject shape = new GameObject(name);
			shape.transform.SetParent(transform, false);
			shape.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = shape.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			return shape.transform;
		}

		/// <summary>A unit block standing on its base (y 0 to 1), so scaling its height raises it from the road.</summary>
		private Mesh Box()
		{
			Mesh mesh = new Mesh { name = "Ice block" };
			var v = new List<Vector3>();
			var t = new List<int>();
			Vector3[] c =
			{
				new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 1f, -0.5f), new Vector3(-0.5f, 1f, -0.5f),
				new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 1f, 0.5f), new Vector3(-0.5f, 1f, 0.5f),
			};
			// Unity's front faces are clockwise seen from outside.
			int[][] faces = { new[] { 0, 3, 2, 1 }, new[] { 5, 6, 7, 4 }, new[] { 4, 7, 3, 0 }, new[] { 1, 2, 6, 5 }, new[] { 3, 7, 6, 2 }, new[] { 4, 0, 1, 5 } };
			foreach (int[] f in faces)
			{
				int start = v.Count;
				foreach (int index in f)
				{
					v.Add(c[index]);
				}
				t.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
			}
			mesh.SetVertices(v);
			mesh.SetTriangles(t, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			assets.Add(mesh);
			return mesh;
		}

		private void OnDestroy()
		{
			foreach (Object asset in assets)
			{
				if (asset != null)
				{
					Object.Destroy(asset);
				}
			}
		}
	}
}
