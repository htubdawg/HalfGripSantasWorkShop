using System.Globalization;
using HalfGripSantasWorkshop;
using UnityEngine;

// Offline checks of the loop-per-zone course: road clearance, corners, junctions, unrolled distance, grid, finish and hall.
// Pass a CSV path to also write the roads for tools/routecheck/plot.py.
CourseLeg[] legs = CourseLayout.Legs;
const float Clearance = 2f * TestRoute.HalfWidth + 20f;
const float MinRadius = 130f; // About 40 m: the Village street corners.

for (int l = 0; l < legs.Length; l++)
{
	CourseLeg leg = legs[l];
	for (int i = 1; i < leg.X.Length; i++)
	{
		float step = leg.Arc[i] - leg.Arc[i - 1];
		Require(step > 0.05f && step <= 4.01f, $"{leg.Name} has a bad sample step of {step} units at {i}.");
	}
	if (leg.Closed)
	{
		Require(leg.X[0] == leg.X[^1] && leg.Z[0] == leg.Z[^1], $"{leg.Name} does not close.");
		Require(leg.Length is > 3500f and < 5500f, $"{leg.Name} is {leg.Length:0} units round, outside a 35–55 second lap.");
	}
	// Corner radius from points 20 units apart either side.
	float tightest = float.PositiveInfinity;
	for (float d = leg.Closed ? 0f : 20f; d < leg.Length - (leg.Closed ? 0f : 20f); d += 4f)
	{
		var a = leg.Point(d - 20f);
		var b = leg.Point(d);
		var c = leg.Point(d + 20f);
		float radius = Circumradius(a, b, c);
		tightest = Math.Min(tightest, radius);
	}
	Require(tightest >= MinRadius, $"{leg.Name} has a {tightest:0}-unit corner, tighter than {MinRadius}.");
	Console.WriteLine($"{leg.Name,-20} {(leg.Closed ? "loop" : "road"),-4} {leg.Length,6:0} units, tightest corner radius {tightest:0}");
}

// Every pair of roads keeps a car-and-a-half of snow between them except where they are meant to meet.
var crossing = (X: 3900f, Z: -150f);
int[] loops = LoopCourse.Loops;
int[] incoming = { CourseLayout.Start, CourseLayout.ArcticToPole, CourseLayout.PoleToVillage, CourseLayout.VillageToLake };
int[] outgoing = { CourseLayout.ArcticToPole, CourseLayout.PoleToVillage, CourseLayout.VillageToLake, CourseLayout.Exit };
var cells = new Dictionary<(int, int), List<(int Leg, float Local, float X, float Z)>>();
for (int l = 0; l < legs.Length; l++)
{
	for (int i = 0; i < legs[l].X.Length; i += 2)
	{
		var key = ((int)Math.Floor(legs[l].X[i] / Clearance), (int)Math.Floor(legs[l].Z[i] / Clearance));
		if (!cells.TryGetValue(key, out var list))
		{
			cells[key] = list = new List<(int, float, float, float)>();
		}
		list.Add((l, legs[l].Arc[i], legs[l].X[i], legs[l].Z[i]));
	}
}
int junctionPairs = 0, crossingPairs = 0;
foreach (var (key, list) in cells)
{
	for (int dx = -1; dx <= 1; dx++)
	for (int dz = -1; dz <= 1; dz++)
	{
		if (!cells.TryGetValue((key.Item1 + dx, key.Item2 + dz), out var others))
		{
			continue;
		}
		foreach (var p in list)
		foreach (var q in others)
		{
			if (q.Leg < p.Leg || (q.Leg == p.Leg && q.Local <= p.Local))
			{
				continue;
			}
			float gap = Hypot(p.X - q.X, p.Z - q.Z);
			if (gap >= Clearance)
			{
				continue;
			}
			if (p.Leg == q.Leg)
			{
				CourseLeg road = legs[p.Leg];
				float apart = Math.Abs(p.Local - q.Local);
				if (road.Closed)
				{
					apart = Math.Min(apart, road.Length - apart);
				}
				if (apart < Clearance * 2f)
				{
					continue;
				}
				if (p.Leg == CourseLayout.PoleLoop && Hypot(p.X - crossing.X, p.Z - crossing.Z) < 90f)
				{
					crossingPairs++;
					continue;
				}
				throw new InvalidOperationException($"{road.Name} runs within {gap:0} units of itself at ({p.X:0}, {p.Z:0}).");
			}
			if (Junction(p.Leg, p.Local, q.Leg, q.Local) || Junction(q.Leg, q.Local, p.Leg, p.Local))
			{
				junctionPairs++;
				continue;
			}
			throw new InvalidOperationException(
				$"{legs[p.Leg].Name} and {legs[q.Leg].Name} come within {gap:0} units at ({p.X:0}, {p.Z:0}).");
		}
	}
}
Require(junctionPairs > 0 && crossingPairs > 0, "The forks, merges or the Pole crossing were not found.");
float crossingAngle = CrossingAngle();
Require(crossingAngle > 60f, $"The Pole crossing is too shallow ({crossingAngle:0} degrees).");
Console.WriteLine($"Road clearance ≥ {Clearance:0} units outside {junctionPairs} junction and {crossingPairs} crossing sample pairs; crossing at {crossingAngle:0}°.");

// The finish is east of everything, so stock braking after it can never trip on another road.
for (int l = 0; l < legs.Length; l++)
{
	if (l != CourseLayout.Exit)
	{
		Require(legs[l].X.Max() < TestRoute.FinishX - 300f, $"{legs[l].Name} reaches past the finish line's longitude.");
	}
}

// Unrolled distance: a course that laps twice in every loop, then exits, round-trips at every step.
var course = new LoopCourse();
var path = new ChasePath(course, new List<Vector3>());
float truck = 0f;
int forks = 0;
while (float.IsInfinity(course.Finish))
{
	truck += 10f;
	if (course.Commit(truck, forks % 3 == 2))
	{
		forks++;
	}
}
Require(course.LapsCommitted == 8 && course.ZoneStart(BossBrain.Zone.ArcticExit) < course.Finish, "Laps or exits were committed out of order.");
float previousStart = 0f;
for (var zone = BossBrain.Zone.NorthPole; zone <= BossBrain.Zone.ArcticExit; zone++)
{
	float start = course.ZoneStart(zone);
	Require(start > previousStart && !float.IsInfinity(start), $"{zone} starts out of order.");
	previousStart = start;
}
float worst = 0f;
for (float d = -200f; d < course.Finish + 600f; d += 7f)
{
	var axis = path.Sample(d);
	float back = path.Project(axis.Point, d + 40f);
	worst = Math.Max(worst, Math.Abs(back - d));
	foreach (float lane in new[] { -9f, 9f })
	{
		var side = path.Sample(d, lane);
		Require(Math.Abs((side.Point - axis.Point).magnitude - 9f) < .05f, "A side lane left its line.");
		worst = Math.Max(worst, Math.Abs(path.Project(side.Point, d - 30f) - d));
	}
	var ahead = path.Sample(d + 4f);
	Require((ahead.Point - axis.Point).magnitude is > 3.5f and < 4.3f, $"The drive jumps at {d:0} units.");
}
Require(worst < 1f, $"Distance did not round-trip on every lap (worst {worst:0.00} units).");
Console.WriteLine($"Unrolled drive with {course.LapsCommitted} extra laps: {course.Finish:0} units to the finish, distance round-trips within {worst:0.00}.");

// Grid, truck staging and finish.
for (int slot = 0; slot < TestRoute.GridSize; slot++)
{
	Vector3 position = TestRoute.GridSlot(slot);
	float distance = path.Project(position, 0f);
	Require(distance is < 0f and > -100f, "Grid slot wasn't staged behind the start.");
	Require(Math.Abs(position.z - path.Sample(distance).Point.z) >= 10.9f, "A grid slot blocks the truck's center lane.");
}
Require((path.Sample(0).Point - new Vector3(0, 0, TestRoute.StartZ)).magnitude < .1f, "The signed start distance is wrong.");
Require((path.Sample(course.Finish).Point - new Vector3(TestRoute.FinishX, 0, TestRoute.FinishZ)).magnitude < .5f, "The finish distance is wrong.");
Require(path.Sample(-1000).Forward.x > .99f && path.Sample(-1000).Point.x < -900f, "Sampling behind staging lost the straight.");
float parkedTruck = new BossBrain(new LoopCourse(), 42).Distance;
Require(parkedTruck > -TestRoute.Staging + 55f && parkedTruck < path.Project(TestRoute.GridSlot(5), 0f) - 30f,
	"The truck at the green light doesn't fit between the back of staging and the last grid row.");
var finish = new Vector3(TestRoute.FinishX, 0, TestRoute.FinishZ);
Vector3 before = finish - Vector3.right * 7, after = finish + Vector3.right * 10;
Require(TestRoute.CrossedFinish(before, after) && TestRoute.CrossedFinish(before, finish), "Forward crossing missed the finish.");
Require(TestRoute.CrossedFinish(before + Vector3.forward * 15, after - Vector3.forward * 10), "A diagonal crossing on the road missed the finish.");
Require(!TestRoute.CrossedFinish(after, before) && !TestRoute.CrossedFinish(finish, finish), "Reversing or standing completed the chase.");
Require(!TestRoute.CrossedFinish(before + Vector3.forward * 30, after + Vector3.forward * 30), "Off-road crossing completed the chase.");
Require(path.Sample(course.Finish + TestRoute.Runoff - 5f).Forward.x > .99f, "The runoff isn't a straight beyond the finish.");

// Stadium's racing line and the meshes.
var controls = TestRoute.ControlPoints().ToArray();
var samples = TestRoute.SampleOpen(controls, 10);
Require((samples[0] - controls[0]).sqrMagnitude < .01f && (samples[^1] - controls[^1]).sqrMagnitude < .01f, "The racing line's ends moved.");
for (int i = 1; i < samples.Count; i++)
{
	Require((samples[i] - samples[i - 1]).magnitude is > 0f and < 8f, "The racing line has a gap or a closing segment.");
}
var (roadMesh, paint, snow) = TestRoute.BuildSurfaces(legs);
foreach (var surface in new[] { roadMesh, paint, snow })
	for (int i = 0; i < surface.Triangles.Count; i += 3)
	{
		Vector3 a = surface.Vertices[surface.Triangles[i]], b = surface.Vertices[surface.Triangles[i + 1]],
			c = surface.Vertices[surface.Triangles[i + 2]];
		Require(Vector3.Cross(b - a, c - a).y > 0f, "Mesh triangle was folded or degenerate.");
	}

// The factory hall sits on the Toy Works road's straight, inside the Workshop phase.
int hallLeg = WorkshopStageLayout.Leg;
float hallLocal = WorkshopStageLayout.Local;
var hall = ChasePath.OnLeg(hallLeg, hallLocal);
Require(hallLocal + WorkshopStageLayout.Entrance > CourseLayout.WorkshopZoneStart, "The factory hall begins before the Workshop phase.");
for (float offset = WorkshopStageLayout.Entrance; offset <= WorkshopStageLayout.Exit; offset += 3f)
{
	var lane = ChasePath.OnLeg(hallLeg, hallLocal + offset);
	Require((lane.Point - hall.Point - hall.Forward * offset).magnitude < .2f && Vector3.Dot(hall.Forward, lane.Forward) > .999f,
		"The factory hall left the straight.");
}
for (int l = 0; l < legs.Length; l++)
{
	if (l == hallLeg)
	{
		continue;
	}
	for (int i = 0; i < legs[l].X.Length; i += 4)
	{
		Vector3 offset = new Vector3(legs[l].X[i], 0f, legs[l].Z[i]) - hall.Point;
		float along = Vector3.Dot(offset, hall.Forward);
		float across = Vector3.Dot(offset, Vector3.Cross(Vector3.up, hall.Forward));
		Require(!(along > WorkshopStageLayout.Entrance - 60f && along < WorkshopStageLayout.Exit + 60f && Math.Abs(across) < 150f),
			$"{legs[l].Name} runs through the factory hall.");
	}
}
Require(WorkshopStageLayout.Partition - .625f > TestRoute.HalfWidth && WorkshopStageLayout.Roof - 1.8f > 4.11f * 3.3f,
	"The partition or an overhead fixture can clip the truck or the driving lanes.");
Console.WriteLine("Grid, finish, racing line, road mesh and factory hall checks passed.");

// Set dressing: an independent pass over the final list. Nothing but the factory front (built over the road) and the rails
// (on the snow beside the exit) may come within a shoulder of the asphalt.
var dressing = DressingPlan.Placements;
int nearest = int.MaxValue;
float closest = float.PositiveInfinity;
foreach (var piece in dressing)
{
	if (piece.Piece is Scenery.SantasWorkshop or Scenery.RailSection)
	{
		continue;
	}
	var box = DressingPlan.Footprint(piece.Piece);
	float s = (float)Math.Sin(piece.Yaw * Math.PI / 180.0), c = (float)Math.Cos(piece.Yaw * Math.PI / 180.0);
	foreach (CourseLeg leg in legs)
	{
		for (int i = 0; i < leg.X.Length; i += 2)
		{
			float dx = leg.X[i] - piece.X, dz = leg.Z[i] - piece.Z;
			if (dx * dx + dz * dz > 200f * 200f * piece.Scale * piece.Scale)
			{
				continue;
			}
			float lx = (dx * c - dz * s) / piece.Scale, lz = (dx * s + dz * c) / piece.Scale;
			float ox = Math.Max(Math.Max(box.X0 - lx, lx - box.X1), 0f) * piece.Scale;
			float oz = Math.Max(Math.Max(box.Z0 - lz, lz - box.Z1), 0f) * piece.Scale;
			float gap = (float)Math.Sqrt(ox * ox + oz * oz) - TestRoute.HalfWidth;
			closest = Math.Min(closest, gap);
		}
	}
}
Require(closest >= 3.5f, $"A dressing piece stands {closest:0.0} units from the road edge.");
var front = dressing.Single(p => p.Piece == Scenery.SantasWorkshop);
Require((new Vector3(front.X, 0f, front.Z) - ChasePath.OnLeg(hallLeg, hallLocal - 62f).Point).magnitude < 0.5f,
	"The factory front isn't centred over the Toy Works road.");
Require(dressing.Count is > 1500 and < 4000, $"Unexpected amount of dressing ({dressing.Count}).");
Console.WriteLine($"Set dressing: {dressing.Count} pieces, nearest {closest:0.0} units beyond the road edge, factory front over the road.");

if (args.Length > 1)
{
	using var json = new StreamWriter(args[1]);
	json.WriteLine("[");
	for (int i = 0; i < dressing.Count; i++)
	{
		var p = dressing[i];
		json.Write(string.Create(CultureInfo.InvariantCulture, $"[\"{p.Piece}\",{p.X:0.##},{p.Z:0.##},{p.Yaw:0.##},{p.Scale:0.###}]"));
		json.WriteLine(i + 1 < dressing.Count ? "," : "");
	}
	json.WriteLine("]");
}

if (args.Length > 0)
{
	using var csv = new StreamWriter(args[0]);
	for (int l = 0; l < legs.Length; l++)
	{
		for (int i = 0; i < legs[l].X.Length; i += 2)
		{
			csv.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{l},{legs[l].X[i]},{legs[l].Z[i]}"));
		}
	}
	void Mark(string label, float x, float z) => csv.WriteLine(string.Create(CultureInfo.InvariantCulture, $"mark,{label},{x},{z}"));
	Mark("Start", 0f, TestRoute.StartZ);
	Mark("Finish", TestRoute.FinishX, TestRoute.FinishZ);
	Mark("North Pole", crossing.X, crossing.Z);
	Mark("Toy Works hall", hall.Point.x, hall.Point.z);
	string[] names = { "", "P2", "P3", "P5" };
	for (int i = 0; i < loops.Length; i++)
	{
		var fork = legs[loops[i]].Point(0f);
		Mark("fork", fork.X, fork.Z);
		if (i > 0)
		{
			var merge = legs[loops[i]].Point(CourseLayout.Merge(i));
			Mark(names[i] + " starts", merge.X, merge.Z);
		}
	}
	Console.WriteLine($"Wrote {args[0]}.");
}

bool Junction(int connector, float connectorLocal, int loop, float loopLocal)
{
	CourseLeg road = legs[loop];
	int index = Array.IndexOf(loops, loop);
	if (index < 0)
	{
		return false;
	}
	const float Reach = 700f;
	float WrapDistance(float a, float b)
	{
		float apart = Math.Abs(a - b) % road.Length;
		return Math.Min(apart, road.Length - apart);
	}
	// A connector leaving at the fork, or arriving at the merge.
	if (connector == outgoing[index] && connectorLocal < Reach && WrapDistance(loopLocal, 0f) < Reach)
	{
		return true;
	}
	return connector == incoming[index] && connectorLocal > legs[connector].Length - Reach &&
		WrapDistance(loopLocal, CourseLayout.Merge(index)) < Reach;
}

float CrossingAngle()
{
	CourseLeg pole = legs[CourseLayout.PoleLoop];
	var directions = new List<(float X, float Z)>();
	for (float d = 0f; d < pole.Length; d += 2f)
	{
		var p = pole.Point(d);
		if (Hypot(p.X - crossing.X, p.Z - crossing.Z) < 3f)
		{
			var a = pole.Point(d - 10f);
			var b = pole.Point(d + 10f);
			float length = Hypot(b.X - a.X, b.Z - a.Z);
			directions.Add(((b.X - a.X) / length, (b.Z - a.Z) / length));
		}
	}
	float best = 0f;
	foreach (var u in directions)
	foreach (var v in directions)
	{
		float angle = (float)(Math.Acos(Math.Clamp(Math.Abs(u.X * v.X + u.Z * v.Z), 0f, 1f)) * 180.0 / Math.PI);
		best = Math.Max(best, angle);
	}
	return best;
}

static float Circumradius((float X, float Z) a, (float X, float Z) b, (float X, float Z) c)
{
	float ab = Hypot(a.X - b.X, a.Z - b.Z), bc = Hypot(b.X - c.X, b.Z - c.Z), ca = Hypot(c.X - a.X, c.Z - a.Z);
	float cross = Math.Abs((b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X));
	return cross < 1e-4f ? float.PositiveInfinity : ab * bc * ca / (2f * cross);
}

static float Hypot(float x, float z) => (float)Math.Sqrt(x * x + z * z);

static void Require(bool condition, string message)
{
	if (!condition) throw new InvalidOperationException(message);
}
