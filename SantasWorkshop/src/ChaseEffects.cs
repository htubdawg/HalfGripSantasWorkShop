using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Owns the temporary blast, snow and slick effects for this race scene.</summary>
	internal sealed class ChaseEffects : MonoBehaviour
	{
		private readonly List<Object> assets = new List<Object>();
		private ParticleSystem flame, sparks, smoke, frost;
		private Mesh chip, slickMesh;
		private MeshRenderer slickRenderer;
		private Material ice, sap, allyTracer;
		private Vector3 slickCenter, slickForward;
		private float slickLeft, sapLeft, fogLeft;
		private bool sapPatch;
		private bool previousFog;
		private Color previousFogColor;
		private float previousFogStart, previousFogEnd;
		private FogMode previousFogMode;

		internal float Grip(Vector3 position) => sapLeft > 0f || OnSlick(position) ? 0.55f : 1f;

		private bool OnSlick(Vector3 position)
		{
			Vector3 offset = position - slickCenter;
			return slickLeft > 0f && Mathf.Abs(offset.y) < 3f &&
				Mathf.Abs(Vector3.Dot(offset, slickForward)) <= 13f &&
				Mathf.Abs(Vector3.Dot(offset, Vector3.Cross(Vector3.up, slickForward))) <= 5f;
		}

		internal void Build(Shader shader)
		{
			chip = new Mesh { name = "Workshop particle" };
			chip.vertices = new[] { Vector3.up, Vector3.down, Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
			chip.triangles = new[] { 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 2, 1, 3, 2, 1, 4, 3, 1, 5, 4, 1, 2, 5 };
			chip.RecalculateNormals();
			assets.Add(chip);
			flame = Emitter("Blast flash", MakeMaterial(shader, new Color(1f, 0.66f, 0.19f), 3.5f), 7.5f, 0.30f, 3.4f, -0.18f);
			sparks = Emitter("Blast sparks", MakeMaterial(shader, new Color(1f, 0.48f, 0.08f), 2.5f), 17f, 0.5f, 0.55f, 1.1f);
			smoke = Emitter("Blast smoke", MakeMaterial(shader, new Color(0.25f, 0.27f, 0.31f), 0.1f), 5f, 1.15f, 2.2f, -0.25f);
			frost = Emitter("Frost burst", MakeMaterial(shader, new Color(0.63f, 0.87f, 1f), 0.7f), 11f, 1.25f, 1.15f, 0.25f);
			ice = MakeMaterial(shader, new Color(0.26f, 0.71f, 0.9f), 0.45f);
			sap = MakeMaterial(shader, new Color(0.37f, 0.75f, 0.18f), 0.55f);
			allyTracer = MakeMaterial(shader, new Color(0.55f, 0.86f, 1f), 2f);

			GameObject slick = new GameObject("Workshop slick");
			slick.transform.SetParent(transform, false);
			slickMesh = new Mesh { name = "Workshop slick patch" };
			assets.Add(slickMesh);
			slick.AddComponent<MeshFilter>().sharedMesh = slickMesh;
			slickRenderer = slick.AddComponent<MeshRenderer>();
			slick.SetActive(false);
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

		internal void Explosion(Vector3 center)
		{
			Burst(flame, center + Vector3.up * 1.5f, 20);
			Burst(sparks, center, 48);
			Burst(smoke, center + Vector3.up * 2.3f, 22);
		}

		internal void Slick(Vector3 center, Vector3 forward, bool frozen)
		{
			slickCenter = center;
			slickForward = forward;
			slickLeft = 4f;
			sapPatch = !frozen;
			Vector3 right = Vector3.Cross(Vector3.up, forward);
			Vector3 lift = center + Vector3.up * 0.075f;
			TestRoute.Surface patch = new TestRoute.Surface();
			patch.Quad(lift - right * 5f - forward * 13f, lift + right * 5f - forward * 13f,
				lift - right * 5f + forward * 13f, lift + right * 5f + forward * 13f);
			slickMesh.SetVertices(patch.Vertices);
			slickMesh.SetTriangles(patch.Triangles, 0);
			slickMesh.RecalculateNormals();
			slickRenderer.sharedMaterial = frozen ? ice : sap;
			slickRenderer.gameObject.SetActive(true);
			Burst(frost, lift + Vector3.up, frozen ? 24 : 9);
		}

		internal void Snow(Vector3 center, bool caught)
		{
			Burst(frost, center, 64);
			if (!caught)
			{
				return;
			}
			if (fogLeft <= 0f)
			{
				previousFog = RenderSettings.fog;
				previousFogColor = RenderSettings.fogColor;
				previousFogStart = RenderSettings.fogStartDistance;
				previousFogEnd = RenderSettings.fogEndDistance;
				previousFogMode = RenderSettings.fogMode;
			}
			fogLeft = 3f;
			RenderSettings.fog = true;
			RenderSettings.fogMode = FogMode.Linear;
			RenderSettings.fogColor = new Color(0.46f, 0.58f, 0.69f);
			RenderSettings.fogStartDistance = 8f;
			RenderSettings.fogEndDistance = 104f;
		}

		internal void Tick(float dt, Vector3 player)
		{
			sapLeft = sapPatch && OnSlick(player) ? 2.5f : Mathf.Max(0f, sapLeft - dt);
			if (slickLeft > 0f)
			{
				slickLeft -= dt;
				if (slickLeft <= 0f)
				{
					slickRenderer.gameObject.SetActive(false);
				}
			}
			if (fogLeft > 0f && fogLeft <= dt)
			{
				RestoreFog();
			}
			else if (fogLeft > 0f)
			{
				fogLeft -= dt;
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
			slickLeft = sapLeft = 0f;
			slickRenderer.gameObject.SetActive(false);
			RestoreFog();
		}

		private void RestoreFog()
		{
			if (fogLeft <= 0f)
			{
				return;
			}
			fogLeft = 0f;
			RenderSettings.fog = previousFog;
			RenderSettings.fogMode = previousFogMode;
			RenderSettings.fogColor = previousFogColor;
			RenderSettings.fogStartDistance = previousFogStart;
			RenderSettings.fogEndDistance = previousFogEnd;
		}

		private void OnDisable() => RestoreFog();

		private void OnDestroy()
		{
			foreach (Object asset in assets)
			{
				Object.Destroy(asset);
			}
		}
	}
}
