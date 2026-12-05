using System;
using System.Collections.Generic;
using System.Text;
using HalfGripTools;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Runs the boss encounter in solo and on the host of a one-human room.</summary>
	internal sealed class BossChase : MonoBehaviour
	{
		private const float ShotDamageScale = 0.34f;
		private const float RamDamageScale = 0.5f;
		private const float IceBraking = 125f;
		private static BossChase current;

		private BossBrain brain;
		private readonly List<float> pack = new List<float>(TestRoute.GridSize);
		private readonly StringBuilder healthBar = new StringBuilder();
		private TrackManager manager;
		private ChasePath path;
		private BossTruck truck;
		private ChaseBarrel barrel;
		private ChaseEffects effects;
		private WorkshopAllies allies;
		private WorkshopProps props;
		private WorkshopRescue rescue;
		private WorkshopStage stage;
		private float specialTarget, specialLane, pitSide;
		private float icePassSide;
		private bool truckImpact;
		private float playerDistance;
		private Ram plow;
		private Collider plowBlade;
		private Spike spike;
		private bool equipmentFound;
		private float nextRam;
		private bool active;
		private string boardText;
		private int shownHealth = -1;
		private int registeredCars = 1;
		private BossBrain.State shownPhase;
		private BossBrain.Zone shownZone;

		/// <summary>The Arctic finale plays unless this machine's chase is still on or the Yeti got away. Rooms without a local fight get it.</summary>
		internal static bool FinaleAllowed => current == null || current.brain.Phase == BossBrain.State.Cleared;

		/// <summary>The local truck's tractor distance, or NaN where this machine runs no chase (the Arctic ice wall reads it).</summary>
		internal static float TruckDistance => current != null && current.active ? current.brain.Distance : float.NaN;

		internal static bool SupportsLocalFight => !Net.InRoom || (Net.IsHost && Net.Players.Count <= 1);

		internal static void Place(Transform course, TrackManager manager, ChasePath path, Shader shader, int floorLayer, string folder)
		{
			if (!SupportsLocalFight)
			{
				Mod.Info("The Workshop chase is available in solo and in a room with one human.");
				return;
			}

			GameObject encounter = new GameObject("Workshop chase");
			encounter.transform.SetParent(course, false);
			BossChase chase = encounter.AddComponent<BossChase>();
			try
			{
				chase.manager = manager;
				chase.path = path;
				ulong seed = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);
				chase.brain = new BossBrain(chase.path.Course, seed, Mod.HealthScale.Value);
				chase.playerDistance = path.Project(manager.playerCarController.transform.position, 0f);
				chase.truck = BossTruck.Create(encounter.transform, shader, folder);
				chase.effects = encounter.AddComponent<ChaseEffects>();
				chase.effects.Build(shader, manager);
				chase.barrel = encounter.AddComponent<ChaseBarrel>();
				chase.barrel.Build(chase.path, shader, floorLayer, chase.effects);
				chase.props = encounter.AddComponent<WorkshopProps>();
				chase.props.Build(path, shader);
				chase.rescue = encounter.AddComponent<WorkshopRescue>();
				chase.rescue.Setup(manager, path, shader);
				chase.allies = new WorkshopAllies(chase.path, chase.brain, chase.truck, chase.barrel, chase.effects);
				chase.truck.Pose(chase.path, chase.brain, initial: true);
				chase.stage = PlaceStage(encounter.transform, path, chase.truck, shader);
				encounter.AddComponent<DashLights>().Setup(manager, chase.brain, folder);
				chase.active = true;
				current = chase;
				Mod.Info($"Built the Santa's Workshop Yeti chase (barrel seed {seed}, CFG health scale {chase.brain.ConfigScale}).");
			}
			catch (Exception e)
			{
				encounter.SetActive(false);
				Object.Destroy(encounter);
				Mod.Log.LogWarning("Could not build the Santa's Workshop chase: " + e);
			}
		}

		private static WorkshopStage PlaceStage(Transform encounter, ChasePath path, BossTruck truck, Shader shader)
		{
			GameObject hall = new GameObject("Santa's Workshop interior");
			hall.transform.SetParent(encounter, false);
			try
			{
				WorkshopStage stage = hall.AddComponent<WorkshopStage>();
				stage.Build(path, truck, shader);
				return stage;
			}
			catch (Exception e)
			{
				hall.SetActive(false);
				Object.Destroy(hall);
				Mod.Log.LogWarning("Could not build the Workshop interior: " + e);
				return null;
			}
		}

		private void FixedUpdate()
		{
			if (!active)
			{
				return;
			}
			if (!SupportsLocalFight)
			{
				gameObject.SetActive(false);
				return;
			}
			if (!manager.raceStarted || RaceTracker.Ended || GameManager.raceOver)
			{
				brain.CancelFrontIce();
				effects.ClearDriverIce();
				return;
			}

			try
			{
				Drive(Time.fixedDeltaTime);
			}
			catch (Exception e)
			{
				Mod.Log.LogWarning("Santa's Workshop stopped the chase: " + e);
				gameObject.SetActive(false);
			}
		}

		private void Drive(float dt)
		{
			CarControllerNew player = manager.playerCarController;
			CarLink vulnerablePlayer = rescue.PlayerInTow ? null : manager.playerCarlink;
			Vector3 position = player.transform.position;
			// Projections without a history of their own pick the lap nearest the truck.
			path.Reference = brain.Distance - 60f;
			playerDistance = path.Project(position, playerDistance);
			var axis = path.Sample(playerDistance);
			float playerSpeed = player.rb == null ? 0f : Vector3.Dot(player.rb.linearVelocity, axis.Forward);
			float lateral = Vector3.Dot(position - axis.Point, Vector3.Cross(Vector3.up, axis.Forward));
			bool driving = vulnerablePlayer != null && vulnerablePlayer.hp > 0f && player.rb != null && !player.rb.isKinematic;
			bool onRoad = Mathf.Abs(lateral) <= TestRoute.HalfWidth && Mathf.Abs(position.y - axis.Point.y) < 4.5f;
			bool frontPass = brain.TryFrontPass(playerDistance - brain.Distance, driving && onRoad);
			if (!driving)
			{
				brain.CancelFrontIce();
			}
			if (frontPass)
			{
				icePassSide = lateral >= 0f ? -1f : 1f;
				effects.FreezeDriver(position);
				TextController.EnqueueRandomText(0.8f, "ICED! TRUCK RAM INCOMING");
				Mod.Info("Workshop chase: truck started a front ram.");
			}
			else if (!brain.FrontIceActive)
			{
				effects.ClearDriverIce();
			}

			BossBrain.Throw previous = brain.Attack;
			float previousAttackTime = brain.AttackTime;
			BossBrain.State state = brain.Phase;
			BossBrain.Zone zone = brain.CurrentZone;
			float truckBefore = brain.Distance;
			var (median, leader) = SamplePack();
			float chaseSpeed = brain.FrontIceActive ? Vector3.ProjectOnPlane(player.rb.linearVelocity, Vector3.up).magnitude : playerSpeed;
			BossBrain.Throw release = brain.Tick(dt, median, leader, playerDistance, chaseSpeed);
			props.Tick(dt, truckBefore, brain);
			bool visible = !brain.TruckGone;
			if (visible)
			{
				float targetLane = brain.FrontRamActive ? lateral : icePassSide * BarrelRules.LaneWidth;
				truck.Pose(path, brain, pitSide, targetLane, dt);
			}
			if (visible != truck.gameObject.activeSelf)
			{
				truck.gameObject.SetActive(visible);
			}
			stage?.Tick(dt, playerDistance, lateral, brain);
			effects.Tick(dt, position);
			if (brain.Phase == BossBrain.State.Chasing)
			{
				if (previous == BossBrain.Throw.None && brain.Attack != BossBrain.Throw.None)
				{
					WarnAttack(brain.Attack, playerSpeed, lateral);
				}
				const float BreathCue = 0.62f;
				if (brain.Attack == BossBrain.Throw.Snow && previousAttackTime < BreathCue && brain.AttackTime >= BreathCue)
				{
					effects.FrostBreath(truck.FrostBreath, truck.Rearward);
				}
				if (release != BossBrain.Throw.None)
				{
					ReleaseAttack(release, lateral);
				}
				if (brain.FrontIceActive)
				{
					if (brain.FrontRamLunging && truck.StrikeFront(player, vulnerablePlayer, brain.Speed, icePassSide))
					{
						brain.EndFrontRam(hit: true);
						Mod.Info("Workshop chase: truck front ram hit.");
					}
				}
				else if (BossBrain.IsTruckAttack(brain.Attack) && brain.AttackTime >= BossBrain.UnderhandRelease && !truckImpact)
				{
					truckImpact = truck.Strike(player, vulnerablePlayer, brain.Attack, pitSide, playerSpeed - brain.Speed);
				}
				barrel.Tick(dt, player, vulnerablePlayer, playerDistance);
				allies.CollectAmmo();
				if (vulnerablePlayer != null)
				{
					CheckRam(player);
				}
			}
			else if (state != brain.Phase)
			{
				barrel.Clear();
				effects.Clear();
			}
			ApplyHit(allies.Attack());
			if (state != brain.Phase || zone != brain.CurrentZone)
			{
				Mod.Info($"Workshop chase: {zone}/{state} to {brain.CurrentZone}/{brain.Phase} at {brain.Distance:0} units.");
			}
		}

		private void WarnAttack(BossBrain.Throw attack, float speed, float lateral)
		{
			if (BossBrain.IsBarrel(attack))
			{
				barrel.Warn(attack, playerDistance, speed, lateral, brain.Distance, brain.Speed);
				return;
			}

			truckImpact = false;
			pitSide = lateral < 0f ? -1f : 1f;
			if (attack == BossBrain.Throw.Ice || attack == BossBrain.Throw.Snow)
			{
				specialLane = Mathf.Clamp(Mathf.Round(lateral / BarrelRules.LaneWidth), -1f, 1f) * BarrelRules.LaneWidth;
				specialTarget = playerDistance + Mathf.Max(12f, speed * (BossBrain.UnderhandRelease + 0.2f));
				barrel.WarnSlick(specialTarget, specialLane);
			}

			string warning = attack switch
			{
				BossBrain.Throw.Snow => "SNOW CLOUD",
				BossBrain.Throw.Ice => "ICE SLICK",
				BossBrain.Throw.BrakeCheck => "BRAKE CHECK",
				_ => "SIDE SWIPE"
			};
			TextController.EnqueueRandomText(0.8f, warning);
		}

		private void ReleaseAttack(BossBrain.Throw attack, float lateral)
		{
			if (BossBrain.IsBarrel(attack))
			{
				barrel.Launch(truck.ReleasePoint());
			}
			else if (attack == BossBrain.Throw.Ice || attack == BossBrain.Throw.Snow)
			{
				barrel.EndWarning();
				var target = path.Sample(specialTarget, specialLane);
				if (attack == BossBrain.Throw.Ice)
				{
					effects.IcePound(truck.IcePound);
					effects.Slick(target.Point, target.Forward, true);
				}
				else
				{
					bool caught = Mathf.Abs(lateral - specialLane) < 7f && Mathf.Abs(playerDistance - specialTarget) < 30f;
					effects.Snow(target.Point + Vector3.up * 2.5f, caught);
				}
			}
		}

		private void CheckRam(CarControllerNew player)
		{
			if (!equipmentFound)
			{
				plow = player.GetComponentInChildren<Ram>();
				plowBlade = plow != null ? plow.GetComponent<Collider>() : null;
				spike = player.GetComponentInChildren<Spike>();
				equipmentFound = true;
			}
			if (!brain.CanDamage || brain.Elapsed < nextRam || player.rb == null ||
				manager.playerCarlink == null || manager.playerCarlink.hp <= 0f)
			{
				return;
			}

			float damage = truck.RamDamage(player, plow, plowBlade, spike, brain.Speed);
			if (ApplyHit(damage * RamDamageScale))
			{
				nextRam = brain.Elapsed + 0.75f;
				player.rb.AddForce(-player.transform.forward * 10f, ForceMode.VelocityChange);
				if (brain.Phase == BossBrain.State.Chasing)
				{
					TextController.EnqueueRandomText(0.5f, "RAM HIT");
				}
			}
		}

		private bool ApplyHit(float damage)
		{
			if (!brain.Hit(damage))
			{
				return false;
			}
			if (brain.Phase != BossBrain.State.Chasing)
			{
				barrel.Clear();
				effects.Clear();
				string message = brain.Phase == BossBrain.State.Cleared ? "CHASE CLEARED" : "PHASE CLEARED";
				TextController.EnqueueRandomText(1.5f, message);
			}
			return true;
		}

		private (float Median, float Leader) SamplePack()
		{
			pack.Clear();
			int registered = 1;
			bool playerDriving = !rescue.PlayerInTow && (manager.playerCarlink == null || manager.playerCarlink.hp > 0f);
			if (playerDriving)
			{
				pack.Add(playerDistance);
			}
			foreach (EnemyController enemy in manager.Enemies)
			{
				if (enemy == null)
				{
					continue;
				}
				registered++;
			}
			allies.Sample(manager, playerDistance, playerDriving, pack);
			registeredCars = Math.Max(registeredCars, registered);
			if (registeredCars > brain.FieldCars)
			{
				brain.SetFieldCars(registeredCars);
				Mod.Info($"Workshop field: {registeredCars} cars, Yeti health scale {brain.HealthScale:0.##}.");
			}
			pack.Sort();
			return (pack.Count == 0 ? playerDistance : (pack[pack.Count / 2] + pack[(pack.Count - 1) / 2]) * 0.5f,
				BossBrain.PackLeader(pack));
		}

		private string Board()
		{
			int health = Mathf.CeilToInt(brain.Health);
			if (shownHealth == health && shownPhase == brain.Phase && shownZone == brain.CurrentZone)
			{
				return boardText;
			}
			shownHealth = health;
			shownPhase = brain.Phase;
			shownZone = brain.CurrentZone;
			string zone = brain.CurrentZone switch
			{
				BossBrain.Zone.NorthPole => "NORTH POLE CROSSING",
				BossBrain.Zone.Village => "VILLAGE STREETS",
				BossBrain.Zone.Workshop => "TOY WORKS ROAD",
				BossBrain.Zone.Finale => "FROZEN LAKE",
				BossBrain.Zone.ArcticExit => "ARCTIC EXIT",
				_ => "ARCTIC GLACIER"
			};
			string status = brain.Phase switch
			{
				BossBrain.State.Sprinting or BossBrain.State.Regrouping => "FOLLOW THE TRUCK OUT",
				BossBrain.State.Workshop => "DRIVE THROUGH THE WORKSHOP",
				BossBrain.State.Cleared => "CHASE CLEARED",
				BossBrain.State.Escaped => "YETI ESCAPED",
				_ => "YETI " + health + "%"
			};

			healthBar.Clear();
			int blocks = (health + 4) / 5;
			for (int block = 1; block <= 20; block++)
			{
				if (BossBrain.IsHealthGate((block - 1) * 5))
				{
					healthBar.Append("<color=#F5BE63>:</color>");
				}
				healthBar.Append(block <= blocks ? "<color=#B3EAF7>|</color>" : "<color=#536773>|</color>");
			}
			return boardText = zone + "\n" + status + "\n" + healthBar;
		}

		private void OnDisable()
		{
			if (current == this)
			{
				current = null;
			}
		}

		// The post-ray hook follows OpenWorld/src/Patches.cs, DeerShotPatch, at
		// 008ce305da0c8991e85a5bee0bd0cc6b51bfc48e. The stock ray's end bounds the test,
		// so the Yeti cannot take a shot through a car or another obstruction.
		[HarmonyPatch(typeof(Gun), "FireRay")]
		private static class RearShots
		{
			private static bool Prefix(Gun __instance, Vector3 origin, Vector3 direction, ref Vector3 __result)
			{
				BossChase chase = current;
				if (chase == null || chase.rescue.PlayerInTow || !chase.manager.raceStarted || RaceTracker.Ended || GameManager.raceOver)
				{
					return true;
				}

				Ray ray = new Ray(origin, direction.normalized);
				bool ammo = chase.barrel.AimAtAmmo(ray, out float reach);
				if (!ammo)
				{
					reach = 1000f;
				}
				int prop = chase.props.Aim(ray, ref reach);
				if ((!ammo && prop < 0) ||
					Physics.Raycast(ray, reach, __instance.hitLayers) ||
					CarTireDamage.Seen(ray, reach, __instance.hitLayers, out _, out _, out _) != null ||
					(chase.truck.gameObject.activeSelf && chase.truck.Shot(ray, reach, chase.brain.Door, out _, out _)))
				{
					return true;
				}

				__result = ray.GetPoint(reach);
				if (prop >= 0)
				{
					chase.props.Break(prop);
				}
				else
				{
					float distance = chase.path.Project(chase.manager.playerCarController.transform.position, chase.playerDistance);
					chase.barrel.ClaimAmmo(chase.manager.playerCarlink, distance, __instance);
				}
				if (__instance.bulletHitEffect != null)
				{
					Object.Instantiate(__instance.bulletHitEffect, __result, Quaternion.LookRotation(-ray.direction));
				}
				return false;
			}

			private static void Postfix(Gun __instance, Vector3 origin, Vector3 direction, ref Vector3 __result)
			{
				BossChase chase = current;
				if (chase == null || chase.rescue.PlayerInTow || !chase.manager.raceStarted || RaceTracker.Ended || GameManager.raceOver || !chase.truck.gameObject.activeSelf)
				{
					return;
				}
				Ray ray = new Ray(origin, direction.normalized);
				float reach = (__result - origin).magnitude;
				if (!chase.truck.Shot(ray, reach, chase.brain.Door, out Vector3 point, out bool exposed))
				{
					return;
				}

				__result = point;
				if (exposed)
				{
					chase.ApplyHit(__instance.Damage * ShotDamageScale);
				}
				if (__instance.bulletHitEffect != null)
				{
					Object.Instantiate(__instance.bulletHitEffect, point, Quaternion.LookRotation(-ray.direction));
				}
			}
		}

		[HarmonyPatch]
		private static class ChaseGrip
		{
			private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
			{
				yield return AccessTools.PropertyGetter(typeof(CarControllerNew), nameof(CarControllerNew.frontTireGrip));
				yield return AccessTools.PropertyGetter(typeof(CarControllerNew), nameof(CarControllerNew.rearTireGrip));
			}

			private static void Postfix(CarControllerNew __instance, ref float __result)
			{
				BossChase chase = current;
				if (chase != null && __instance == chase.manager.playerCarController)
				{
					__result *= chase.effects.Grip(__instance.transform.position);
				}
			}
		}

		[HarmonyPatch(typeof(CarControllerNew), "FixedUpdate")]
		private static class IceBrakes
		{
			private static void Prefix(CarControllerNew __instance, out (float Engine, float Brake)? __state)
			{
				__state = null;
				BossChase chase = current;
				if (chase == null || __instance != chase.manager.playerCarController || !chase.brain.FrontIceActive ||
					chase.rescue.PlayerInTow || chase.manager.playerCarlink == null || chase.manager.playerCarlink.hp <= 0f ||
					RaceTracker.Ended || GameManager.raceOver || __instance.rb == null || __instance.rb.isKinematic)
				{
					return;
				}

				__state = (__instance.engineAccel, __instance.brakeAccel);
				__instance.engineAccel = 0f;
				__instance.brakeAccel = __instance.carStats.brakeDeccel;
			if (!chase.brain.FrontImpactSliding)
				{
					// Ease into a stop even on ice. Leave the rigidbody free to react to a hit.
					Vector3 velocity = __instance.rb.linearVelocity;
					__instance.rb.linearVelocity = Vector3.MoveTowards(velocity, Vector3.up * velocity.y, IceBraking * Time.fixedDeltaTime);
				}
			}

			private static void Postfix(CarControllerNew __instance, (float Engine, float Brake)? __state)
			{
				if (__state is { } controls)
				{
					__instance.engineAccel = controls.Engine;
					__instance.brakeAccel = controls.Brake;
				}
			}
		}

		[HarmonyPatch(typeof(EnemyGun), "FireAtTarget")]
		private static class StockAiShots
		{
			private static bool Prefix(EnemyController ___enemyController) => !IsWorkshopAlly(___enemyController);
		}

		[HarmonyPatch(typeof(EnemyGun), "Update")]
		private static class StockAiTargeting
		{
			private static bool Prefix(EnemyController ___enemyController) => !IsWorkshopAlly(___enemyController);
		}

		[HarmonyPatch(typeof(EnemyController), nameof(EnemyController.FollowPath))]
		private static class AllyDriving
		{
			private static bool Prefix(EnemyController __instance, PitGuard ___pitGuard) => !IsWorkshopAlly(__instance) ||
				(___pitGuard != null && ___pitGuard.Braking) ||
				!current.manager.raceStarted || RaceTracker.Ended || GameManager.raceOver || !current.allies.Drive(__instance);
		}

		[HarmonyPatch(typeof(EnemyController), "DetectStateTransitions")]
		private static class AllyHolding
		{
			private static void Prefix(EnemyController __instance, ref float ___stuckTimer)
			{
				if (IsWorkshopAlly(__instance) && current.allies.Holding(__instance))
				{
					// An upright car deliberately waiting for a gap still gets the stock off-road and rollover checks.
					___stuckTimer = 0f;
				}
			}
		}

		[HarmonyPatch(typeof(Ram), "OnCollisionEnter")]
		private static class PlowContact
		{
			private static bool Prefix(Collision collision) => current == null || !current.truck.OwnsBody(collision.rigidbody);
		}

		private static bool IsWorkshopAlly(EnemyController enemy) =>
			current != null && enemy != null && enemy.trackManager == current.manager;

		[HarmonyPatch(typeof(StatusInfo), "Update")]
		private static class StatusBoard
		{
			private static bool Prefix(TrackManager ___tm, TextMeshPro ___statusText)
			{
				BossChase chase = current;
				if (chase == null || ___tm != chase.manager || ___statusText == null)
				{
					return true;
				}
				string text = chase.Board();
				if (___statusText.text != text)
				{
					___statusText.text = text;
				}
				return false;
			}
		}

		[HarmonyPatch(typeof(LapCounter), "Update")]
		private static class Countdown
		{
			private static bool Prefix(LapCounter __instance, TrackManager ___tm)
			{
				BossChase chase = current;
				if (chase == null || ___tm != chase.manager || __instance.lapCounter == null)
				{
					return true;
				}
				string text = chase.brain.Phase is not (BossBrain.State.Cleared or BossBrain.State.Escaped)
					? "CHASE " + Mathf.CeilToInt(Mathf.Max(0f, BossBrain.TimeLimit - chase.brain.Elapsed)) + "s"
					: "REACH THE EXIT";
				if (__instance.lapCounter.text != text)
				{
					__instance.lapCounter.text = text;
				}
				return false;
			}
		}

		[HarmonyPatch(typeof(RaceOutcomeText), nameof(RaceOutcomeText.Show))]
		private static class Outcome
		{
			private static bool Prefix()
			{
				BossChase chase = current;
				if (chase == null || !chase.manager.lapManager.HasPlayerFinished())
				{
					return true;
				}
				chase.brain.Escape();
				chase.barrel.Clear();
				chase.effects.Clear();
				TextController.EnqueueRandomText(2f, chase.brain.Phase == BossBrain.State.Cleared ? "CHASE CLEARED" : "YETI ESCAPED");
				return false;
			}
		}
	}
}
