using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>
	/// The Arctic exit's reward (PLAN P6): once the local driver is on the exit road after the Yeti is beaten, the North Pole
	/// train runs in on the railway beside the straight and stands at the station as they reach the finish, and Santa's sleigh
	/// sweeps in low behind it, over the road and up into the sky. Cosmetic and per machine: each plays it for its own driver
	/// from <see cref="FinaleTimeline"/>. After an escape there is no train.
	/// </summary>
	internal sealed class ArcticFinale : MonoBehaviour
	{
		private const float CheckInterval = 0.2f;
		private readonly List<Object> owned = new List<Object>();
		private TrackManager manager;
		private Transform course;
		private BerkshireConsist train;
		private Transform trainRoot;
		private SleighRig sleigh;
		private AudioSource chuff, bell, whistle, bells;
		private ParticleSystem steam;
		private Vector3[] flight;
		private float[] flightArc;
		private float nextCheck;
		private bool started, stoodWhistled, failed;
		private float clock, approach, sleighStart;

		internal static void Place(Transform course, TrackManager manager, Shader shader, string folder)
		{
			GameObject root = new GameObject("Arctic finale");
			root.transform.SetParent(course, false);
			ArcticFinale finale = root.AddComponent<ArcticFinale>();
			try
			{
				finale.Build(course, manager, shader, folder);
				Mod.Info("Built the Arctic finale (train and sleigh wait out of sight).");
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

			sleigh = SleighRig.Create(transform, folder, shader);
			Light glow = sleigh.Nose.gameObject.AddComponent<Light>();
			glow.type = LightType.Point;
			glow.color = new Color(1f, .18f, .1f);
			glow.range = 30f;
			glow.intensity = 2f;
			sleigh.gameObject.SetActive(false);

			string arctic = Path.Combine(folder, "arctic");
			Transform engine = train.Cars[0];
			chuff = Speaker(engine, SleighAssets.ReadPcm(Path.Combine(arctic, "train-chuff.wav"), "Train chuff", owned), true, .8f);
			bell = Speaker(engine, SleighAssets.ReadPcm(Path.Combine(arctic, "train-bell.wav"), "Train bell", owned), true, .6f);
			whistle = Speaker(engine, SleighAssets.ReadPcm(Path.Combine(arctic, "train-whistle.wav"), "Train whistle", owned), false, 1f);
			bells = Speaker(sleigh.transform, sleigh.Bells, true, .9f);
			steam = Steam(train.SteamOutlet, Path.Combine(arctic, "steam.png"), shader);
			BuildFlight();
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

		/// <summary>The sleigh's line from <see cref="FinaleTimeline.SleighFlight"/>, so it flies at a steady speed.</summary>
		private void BuildFlight()
		{
			var (points, arc) = FinaleTimeline.SleighFlight();
			flight = Array.ConvertAll(points, p => new Vector3(p.X, p.Y, p.Z));
			flightArc = arc;
		}

		private float ArcAt(int linePoint) => FinaleTimeline.ArcTo(flightArc, linePoint);

		private Vector3 Fly(float distance)
		{
			int hi = Array.BinarySearch(flightArc, distance);
			if (hi < 0)
			{
				hi = ~hi;
			}
			hi = Mathf.Clamp(hi, 1, flight.Length - 1);
			float span = flightArc[hi] - flightArc[hi - 1];
			float t = span > 0f ? Mathf.Clamp01((distance - flightArc[hi - 1]) / span) : 0f;
			return Vector3.Lerp(flight[hi - 1], flight[hi], t);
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
			sleighStart = stand + FinaleTimeline.SleighLag - ArcAt(FinaleTimeline.SleighBesideEngine) / FinaleTimeline.SleighSpeed;
			started = true;
			clock = 0f;
			trainRoot.gameObject.SetActive(true);
			PoseTrain(approach);
			chuff.Play();
			whistle.Play();
			steam.Play();
			Mod.Info($"Arctic finale: the train starts {approach:0} units out and stands in {stand:0.0} s; the sleigh leaves at {sleighStart:0.0} s.");
		}

		private void Play(float dt)
		{
			clock += dt;
			var (remaining, speed) = FinaleTimeline.Train(approach, clock);
			PoseTrain(remaining);
			train.TurnWheels(approach - remaining);
			// The recorded cycle is one driver turn at a walk; following the wheels exactly would chirp, so it only quickens.
			chuff.pitch = Mathf.Lerp(.55f, 1.5f, speed / FinaleTimeline.CruiseSpeed);
			chuff.volume = Mathf.Lerp(chuff.volume, speed > 1f ? .8f : 0f, dt * 2f);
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

			float flown = (clock - sleighStart) * FinaleTimeline.SleighSpeed;
			bool flying = flown >= 0f && flown <= flightArc[flightArc.Length - 1];
			if (flying != sleigh.gameObject.activeSelf)
			{
				sleigh.gameObject.SetActive(flying);
				if (flying)
				{
					bells.Play();
				}
			}
			if (flying)
			{
				Vector3 here = Fly(flown), ahead = Fly(flown + 12f), further = Fly(flown + 40f);
				Vector3 heading = ahead - here;
				// Bank into the turn from how the heading swings over the next stretch of the line.
				Vector3 flat = Vector3.ProjectOnPlane(heading, Vector3.up), next = Vector3.ProjectOnPlane(further - ahead, Vector3.up);
				float swing = flat.sqrMagnitude > 0f && next.sqrMagnitude > 0f ? Vector3.SignedAngle(flat, next, Vector3.up) : 0f;
				sleigh.transform.localPosition = here;
				if (heading.sqrMagnitude > 0f)
				{
					sleigh.transform.localRotation = Quaternion.LookRotation(heading, Vector3.up) * Quaternion.Euler(0f, 0f, Mathf.Clamp(-swing * 1.2f, -28f, 28f));
				}
				sleigh.Pose(clock - sleighStart);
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
