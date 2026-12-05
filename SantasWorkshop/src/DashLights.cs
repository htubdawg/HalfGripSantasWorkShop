using System;
using System.IO;
using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Shows the boss wind-up on the local cockpit's interior camera.</summary>
	internal sealed class DashLights : MonoBehaviour
	{
		private const int Rows = 6;
		private const int Cell = 16;
		private const float Pitch = 0.55f;
		private const float Width = 0.46f;
		private readonly SpriteRenderer[] lamps = new SpriteRenderer[Rows];
		private readonly Sprite[] sprites = new Sprite[8];
		private TrackManager manager;
		private BossBrain brain;
		private string folder;
		private Camera attachedCamera;
		private GameObject column;
		private Texture2D atlas;
		private BossBrain.Throw shown;

		internal void Setup(TrackManager track, BossBrain chase, string modFolder)
		{
			manager = track;
			brain = chase;
			folder = modFolder;
		}

		private void LateUpdate()
		{
			var player = manager.playerCarController;
			Camera camera = player != null ? player.interiorCamera : null;
			if (camera != attachedCamera)
			{
				Release();
				attachedCamera = camera;
				if (camera != null)
				{
					try
					{
						Build(camera);
					}
					catch (Exception e)
					{
						Release();
						Mod.Log.LogWarning("Could not build the Santa's Workshop dash lights: " + e);
					}
				}
			}
			if (column == null)
			{
				return;
			}

			bool racing = !RaceTracker.Ended && !GameManager.raceOver;
			if (column.activeSelf != racing)
			{
				column.SetActive(racing);
			}
			var warning = racing && manager.raceStarted && brain.Phase == BossBrain.State.Chasing &&
				brain.AttackTime < BossBrain.ReleaseTime(brain.Attack) ? brain.Attack : BossBrain.Throw.None;
			Show(warning);
		}

		private void Build(Camera camera)
		{
			// The scene dump places the interior camera at CarInterior/Head/InteriorCamera.
			Transform interior = camera.transform.parent.parent;
			var socket = interior.Find("EnemyTargetingLED/Off")?.GetComponent<SpriteRenderer>();
			var lit = interior.Find("EnemyTargetingLED/On")?.GetComponent<SpriteRenderer>();
			if (socket == null || lit == null)
			{
				throw new InvalidOperationException("The stock cockpit indicator was missing.");
			}

			atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
			if (!ImageConversion.LoadImage(atlas, File.ReadAllBytes(Path.Combine(folder, "textures", "dash.png")), true) ||
				atlas.width != sprites.Length * Cell || atlas.height != Cell)
			{
				throw new InvalidOperationException("The dash sprite atlas did not have eight 16-pixel cells.");
			}
			for (int i = 0; i < sprites.Length; i++)
			{
				sprites[i] = Sprite.Create(atlas, new Rect(i * Cell, 0, Cell, Cell), new Vector2(0.5f, 0.5f),
					Cell / Width, 0, SpriteMeshType.FullRect);
			}

			column = new GameObject("Workshop attack indicators");
			column.transform.SetParent(socket.transform.parent, false);
			column.transform.localPosition = socket.transform.localPosition + new Vector3(-0.53f, -Pitch, 0f);
			for (int row = 0; row < Rows; row++)
			{
				var position = new Vector3(0f, -row * Pitch, 0f);
				AddSprite("Socket", socket, position, socket.sortingOrder).sprite = sprites[0];
				position.z += lit.transform.localPosition.z - socket.transform.localPosition.z;
				lamps[row] = AddSprite("Lamp", lit, position, Math.Max(lit.sortingOrder, socket.sortingOrder + 1));
				lamps[row].enabled = false;
			}
			shown = BossBrain.Throw.None;
		}

		private SpriteRenderer AddSprite(string name, SpriteRenderer stock, Vector3 position, int order)
		{
			var part = new GameObject(name) { layer = stock.gameObject.layer };
			part.transform.SetParent(column.transform, false);
			part.transform.localPosition = position;
			part.transform.localRotation = stock.transform.localRotation;
			var renderer = part.AddComponent<SpriteRenderer>();
			renderer.sharedMaterial = stock.sharedMaterial;
			renderer.sortingLayerID = stock.sortingLayerID;
			renderer.sortingOrder = order;
			return renderer;
		}

		private void Show(BossBrain.Throw warning)
		{
			if (shown == warning)
			{
				return;
			}
			shown = warning;
			var (row, sprite) = warning switch
			{
				BossBrain.Throw.AmmoRoll => (0, 1),
				BossBrain.Throw.Underhand => (0, 2),
				BossBrain.Throw.Explosive => (1, 3),
				BossBrain.Throw.IceBarrel => (2, 4),
				BossBrain.Throw.Snow or BossBrain.Throw.FrostBolt => (3, 5),
				BossBrain.Throw.Ice or BossBrain.Throw.IceWall => (4, 6),
				BossBrain.Throw.BrakeCheck or BossBrain.Throw.Pit or BossBrain.Throw.Cutoff => (5, 7),
				_ => (-1, 0)
			};
			for (int i = 0; i < lamps.Length; i++)
			{
				lamps[i].enabled = i == row;
			}
			if (row >= 0)
			{
				lamps[row].sprite = sprites[sprite];
			}
		}

		private void OnDisable()
		{
			if (column != null)
			{
				column.SetActive(false);
			}
		}

		private void OnDestroy() => Release();

		private void Release()
		{
			if (column != null)
			{
				column.SetActive(false);
				Destroy(column);
			}
			column = null;
			foreach (Sprite sprite in sprites)
			{
				Destroy(sprite);
			}
			Array.Clear(sprites, 0, sprites.Length);
			Destroy(atlas);
			atlas = null;
		}
	}
}
