using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>
	/// The Arctic exit's reward: the North Pole train runs in and stands at the station as the local driver reaches the finish.
	/// Each machine plays it for its own driver using <see cref="FinaleTimeline"/>.
	/// </summary>
	internal sealed class ArcticFinale : MonoBehaviour
	{
		private const float CheckInterval = 0.2f;
		private const float ChuffVolume = 0.64f;
		private readonly List<Object> owned = new List<Object>();
		private TrackManager manager;
		private Transform course;
		private BerkshireConsist train;
		private Transform trainRoot;
		private AudioSource chuff, bell, whistle;
		private ParticleSystem steam;
		private float nextCheck;
		private bool started, stoodWhistled, failed;
		private float clock, approach;

		internal static void Place(Transform course, TrackManager manager, Shader shader, string folder)
		{
			GameObject root = new GameObject("Arctic finale");
			root.transform.SetParent(course, false);
			ArcticFinale finale = root.AddComponent<ArcticFinale>();
			try
			{
				finale.Build(course, manager, shader, folder);
				Mod.Info("Built the Arctic finale. The train waits out of sight.");
			}
			catch (Exception e)
			{
				root.SetActive(false);
				Object.Destroy(root);
				Mod.Log.LogWarning("Could not build the Arctic finale: " + e);
			}
		}

		private void Build(Transform courseRoot, TrackManager trackManager, Shader shader, string folder)
		{
			manager = trackManager;
			course = courseRoot;
			train = BerkshireConsist.Create(transform, shader, FinaleTimeline.Coaches);
			trainRoot = train.Cars[0].parent;
			trainRoot.localRotation = Quaternion.Euler(0f, -90f, 0f);
			PoseTrain(FinaleTimeline.MaxApproach);
			trainRoot.gameObject.SetActive(false);

			string arctic = Path.Combine(folder, "arctic");
			Transform engine = train.Cars[0];
			chuff = Speaker(engine, SleighAssets.ReadPcm(Path.Combine(arctic, "train-chuff.wav"), "Train chuff", owned), true, ChuffVolume);
			bell = Speaker(engine, SleighAssets.ReadPcm(Path.Combine(arctic, "train-bell.wav"), "Train bell", owned), true, 0.48f);
			whistle = Speaker(engine, SleighAssets.ReadPcm(Path.Combine(arctic, "train-whistle.wav"), "Train whistle", owned), false, 0.8f);
			steam = Steam(train.SteamOutlet, Path.Combine(arctic, "steam.png"), shader);
		}

		private AudioSource Speaker(Transform parent, AudioClip clip, bool loop, float volume)
		{
			AudioSource source = parent.gameObject.AddComponent<AudioSource>();
			source.clip = clip;
			source.loop = loop;
			source.volume = volume;
			source.playOnAwake = false;
			source.spatialBlend = 1f;
			source.rolloffMode = AudioRolloffMode.Linear;
			source.minDistance = 40f;
			source.maxDistance = 1800f;
			source.dopplerLevel = 0f;
			return source;
		}

		/// <summary>Pixel steam puffs from the shipped three-frame sheet, on the see-through sprite shader the game keeps.</summary>
		private ParticleSystem Steam(Transform outlet, string sheet, Shader fallback)
		{
			Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Train steam", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
			owned.Add(texture);
			if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(sheet), true))
			{
				throw new InvalidDataException("Could not load " + sheet);
			}
			Shader sprite = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
			Material material = new Material(sprite != null ? sprite : fallback) { name = "Train steam", mainTexture = texture };
			owned.Add(material);
			if (material.HasProperty("_BaseMap"))
			{
				material.SetTexture("_BaseMap", texture);
			}

			GameObject emitter = new GameObject("Train steam");
			emitter.transform.SetParent(outlet, false);
			emitter.SetActive(false);
			ParticleSystem particles = emitter.AddComponent<ParticleSystem>();
			var main = particles.main;
			main.playOnAwake = false;
			main.loop = true;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 11f);
			main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
			main.startSize = new ParticleSystem.MinMaxCurve(5f, 9f);
			main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
			main.gravityModifier = -0.15f;
			main.maxParticles = 160;
			var shape = particles.shape;
			shape.shapeType = ParticleSystemShapeType.Cone;
			shape.angle = 12f;
			shape.radius = 0.6f;
			emitter.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
			var sheetFrames = particles.textureSheetAnimation;
			sheetFrames.enabled = true;
			sheetFrames.numTilesX = 3;
			sheetFrames.numTilesY = 1;
			sheetFrames.startFrame = new ParticleSystem.MinMaxCurve(0f, 2.99f);
			sheetFrames.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
			var grow = particles.sizeOverLifetime;
			grow.enabled = true;
			grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, .5f), new Keyframe(1f, 1.6f)));
			var fade = particles.colorOverLifetime;
			fade.enabled = true;
			var gradient = new Gradient();
			gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(.75f, .8f, .9f), 1f) },
				new[] { new GradientAlphaKey(.9f, 0f), new GradientAlphaKey(.7f, .6f), new GradientAlphaKey(0f, 1f) });
			fade.color = gradient;
			var renderer = emitter.GetComponent<ParticleSystemRenderer>();
			renderer.renderMode = ParticleSystemRenderMode.Billboard;
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			emitter.SetActive(true);
			return particles;
		}

		private void PoseTrain(float remaining)
		{
			trainRoot.localPosition = new Vector3(FinaleTimeline.StopX + remaining, FinaleTimeline.RailheadHeight, FinaleTimeline.RailZ);
		}

		private void Update()
		{
			if (failed)
			{
				return;
			}
			try
			{
				if (!started)
				{
					Watch();
				}
				else
				{
					Play(Time.deltaTime);
				}
			}
			catch (Exception e)
			{
				failed = true;
				Mod.Log.LogWarning("Santa's Workshop stopped the Arctic finale: " + e);
				gameObject.SetActive(false);
			}
		}

		/// <summary>Starts once the local driver is committed to the finish on the exit road and the Yeti didn't get away.</summary>
		private void Watch()
		{
			if (Time.time < nextCheck || manager == null || !manager.raceStarted || manager.playerCarController == null)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			Vector3 local = course.InverseTransformPoint(manager.playerCarController.transform.position);
			if (local.x < CourseLayout.FinishX - 2600f || !BossChase.FinaleAllowed)
			{
				return;
			}
			CourseLeg exit = CourseLayout.Legs[CourseLayout.Exit];
			var (along, error) = exit.Nearest(local.x, local.z, 0f, CourseLayout.FinishLocal);
			if (along < FinaleTimeline.TriggerLocal || error > TestRoute.HalfWidth + 20f)
			{
				return;
			}
			Rigidbody body = manager.playerCarController.rb;
			float speed = body == null ? 0f : Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude;
			float stopTime = FinaleTimeline.StopTime(CourseLayout.FinishLocal - along, speed);
			approach = FinaleTimeline.Approach(stopTime);
			float stand = FinaleTimeline.Arrival(approach);
			started = true;
			clock = 0f;
			trainRoot.gameObject.SetActive(true);
			PoseTrain(approach);
			chuff.Play();
			whistle.Play();
			steam.Play();
			Mod.Info($"Arctic finale: the train starts {approach:0} units out and stands in {stand:0.0} s.");
		}

		private void Play(float dt)
		{
			clock += dt;
			var (remaining, speed) = FinaleTimeline.Train(approach, clock);
			PoseTrain(remaining);
			train.TurnWheels(approach - remaining);
			// The recorded cycle is one driver turn at a walk; following the wheels exactly would chirp, so it only quickens.
			chuff.pitch = Mathf.Lerp(.55f, 1.5f, speed / FinaleTimeline.CruiseSpeed);
			chuff.volume = Mathf.Lerp(chuff.volume, speed > 1f ? ChuffVolume : 0f, dt * 2f);
			var emission = steam.emission;
			emission.rateOverTime = speed > 1f ? 8f + speed * 0.2f : 3f;
			if (speed < 25f && speed > 0f && !bell.isPlaying)
			{
				bell.Play();
			}
			if (speed <= 0f && !stoodWhistled)
			{
				stoodWhistled = true;
				whistle.Play();
				bell.loop = false;
			}

		}

		private void OnDestroy()
		{
			foreach (Object resource in owned)
			{
				Object.Destroy(resource);
			}
		}
	}
}
