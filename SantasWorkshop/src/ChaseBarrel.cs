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
		// Owner (2026-12-04): the ammo barrel's 2.35 s fuse sat too long on the road; 1.5 s, then 1 s (2026-12-05). Owner
		// (2026-12-05): the explosive "barely does anything because the fuse is too long": 1 s as well, and it goes off when a car
		// touches it (TouchCars).
		private const float AmmoFuse = 1f;
		private const float ExplosiveFuse = 1f;
		// Give a remote holder time to report its first trigger before the host resolves a silent holder's fuse.
		private const float BurstReportGrace = 0.6f;
		/// <summary>What the heavy roll does to a car it hits (crash damage, and the jolt in units/s).</summary>
		private const float HeavyDamage = 14f, HeavyJolt = 7f;
		private float Fuse => IsAmmo ? AmmoFuse : ExplosiveFuse;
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
		/// <summary>The ammo, explosive and ice rollouts slow to a stop near where the old scripted roll stopped (v0 / damping).</summary>
		private const float RolloutDamping = 2f / AmmoRollTime;
		/// <summary>The rolling radius in game units (the mesh's 1.24 at <see cref="Size"/>).</summary>
		private const float Height = 1.24f * Size;
		private const float MeshRadius = 1.24f;
		private const float LaneWidth = BarrelRules.LaneWidth;

		private ChasePath path;
		private ChaseEffects effects;
		private Material wood, hoops, paint, ammoPaint, explosivePaint, iceBarrelPaint;
		private MeshRenderer barrelRenderer, markerRenderer;
		private Material[] attackMaterials, ammoMaterials, fuseMaterials, explosiveMaterials, iceBarrelMaterials;
		private Mesh model, strip;
		private Rigidbody barrelBody;
		private CapsuleCollider barrelCollider;
		private Transform barrel, marker;
		private BossBrain.Throw attack;
		private float lane, rollStart, elapsed;
		private float warningStart, warningEnd;
		private float warningHalfWidth;
		private float warningOtherLane = float.NaN;
		private Vector3 origin, previous;
		private bool live;

		/// <summary>
		/// In a room the barrel is one physics body on one machine, as Open World's physics cars are: the machine holding it simulates it
		/// and sends its states (<see cref="BodyState"/>); every other machine draws a kinematic copy played back from them
		/// (<see cref="TakeState"/>), solid, so it pushes and is met as another player's car is. A machine whose car is about to touch the
		/// copy takes the body a moment before (<see cref="AboutToTouch"/>, Open World's contact physics), so every car meets a real barrel.
		/// The host holds it from the throw and settles takes and timed bursts (<see cref="BossRoom.BarrelHold"/>).
		/// </summary>
		internal bool Room;
		/// <summary>This machine's and the room host's ids (<c>Net.LocalId</c>, <c>Net.HostId</c>).</summary>
		internal ulong Local, Host;
		private readonly BossRoom.BarrelHold hold = new BossRoom.BarrelHold();
		private readonly BodyPlayback playback = new BodyPlayback();
		private bool released;
		private Vector3 coastVelocity;
		private float coastLeft;

		/// <summary>This machine simulates the barrel (alone always).</summary>
		internal bool Holding => !Room || hold.Holder == Local;
		internal int Seq => hold.Seq;
		internal int Takes => hold.Takes;
		internal ulong Holder => hold.Holder;

		private static double RealClock => Time.realtimeSinceStartupAsDouble;

		/// <summary>Called when a car on this machine takes the ammo barrel, so the room can clear it everywhere.</summary>
		internal System.Action Taken;
		/// <summary>Report the first trigger to the host, or publish the host's settled burst.</summary>
		internal System.Action<BossRoom.BurstKind, Vector3> Burst;
		/// <summary>An AI teammate's car touched the ammo barrel: true if that teammate took it (not full).</summary>
		internal System.Func<CarControllerNew, bool> AllyTouchedAmmo;
		private readonly List<CarControllerNew> struck = new List<CarControllerNew>(8);
		// Where the next ammo barrel is expected to stop, from the wind-up, so a teammate can set off before the throw.
		private float expectedStop = float.NaN;
		private bool ammoFullShown;
		private bool ammoRangeShown;
		private bool touchingAmmo;
		private bool fuseLit;
		private bool takePending, burstSent;
		private Vector3? burstAt;
		private bool IsAmmo => attack == BossBrain.Throw.AmmoRoll;
		private bool HasFuse => IsAmmo || attack == BossBrain.Throw.Explosive;
		private bool IsTimedOffense => attack is BossBrain.Throw.Explosive or BossBrain.Throw.IceBarrel;
		private BossRoom.BurstKind OffensiveBurst => attack == BossBrain.Throw.IceBarrel ? BossRoom.BurstKind.Slick : BossRoom.BurstKind.Blast;
		private float BlastRadius => IsAmmo ? BarrelRules.AmmoBlastRadius : BarrelRules.RedBlastRadius;
		private bool IsHeavy => attack == BossBrain.Throw.Underhand;
		private float RolloutSpeed => IsAmmo ? AmmoRollSpeed : 32f;
		private float StopDistance => rollStart - 0.5f * RolloutSpeed * AmmoRollTime;

		internal static readonly Color IceBlue = new Color(0.58f, 0.88f, 1f);

		private Material Warning => attack switch
		{
			BossBrain.Throw.AmmoRoll => ammoPaint,
			BossBrain.Throw.Explosive => explosivePaint,
			BossBrain.Throw.IceBarrel => iceBarrelPaint,
			_ => paint
		};

		private Material[] Skin => attack switch
		{
			BossBrain.Throw.AmmoRoll => ammoMaterials,
			BossBrain.Throw.Explosive => explosiveMaterials,
			BossBrain.Throw.IceBarrel => iceBarrelMaterials,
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

			ammoPaint = Material(shader, new Color(0.10f, 0.32f, 0.91f));
			ammoPaint.EnableKeyword("_EMISSION");
			ammoPaint.SetColor("_EmissionColor", new Color(0.055f, 0.17f, 0.70f));

			model = BarrelMesh();
			attackMaterials = new[] { wood, hoops };
			ammoMaterials = new[] { wood, ammoPaint };
			fuseMaterials = new[] { wood, paint };
			explosivePaint = Glow(shader, new Color(1f, 0.19f, 0.12f));
			iceBarrelPaint = Glow(shader, IceBlue);
			explosiveMaterials = new[] { wood, explosivePaint };
			iceBarrelMaterials = new[] { wood, iceBarrelPaint };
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
			if (kind == BossBrain.Throw.Explosive)
			{
				lane = BarrelRules.RedBlastLane(lane, lateral);
			}
			float windup = BossBrain.UnderhandRelease;
			float rearAtRelease = truckDistance + truckSpeed * windup - 65f;
			markerRenderer.sharedMaterial = Warning;
			struck.Clear();
			expectedStop = IsAmmo ? rearAtRelease - 5f - 0.5f * RolloutSpeed * AmmoRollTime : float.NaN;
			if (kind == BossBrain.Throw.Explosive)
			{
				MarkBlast(rearAtRelease - 5f - 0.5f * RolloutSpeed * AmmoRollTime);
				return;
			}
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

		internal void Launch(Vector3 release, int seq)
		{
			hold.Begin(seq, Room ? Host : Local);
			released = false;
			takePending = burstSent = false;
			burstAt = null;
			coastLeft = 0f;
			rollStart = path.Project(release) - 5f;
			expectedStop = float.NaN;
			origin = previous = release;
			fuseLit = false;
			barrel.position = release;
			barrelRenderer.sharedMaterials = Skin;
			barrel.gameObject.SetActive(true);
			if (HasFuse)
			{
				MarkBlast(StopDistance);
			}
			live = true;
			elapsed = 0f;
			playback.Clear();
		}

		internal void Tick(float dt, CarControllerNew player, CarLink link, float playerDistance, IReadOnlyList<EnemyController> ais)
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
			SyncHolding();
			if (!Holding)
			{
				PlayBack(dt);
			}
			Vector3 at = Holding ? barrelBody.position : barrel.position;
			if (IsHeavy)
			{
				if (elapsed >= RollDuration)
				{
					Clear();
				}
			}
			else if (IsAmmo)
			{
				TickAmmo(player, link, playerDistance, at);
			}
			TouchCars(player, link, ais);
			if (live && IsTimedOffense)
			{
				TickOffensive(at);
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

		/// <summary>
		/// The body on the machine holding it, a solid kinematic copy elsewhere: the body made from the copy where it is (at the newest
		/// state's velocity, or still coasting) when the barrel is taken here, and the copy from the body when another machine takes it
		/// (Open World's <c>TrafficBody.FromRemote</c> and <c>ToRemote</c>).
		/// </summary>
		private void SyncHolding()
		{
			if (Holding)
			{
				if (!released)
				{
					released = true;
					Release();
				}
				else if (barrelBody.isKinematic)
				{
					FromRemote();
				}
				return;
			}
			if (!released)
			{
				// The drop is over: a solid copy on the road, waiting for the holder's states.
				released = true;
				var track = path.Sample(rollStart, lane);
				coastVelocity = -track.Forward * (IsHeavy ? RollSpeed : RolloutSpeed);
				coastLeft = (float)BodyPlayback.Coast;
				barrelCollider.enabled = true;
			}
			else if (!barrelBody.isKinematic)
			{
				ToRemote();
			}
		}

		private void FromRemote()
		{
			Vector3 velocity = coastLeft > 0f ? coastVelocity : Vector3.zero;
			if (playback.Count > 0)
			{
				BodyState newest = playback.Newest;
				velocity = new Vector3(newest.Vx, newest.Vy, newest.Vz);
			}
			barrelBody.position = barrel.position;
			barrelBody.rotation = barrel.rotation;
			barrelBody.mass = IsHeavy ? AttackBarrelMass : RolloutMass;
			barrelBody.linearDamping = IsHeavy ? 0.12f : RolloutDamping;
			barrelBody.angularDamping = IsHeavy ? 0.12f : RolloutDamping;
			barrelCollider.enabled = true;
			barrelBody.isKinematic = false;
			barrelBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
			barrelBody.linearVelocity = velocity;
			Vector3 flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
			barrelBody.angularVelocity = flat.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, flat) * (1f / Height) : Vector3.zero;
			playback.Clear();
			coastLeft = 0f;
		}

		private void ToRemote()
		{
			coastVelocity = barrelBody.linearVelocity;
			coastLeft = (float)BodyPlayback.Coast;
			barrelBody.collisionDetectionMode = CollisionDetectionMode.Discrete;
			barrelBody.isKinematic = true;
			playback.Clear();
		}

		/// <summary>
		/// Is this machine's car <paramref name="car"/>, swept along its velocity for a moment, about to touch the copy? Open World's
		/// contact test (<see cref="BarrelRules.Sweeps"/>) against the barrel's box: its length along its axis, its width across.
		/// </summary>
		internal bool AboutToTouch(CarControllerNew car)
		{
			if (!Room || Holding || !live || !released || car == null || car.rb == null || car.rb.isKinematic)
			{
				return false;
			}
			Vector3 p = car.rb.position, v = car.rb.linearVelocity, f = car.transform.forward;
			Vector3 at = barrel.position;
			if (Mathf.Abs(at.y - p.y) > 8f)
			{
				return false;
			}
			float fl = Mathf.Sqrt(f.x * f.x + f.z * f.z);
			Vector3 axis = barrel.up;
			float al = Mathf.Sqrt(axis.x * axis.x + axis.z * axis.z);
			if (fl < 1e-3f)
			{
				return false;
			}
			double hx = al > 1e-3f ? axis.x / al : 1.0, hz = al > 1e-3f ? axis.z / al : 0.0;
			double radius = MeshRadius * Size, half = Mathf.Max(1.5f * Size * al, MeshRadius * Size);
			return BarrelRules.Sweeps(p.x, p.z, f.x / fl, f.z / fl, BarrelRules.CarHalfLength, BarrelRules.CarHalfWidth, v.x, v.z,
				BarrelRules.TouchAhead, BarrelRules.TouchExtra, at.x, at.z, hx, hz, half, radius, BarrelRules.TouchMargin);
		}

		/// <summary>This machine takes the body now (provisional until the host's word, which a follower that lost the race follows).</summary>
		internal void TakeHere()
		{
			takePending = true;
			hold.Holder = Local;
			SyncHolding();
		}

		/// <summary>The host: machine <paramref name="who"/> claims take <paramref name="take"/>; true if it won (then tell the room).</summary>
		internal bool SettleTake(int seq, int take, ulong who)
		{
			if (!live || !hold.Settle(seq, take, who))
			{
				return false;
			}
			SyncHolding();
			return true;
		}

		/// <summary>The host's word on who holds the barrel of attack <paramref name="seq"/>.</summary>
		internal void SetHolder(int seq, int take, ulong who)
		{
			ulong before = hold.Holder;
			if (!live || !hold.Apply(seq, take, who))
			{
				return;
			}
			takePending = false;
			if (who != Local)
			{
				burstAt = null;
				burstSent = false;
			}
			if (who != before && who != Local && before != Local && playback.Count > 0)
			{
				// Another machine took it from a third: carry on from the last holder's newest state until the new one's come.
				BodyState newest = playback.Newest;
				coastVelocity = new Vector3(newest.Vx, newest.Vy, newest.Vz);
				coastLeft = (float)BodyPlayback.Coast;
				playback.Clear();
			}
			SyncHolding();
		}

		/// <summary>The holder's barrel body now, for the room (false while it is still scripted from the hand, held elsewhere, or gone).</summary>
		internal bool BodyState(out BodyState state)
		{
			state = default;
			if (!live || !Holding || barrelBody.isKinematic)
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

		/// <summary>The holder's barrel body (from machine <paramref name="from"/>), for the copy's playback.</summary>
		internal void TakeState(ulong from, BodyState state)
		{
			if (live && !Holding && from == hold.Holder)
			{
				playback.Add(state, RealClock);
			}
		}

		/// <summary>
		/// The copy on the road (kinematic, so it pushes and is met as a stand-in car is): where the holder's body is, played back a little
		/// behind; before any state, carried on along its last velocity for a moment, then held.
		/// </summary>
		private void PlayBack(float dt)
		{
			Vector3 position;
			Quaternion rotation;
			if (playback.Sample(RealClock, out BodyState at))
			{
				position = new Vector3(at.X, at.Y, at.Z);
				rotation = new Quaternion(at.Qx, at.Qy, at.Qz, at.Qw);
			}
			else if (coastLeft > 0f)
			{
				coastLeft -= dt;
				position = barrel.position + coastVelocity * dt;
				rotation = barrel.rotation;
			}
			else
			{
				return;
			}
			barrelBody.MovePosition(position);
			barrelBody.MoveRotation(rotation);
			barrel.SetPositionAndRotation(position, rotation);
		}

		private void TickAmmo(CarControllerNew player, CarLink link, float playerDistance, Vector3 position)
		{
			if (elapsed >= Fuse)
			{
				if (Holding)
				{
					AreaBlast.Apply(position, BlastRadius, 18f, 4f, BlastSource.World);
				}
				effects.Explosion(position, Ground(position).Point, BlastRadius);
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
			FlashFuse();
		}

		private void FlashFuse()
		{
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

		/// <summary>
		/// Where the ammo barrel is for a teammate going for it, and how long until it blows: the body's real place once it is on the
		/// road (cars shove it), its expected stop during the drop, and during the wind-up (<paramref name="untilThrow"/> seconds before
		/// the throw) the stop worked out from the warning, so a teammate can set off early.
		/// </summary>
		internal bool AmmoPickup(out float distance, out float targetLane, out float timeLeft, float untilThrow = float.NaN)
		{
			distance = StopDistance;
			targetLane = lane;
			timeLeft = AmmoFuse - elapsed;
			if (!live)
			{
				if (attack != BossBrain.Throw.AmmoRoll || float.IsNaN(expectedStop) || !(untilThrow >= 0f))
				{
					return false;
				}
				distance = expectedStop;
				timeLeft = untilThrow + AmmoFuse;
				return true;
			}
			if (!IsAmmo)
			{
				return false;
			}
			if (released)
			{
				Vector3 at = Holding && !barrelBody.isKinematic ? barrelBody.position : barrel.position;
				distance = path.Project(at, StopDistance);
				var road = path.Sample(distance);
				targetLane = Vector3.Dot(at - road.Point, Vector3.Cross(Vector3.up, road.Forward));
			}
			return true;
		}

		/// <summary>
		/// Owner (2026-12-05): the bots "just drive right through" the barrels. On the machine holding the barrel, every car driven
		/// there that touches it (the player's, and on the host or alone the AI's) sets it off, whatever the physics contact did: the
		/// explosive blows at once, the sap splashes under the car, the heavy roll hits the car (damage and a jolt) and is knocked
		/// away, and a teammate takes an ammo barrel. The player's ammo touch stays in <see cref="TickAmmo"/>.
		/// </summary>
		private void TouchCars(CarControllerNew player, CarLink link, IReadOnlyList<EnemyController> ais)
		{
			if (!live || !Holding || barrelBody.isKinematic || burstAt.HasValue)
			{
				return;
			}
			Vector3 at = barrelBody.position;
			if (player != null && player.rb != null && !player.rb.isKinematic && link != null && link.hp > 0f && Touches(player, false, at))
			{
				Struck(player, link, null, at);
			}
			if (ais == null)
			{
				return;
			}
			foreach (EnemyController ai in ais)
			{
				if (!live || burstAt.HasValue)
				{
					return;
				}
				CarControllerNew car = ai != null && ai.alive ? ai.carController : null;
				if (car != null && car.rb != null && !car.rb.isKinematic && Touches(car, true, at))
				{
					Struck(car, null, ai, at);
				}
			}
		}

		private bool Touches(CarControllerNew car, bool ai, Vector3 at)
		{
			// The AI's cars are drawn half as big again as the player's (scale 1.5): a longer body to meet.
			return TouchCar(car, previous, at, MeshRadius * Size, ai ? 7f : 4.5f);
		}

		private void Struck(CarControllerNew car, CarLink link, EnemyController ai, Vector3 at)
		{
			switch (attack)
			{
				case BossBrain.Throw.Explosive:
				case BossBrain.Throw.IceBarrel:
					burstAt = at;
					return;
				case BossBrain.Throw.AmmoRoll:
					if (ai != null && AllyTouchedAmmo != null && AllyTouchedAmmo(car))
					{
						Clear();
						Taken?.Invoke();
					}
					return;
				case BossBrain.Throw.Underhand:
					if (struck.Contains(car))
					{
						return;
					}
					struck.Add(car);
					Vector3 away = Vector3.ProjectOnPlane(car.rb.worldCenterOfMass - at, Vector3.up);
					away = away.sqrMagnitude > 0.01f ? away.normalized : car.transform.right;
					if (link != null)
					{
						link.TakeCrashDamage(HeavyDamage);
					}
					else
					{
						ai.TakeDamage(HeavyDamage, at, -away, DamageMarkKind.Impact, -1f, null, true);
					}
					Vector3 velocity = car.rb.linearVelocity;
					car.rb.AddForce(away * HeavyJolt + Vector3.up * (HeavyJolt * 0.6f) - Vector3.ProjectOnPlane(velocity, Vector3.up) * 0.25f,
						ForceMode.VelocityChange);
					// Knocked on by the car rather than ridden over.
					barrelBody.linearVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up) * 0.9f - away * 6f + Vector3.up * 5f;
					return;
			}
		}

		private void TickOffensive(Vector3 at)
		{
			float fuse = attack == BossBrain.Throw.Explosive ? ExplosiveFuse : IceSpill.RollTime;
			if (Holding)
			{
				if (elapsed >= fuse)
				{
					burstAt ??= at;
				}
				if (burstAt is Vector3 first && !takePending && !burstSent)
				{
					burstSent = true;
					if (!Room || Local == Host)
					{
						SettleBurst(Seq, Takes, hold.Holder, OffensiveBurst, first);
					}
					else
					{
						Burst?.Invoke(OffensiveBurst, first);
					}
					return;
				}
			}
			else if (Local == Host && elapsed >= fuse + BurstReportGrace)
			{
				SettleBurst(Seq, Takes, hold.Holder, OffensiveBurst, at);
				return;
			}
			if (attack == BossBrain.Throw.Explosive)
			{
				FlashFuse();
			}
		}

		private void DrawIceSpill(Vector3 at)
		{
			float distance = path.Project(at);
			var road = path.Sample(distance);
			effects.FreezeSpill(new Vector3(at.x, road.Point.y, at.z), road.Forward, distance);
		}

		/// <summary>Apply damage once on the host and tell the room where to play the effect.</summary>
		internal void SettleBurst(int seq, int take, ulong who, BossRoom.BurstKind kind, Vector3 at)
		{
			if (!live || !IsTimedOffense || kind != OffensiveBurst || !hold.TryBurst(seq, take, who))
			{
				return;
			}
			BurstHere(seq, kind, at);
			if (Room)
			{
				Burst?.Invoke(kind, at);
			}
			if (kind == BossRoom.BurstKind.Blast)
			{
				AreaBlast.Apply(at, BlastRadius, 26f, 4f, BlastSource.World);
			}
		}

		/// <summary>Play the confirmed effect at the same position on every machine and retire its barrel.</summary>
		internal void BurstHere(int seq, BossRoom.BurstKind kind, Vector3 at)
		{
			if (!live || seq != Seq || !IsTimedOffense || kind != OffensiveBurst)
			{
				return;
			}
			Clear();
			if (kind == BossRoom.BurstKind.Blast)
			{
				effects.Explosion(at, Ground(at).Point, BlastRadius);
			}
			else
			{
				DrawIceSpill(at);
			}
		}

		internal bool TryAllyPickup(CarControllerNew car, float distance)
		{
			if (!live || !IsAmmo || elapsed < RollEntryTime || car.rb == null ||
				!BarrelRules.CanClaimAmmo(distance, rollStart) || !TouchCar(car, previous, barrel.position, AmmoHitRadius, 7f))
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

		private static bool TouchCar(CarControllerNew player, Vector3 a, Vector3 b, float radius, float halfLength = 4.5f)
		{
			Vector3 center = player.rb.worldCenterOfMass;
			Vector3 axle = player.transform.forward * halfLength;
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

		private void MarkBlast(float distance)
		{
			warningOtherLane = float.NaN;
			warningStart = distance - BlastRadius;
			warningEnd = distance + BlastRadius;
			warningHalfWidth = BlastRadius + 1.5f;
			var rest = path.Sample(distance, lane);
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
			markerRenderer.sharedMaterial = iceBarrelPaint;
			Mark(target - 13f, target + 13f);
		}

		/// <summary>Draw the warning in the same local road frame as the roof hazard's footprint.</summary>
		internal void WarnRoof(float distance, float width, float depth, IReadOnlyList<float> lanes)
		{
			lane = lanes[0];
			warningOtherLane = lanes.Count > 1 ? lanes[1] : float.NaN;
			warningStart = distance - depth * 0.5f;
			warningEnd = distance + depth * 0.5f;
			warningHalfWidth = width * 0.5f + 2.5f;
			markerRenderer.sharedMaterial = paint;
			TestRoute.Surface outline = new TestRoute.Surface();
			foreach (float offset in lanes)
			{
				var road = path.Sample(distance, offset);
				Vector3 center = road.Point + Vector3.up * 0.09f;
				Vector3 right = Vector3.Cross(Vector3.up, road.Forward);
				float x = width * 0.5f, z = depth * 0.5f;
				const float edge = 0.75f;
				Vector3 Corner(float across, float along) => center + right * across + road.Forward * along;
				void Band(float left, float rightEdge, float back, float front) =>
					outline.Quad(Corner(left, back), Corner(rightEdge, back), Corner(left, front), Corner(rightEdge, front));

				Band(-x, -x + edge, -z, z);
				Band(x - edge, x, -z, z);
				Band(-x + edge, x - edge, -z, -z + edge);
				Band(-x + edge, x - edge, z - edge, z);
			}
			SetMarker(outline);
		}

		internal void EndWarning() => marker.gameObject.SetActive(false);

		internal bool WarnsLane(float start, float end, float offset) => marker.gameObject.activeSelf &&
			end >= warningStart && start <= warningEnd &&
			(Mathf.Abs(offset - lane) < warningHalfWidth || Mathf.Abs(offset - warningOtherLane) < warningHalfWidth);

		private void Mark(float start, float end)
		{
			warningOtherLane = float.NaN;
			warningStart = start;
			warningEnd = end;
			warningHalfWidth = 7f;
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
			Object.Destroy(iceBarrelPaint);
		}
	}
}
