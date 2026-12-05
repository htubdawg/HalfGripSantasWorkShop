using System;
using System.Collections.Generic;

namespace HalfGripSantasWorkshop
{
	/// <summary>
	/// What one car can do, taken from its equipped stats the way the game's car code uses them (0.419 decompile:
	/// <c>CarControllerNew.FixedUpdate</c>, <c>CarLink.Engine</c>, <c>EnemyController.AccelInGear</c>).
	/// </summary>
	internal struct CarPace
	{
		/// <summary>Fastest it goes on a straight: the redline in top gear, or less where drag and rolling stop it first.</summary>
		public float TopSpeed;
		/// <summary>Sideways grip at rest, in units/s²: each wheel holds <c>2 × tireGrip</c> per unit of its share of the weight.</summary>
		public float Grip;
		/// <summary>The car's <c>downForce</c>: extra weight of <c>downForce × v² / 10000</c> units/s², so more grip at speed.</summary>
		public float DownForce;
		/// <summary>Net forward acceleration at full throttle in the best gear, at <c>i / (n − 1) × TopSpeed</c>.</summary>
		public float[] Accel;

		/// <summary>The fastest it can take a bend of this radius: <c>v² = grip(v) × r</c>.</summary>
		internal float CornerSpeed(float radius, float gravity)
		{
			if (float.IsInfinity(radius) || float.IsNaN(radius))
			{
				return TopSpeed;
			}
			float load = DownForce / 10000f / Math.Max(1f, gravity);
			float denominator = 1f - Grip * radius * load;
			if (denominator <= 0f)
			{
				return TopSpeed;
			}
			return Math.Min(TopSpeed, (float)Math.Sqrt(Grip * radius / denominator));
		}

		/// <summary>Brake for bends on the driven branch, allowing for the tighter radius of an inside lane.</summary>
		internal float AllySpeedLimit(LoopCourse course, float distance, float lane, float gravity, float braking)
		{
			float limit = TopSpeed;
			for (float ahead = 0f; ahead <= 144f; ahead += 24f)
			{
				float radius = Math.Max(1f, TruckPace.Radius(course, distance + ahead) - Math.Abs(lane));
				float bend = CornerSpeed(radius, gravity) * 0.97f;
				limit = Math.Min(limit, (float)Math.Sqrt(bend * bend + 2f * braking * ahead));
			}
			return limit;
		}

		internal float AccelAt(float speed)
		{
			if (Accel == null || Accel.Length < 2 || TopSpeed <= 0f)
			{
				return 0f;
			}
			float at = Math.Clamp(speed / TopSpeed, 0f, 1f) * (Accel.Length - 1);
			int i = Math.Min((int)Math.Floor(at), Accel.Length - 2);
			float t = at - i;
			return Accel[i] + (Accel[i + 1] - Accel[i]) * t;
		}

		/// <summary>The table and top speed from a car's figures (torque curve sampled on a uniform grid from 0 to 1 of the redline).</summary>
		internal static CarPace From(float speedMultiplier, float engineAccel, float[] forwardRatios, float[] torque, float tireGrip,
			float downForce, float airDrag, float rollingFriction, int samples = 9)
		{
			float top = 0f;
			foreach (float ratio in forwardRatios)
			{
				if (ratio > 0f)
				{
					top = Math.Max(top, speedMultiplier / ratio);
				}
			}
			float Net(float v)
			{
				float best = 0f;
				foreach (float ratio in forwardRatios)
				{
					float rev = ratio > 0f ? v * ratio / Math.Max(1f, speedMultiplier) : 2f;
					if (rev < 1f)
					{
						best = Math.Max(best, Curve(torque, rev) * ratio * engineAccel);
					}
				}
				// Rolling: (rollingFriction / 100 + the surface's 1) of a quarter of the weight at each of four wheels. Drag: v² / 10000.
				return best - (rollingFriction / 100f + 1f) - airDrag * v * v / 10000f;
			}
			// Where drag and rolling stop the car short of the redline.
			for (int i = 1; i <= 64; i++)
			{
				float v = top * i / 64f;
				if (Net(v) <= 0f)
				{
					top = top * (i - 1) / 64f;
					break;
				}
			}
			var pace = new CarPace { TopSpeed = top, Grip = 2f * tireGrip, DownForce = downForce, Accel = new float[samples] };
			for (int i = 0; i < samples; i++)
			{
				pace.Accel[i] = Math.Max(0f, Net(top * i / (samples - 1)));
			}
			return pace;
		}

		private static float Curve(float[] samples, float x)
		{
			if (samples == null || samples.Length < 2)
			{
				return 1f;
			}
			float at = Math.Clamp(x, 0f, 1f) * (samples.Length - 1);
			int i = Math.Min((int)Math.Floor(at), samples.Length - 2);
			return samples[i] + (samples[i + 1] - samples[i]) * (at - i);
		}
	}

	/// <summary>
	/// Owner (2026-12-05): the truck performs a little worse than the slowest equipped car on this track: about 10% under what
	/// that car can hold through the loops' bends (not under its top speed on a straight), and with a little less pull. So every
	/// car can catch and pass it, and none can sit on its tail at part throttle.
	///
	/// At any point the truck's limit is 90% of the slowest car's speed for the road ahead: each bend's radius (plus the road's half
	/// width, the room a car's line takes), and a braking approach to the next bend so the truck slows into it the way a car does.
	/// No Unity types (<c>tools/bosssim</c> checks it).
	/// </summary>
	internal sealed class TruckPace
	{
		internal const float Margin = 0.9f;
		internal const float AccelMargin = 0.85f;
		/// <summary>How hard the truck slows for a bend ahead, in units/s² (it brakes much harder when it must).</summary>
		internal const float CornerBraking = 40f;
		private const float Look = 300f;
		private const float Step = 12f;
		private const float Probe = 10f;

		private readonly float gravity;
		private readonly float lineRoom;
		private readonly List<CarPace> cars = new List<CarPace>();

		internal TruckPace(float gravity, float lineRoom)
		{
			this.gravity = gravity;
			this.lineRoom = lineRoom;
		}

		internal int Cars => cars.Count;

		internal void Set(IEnumerable<CarPace> field)
		{
			cars.Clear();
			foreach (CarPace car in field)
			{
				if (car.TopSpeed > 1f && car.Grip > 0f)
				{
					cars.Add(car);
				}
			}
		}

		/// <summary>The slowest car's straight-line speed.</summary>
		internal float SlowestTop()
		{
			float top = float.PositiveInfinity;
			foreach (CarPace car in cars)
			{
				top = Math.Min(top, car.TopSpeed);
			}
			return top;
		}

		/// <summary>The slowest car's speed through a bend of this radius.</summary>
		internal float SlowestCorner(float radius)
		{
			float speed = float.PositiveInfinity;
			foreach (CarPace car in cars)
			{
				speed = Math.Min(speed, car.CornerSpeed(radius + lineRoom, gravity));
			}
			return speed;
		}

		/// <summary>The truck's speed limit at this distance: 90% of the slowest car's, braking for the bends ahead.</summary>
		internal float Limit(LoopCourse course, float distance)
		{
			if (cars.Count == 0)
			{
				return float.PositiveInfinity;
			}
			float limit = Margin * SlowestTop();
			for (float ahead = 0f; ahead <= Look; ahead += Step)
			{
				float bend = Margin * SlowestCorner(Radius(course, distance + ahead));
				limit = Math.Min(limit, (float)Math.Sqrt(bend * bend + 2f * CornerBraking * ahead));
			}
			return limit;
		}

		/// <summary>The truck's pull at this speed: 85% of the weakest car's at the same speed, never quite nothing.</summary>
		internal float Accel(float speed)
		{
			float accel = float.PositiveInfinity;
			foreach (CarPace car in cars)
			{
				accel = Math.Min(accel, car.AccelAt(speed / Margin));
			}
			return cars.Count == 0 ? float.PositiveInfinity : Math.Max(1.5f, AccelMargin * accel);
		}

		/// <summary>The road's radius of curvature here, from the heading a little before and after (infinite on a straight).</summary>
		internal static float Radius(LoopCourse course, float distance)
		{
			var a = course.Sample(distance - Probe);
			var b = course.Sample(distance + Probe);
			float cross = Math.Abs(a.Fx * b.Fz - a.Fz * b.Fx);
			float dot = a.Fx * b.Fx + a.Fz * b.Fz;
			// The turned angle from its sine and cosine without Atan2: good to a few percent up to a right angle over 20 units.
			float angle = dot > 0f ? cross * (1f + cross * cross / 6f) : (float)Math.PI - cross;
			return angle < 1e-4f ? float.PositiveInfinity : 2f * Probe / angle;
		}
	}
}
