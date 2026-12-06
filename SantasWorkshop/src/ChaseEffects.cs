using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Owns the temporary blast, snow and slick effects for this race scene.</summary>
	internal sealed class ChaseEffects : MonoBehaviour
	{
		private const float WaveDuration = 0.32f;
		private const float FlashDuration = 0.18f;
		private static readonly Color WaveColor = new Color(0.76f, 0.94f, 1f);
		private readonly List<Object> assets = new List<Object>();
		private ParticleSystem flame, sparks, smoke, frost, breath;
		private readonly ParticleSystem[] nitro = new ParticleSystem[2];
		private Mesh chip, slickMesh;
		private MeshRenderer slickRenderer;
		private Transform iceSpill;
		private Material ice, allyTracer, waveMaterial;
		private TrackManager manager;
		private GameObject stockBlast;
		private AudioClip stockBoom;
		private Transform wave;
		private Light flash;
		private float blastAge, blastRadius;
		private Vector3 slickCenter, slickForward;
		private Vector3 spillCenter, spillForward, spillRight;
		private float spillDistance;
		private float slickLeft, spillLeft, fogLeft, frostLeft;
		private bool frontIced, fogApplied;
		private bool previousFog;
		private Color previousFogColor;
		private float previousFogStart, previousFogEnd;
		private FogMode previousFogMode;
		internal TruckFinaleScene Finale { private get; set; }

		internal float Grip(Vector3 position, bool localDriver)
		{
			if (OnIceSpill(position))
			{
				return IceSpill.Grip;
			}
			if (Finale != null && Finale.OnIce(position))
			{
				return TruckFinaleRules.IceGrip;
			}
			if (OnSlick(position))
			{
				return 0.20f;
			}
			return localDriver && (frontIced || frostLeft > 0f) ? 0.55f : 1f;
		}

		private bool OnIceSpill(Vector3 position)
		{
			Vector3 offset = position - spillCenter;
			return spillLeft > 0f && Mathf.Abs(offset.y) < 3f &&
				IceSpill.Contains(Vector3.Dot(offset, spillRight), Vector3.Dot(offset, spillForward));
		}

		internal bool IceInLane(ChasePath path, float start, float end, float lane)
		{
			if (spillLeft <= 0f)
			{
				return false;
			}
			float from = Mathf.Max(start, spillDistance - 18f), to = Mathf.Min(end, spillDistance + 18f);
			for (float distance = from; distance <= to; distance += 3f)
			{
				if (OnIceSpill(path.Sample(distance, lane).Point))
				{
					return true;
				}
			}
			return from <= to && OnIceSpill(path.Sample(to, lane).Point);
		}

		private bool OnSlick(Vector3 position)
		{
			Vector3 offset = position - slickCenter;
			return slickLeft > 0f && Mathf.Abs(offset.y) < 3f &&
				Mathf.Abs(Vector3.Dot(offset, slickForward)) <= 13f &&
				Mathf.Abs(Vector3.Dot(offset, Vector3.Cross(Vector3.up, slickForward))) <= 5f;
		}

		internal void Build(Shader shader, TrackManager trackManager, Transform tractor)
		{
			manager = trackManager;
			chip = new Mesh { name = "Workshop particle" };
			chip.vertices = new[] { Vector3.up, Vector3.down, Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
			chip.triangles = new[] { 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 2, 1, 3, 2, 1, 4, 3, 1, 5, 4, 1, 2, 5 };
			chip.RecalculateNormals();
			assets.Add(chip);
			flame = Emitter("Blast fireball", MakeMaterial(shader, new Color(1f, 0.39f, 0.07f), 2.8f), 11f, 0.44f, 4.2f, -0.20f);
			sparks = Emitter("Blast sparks", MakeMaterial(shader, new Color(1f, 0.68f, 0.22f), 3f), 23f, 0.72f, 0.48f, 1.1f);
			smoke = Emitter("Blast smoke", MakeMaterial(shader, new Color(0.24f, 0.27f, 0.33f), 0.1f), 6f, 1.7f, 3.2f, -0.38f);
			frost = Emitter("Frost burst", MakeMaterial(shader, new Color(0.63f, 0.87f, 1f), 0.7f), 11f, 1.25f, 1.15f, 0.25f);
			breath = Emitter("Yeti frost breath", MakeMaterial(shader, new Color(0.68f, 0.87f, 1f), 1.15f), 12f, 0.65f, 0.49f, -0.08f);
			var breathShape = breath.shape;
			breathShape.shapeType = ParticleSystemShapeType.Cone;
			breathShape.radius = 0.18f;
			breathShape.angle = 17f;
			Material blueFlame = MakeMaterial(shader, new Color(0.18f, 0.58f, 1f), 3.5f);
			for (int i = 0; i < nitro.Length; i++)
			{
				ParticleSystem jet = Emitter("Nitro exhaust", blueFlame, 15f, 0.23f, 0.62f, 0f);
				jet.transform.SetParent(tractor, false);
				jet.transform.localPosition = new Vector3(i == 0 ? -1.30f : 1.30f, 4.55f, 0.95f) * BossTruck.Scale;
				jet.transform.localRotation = Quaternion.Euler(-67f, 180f, 0f);
				var main = jet.main;
				main.loop = true;
				main.simulationSpace = ParticleSystemSimulationSpace.Local;
				var shape = jet.shape;
				shape.shapeType = ParticleSystemShapeType.Cone;
				shape.radius = 0.15f;
				shape.angle = 12f;
				nitro[i] = jet;
			}
			ice = MakeMaterial(shader, new Color(0.26f, 0.71f, 0.9f), 0.45f);
			allyTracer = MakeMaterial(shader, new Color(0.55f, 0.86f, 1f), 2f);

			GameObject slick = new GameObject("Workshop slick");
			slick.transform.SetParent(transform, false);
			slickMesh = new Mesh { name = "Workshop slick patch" };
			assets.Add(slickMesh);
			slick.AddComponent<MeshFilter>().sharedMesh = slickMesh;
			slickRenderer = slick.AddComponent<MeshRenderer>();
			slickRenderer.sharedMaterial = ice;
			slick.SetActive(false);

			iceSpill = new GameObject("Barrel ice spill").transform;
			iceSpill.SetParent(transform, false);
			iceSpill.gameObject.AddComponent<MeshFilter>().sharedMesh = SpillMesh();
			var spillRenderer = iceSpill.gameObject.AddComponent<MeshRenderer>();
			spillRenderer.sharedMaterial = MakeMaterial(shader, new Color(0.48f, 0.77f, 0.93f), 0.55f);
			spillRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			iceSpill.gameObject.SetActive(false);

			wave = new GameObject("Barrel shock ring").transform;
			wave.SetParent(transform, false);
			waveMaterial = MakeMaterial(shader, WaveColor, 2.5f);
			wave.gameObject.AddComponent<MeshFilter>().sharedMesh = WaveMesh();
			MeshRenderer waveRenderer = wave.gameObject.AddComponent<MeshRenderer>();
			waveRenderer.sharedMaterial = waveMaterial;
			waveRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			wave.gameObject.SetActive(false);

			flash = new GameObject("Barrel blast light").AddComponent<Light>();
			flash.transform.SetParent(transform, false);
			flash.type = LightType.Point;
			flash.color = new Color(1f, 0.62f, 0.27f);
			flash.enabled = false;
		}

		internal void AllyShot(Vector3 origin, Vector3 impact)
		{
			GameObject tracer = new GameObject("Workshop ally tracer");
			tracer.transform.SetParent(transform, false);
			LineRenderer line = tracer.AddComponent<LineRenderer>();
			line.sharedMaterial = allyTracer;
			line.widthMultiplier = 0.14f;
			line.positionCount = 2;
			line.SetPosition(0, origin);
			line.SetPosition(1, impact);
			Object.Destroy(tracer, 0.18f);
		}

		internal void Explosion(Vector3 center, Vector3 road, float radius)
		{
			FindStockBlast();
			if (stockBlast == null)
			{
				Burst(flame, center + Vector3.up * 0.5f, 24);
				Burst(sparks, center, 48);
				Burst(smoke, center + Vector3.up, 21);
			}
			else
			{
				GameObject made = Object.Instantiate(stockBlast, center, Quaternion.identity, transform);
				made.transform.localScale = Vector3.one * 1.15f;
				Transform carParts = made.transform.Find("CarParticles");
				if (carParts != null)
				{
					carParts.gameObject.SetActive(false);
				}
				foreach (ParticleSystem particles in made.GetComponentsInChildren<ParticleSystem>())
				{
					var main = particles.main;
					// The clone has a single owner and lifetime. The stock emitters destroy themselves on stop.
					main.stopAction = ParticleSystemStopAction.None;
					particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
					main.scalingMode = ParticleSystemScalingMode.Hierarchy;
					main.startLifetimeMultiplier *= 0.75f;
					particles.Play(false);
				}
				Object.Destroy(made, 4f);
			}
			if (stockBoom != null)
			{
				SoundController.PlaySoundAtPosition(stockBoom, center, 0.8f, 25f, 500f);
			}

			wave.position = road + Vector3.up * 0.11f;
			flash.transform.position = center + Vector3.up * 0.65f;
			flash.range = radius * 4f;
			blastRadius = radius;
			blastAge = 0f;
			wave.gameObject.SetActive(true);
			UpdateBlast();
		}

		// Stock wreck particles and sound lookup adapted from htubdawg/HalfGripGrenade,
		// Grenade/src/Effects.cs at dc10736e97c2644e92258bfb5a0f1cae7b723556.
		private void FindStockBlast()
		{
			if (stockBlast != null && stockBoom != null)
			{
				return;
			}
			foreach (EnemyController car in manager.Enemies)
			{
				if (car == null)
				{
					continue;
				}
				if (stockBlast == null)
				{
					EnemyCarEffectController source = car.GetComponentInChildren<EnemyCarEffectController>(true);
					if (source != null)
					{
						stockBlast = source.bigExplosionEffect;
					}
				}
				if (stockBoom == null)
				{
					stockBoom = car.destroySound;
				}
				if (stockBlast != null && stockBoom != null)
				{
					break;
				}
			}
		}

		private void Update()
		{
			if (wave != null && wave.gameObject.activeSelf)
			{
				blastAge += Time.deltaTime;
				UpdateBlast();
			}
		}

		private void UpdateBlast()
		{
			float t = Mathf.Clamp01(blastAge / WaveDuration);
			float travel = 1f - t;
			float radius = blastRadius * (1f - 0.82f * travel * travel);
			float fade = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f);
			wave.localScale = new Vector3(radius, 1f, radius);
			waveMaterial.color = Color.Lerp(new Color(0.16f, 0.20f, 0.27f), WaveColor, fade);
			waveMaterial.SetColor("_EmissionColor", WaveColor * (2.5f * fade * fade));
			wave.gameObject.SetActive(t < 1f);

			float light = 1f - Mathf.Clamp01(blastAge / FlashDuration);
			flash.intensity = 25f * light * light;
			flash.enabled = light > 0f;
		}

		private Mesh WaveMesh()
		{
			const int segments = 36;
			var ring = new TestRoute.Surface();
			for (int i = 0; i < segments; i++)
			{
				float a = i * 2f * Mathf.PI / segments;
				float b = (i + 1) * 2f * Mathf.PI / segments;
				Vector3 start = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
				Vector3 end = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b));
				ring.Quad(start, start * 0.89f, end, end * 0.89f);
				if (i % 4 < 2)
				{
					ring.Quad(start * 0.78f, start * 0.72f, end * 0.78f, end * 0.72f);
				}
			}
			var mesh = new Mesh { name = "Barrel shock ring" };
			mesh.SetVertices(ring.Vertices);
			mesh.SetTriangles(ring.Triangles, 0);
			mesh.RecalculateNormals();
			assets.Add(mesh);
			return mesh;
		}

		internal void Slick(Vector3 center, Vector3 forward)
		{
			slickCenter = center;
			slickForward = forward;
			slickLeft = 4f;
			Vector3 right = Vector3.Cross(Vector3.up, forward);
			Vector3 lift = center + Vector3.up * 0.075f;
			TestRoute.Surface patch = new TestRoute.Surface();
			patch.Quad(lift - right * 5f - forward * 13f, lift + right * 5f - forward * 13f,
				lift - right * 5f + forward * 13f, lift + right * 5f + forward * 13f);
			slickMesh.SetVertices(patch.Vertices);
			slickMesh.SetTriangles(patch.Triangles, 0);
			slickMesh.RecalculateNormals();
			slickRenderer.gameObject.SetActive(true);
			Burst(frost, lift + Vector3.up, 24);
		}

		private Mesh SpillMesh()
		{
			int count = IceSpill.Rim.Length;
			var vertices = new Vector3[count + 1];
			var triangles = new int[count * 3];
			for (int i = 0; i < count; i++)
			{
				var (x, z) = IceSpill.Rim[i];
				vertices[i + 1] = new Vector3(x, 0f, z);
				triangles[i * 3 + 1] = i + 1;
				triangles[i * 3 + 2] = (i + 1) % count + 1;
			}
			var mesh = new Mesh { name = "Ice spill outline", vertices = vertices, triangles = triangles };
			mesh.RecalculateNormals();
			assets.Add(mesh);
			return mesh;
		}

		internal void FreezeSpill(Vector3 center, Vector3 forward, float distance)
		{
			spillCenter = center;
			spillForward = forward;
			spillRight = Vector3.Cross(Vector3.up, forward);
			spillDistance = distance;
			spillLeft = IceSpill.Life;
			iceSpill.SetPositionAndRotation(center + Vector3.up * 0.085f, Quaternion.LookRotation(forward));
			iceSpill.gameObject.SetActive(true);
			Burst(frost, center + Vector3.up, 18);
		}

		internal void FrostBreath(Vector3 mouth, Vector3 direction)
		{
			breath.transform.rotation = Quaternion.LookRotation(direction);
			Burst(breath, mouth, 27);
		}

		internal void IcePound(Vector3 deck) => Burst(frost, deck, 15);

		internal void Shatter(Vector3 at) => Burst(frost, at, 40);

		/// <summary>The scene's lit, emissive material in a flat palette colour, for other Workshop effects.</summary>
		internal Material Paint(Shader shader, Color color, float emission) => MakeMaterial(shader, color, emission);

		internal void FreezeDriver(Vector3 position)
		{
			frontIced = true;
			Burst(frost, position + Vector3.up, 24);
			UpdateFog();
		}

		/// <summary>A frost bolt caught the driver: frosted view and the ice grip for <paramref name="seconds"/>.</summary>
		internal void FrostHit(Vector3 position, float seconds)
		{
			frostLeft = Mathf.Max(frostLeft, seconds);
			Burst(frost, position + Vector3.up, 30);
			UpdateFog();
		}

		internal void ClearDriverIce()
		{
			if (frontIced)
			{
				frontIced = false;
				UpdateFog();
			}
		}

		internal void Snow(Vector3 center, bool caught)
		{
			Burst(frost, center, 64);
			if (!caught)
			{
				return;
			}
			fogLeft = 3f;
			UpdateFog();
		}

		private void UpdateFog()
		{
			if (!frontIced && fogLeft <= 0f && frostLeft <= 0f)
			{
				RestoreFog();
				return;
			}
			if (!fogApplied)
			{
				fogApplied = true;
				previousFog = RenderSettings.fog;
				previousFogColor = RenderSettings.fogColor;
				previousFogStart = RenderSettings.fogStartDistance;
				previousFogEnd = RenderSettings.fogEndDistance;
				previousFogMode = RenderSettings.fogMode;
			}
			RenderSettings.fog = true;
			RenderSettings.fogMode = FogMode.Linear;
			RenderSettings.fogColor = new Color(0.46f, 0.58f, 0.69f);
			RenderSettings.fogStartDistance = 8f;
			RenderSettings.fogEndDistance = frontIced || frostLeft > 0f ? 72f : 104f;
		}

		internal void Tick(float dt)
		{
			if (spillLeft > 0f)
			{
				spillLeft -= dt;
				if (spillLeft <= 0f)
				{
					iceSpill.gameObject.SetActive(false);
				}
			}
			if (slickLeft > 0f)
			{
				slickLeft -= dt;
				if (slickLeft <= 0f)
				{
					slickRenderer.gameObject.SetActive(false);
				}
			}
			if (frostLeft > 0f)
			{
				frostLeft = Mathf.Max(0f, frostLeft - dt);
				if (frostLeft == 0f)
				{
					UpdateFog();
				}
			}
			if (fogLeft > 0f)
			{
				fogLeft = Mathf.Max(0f, fogLeft - dt);
				if (fogLeft == 0f)
				{
					UpdateFog();
				}
			}
		}

		internal void Nitro(float boost)
		{
			foreach (ParticleSystem jet in nitro)
			{
				var emission = jet.emission;
				emission.enabled = boost > 0f;
				emission.rateOverTime = 140f * boost;
				if (boost > 0f && !jet.isPlaying)
				{
					jet.Play();
				}
			}
		}

		private ParticleSystem Emitter(string name, Material material, float speed, float lifetime, float size, float gravity)
		{
			GameObject emitter = new GameObject(name);
			emitter.transform.SetParent(transform, false);
			emitter.SetActive(false);
			ParticleSystem particles = emitter.AddComponent<ParticleSystem>();
			var main = particles.main;
			main.playOnAwake = false;
			main.loop = false;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
			main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
			main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
			main.gravityModifier = gravity;
			var emission = particles.emission;
			emission.enabled = false;
			var shape = particles.shape;
			shape.shapeType = ParticleSystemShapeType.Hemisphere;
			shape.radius = 0.75f;
			emitter.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
			var scale = particles.sizeOverLifetime;
			scale.enabled = true;
			scale.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
				new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
			var renderer = emitter.GetComponent<ParticleSystemRenderer>();
			renderer.renderMode = ParticleSystemRenderMode.Mesh;
			renderer.mesh = chip;
			renderer.sharedMaterial = material;
			emitter.SetActive(true);
			return particles;
		}

		private static void Burst(ParticleSystem system, Vector3 center, int count)
		{
			system.transform.position = center;
			system.Emit(count);
			system.Play();
		}

		private Material MakeMaterial(Shader shader, Color color, float emission)
		{
			Material material = new Material(shader) { color = color };
			material.EnableKeyword("_EMISSION");
			material.SetColor("_EmissionColor", color * emission);
			assets.Add(material);
			return material;
		}

		internal void Clear()
		{
			slickLeft = spillLeft = frostLeft = 0f;
			ClearDriverIce();
			fogLeft = 0f;
			breath.Clear();
			slickRenderer.gameObject.SetActive(false);
			iceSpill.gameObject.SetActive(false);
			RestoreFog();
		}

		private void RestoreFog()
		{
			if (!fogApplied)
			{
				return;
			}
			fogApplied = false;
			RenderSettings.fog = previousFog;
			RenderSettings.fogMode = previousFogMode;
			RenderSettings.fogColor = previousFogColor;
			RenderSettings.fogStartDistance = previousFogStart;
			RenderSettings.fogEndDistance = previousFogEnd;
		}

		private void OnDisable()
		{
			RestoreFog();
			if (wave != null)
			{
				wave.gameObject.SetActive(false);
			}
			if (flash != null)
			{
				flash.enabled = false;
			}
		}

		private void OnDestroy()
		{
			foreach (Object asset in assets)
			{
				Object.Destroy(asset);
			}
		}
	}
}
