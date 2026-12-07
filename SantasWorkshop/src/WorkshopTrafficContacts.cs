using System.Collections.Generic;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Friendly car bodies never trade collision impulses, even when a driver cuts in too late for the bot to yield.</summary>
	internal sealed class WorkshopTrafficContacts
	{
		private readonly List<CarControllerNew> humans = new List<CarControllerNew>();
		private readonly List<CarControllerNew> bots = new List<CarControllerNew>();
		private readonly List<Collider> humanParts = new List<Collider>();
		private readonly List<Collider> botParts = new List<Collider>();
		private readonly HashSet<(Collider Human, Collider Bot)> changed = new HashSet<(Collider, Collider)>();
		private float nextRefresh;

		internal void Refresh(TrackManager manager)
		{
			if (Time.fixedTime < nextRefresh) return;
			nextRefresh = Time.fixedTime + 0.12f;
			humans.Clear();
			bots.Clear();
			changed.RemoveWhere(pair => pair.Human == null || pair.Bot == null);
			if (manager.playerCarController != null) humans.Add(manager.playerCarController);
			foreach (EnemyController enemy in manager.Enemies)
			{
				if (enemy == null || enemy.carController == null) continue;
				// RaceSync.SpawnProxy assigns peer 0 to AI proxies and a real peer ID to human proxies.
				// HalfGripMods mods/Multiplayer/src/RaceSync.cs at 47d3babfc4fc1f1da1fcc9283099f8b1e2800ba5.
				bool bot = !BossChase.IsStandIn(enemy) || BossChase.PeerOf(enemy) == 0UL;
				(bot ? bots : humans).Add(enemy.carController);
			}

			foreach (CarControllerNew human in humans)
			{
				if (human.rb == null) continue;
				human.rb.GetComponentsInChildren(false, humanParts);
				foreach (CarControllerNew bot in bots)
				{
					if (bot.rb == null) continue;
					bot.rb.GetComponentsInChildren(false, botParts);
					foreach (Collider first in humanParts)
					foreach (Collider second in botParts)
					{
						if (!SolidBodyPart(first, human.rb) || !SolidBodyPart(second, bot.rb) ||
							Physics.GetIgnoreCollision(first, second)) continue;
						Physics.IgnoreCollision(first, second);
						changed.Add((first, second));
					}
				}
			}
		}

		private static bool SolidBodyPart(Collider shape, Rigidbody body) =>
			shape != null && shape.enabled && !shape.isTrigger && shape.attachedRigidbody == body;

		internal void Restore()
		{
			foreach (var pair in changed)
			{
				if (pair.Human != null && pair.Bot != null) Physics.IgnoreCollision(pair.Human, pair.Bot, false);
			}
			changed.Clear();
			nextRefresh = 0f;
		}
	}
}
