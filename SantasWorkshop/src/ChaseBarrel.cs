using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Shows the selected lane from wind-up through impact, and resolves one barrel at a time.</summary>
	internal sealed class ChaseBarrel : MonoBehaviour
	{
		private const float AmmoRollTime = 0.9f;
		private const float AmmoRollSpeed = 16f;
		// Owner (2026-12-04): the ammo barrel's 2.35 s fuse sat too long on the road; 1.5 s, then 1 s (2026-12-05). The explosive
		// keeps its dodge time.
		private const float AmmoFuse = 1f;
		private const float ExplosiveFuse = 2.35f;
		private float Fuse => IsAmmo ? AmmoFuse : ExplosiveFuse;
		private const float BlastRadius = BarrelRules.BlastRadius;
		/// <summary>
		/// Owner (2026-12-05): larger barrels. The mesh is built at a 0.75 m drum and shown 1.6 times that: about 1.2 m across and
		/// 1.45 m long, a car's bonnet high when it lies on its side.
		/// </summary>
		private const float Size = 1.6f;
		private const float AmmoHitRadius = 1.7f * Size;
		private const float RollEntryTime = 0.36f;
		private const float RollSpeed = 44f;
		private const float RollDuration = 2.8f;
		/// <summary>Owner (2026-12-05): every barrel is a physics body on the road. The heavy roll stays the heaviest.</summary>
		private const float AttackBarrelMass = 650f;
		private const float RolloutMass = 260f;
		/// <summary>The ammo, explosive and sap rollouts slow to a stop near where the old scripted roll stopped (v0 / damping).</summary>
		private const float RolloutDamping = 2f / AmmoRollTime;
		/// <summary>The rolling radius in game units (the mesh's 1.24 at <see cref="Size"/>).</summary>
		private const float Height = 1.24f * Size;
		private const float MeshRadius = 1.24f;
		private const float LaneWidth = BarrelRules.LaneWidth;

		private ChasePath path;
		private ChaseEffects effects;
		private Material wood, hoops, paint, ammoPaint, explosivePaint, sapPaint;
		private MeshRenderer barrelRenderer, markerRenderer;
		private Material[] attackMaterials, ammoMaterials, fuseMaterials, explosiveMaterials, sapMaterials;
		private Mesh model, strip;
		private Rigidbody barrelBody;
		private CapsuleCollider barrelCollider;
		private Transform barrel, marker;
		private BossBrain.Throw attack;
		private float lane, rollStart, elapsed;
		private float warningStart, warningEnd;
		private Vector3 origin, previous;
		private bool live;

		/// <summary>Whether this machine's fuse blasts hurt cars. A room's follower only shows its blast (the host's reaches its car).</summary>
		internal bool Blasts = true;

		/// <summary>
		/// A room's follower: the barrel's body is the host's (the authority on projectiles), and this machine only plays it back from the
		/// host's states (<see cref="TakeState"/>), as Open World's traffic draws the bodies another machine holds. No collider here: this
		/// machine's car meets the real barrel through its stand-in on the host, and touches or shots on the copy are claims to the host.
		/// </summary>
		internal bool Echo;
		private readonly BodyPlayback playback = new BodyPlayback();

		private static double RealClock => Time.realtimeSinceStartupAsDouble;

		/// <summary>Called when a car on this machine takes the ammo barrel, so the room can clear it everywhere.</summary>
		internal System.Action Taken;
		private bool ammoFullShown;
		private bool ammoRangeShown;
		private bool touchingAmmo;
		private bool fuseLit;
		private bool IsAmmo => attack == BossBrain.Throw.AmmoRoll;
		private bool HasFuse => IsAmmo || attack == BossBrain.Throw.Explosive;
		private bool IsHeavy => attack == BossBrain.Throw.Underhand;
		private float RolloutSpeed => IsAmmo ? AmmoRollSpeed : 32f;
		private float StopDistance => rollStart - 0.5f * RolloutSpeed * AmmoRollTime;

		private Material Warning => attack switch
		{
			BossBrain.Throw.AmmoRoll => ammoPaint,
			BossBrain.Throw.Explosive => explosivePaint,
			BossBrain.Throw.Sap => sapPaint,
			_ => paint
		};

		private Material[] Skin => attack switch
		{
			BossBrain.Throw.AmmoRoll => ammoMaterials,
			BossBrain.Throw.Explosive => explosiveMaterials,
			BossBrain.Throw.Sap => sapMaterials,
			_ => attackMaterials
		};

		internal void Build(ChasePath route, Shader shader, int floorLayer, ChaseEffects chaseEffects)
		{
			path = route;
			effects = chaseEffects;
			wood = Material(shader, new Color(0.63f, 0.24f, 0.08f));
			hoops = Material(shader, new Color(0.18f, 0.23f, 0.29f));
			paint = Material(shader, new Color(1f, 0.59f, 0.04f));
			paint.EnableKeyword("_EMISSION");
			paint.SetColor("_EmissionColor", new Color(0.8f, 0.29f, 0.01f));

			ammoPaint = Material(shader, new Color(0.32f, 0.87f, 1f));
			ammoPaint.EnableKeyword("_EMISSION");
			ammoPaint.SetColor("_EmissionColor", new Color(0.14f, 0.6f, 0.85f));

			model = BarrelMesh();
			attackMaterials = new[] { wood, hoops };
			ammoMaterials = new[] { wood, ammoPaint };
			fuseMaterials = new[] { wood, paint };
			explosivePaint = Glow(shader, new Color(1f, 0.19f, 0.12f));
			sapPaint = Glow(shader, new Color(0.43f, 0.93f, 0.20f));
			explosiveMaterials = new[] { wood, explosivePaint };
			sapMaterials = new[] { wood, sapPaint };
			barrel = Display("Barrel", model, attackMaterials);
			barrelRenderer = barrel.GetComponent<MeshRenderer>();
			int hazardLayer = LayerMask.NameToLayer("DestructibleObject");
			if (hazardLayer >= 0)
			{
				barrel.gameObject.layer = hazardLayer;
			}
			barrel.localScale = Vector3.one * Size;
			// The collider is in the barrel's own (unscaled mesh) units: the transform's scale makes it the shown size.
			barrelCollider = barrel.gameObject.AddComponent<CapsuleCollider>();
			barrelCollider.radius = MeshRadius;
			barrelCollider.height = 3f;
			barrelCollider.includeLayers = (1 << floorLayer) | LayerMask.GetMask("Player", "Enemy");
			barrelCollider.enabled = false;
			barrelBody = barrel.gameObject.AddComponent<Rigidbody>();
			barrelBody.mass = AttackBarrelMass;
			barrelBody.isKinematic = true;
			barrelBody.maxAngularVelocity = 50f;
			barrelBody.linearDamping = 0.12f;
			barrelBody.angularDamping = 0.12f;
			strip = new Mesh { name = "Lane warning" };
			marker = Display("Lane warning", strip, new[] { paint });
			markerRenderer = marker.GetComponent<MeshRenderer>();
		}

		internal void Warn(BossBrain.Throw kind, float playerDistance, float playerSpeed, float lateral, float truckDistance, float truckSpeed)
		{
			attack = kind;
			ammoFullShown = false;
			ammoRangeShown = false;
			touchingAmmo = false;
			lane = Mathf.Clamp(Mathf.Round(lateral / LaneWidth), -1f, 1f) * LaneWidth;
			float windup = BossBrain.UnderhandRelease;
			float rearAtRelease = truckDistance + truckSpeed * windup - 65f;
			markerRenderer.sharedMaterial = Warning;
			if (!IsHeavy)
			{
				Mark(rearAtRelease - 18f, rearAtRelease + 5f);
				return;
			}

			float playerAtRelease = playerDistance + playerSpeed * windup;
			float untilCrossing = Mathf.Clamp((rearAtRelease - playerAtRelease) / (RollSpeed + Mathf.Max(playerSpeed, 0f)), 0.4f, 1.8f);
			float target = rearAtRelease - RollSpeed * untilCrossing;
			Mark(target - 20f, target + 20f);
		}

		internal void Launch(Vector3 release)
		{
			rollStart = path.Project(release) - 5f;
			origin = previous = release;
			fuseLit = false;
			barrel.position = release;
			barrelRenderer.sharedMaterials = Skin;
			barrel.gameObject.SetActive(true);
			if (HasFuse)
			{
				MarkBlast();
			}
			live = true;
			elapsed = 0f;
			playback.Clear();
		}

		internal void Tick(float dt, CarControllerNew player, CarLink link, float playerDistance)
		{
			if (!live)
			{
				return;
			}

			elapsed += dt;
			if (elapsed < RollEntryTime)
			{
				// Scripted from the Yeti's hand down onto the road behind the open rear, clear of the trailer.
				var track = path.Sample(rollStart, lane);
				float entry = Mathf.Clamp01(elapsed / RollEntryTime);
				Vector3 position = Vector3.Lerp(origin, track.Point + Vector3.up * Height, entry);
				if (IsHeavy)
				{
					position += Vector3.up * (4f * entry * (1f - entry));
				}
				barrel.SetPositionAndRotation(position, Quaternion.LookRotation(track.Forward) * Quaternion.Euler(0f, 0f, 90f));
				previous = position;
				return;
			}

			// On the road every barrel is a rigidbody: cars shove it, it rolls where the road takes it, and the fuse, the ammo
			// touch, the blast and the slick all follow where it really is.
			if (Echo)
			{
				PlayBack();
			}
			else if (barrelBody.isKinematic)
			{
				Release();
			}
			Vector3 at = Echo ? barrel.position : barrelBody.position;
			if (IsHeavy)
			{
				if (elapsed >= RollDuration)
				{
					Clear();
				}
			}
			else if (HasFuse)
			{
				TickFuse(player, link, playerDistance, at);
			}
			else if (attack == BossBrain.Throw.Sap && elapsed >= RollEntryTime + AmmoRollTime)
			{
				var (point, forward) = Ground(at);
				Clear();
				effects.Slick(point, forward, false);
			}
			previous = at;
		}

		/// <summary>The road surface under a point and the road's direction there.</summary>
		private (Vector3 Point, Vector3 Forward) Ground(Vector3 at)
		{
			var road = path.Sample(path.Project(at), 0f);
			return (new Vector3(at.x, road.Point.y, at.z), road.Forward);
		}

		private void Release()
		{
			// The barrel is scripted until it clears the trailer. The rigidbody takes over on the road, rolling back toward the
			// pack: the heavy roll keeps its pace, the rollouts slow to a stop like the old scripted roll.
			var track = path.Sample(rollStart, lane);
			float speed = IsHeavy ? RollSpeed : RolloutSpeed;
			barrelBody.position = track.Point + Vector3.up * (Height + 0.08f);
			barrelBody.rotation = Quaternion.LookRotation(track.Forward) * Quaternion.Euler(0f, 0f, 90f);
			barrelBody.mass = IsHeavy ? AttackBarrelMass : RolloutMass;
			barrelBody.linearDamping = IsHeavy ? 0.12f : RolloutDamping;
			barrelBody.angularDamping = IsHeavy ? 0.12f : RolloutDamping;
			barrelCollider.enabled = true;
			barrelBody.isKinematic = false;
			barrelBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
			barrelBody.linearVelocity = -track.Forward * speed;
			barrelBody.angularVelocity = -Vector3.Cross(Vector3.up, track.Forward) * (speed / Height);
		}

		/// <summary>The host's barrel body now, for the room (false while it is still scripted from the hand, or gone).</summary>
		internal bool BodyState(out BodyState state)
		{
			state = default;
			if (!live || Echo || barrelBody.isKinematic)
			{
				return false;
			}
			Vector3 p = barrelBody.position, v = barrelBody.linearVelocity;
			Quaternion q = barrelBody.rotation;
			state = new BodyState
			{
				X = p.x, Y = p.y, Z = p.z, Qx = q.x, Qy = q.y, Qz = q.z, Qw = q.w, Vx = v.x, Vy = v.y, Vz = v.z, Stamp = RealClock,
			};
			return true;
		}

		/// <summary>A follower: the host's barrel body, for the copy's playback.</summary>
		internal void TakeState(BodyState state)
		{
			if (live && Echo)
			{
				playback.Add(state, RealClock);
			}
		}

		/// <summary>A follower's copy on the road: where the host's body is, played back a little behind; held at the drop until a state comes.</summary>
		private void PlayBack()
		{
			if (!playback.Sample(RealClock, out BodyState at))
			{
				return;
			}
			barrel.SetPositionAndRotation(new Vector3(at.X, at.Y, at.Z), new Quaternion(at.Qx, at.Qy, at.Qz, at.Qw));
		}

		private void TickFuse(CarControllerNew player, CarLink link, float playerDistance, Vector3 position)
		{
			if (elapsed >= Fuse)
			{
				if (Blasts)
				{
					AreaBlast.Apply(position, BlastRadius, IsAmmo ? 18f : 26f, 4f, BlastSource.World);
				}
				effects.Explosion(position, Ground(position).Point);
				Clear();
				return;
			}

			bool atAmmo = IsAmmo && link != null && link.hp > 0f && player.rb != null && TouchCar(player, previous, position, AmmoHitRadius);
			if (atAmmo && !touchingAmmo)
			{
				ClaimAmmo(link, playerDistance);
				if (!live)
				{
					return;
				}
			}
			touchingAmmo = atAmmo;
			bool lit = elapsed >= Fuse - 0.85f && (int)(elapsed * 12f) % 2 == 0;
			if (lit != fuseLit)
			{
				fuseLit = lit;
				barrelRenderer.sharedMaterials = lit ? fuseMaterials : Skin;
				markerRenderer.sharedMaterial = lit ? paint : Warning;
			}
		}

		internal bool AimAtAmmo(Ray ray, out float reach)
		{
			reach = 0f;
			if (!live || !IsAmmo)
			{
				return false;
			}
			Vector3 offset = barrel.position - ray.origin;
			float projection = Vector3.Dot(offset, ray.direction);
			float discriminant = AmmoHitRadius * AmmoHitRadius - (offset - projection * ray.direction).sqrMagnitude;
			if (projection <= 0f || discriminant < 0f)
			{
				return false;
			}
			reach = Mathf.Max(0f, projection - Mathf.Sqrt(discriminant));
			return reach < 1000f;
		}

		internal bool AmmoPickup(out float distance, out float targetLane, out float timeLeft)
		{
			distance = StopDistance;
			targetLane = lane;
			timeLeft = AmmoFuse - elapsed;
			return live && IsAmmo;
		}

		internal bool TryAllyPickup(CarControllerNew car, float distance)
		{
			if (!live || !IsAmmo || elapsed < RollEntryTime || car.rb == null ||
				!BarrelRules.CanClaimAmmo(distance, rollStart) || !TouchCar(car, barrel.position, barrel.position, AmmoHitRadius))
			{
				return false;
			}
			Clear();
			Taken?.Invoke();
			return true;
		}

		internal void ClaimAmmo(CarLink link, float playerDistance, Gun gun = null)
		{
			if (!live || !IsAmmo || link == null || link.hp <= 0f)
			{
				return;
			}
			if (!BarrelRules.CanClaimAmmo(playerDistance, rollStart))
			{
				if (!ammoRangeShown)
				{
					ammoRangeShown = true;
					TextController.EnqueueRandomText(0.75f, "GET CLOSER FOR AMMO");
				}
				return;
			}

			int granted = BarrelAmmo.Refill(link, gun, out bool full);
			if (granted > 0)
			{
				Clear();
				Taken?.Invoke();
				Mod.Info($"Ammo barrel refilled {granted} rack slot(s).");
				TextController.EnqueueRandomText(0.75f, Loc.T("Ammo!"));
			}
			else if (full && !ammoFullShown)
			{
				ammoFullShown = true;
				TextController.EnqueueRandomText(0.75f, Loc.T("Ammo already full"));
			}
		}

		private static bool TouchCar(CarControllerNew player, Vector3 a, Vector3 b, float radius)
		{
			Vector3 center = player.rb.worldCenterOfMass;
			Vector3 axle = player.transform.forward * 4.5f;
			// Compare to the car's longitudinal segment so the same lane is hittable at the nose and tail.
			Vector3 contact = center + axle * Mathf.Clamp(Vector3.Dot((a + b) * 0.5f - center, axle) / axle.sqrMagnitude, -1f, 1f);
			Vector3 span = b - a;
			float t = span.sqrMagnitude > 0.001f ? Mathf.Clamp01(Vector3.Dot(contact - a, span) / span.sqrMagnitude) : 0f;
			Vector3 delta = contact - (a + t * span);
			return Mathf.Abs(delta.y) <= 3.2f && new Vector2(delta.x, delta.z).sqrMagnitude <= (radius + 2f) * (radius + 2f);
		}

		internal void Clear()
		{
			live = false;
			barrelCollider.enabled = false;
			if (!barrelBody.isKinematic)
			{
				barrelBody.collisionDetectionMode = CollisionDetectionMode.Discrete;
				barrelBody.isKinematic = true;
			}
			barrel.gameObject.SetActive(false);
			marker.gameObject.SetActive(false);
		}

		private void MarkBlast()
		{
			warningStart = StopDistance - BlastRadius;
			warningEnd = StopDistance + BlastRadius;
			var rest = path.Sample(StopDistance, lane);
			Vector3 center = rest.Point + Vector3.up * 0.09f;
			Vector3 right = Vector3.Cross(Vector3.up, rest.Forward);
			TestRoute.Surface circle = new TestRoute.Surface();
			const int sides = 20;
			float inside = BlastRadius - 0.8f;
			for (int i = 0; i < sides; i++)
			{
				float a = i * 2f * Mathf.PI / sides;
				float b = (i + 1) * 2f * Mathf.PI / sides;
				Vector3 first = rest.Forward * Mathf.Sin(a) + right * Mathf.Cos(a);
				Vector3 second = rest.Forward * Mathf.Sin(b) + right * Mathf.Cos(b);
				circle.Quad(center + first * inside, center + first * BlastRadius,
					center + second * inside, center + second * BlastRadius);
			}
			markerRenderer.sharedMaterial = Warning;
			SetMarker(circle);
		}

		internal void WarnSlick(float target, float targetLane)
		{
			lane = targetLane;
			markerRenderer.sharedMaterial = ammoPaint;
			Mark(target - 13f, target + 13f);
		}

		internal void EndWarning() => marker.gameObject.SetActive(false);

		internal bool WarnsLane(float start, float end, float offset) => marker.gameObject.activeSelf &&
			end >= warningStart && start <= warningEnd && Mathf.Abs(offset - lane) < 7f;

		private void Mark(float start, float end)
		{
			warningStart = start;
			warningEnd = end;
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
			SetMarker(outline);
		}

		private void SetMarker(TestRoute.Surface surface)
		{
			strip.Clear();
			strip.SetVertices(surface.Vertices);
			strip.SetTriangles(surface.Triangles, 0);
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

		private static Material Glow(Shader shader, Color color)
		{
			Material material = Material(shader, color);
			material.EnableKeyword("_EMISSION");
			material.SetColor("_EmissionColor", color * 0.7f);
			return material;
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
			float[] radii = { 1f, 1.06f, 1.19f, 1.19f, MeshRadius, 1.19f, 1.19f, 1.06f, 1f };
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
			Object.Destroy(ammoPaint);
			Object.Destroy(explosivePaint);
			Object.Destroy(sapPaint);
		}
	}
}
