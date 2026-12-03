using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Parks the assembled boss truck on the test course for checking the rear bay from a car.</summary>
	internal sealed class BossTruckPreview : MonoBehaviour
	{
		private const float Scale = 3.3f;
		private const float HoldSeconds = 6f;
		private const float HalfCycle = HoldSeconds + BossModel.DoorSeconds;
		private const float CycleLength = HalfCycle * 2f;

		private readonly List<Object> assets = new List<Object>();
		private Transform leftDoor, rightDoor;
		private float phase;

		internal static void Place(Transform course, Shader shader, string folder)
		{
			GameObject parked = new GameObject("Boss truck preview");
			parked.SetActive(false);
			parked.transform.SetParent(course, false);
			// The matching straight runs in +X. Leave room for the doors to swing outside the road edge.
			parked.transform.localPosition = new Vector3(12f, TestRoute.SnowHeight, -TestRoute.Radius - TestRoute.HalfWidth - 9f);
			parked.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
			BossTruckPreview preview = null;
			try
			{
				preview = parked.AddComponent<BossTruckPreview>();
				preview.Build(shader, folder);
				// Activate only the complete assembly. Unity only calls OnDestroy on active objects.
				parked.SetActive(true);
				Mod.Info("Parked the Santa's Workshop boss truck by the starting straight.");
			}
			catch (Exception e)
			{
				preview?.ReleaseAssets();
				parked.SetActive(false);
				Object.Destroy(parked);
				Mod.Log.LogWarning("Could not build the Santa's Workshop truck preview: " + e);
			}
		}

		private void Build(Shader shader, string folder)
		{
			Material[] materials = new Material[BossModel.Palette.Length + 2];
			materials[0] = MakeMaterial(shader, Color.white, LoadTexture(folder, "truck.png"));
			materials[1] = MakeMaterial(shader, Color.white, LoadTexture(folder, "yeti-coat.png"));
			for (int i = 0; i < BossModel.Palette.Length; i++)
			{
				materials[i + 2] = MakeMaterial(shader, BossModel.Palette[i]);
			}

			Transform tractor = Part(transform, "Tractor", BossModel.Tractor, materials);
			Transform trailer = Part(transform, "Trailer shell", BossModel.Trailer, materials, BossModel.Kingpin);
			Part(trailer, "Rear frame", BossModel.RearFrame, materials);
			Part(trailer, "Blackout liner", BossModel.Blackout, materials);
			Part(trailer, "Standing platform", BossModel.Platform, materials);
			leftDoor = Part(trailer, "Left door", BossModel.LeftDoor, materials, BossModel.LeftHinge);
			rightDoor = Part(trailer, "Right door", BossModel.RightDoor, materials, BossModel.RightHinge);
			Transform yeti = Part(trailer, "Yeti", BossModel.Yeti, materials, BossModel.YetiStand);
			yeti.localRotation = Quaternion.Euler(0f, 180f, 0f);

			var wheel = ReadMesh("Truck wheel", BossModel.Wheel, materials);
			foreach (Vector3 point in BossModel.TractorWheels)
			{
				Attach(tractor, "Wheel", wheel.mesh, wheel.materials, point);
			}
			foreach (Vector3 point in BossModel.TrailerWheels)
			{
				Attach(trailer, "Wheel", wheel.mesh, wheel.materials, point);
			}
		}

		private void Update()
		{
			phase = (phase + Time.deltaTime) % CycleLength;
			float openness = DoorOpenness(phase);
			leftDoor.localRotation = Quaternion.Euler(0f, BossModel.LeftAngle * openness, 0f);
			rightDoor.localRotation = Quaternion.Euler(0f, BossModel.RightAngle * openness, 0f);
		}

		/// <summary>A closed hold, opening, open hold, then closing. Use scaled time so the preview pauses with the race.</summary>
		internal static float DoorOpenness(float phase)
		{
			float swing = Math.Min(phase - HoldSeconds, CycleLength - phase);
			return Math.Max(0f, Math.Min(1f, swing / BossModel.DoorSeconds));
		}

		private Transform Part(Transform parent, string name, string model, Material[] materials, Vector3 position = default)
		{
			var part = ReadMesh(name, model, materials);
			return Attach(parent, name, part.mesh, part.materials, position);
		}

		private static Transform Attach(Transform parent, string name, Mesh mesh, Material[] materials, Vector3 position)
		{
			GameObject part = new GameObject(name);
			part.transform.SetParent(parent, false);
			part.transform.localPosition = position * Scale;
			part.AddComponent<MeshFilter>().sharedMesh = mesh;
			part.AddComponent<MeshRenderer>().sharedMaterials = materials;
			return part.transform;
		}

		private (Mesh mesh, Material[] materials) ReadMesh(string name, string model, Material[] palette)
		{
			using MemoryStream packed = new MemoryStream(Convert.FromBase64String(model));
			using DeflateStream unpacked = new DeflateStream(packed, CompressionMode.Decompress);
			using BinaryReader reader = new BinaryReader(unpacked);
			int count = reader.ReadUInt16();
			Vector3[] vertices = new Vector3[count];
			Vector3[] normals = new Vector3[count];
			Vector2[] uv = new Vector2[count];
			for (int i = 0; i < count; i++)
			{
				vertices[i] = ReadVector(reader) * Scale;
				normals[i] = ReadVector(reader);
				uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			}

			Mesh mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
			assets.Add(mesh);
			mesh.vertices = vertices;
			mesh.normals = normals;
			mesh.uv = uv;
			mesh.subMeshCount = reader.ReadByte();
			Material[] materials = new Material[mesh.subMeshCount];
			for (int sub = 0; sub < materials.Length; sub++)
			{
				materials[sub] = palette[reader.ReadByte()];
				int[] triangles = new int[reader.ReadUInt16()];
				for (int i = 0; i < triangles.Length; i++)
				{
					triangles[i] = reader.ReadUInt16();
				}
				mesh.SetTriangles(triangles, sub, false);
			}
			mesh.RecalculateBounds();
			mesh.UploadMeshData(true);
			return (mesh, materials);
		}

		private static Vector3 ReadVector(BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

		private Material MakeMaterial(Shader shader, Color color, Texture2D texture = null)
		{
			// Use the same lit shader as Stadium's floor, which is available in the player build.
			Material material = new Material(shader) { color = color, hideFlags = HideFlags.HideAndDontSave };
			assets.Add(material);
			if (texture != null)
			{
				material.SetTexture("_BaseMap", texture);
			}
			material.SetFloat("_Smoothness", 0.10f);
			return material;
		}

		private Texture2D LoadTexture(string folder, string name)
		{
			byte[] png = File.ReadAllBytes(Path.Combine(folder, "textures", name));
			Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
			{
				name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
				hideFlags = HideFlags.HideAndDontSave,
			};
			assets.Add(texture);
			if (!ImageConversion.LoadImage(texture, png, true))
			{
				throw new InvalidDataException("Could not read " + name);
			}
			return texture;
		}

		private void OnDestroy() => ReleaseAssets();

		private void ReleaseAssets()
		{
			foreach (Object asset in assets)
			{
				Object.Destroy(asset);
			}
			assets.Clear();
		}
	}
}
