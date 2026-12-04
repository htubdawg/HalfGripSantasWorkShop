using System;
using System.Collections.Generic;
using HalfGripTools;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Runs the short boss encounter in solo and on the host of a one-human room.</summary>
	internal sealed class BossChase : MonoBehaviour
	{
		private const float ShotDamageScale = 0.34f;
		private static BossChase current;

		private readonly BossBrain brain = new BossBrain();
		private readonly List<float> pack = new List<float>(TestRoute.GridSize);
		private TrackManager manager;
		private ChasePath path;
		private BossTruck truck;
		private ChaseBarrel barrel;
		private float playerDistance;
		private bool active;
		private string boardText;
		private int shownHealth = -1;
		private BossBrain.State shownPhase;

		private static bool SupportsLocalFight => !Net.InRoom || (Net.IsHost && Net.Players.Count <= 1);
		private float Exit => path.Length - 105f;

		internal static void Place(Transform course, TrackManager manager, PathManager line, Shader shader, string folder)
		{
			if (!SupportsLocalFight)
			{
				Mod.Info("The P1 chase is available in solo and in a room with one human.");
				return;
			}

			GameObject encounter = new GameObject("Short P1 chase");
			encounter.transform.SetParent(course, false);
			BossChase chase = encounter.AddComponent<BossChase>();
			try
			{
				chase.manager = manager;
				chase.path = new ChasePath(line);
				chase.playerDistance = chase.path.Project(manager.playerCarController.transform.position, 0f);
				chase.truck = BossTruck.Create(encounter.transform, shader, folder);
				chase.barrel = encounter.AddComponent<ChaseBarrel>();
				chase.barrel.Build(chase.path, shader);
				chase.truck.Pose(chase.path, chase.brain);
				chase.active = true;
				current = chase;
				Mod.Info("Built the short Santa's Workshop Yeti chase.");
			}
			catch (Exception e)
			{
				encounter.SetActive(false);
				Object.Destroy(encounter);
				Mod.Log.LogWarning("Could not build the Santa's Workshop chase: " + e);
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
			Vector3 position = player.transform.position;
			playerDistance = path.Project(position, playerDistance);
			var axis = path.Sample(playerDistance);
			float playerSpeed = player.rb == null ? 0f : Vector3.Dot(player.rb.linearVelocity, axis.Forward);
			float lateral = Vector3.Dot(position - axis.Point, Vector3.Cross(Vector3.up, axis.Forward));

			BossBrain.Throw previous = brain.Attack;
			BossBrain.State state = brain.Phase;
			BossBrain.Throw release = brain.Tick(dt, Median(), playerDistance, playerSpeed, Exit);
			if (!brain.TruckGone)
			{
				truck.Pose(path, brain);
			}
			else if (truck.gameObject.activeSelf)
			{
				truck.gameObject.SetActive(false);
			}
			if (brain.Phase == BossBrain.State.Chasing)
			{
				if (previous == BossBrain.Throw.None && brain.Attack != BossBrain.Throw.None)
				{
					barrel.Warn(brain.Attack, playerDistance, playerSpeed, lateral, brain.Distance, brain.Speed);
				}
				if (release != BossBrain.Throw.None)
				{
					barrel.Launch(truck.ReleasePoint(), brain.Distance);
				}
				barrel.Tick(dt, player, manager.playerCarlink);
			}
			else if (state != brain.Phase)
			{
				barrel.Clear();
				if (brain.Phase == BossBrain.State.Cleared || brain.Phase == BossBrain.State.Escaped)
				{
					Mod.Info(brain.Health == 0f ? "P1 phase gate cleared." : "The Yeti escaped the P1 chase.");
				}
			}
		}

		private float Median()
		{
			pack.Clear();
			pack.Add(playerDistance);
			foreach (EnemyController enemy in manager.Enemies)
			{
				if (enemy != null && enemy.alive)
				{
					pack.Add(path.Project(enemy.transform.position, playerDistance));
				}
			}
			pack.Sort();
			return (pack[pack.Count / 2] + pack[(pack.Count - 1) / 2]) * 0.5f;
		}

		private string Board()
		{
			int health = Mathf.CeilToInt(brain.Health);
			if (shownHealth == health && shownPhase == brain.Phase)
			{
				return boardText;
			}
			shownHealth = health;
			shownPhase = brain.Phase;
			int blocks = (health + 9) / 10;
			string bar = "<color=#B3EAF7>" + new string('|', blocks) + "</color><color=#536773>" + new string('|', 10 - blocks) + "</color>";
			string line;
			switch (brain.Phase)
			{
				case BossBrain.State.Sprinting: line = "P1 CLEARED\nTruck sprinting"; break;
				case BossBrain.State.Cleared: line = "P1 CLEARED\nDrive to finish"; break;
				case BossBrain.State.Escaped: line = "YETI ESCAPED\nDrive to finish"; break;
				default: line = "ARCTIC START\nYETI " + health + "%"; break;
			}
			return boardText = line + "\n" + bar;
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
			private static void Postfix(Gun __instance, Vector3 origin, Vector3 direction, ref Vector3 __result)
			{
				BossChase chase = current;
				if (chase == null || !chase.manager.raceStarted || RaceTracker.Ended || !chase.truck.gameObject.activeSelf)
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
				bool hit = exposed && chase.brain.Hit(__instance.Damage * ShotDamageScale, chase.Exit);
				if (hit && chase.brain.Phase == BossBrain.State.Sprinting)
				{
					chase.barrel.Clear();
					TextController.EnqueueRandomText(1.5f, "PHASE CLEARED");
				}
				if (__instance.bulletHitEffect != null)
				{
					Object.Instantiate(__instance.bulletHitEffect, point, Quaternion.LookRotation(-ray.direction));
				}
			}
		}

		// The stock drivers fill the field in P1. Their usual attacks on the player are
		// suppressed during this chase so the barrel checks isolate the Yeti's attacks.
		[HarmonyPatch(typeof(EnemyGun), "FireAtTarget")]
		private static class StockAiShots
		{
			private static bool Prefix() => current == null;
		}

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
				string text = chase.brain.Phase == BossBrain.State.Chasing
					? "CHASE " + Mathf.CeilToInt(Mathf.Max(0f, BossBrain.TimeLimit - chase.brain.Elapsed)) + "s"
					: "FINISH THE LAP";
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
				TextController.EnqueueRandomText(2f, chase.brain.Health == 0f ? "CHASE CLEARED" : "YETI ESCAPED");
				return false;
			}
		}
	}
}
