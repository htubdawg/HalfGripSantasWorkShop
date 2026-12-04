using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Owns the sleigh and its five-buck team. The caller sets the root pose and flight time.</summary>
	internal sealed class SleighRig : MonoBehaviour
	{
		// Formation from HalfGripOpenWorld@e3abf22fee80d1deac9aeefc391f863dfa99f1fa:tools/santa/README.md.
		private static readonly (float X, float Y, float Z, float Phase, float Size)[] Formation =
		{
			(-.80f, .02f, 3.25f, .32f, 1.06f), (.80f, .03f, 3.34f, 2.71f, 1.06f),
			(-.81f, .14f, 5.80f, 4.58f, 1.06f), (.81f, .19f, 5.90f, 1.33f, 1.06f),
			(0f, .35f, 8.51f, 3.82f, 1.12f),
		};

		private readonly List<Object> owned = new List<Object>();
		private readonly Transform[][] bones = new Transform[Formation.Length][];
		private ReindeerTeam bucks;
		private SleighHarness harness;
		private Vector3[] hooks;
		internal Transform Nose { get; private set; }
		internal AudioClip Bells { get; private set; }

		internal static SleighRig Create(Transform parent, string modFolder, Shader shader)
		{
			var root = new GameObject("Santa's sleigh team");
			root.transform.SetParent(parent, false);
			SleighRig rig = root.AddComponent<SleighRig>();
			try
			{
				rig.Build(modFolder, shader);
				return rig;
			}
			catch
			{
				root.SetActive(false);
				Object.Destroy(root);
				throw;
			}
		}

		private void Build(string modFolder, Shader shader)
		{
			gameObject.AddComponent<MeshFilter>().sharedMesh =
				SleighAssets.Model(modFolder, shader, owned, out var paints, out hooks);
			gameObject.AddComponent<MeshRenderer>().sharedMaterials = paints;
			Bells = SleighAssets.Bells(modFolder, owned);
			bucks = new ReindeerTeam(shader);
			for (int i = 0; i < Formation.Length; i++)
			{
				var (x, y, z, _, size) = Formation[i];
				bones[i] = bucks.AddBuck(transform, new Vector3(-x, y, z) * 3.3f, size);
			}
			Nose = new GameObject("Lead buck nose").transform;
			Nose.SetParent(bones[4][5], false);
			Nose.localPosition = new Vector3(0f, -.031f, .265f) * 3.3f;
			GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			core.name = "Red nose core";
			core.transform.SetParent(Nose, false);
			core.transform.localScale = new Vector3(.045f, .034f, .032f) * 6.6f;
			Collider collider = core.GetComponent<Collider>();
			collider.enabled = false;
			Object.Destroy(collider);
			var renderer = core.GetComponent<MeshRenderer>();
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.sharedMaterial = SleighAssets.Lit(shader, owned, core.name, new Color(.85f, .024f, .014f), .24f);
			SleighAssets.Emit(renderer.sharedMaterial, new Color(3.8f, .065f, .015f));
			harness = new SleighHarness(transform, bones, shader, owned);
			Pose(0f);
		}

		internal void Pose(float flightTime)
		{
			for (int i = 0; i < Formation.Length; i++)
			{
				bucks.Gallop(bones[i], flightTime, Formation[i].Phase);
			}
			harness.Draw(transform, hooks, bones, flightTime);
		}

		private void OnDestroy()
		{
			bucks?.Dispose();
			foreach (Object resource in owned)
			{
				Object.Destroy(resource);
			}
		}
	}
}
