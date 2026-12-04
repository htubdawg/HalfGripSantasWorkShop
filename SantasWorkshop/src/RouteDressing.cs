using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Builds <see cref="DressingPlan"/> in the scene from the shared Village and Arctic kits.</summary>
	internal static class RouteDressing
	{
		internal static VillageAssets Place(Transform course, Shader shader)
		{
			VillageAssets kit = null;
			try
			{
				kit = VillageAssets.Create(course, shader);
				kit.gameObject.name = "Route dressing";
				int solid = 0;
				foreach (Placement piece in DressingPlan.Placements)
				{
					Transform prop = Add(kit, piece);
					prop.localScale = Vector3.one * piece.Scale;
					if (piece.Solid)
					{
						AddCollider(prop, piece.Piece);
						solid++;
					}
				}
				Mod.Info($"Dressed the Workshop roads with {DressingPlan.Placements.Count} pieces ({solid} solid).");
				return kit;
			}
			catch (Exception e)
			{
				// Scenery is optional: the chase still runs on bare snow.
				if (kit != null)
				{
					kit.gameObject.SetActive(false);
					Object.Destroy(kit.gameObject);
				}
				Mod.Log.LogWarning("Could not dress the Santa's Workshop roads: " + e);
				return null;
			}
		}

		private static Transform Add(VillageAssets kit, Placement piece)
		{
			Vector3 position = new Vector3(piece.X, 0f, piece.Z);
			Quaternion rotation = Quaternion.Euler(0f, piece.Yaw, 0f);
			return piece.Piece switch
			{
				Scenery.IceShelf => kit.Add(ArcticAsset.IceShelf, position, rotation),
				Scenery.IceSpires => kit.Add(ArcticAsset.IceSpires, position, rotation),
				Scenery.Snowbank => kit.Add(ArcticAsset.Snowbank, position, rotation),
				Scenery.RailSection => kit.Add(ArcticAsset.RailSection, position, rotation),
				Scenery.NorthPolePlatform => kit.Add(ArcticAsset.NorthPolePlatform, position, rotation),
				_ => kit.Add((VillageAsset)Enum.Parse(typeof(VillageAsset), piece.Piece.ToString()), position, rotation),
			};
		}

		/// <summary>A box round each piece; the factory front keeps its real shape so the road runs through its opening.</summary>
		private static void AddCollider(Transform prop, Scenery piece)
		{
			Mesh mesh = prop.GetComponent<MeshFilter>().sharedMesh;
			if (piece == Scenery.SantasWorkshop)
			{
				prop.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
				return;
			}
			BoxCollider box = prop.gameObject.AddComponent<BoxCollider>();
			box.center = mesh.bounds.center;
			box.size = mesh.bounds.size;
		}
	}
}
