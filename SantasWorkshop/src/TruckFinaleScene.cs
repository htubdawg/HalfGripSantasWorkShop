using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>Draws Santa's resupply and the ice that follows the rig during its last fight.</summary>
	internal sealed class TruckFinaleScene : MonoBehaviour
	{
		private const float IceStep = 4f;
		private const float IceMaxJoin = 18f;
		private readonly Transform[] gifts = new Transform[TruckFinaleRules.GiftCount];
		private readonly List<IceSample> trail = new List<IceSample>(128);
		private readonly List<Vector3> vertices = new List<Vector3>(512);
		private readonly List<int> indices = new List<int>(768);
		private ChasePath path;
		private SleighRig sleigh;
		private AudioSource bells;
		private Mesh cube, ice;
		private float lastIceDistance;
		private bool hasIce, iceDirty;
		private float newestIce = float.NegativeInfinity;
		internal ushort Taken { get; private set; }

		private struct IceSample
		{
			internal float At;
			internal Vector3 Center, Right;
		}

		internal void Build(ChasePath route, string folder, Shader shader, ChaseEffects effects)
		{
			path = route;
			cube = WorkshopProps.UnitCube();
			Material wrap = effects.Paint(shader, new Color(0.10f, 0.53f, 0.30f), 0.35f);
			Material ribbon = effects.Paint(shader, new Color(1f, 0.69f, 0.14f), 1.2f);
			for (int i = 0; i < gifts.Length; i++)
			{
				Transform present = new GameObject("Santa's ammo present").transform;
				present.SetParent(transform, false);
				WorkshopProps.Cube(present, cube, wrap, Vector3.zero, new Vector3(3.3f, 2.4f, 3.1f));
				WorkshopProps.Cube(present, cube, ribbon, Vector3.zero, new Vector3(0.48f, 2.46f, 3.16f));
				WorkshopProps.Cube(present, cube, ribbon, Vector3.zero, new Vector3(3.36f, 2.46f, 0.48f));
				gifts[i] = present;
				present.gameObject.SetActive(false);
			}
			BuildSleigh(folder, shader);

			ice = new Mesh { name = "Truck wheel-width ice trail" };
			ice.MarkDynamic();
			gameObject.AddComponent<MeshFilter>().sharedMesh = ice;
			var renderer = gameObject.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = effects.Paint(shader, new Color(0.35f, 0.70f, 0.87f), 0.75f);
			renderer.shadowCastingMode = ShadowCastingMode.Off;
		}

		private void BuildSleigh(string folder, Shader shader)
		{
			try
			{
				sleigh = SleighRig.Create(transform, folder, shader);
			}
			catch (System.Exception error)
			{
				Mod.Log.LogWarning("Santa's sleigh could not load for the truck fight. " + error);
				return;
			}
			Light glow = sleigh.Nose.gameObject.AddComponent<Light>();
			glow.type = LightType.Point;
			glow.color = new Color(1f, 0.18f, 0.1f);
			glow.range = 30f;
			glow.intensity = 2f;
			bells = sleigh.gameObject.AddComponent<AudioSource>();
			bells.clip = sleigh.Bells;
			bells.outputAudioMixerGroup = SoundController.AmbientGroup;
			bells.spatialBlend = 1f;
			bells.dopplerLevel = 0f;
			bells.minDistance = 50f;
			bells.maxDistance = 550f;
			bells.loop = true;
			bells.playOnAwake = false;
			sleigh.gameObject.SetActive(false);
		}

		internal void Resupply(BossBrain brain)
		{
			float age = brain.FinaleAge;
			int wave = 0;
			for (int next = 1; next < TruckFinaleRules.WaveCount && brain.GiftDrop(next) > 0f; next++)
			{
				wave = next;
			}
			float dropTime = brain.GiftDrop(wave);
			float flightAge = age - dropTime;
			bool flying = sleigh != null && brain.TruckTarget && dropTime > 0f && flightAge < TruckFinaleRules.FlightTime;
			if (flying)
			{
				var road = path.Sample(TruckFinaleRules.FlightDistance(brain.GiftMark(wave), flightAge));
				float y = TruckFinaleRules.FlightHeight(flightAge);
				const float LookAhead = 0.1f;
				sleigh.transform.SetPositionAndRotation(road.Point + Vector3.up * y,
					Quaternion.LookRotation(road.Forward + Vector3.up * (TruckFinaleRules.FlightHeight(flightAge + LookAhead) - y) /
						(TruckFinaleRules.SleighSpeed * LookAhead)));
				if (!sleigh.gameObject.activeSelf)
				{
					sleigh.gameObject.SetActive(true);
					bells.Play();
				}
				sleigh.Pose(flightAge);
			}
			else if (sleigh != null && sleigh.gameObject.activeSelf)
			{
				sleigh.gameObject.SetActive(false);
			}

			for (int i = 0; i < gifts.Length; i++)
			{
				float drop = brain.GiftDrop(i / 3);
				float giftAge = age - drop;
				bool shown = brain.TruckTarget && drop > 0f && giftAge <= TruckFinaleRules.GiftFallTime + TruckFinaleRules.GiftLife &&
					(Taken & (1 << i)) == 0;
				if (shown)
				{
					float fall = Mathf.Clamp01(giftAge / TruckFinaleRules.GiftFallTime);
					float height = Mathf.Lerp(TruckFinaleRules.FlightHeight(0f) - 1f, 1.24f, fall * fall);
					var road = path.Sample(brain.GiftMark(i / 3) - TruckFinaleRules.GiftLead * (1f - fall), TruckFinaleRules.GiftLane(i) * fall);
					gifts[i].SetPositionAndRotation(road.Point + Vector3.up * height,
						Quaternion.LookRotation(road.Forward) * Quaternion.Euler(0f, 45f + 120f * fall, 30f * Mathf.Sin(fall * Mathf.PI)));
				}
				if (gifts[i].gameObject.activeSelf != shown)
				{
					gifts[i].gameObject.SetActive(shown);
				}
			}
		}

		internal bool NearGift(BossBrain brain, int index, Vector3 car, float range)
		{
			if (!brain.TruckTarget || index < 0 || index >= gifts.Length || (Taken & (1 << index)) != 0)
			{
				return false;
			}
			float drop = brain.GiftDrop(index / 3);
			float age = brain.FinaleAge - drop;
			if (drop <= 0f || age < TruckFinaleRules.GiftFallTime || age > TruckFinaleRules.GiftFallTime + TruckFinaleRules.GiftLife)
			{
				return false;
			}
			return (car - path.Sample(brain.GiftMark(index / 3), TruckFinaleRules.GiftLane(index)).Point).sqrMagnitude <= range * range;
		}

		internal void Collect(int index) => Taken |= (ushort)(1 << index);

		internal TruckIcePoint[] CaptureIce()
		{
			int count = Mathf.Min(trail.Count, BossRoom.TruckIceHistory);
			if (count == 0)
			{
				return System.Array.Empty<TruckIcePoint>();
			}
			var points = new TruckIcePoint[count];
			for (int i = 0; i < count; i++)
			{
				IceSample sample = trail[trail.Count - count + i];
				points[i] = new TruckIcePoint(sample.At, sample.Center.x, sample.Center.z, sample.Right.x, sample.Right.z);
			}
			return points;
		}

		internal void Follow(ushort taken, TruckIcePoint[] points)
		{
			Taken |= taken;
			foreach (TruckIcePoint point in points)
			{
				if (point.At > newestIce)
				{
					trail.Add(new IceSample { At = point.At, Center = new Vector3(point.X, 0.07f, point.Z),
						Right = new Vector3(point.RightX, 0f, point.RightZ) });
					newestIce = point.At;
					iceDirty = true;
				}
			}
		}

		internal void Ice(BossBrain brain, BossTruck truck, float clock, bool authority)
		{
			while (trail.Count > 0 && clock - trail[0].At > TruckFinaleRules.IceLife)
			{
				trail.RemoveAt(0);
				iceDirty = true;
			}
			if (authority && brain.TruckTarget && (!hasIce || brain.Distance - lastIceDistance >= IceStep))
			{
				Vector3 right = Vector3.Cross(Vector3.up, truck.HitFrame.forward).normalized;
				Vector3 center = truck.RearPoint;
				center.y = 0.07f;
				trail.Add(new IceSample { At = clock, Center = center, Right = right });
				lastIceDistance = brain.Distance;
				hasIce = iceDirty = true;
			}
			if (iceDirty)
			{
				DrawIce();
				iceDirty = false;
			}
		}

		private void DrawIce()
		{
			vertices.Clear();
			indices.Clear();
			foreach (IceSample sample in trail)
			{
				var across = sample.Right * TruckFinaleRules.IceHalfWidth;
				vertices.Add(transform.InverseTransformPoint(sample.Center - across));
				vertices.Add(transform.InverseTransformPoint(sample.Center + across));
			}
			for (int i = 0; i + 3 < vertices.Count; i += 2)
			{
				if (!JoinIce(trail[i / 2 + 1].Center - trail[i / 2].Center))
				{
					continue;
				}
				indices.Add(i);
				indices.Add(i + 2);
				indices.Add(i + 1);
				indices.Add(i + 1);
				indices.Add(i + 2);
				indices.Add(i + 3);
			}
			ice.Clear();
			ice.SetVertices(vertices);
			ice.SetTriangles(indices, 0);
			ice.RecalculateNormals();
		}

		internal bool OnIce(Vector3 car)
		{
			if (car.y > 3f)
			{
				return false;
			}
			for (int i = 1; i < trail.Count; i++)
			{
				Vector3 a = trail[i - 1].Center, span = trail[i].Center - a;
				if (!JoinIce(span))
				{
					continue;
				}
				float along = Vector3.Dot(car - a, span) / span.sqrMagnitude;
				if (along is < 0f or > 1f)
				{
					continue;
				}
				Vector3 across = Vector3.Lerp(trail[i - 1].Right, trail[i].Right, along);
				if (Mathf.Abs(Vector3.Dot(car - a - span * along, across.normalized)) <= TruckFinaleRules.IceHalfWidth)
				{
					return true;
				}
			}
			return false;
		}

		private static bool JoinIce(Vector3 span) => span.sqrMagnitude is >= 0.01f and <= IceMaxJoin * IceMaxJoin;

		private void OnDestroy()
		{
			Object.Destroy(cube);
			Object.Destroy(ice);
		}
	}
}
