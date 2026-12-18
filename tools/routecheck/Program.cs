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

// A late exit decision must leave a lagging driver on their extra lap until they reach the chosen fork.
var guided = new LoopCourse();
for (int i = 0; i < loops.Length; i++)
{
	float lapFork = guided.NextFork;
	Require(!guided.ExitOpen(i) && guided.TryFork(lapFork - 140f, out int shownLoop, out bool shownExit) && shownLoop == i && !shownExit,
		$"{legs[loops[i]].Name} did not start with its exit closed.");
	guided.Decide(false);
	float exitFork = guided.NextFork;
	guided.Decide(true);
	Require(guided.ExitOpen(i) && guided.TryFork(exitFork - 140f, out shownLoop, out shownExit) && shownLoop == i && shownExit &&
		guided.TryFork(lapFork + 30f, out shownLoop, out shownExit) && shownLoop == i && !shownExit,
		$"{legs[loops[i]].Name} gave a lagging driver the wrong lap's instruction.");

	float local = LoopCourse.ExitGateLocal(i, TestRoute.HalfWidth);
	Require(LoopCourse.ExitIsRight(i, local) == (i != 1), $"{legs[outgoing[i]].Name} has the wrong exit direction.");
	var gate = ChasePath.OnLeg(outgoing[i], local);
	Vector3 right = new Vector3(gate.Forward.z, 0f, -gate.Forward.x);
	foreach (float side in new[] { -1f, 0f, 1f })
	{
		Vector3 edge = gate.Point + side * (TestRoute.HalfWidth + 1f) * right;
		for (int l = 0; l < legs.Length; l++)
		{
			if (l != outgoing[i])
			{
				float error = legs[l].Nearest(edge.x, edge.z, 0f, legs[l].Length).Error;
				Require(error > (TestRoute.HalfWidth + 8f) * (TestRoute.HalfWidth + 8f),
					$"{legs[outgoing[i]].Name}'s barricade intrudes on {legs[l].Name}.");
			}
		}
	}
	Console.WriteLine($"{legs[outgoing[i]].Name,-20} barricade at {local:0} units, clear of every other road.");
}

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

// Ice clips at the asphalt, then tests grip with those same triangles.
var straightRoad = new TestRoute.Surface();
straightRoad.Quad(new Vector3(-22f, 0f, 0f), new Vector3(22f, 0f, 0f),
	new Vector3(-22f, 0f, 40f), new Vector3(22f, 0f, 40f));
var straightIce = new TruckIceSurface(straightRoad);
float fullIce = TruckFinaleRules.IceHalfWidth(60f);
var centeredIce = straightIce.ClipStrip(new Vector2(-fullIce, 5f), new Vector2(fullIce, 5f),
	new Vector2(-fullIce, 15f), new Vector2(fullIce, 15f));
Require(TruckIceSurface.Covers(new Vector2(fullIce - 0.1f, 10f), centeredIce) &&
	!TruckIceSurface.Covers(new Vector2(fullIce + 0.1f, 10f), centeredIce), "The centered trail did not cover two-thirds of the road.");
var edgeIce = straightIce.ClipStrip(new Vector2(7f, 33f), new Vector2(38f, 33f),
	new Vector2(10f, 45f), new Vector2(40f, 45f));
Require(edgeIce.Length > 0 && edgeIce.All(vertex => vertex.x <= 22.001f && vertex.y <= 40.001f) &&
	TruckIceSurface.Covers(new Vector2(21.9f, 39.9f), edgeIce) &&
	!TruckIceSurface.Covers(new Vector2(22.1f, 39.9f), edgeIce) &&
	!TruckIceSurface.Covers(new Vector2(21.9f, 40.1f), edgeIce), "Ice or grip extended beyond the shoulder or an open road end.");

var lakeIce = new TruckIceSurface(roadMesh);
float lakeMerge = CourseLayout.Merge(3);
foreach (float distance in new[] { 0f, lakeMerge - 3f, lakeMerge + 3f, legs[CourseLayout.LakeLoop].Length * 0.5f })
{
	var from = ChasePath.OnLeg(CourseLayout.LakeLoop, distance, 19f);
	var to = ChasePath.OnLeg(CourseLayout.LakeLoop, distance + 7f, 19f);
	Vector3 acrossFrom = Vector3.Cross(Vector3.up, from.Forward) * fullIce;
	Vector3 acrossTo = Vector3.Cross(Vector3.up, to.Forward) * fullIce;
	var patch = lakeIce.ClipStrip(TruckIceSurface.Ground(from.Point - acrossFrom), TruckIceSurface.Ground(from.Point + acrossFrom),
		TruckIceSurface.Ground(to.Point - acrossTo), TruckIceSurface.Ground(to.Point + acrossTo));
	Require(patch.Length > 0, "A trailer on the Frozen Lake road lost its trail.");
	for (int i = 0; i < patch.Length; i += 3)
	{
		Vector2 center = (patch[i] + patch[i + 1] + patch[i + 2]) / 3f;
		Require(OnAsphalt(center), $"Ice crossed a pavement boundary at Frozen Lake distance {distance:0}.");
	}
}
Console.WriteLine("Truck ice covers two-thirds of a straight and stays on asphalt at a shoulder, open end, loop seam and merge.");

bool OnAsphalt(Vector2 point)
{
	for (int i = 0; i < roadMesh.Triangles.Count; i += 3)
	{
		Vector2 a = TruckIceSurface.Ground(roadMesh.Vertices[roadMesh.Triangles[i]]);
		Vector2 b = TruckIceSurface.Ground(roadMesh.Vertices[roadMesh.Triangles[i + 1]]);
		Vector2 c = TruckIceSurface.Ground(roadMesh.Vertices[roadMesh.Triangles[i + 2]]);
		if (OnRight(a, b) && OnRight(b, c) && OnRight(c, a)) return true;
	}
	return false;

	bool OnRight(Vector2 a, Vector2 b) => (b.x - a.x) * (point.y - a.y) - (b.y - a.y) * (point.x - a.x) <= 0.02f;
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
// The hall's shell (WorkshopHall): nothing over the road below the headroom, the factory windows open, the trailer under every beam.
var hallBoxes = WorkshopHall.Boxes();
float lowestOverRoad = float.MaxValue, nearestSide = float.MaxValue;
foreach (var box in hallBoxes)
{
	var corners = box.Corners();
	float x0 = corners.Min(c => c.X), x1 = corners.Max(c => c.X), y0 = corners.Min(c => c.Y), y1 = corners.Max(c => c.Y);
	float z0 = corners.Min(c => c.Z), z1 = corners.Max(c => c.Z);
	bool alongHall = z1 > WorkshopStageLayout.Entrance && z0 < WorkshopStageLayout.Exit;
	if (alongHall && x1 > -WorkshopHall.RoadEdge && x0 < WorkshopHall.RoadEdge && y1 > 0.1f)
	{
		Require(y0 >= WorkshopHall.Headroom, $"The hall's {box.Name} hangs over the road at {y0:0.00} (z {box.Z:0}).");
		lowestOverRoad = Math.Min(lowestOverRoad, y0);
	}
	else if (alongHall && y0 < WorkshopHall.Headroom && y1 > 0.1f)
	{
		nearestSide = Math.Min(nearestSide, Math.Min(Math.Abs(x0) , Math.Abs(x1)) - WorkshopHall.RoadEdge);
	}
	foreach (var (open, close) in WorkshopHall.Windows)
	{
		bool inWindow = z1 > open && z0 < close && x1 > WorkshopStageLayout.Partition - 1f && x0 < WorkshopStageLayout.Partition + 1f &&
			y1 > 3.2f && y0 < 10.2f;
		Require(!inWindow || box.Name == "Window mullion", $"The hall's {box.Name} blocks a factory window (z {box.Z:0}).");
	}
}
Require(WorkshopHall.Headroom > 4.11f * 3.3f + 0.5f, "The hall's headroom doesn't clear the trailer.");
Console.WriteLine($"Factory hall shell: {hallBoxes.Count} boxes, lowest over the road {lowestOverRoad:0.00} (trailer 13.56), nearest beside it {nearestSide:0.00} past the edge, windows open.");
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
// The Workshop boarding (owner, 2026-12-05): the road runs straight on past the hall to where the tractor stands as the Yeti
// lands, so the rear bay passes beside his take-off, and no scenery stands in his run out or his leap.
{
	float worstOff = 0f;
	for (float z = WorkshopStageLayout.Exit; z <= WorkshopStageLayout.BoardAhead + 10f; z += 5f)
	{
		var at = ChasePath.OnLeg(hallLeg, hallLocal + z);
		Vector3 rel = at.Point - hall.Point;
		worstOff = Math.Max(worstOff, Math.Abs(Vector3.Dot(rel, Vector3.Cross(Vector3.up, hall.Forward))));
	}
	Require(worstOff < 3f, $"The road bends {worstOff:0.0} units off the hall's line before the Yeti lands.");
	Vector3 right = Vector3.Cross(Vector3.up, hall.Forward);
	Vector3 takeOff = hall.Point + right * WorkshopStageLayout.LeapX + hall.Forward * WorkshopStageLayout.LeapZ;
	foreach (var piece in dressing)
	{
		Require(BoxGap(piece, takeOff.x, takeOff.z) > 25f, $"A {piece.Piece} stands on the Yeti's take-off beside the hall.");
	}
	Console.WriteLine($"Workshop boarding: road within {worstOff:0.0} of the hall's line to the board point, take-off clear.");
}
// Open World's street lamps along the two town loops: the footprint holds the whole model, and the lamps line most of each kerb.
{
	var (body, bulbs) = StreetLampMesh.Build();
	var box = DressingPlan.Footprint(Scenery.StreetLamp);
	var all = body.V.Concat(bulbs.V).ToList();
	Console.WriteLine($"Street lamp bounds x {all.Min(v => v.x):0.00}..{all.Max(v => v.x):0.00}, z {all.Min(v => v.z):0.00}..{all.Max(v => v.z):0.00}, top {all.Max(v => v.y):0.00}.");
	foreach (var v in body.V.Concat(bulbs.V))
	{
		Require(v.x >= box.X0 && v.x <= box.X1 && v.z >= box.Z0 && v.z <= box.Z1 && v.y <= StreetLampMesh.PostHeight + 0.01f,
			$"The street lamp reaches past its footprint at ({v.x:0.00}, {v.y:0.00}, {v.z:0.00}).");
	}
	foreach (int legIndex in new[] { CourseLayout.PoleLoop })
	{
		CourseLeg town = legs[legIndex];
		const float limit = 30f;
		int count = dressing.Count(p => p.Piece == Scenery.StreetLamp && Enumerable.Range(0, town.X.Length)
			.Any(i => (town.X[i] - p.X) * (town.X[i] - p.X) + (town.Z[i] - p.Z) * (town.Z[i] - p.Z) < limit * limit));
		Require(count * 3 >= town.Length / (DressingPlan.LampSpacing * 0.5f), $"Too few street lamps fit along {town.Name} ({count}).");
		int slots = (int)(legs[legIndex].Length / (DressingPlan.LampSpacing * 0.5f));
		Console.WriteLine($"Street lamps on {legs[legIndex].Name}: {count} of {slots} kerb spots, {body.T.Count / 3 + bulbs.T.Count / 3} triangles each.");
	}
}
Console.WriteLine($"Set dressing: {dressing.Count} pieces, nearest {closest:0.0} units beyond the road edge, factory front over the road.");

// The union should leave only four open ends, the two sides of each connector where the wall tapers away.
foreach (bool lake in new[] { false, true })
{
	var walls = CourseWallPlan.Build(lake);
	var endpoints = new List<(System.Numerics.Vector2 Point, float Height, int Uses)>();
	foreach (var wall in walls)
	{
		Count(wall.A, wall.HeightA);
		Count(wall.B, wall.HeightB);
		var middle = (wall.A + wall.B) * 0.5f;
		foreach (CourseLeg leg in legs)
		{
			float distance = leg.Nearest(middle.X, middle.Y, 0f, leg.Length).Error;
			Require(distance >= 30f * 30f, $"A village wall cuts into {leg.Name} at {middle}, {MathF.Sqrt(distance):0.0} units from its center.");
		}
	}
	var ends = endpoints.Where(end => end.Uses != 2).ToArray();
	Require(ends.Length == 4 && ends.All(end => end.Uses == 1 && end.Height < 0.01f),
		$"Village wall has unexpected ends or branches: {string.Join(", ", ends)}.");
	Console.WriteLine($"{(lake ? "Frozen Lake" : "Village Streets")} walls: {walls.Count} joined segments and four tapered connector ends.");

	void Count(System.Numerics.Vector2 point, float height)
	{
		int match = endpoints.FindIndex(end => System.Numerics.Vector2.DistanceSquared(end.Point, point) < 0.02f * 0.02f);
		if (match < 0) endpoints.Add((point, height, 1));
		else
		{
			var end = endpoints[match];
			endpoints[match] = (end.Point, end.Height, end.Uses + 1);
		}
	}
}

foreach (bool lake in new[] { false, true })
{
	var (chunks, shell, shops, yards, shore) = VillageFacade.Build(lake);
	float expected = CourseWallPlan.Build(lake).Sum(edge => System.Numerics.Vector2.Distance(edge.A, edge.B));
	float length = 0f;
	for (int i = 0; i < shell.Vertices.Count; i += 4)
	{
		var a = shell.Vertices[i];
		var b = shell.Vertices[i + 1];
		length += Vector3.Distance(a, b);
		Vector3 middle = (a + b) * 0.5f;
		Require(legs.Min(leg => leg.Nearest(middle.x, middle.z, 0f, leg.Length).Error) >= 29.9f * 29.9f,
			"A storefront contact face enters a road or junction.");
	}
	Require(Math.Abs(length - expected) < expected * 0.0005f,
		$"Storefronts left a section of the clipped frontage uncovered ({length:0.00} of {expected:0.00}).");
	Require(shops > (lake ? 100 : 200) && yards > (lake ? 10 : 20) && shops >= yards * 6 &&
		chunks.Sum(chunk => chunk[VillageFacade.WindowLight].Triangles.Count) > shops * 26 &&
		chunks.Sum(chunk => chunk[VillageFacade.CourtyardFence].Triangles.Count) > yards * 60,
		"The storefront rows lost their lit windows or short fenced yards.");
	Require(lake ? shore > 100 : shore == 0, "The open waterfront is missing or appeared on Village Streets.");
	Console.WriteLine($"{(lake ? "Frozen Lake" : "Village Streets")} facade: {shops} shops, {yards} yards, {shore} open shore sections and {length:0} units of joined frontage.");
}

{
	var ice = LakeScenery.Build();
	Require(ice[0].Vertices.Count + ice[1].Vertices.Count > 1000 && ice[4].Vertices.Count > 50, "Frozen Lake lost its ice surface or fracture detail.");
	foreach (Vector3 point in ice.SelectMany(surface => surface.Vertices).Where((_, index) => index % 8 == 0))
	{
		Require(LakeScenery.Inside(point.x, point.z) &&
			legs.Min(leg => leg.Nearest(point.x, point.z, 0f, leg.Length).Error) > 38f * 38f,
			"The decorative ice reaches a road or crosses the shore.");
	}
}

// Arctic start: the ice wall stands between the parked truck and the grid, covers the road, keeps off the dressing, breaks
// just after green, and its fragments come to rest well behind the back row and sink out of sight before it is removed.
{
	var wallAt = course.Sample(IceWallPlan.WallDistance);
	Require(Math.Abs(wallAt.Z - TestRoute.StartZ) < 0.5f && Math.Abs(wallAt.Fz) < 1e-3f && wallAt.Fx > 0.999f,
		"The ice wall isn't across the staging straight.");
	float bumper = BossBrain.StartDistance + BossBrain.TractorBumper;
	Require(bumper <= IceWallPlan.WallDistance - IceWallPlan.HalfDepth - 4f, "The parked truck's bumper is in or ahead of the ice wall.");
	Require(BossBrain.StartDistance - 70f >= -TestRoute.Staging, "The parked truck's trailer hangs off the staging road.");
	Require(IceWallPlan.HalfWidth >= TestRoute.HalfWidth + 3f, "The ice wall doesn't cover the road.");
	Require(IceWallPlan.Height >= 4.6f * IceWallPlan.UnitsPerMetre, "The ice wall is too low to hide the truck's stacks.");
	float delay = IceWallPlan.BreakDelay;
	Require(delay > 0.03f && delay < 0.4f, $"The ice wall breaks {delay:0.00} s after green.");
	float backRow = float.PositiveInfinity;
	for (int slot = 0; slot < TestRoute.GridSize; slot++)
	{
		backRow = Math.Min(backRow, TestRoute.GridSlot(slot).x - 7f);
	}
	float reach = float.NegativeInfinity, showing = float.PositiveInfinity, wide = 0f;
	float firstLand = float.PositiveInfinity, lastLand = 0f;
	for (int i = 0; i < IceWallPlan.Count; i++)
	{
		var (side, up) = IceWallPlan.Rest(i);
		float settled = 0f;
		for (float t = 0f; t <= IceWallPlan.Lifetime + 0.001f; t += 1f / 96f)
		{
			var pose = IceWallPlan.Pose(i, t);
			reach = Math.Max(reach, IceWallPlan.WallDistance + pose.Forward + IceWallPlan.PieceReach);
			wide = Math.Max(wide, Math.Abs(side + pose.Side));
			Require(up + pose.Up >= IceWallPlan.RestHeight - IceWallPlan.SinkDepth - 0.01f, "An ice fragment falls through the snow.");
			if (t > 3f)
			{
				// Nothing moves along the road once the fragments have landed and slid.
				Require(Math.Abs(pose.Forward - settled) < 1e-3f || t < 3f + 1f / 96f, "An ice fragment is still sliding after 3 s.");
			}
			settled = pose.Forward;
		}
		// The landing thud plays at LandTime: the fragment must be in the air just before it and on the snow from then on.
		float land = IceWallPlan.LandTime(i);
		Require(land > 0.2f && land < 2.5f, $"Ice fragment {i + 1} lands {land:0.00} s after the break.");
		Require(up + IceWallPlan.Pose(i, land - 0.05f).Up > IceWallPlan.RestHeight + 0.2f, $"Ice fragment {i + 1} is down before its thud.");
		Require(Math.Abs(up + IceWallPlan.Pose(i, land + 0.001f).Up - IceWallPlan.RestHeight) < 0.01f, $"Ice fragment {i + 1} isn't down at its thud.");
		firstLand = Math.Min(firstLand, land);
		lastLand = Math.Max(lastLand, land);
		var end = IceWallPlan.Pose(i, IceWallPlan.Lifetime);
		showing = Math.Min(showing, up + end.Up + IceWallPlan.PieceReach);
		var mid = IceWallPlan.Pose(i, 0.5f);
		bool middle = Math.Abs(side) < 3f * IceWallPlan.Scale * IceWallPlan.UnitsPerMetre;
		// The truck reaches the wall's old place within a fifth of a second; by half a second the middle pieces are up or aside.
		Require(!middle || up + mid.Up > 4.2f * IceWallPlan.UnitsPerMetre + IceWallPlan.PieceReach || Math.Abs(side + mid.Side) > 4.5f + IceWallPlan.PieceReach,
			$"Ice fragment {i + 1} hangs in the truck's path half a second after the break.");
	}
	Require(reach <= backRow - 5f, $"Ice fragments slide to {reach:0} units, into the back row of the grid at {backRow:0}.");
	Require(showing <= 0.5f, $"An ice fragment still shows {showing:0.0} units above the snow when the wall is removed.");
	// The intact wall's footprint against the dressing.
	float wallGap = float.PositiveInfinity;
	foreach (Placement piece in dressing)
	{
		for (float across = -IceWallPlan.HalfWidth; across <= IceWallPlan.HalfWidth; across += 2f)
		{
			for (float along = -IceWallPlan.HalfDepth; along <= IceWallPlan.HalfDepth; along += 2f)
			{
				wallGap = Math.Min(wallGap, BoxGap(piece, IceWallPlan.WallDistance + along, TestRoute.StartZ + across));
			}
		}
	}
	Require(wallGap >= 1f, $"A dressing piece stands {wallGap:0.0} units from the ice wall.");
	Console.WriteLine($"Arctic start: wall {IceWallPlan.WallDistance - bumper:0} units ahead of the parked truck, breaks {IceWallPlan.BreakDelay:0.00} s after green, " +
		$"fragments land {firstLand:0.00}–{lastLand:0.00} s and rest by {reach:0} (back row {backRow:0}), {wide:0} units wide at most, dressing {wallGap:0.0} units clear.");
}

// Arctic finale: the train stands with the locomotive by the finish and the middle coach at the platform, it starts on laid
// rail, nothing stands in its corridor, the rail keeps off the roads, the timing halts on time, and the sleigh flies clear.
float BoxGap(Placement piece, float px, float pz)
{
	var box = DressingPlan.Footprint(piece.Piece);
	float s = (float)Math.Sin(piece.Yaw * Math.PI / 180.0), c = (float)Math.Cos(piece.Yaw * Math.PI / 180.0);
	float dx = px - piece.X, dz = pz - piece.Z;
	float lx = (dx * c - dz * s) / piece.Scale, lz = (dx * s + dz * c) / piece.Scale;
	float ox = Math.Max(Math.Max(box.X0 - lx, lx - box.X1), 0f) * piece.Scale;
	float oz = Math.Max(Math.Max(box.Z0 - lz, lz - box.Z1), 0f) * piece.Scale;
	return (float)Math.Sqrt(ox * ox + oz * oz);
}
var platform = dressing.Single(p => p.Piece == Scenery.NorthPolePlatform);
float railZ = FinaleTimeline.RailZ;
int lastCar = FinaleTimeline.Coaches + 1;
Require(Math.Abs(FinaleTimeline.StopX - TestRoute.FinishX) < 60f, $"The locomotive stands {FinaleTimeline.StopX - TestRoute.FinishX:0} units from the finish.");
Require(Math.Abs(FinaleTimeline.StopX + FinaleTimeline.CarBehind(3) - platform.X) < 0.5f && Math.Abs(platform.Z - FinaleTimeline.PlatformZ) < 0.5f,
	"The middle coach doesn't stand at the platform.");
Require(BoxGap(platform, platform.X, railZ) is > 2f and < 7f, "The platform's edge isn't beside the train.");
Require(FinaleTimeline.StopX + FinaleTimeline.MaxApproach + FinaleTimeline.CarBehind(lastCar) + 30f <= FinaleTimeline.RailEastX,
	"The train would start off the end of the laid rail.");
Require(FinaleTimeline.StopX - 30f >= FinaleTimeline.RailWestX, "The locomotive would stand off the west end of the rail.");
float corridor = float.PositiveInfinity;
foreach (var piece in dressing)
{
	if (piece.Piece is Scenery.RailSection or Scenery.NorthPolePlatform || Math.Abs(piece.Z - railZ) > 250f * piece.Scale)
	{
		continue;
	}
	for (float x = FinaleTimeline.RailWestX; x <= FinaleTimeline.RailEastX; x += 2f)
	{
		if (Math.Abs(x - piece.X) < 250f * piece.Scale)
		{
			corridor = Math.Min(corridor, BoxGap(piece, x, railZ));
		}
	}
}
Require(corridor >= DressingPlan.RailCorridor, $"A dressing piece stands {corridor:0.0} units from the rail.");
float railToRoad = float.PositiveInfinity;
foreach (CourseLeg leg in legs)
{
	for (int i = 0; i < leg.X.Length; i++)
	{
		if (leg.X[i] < FinaleTimeline.RailWestX - 200f)
		{
			continue;
		}
		float x = Math.Clamp(leg.X[i], FinaleTimeline.RailWestX, FinaleTimeline.RailEastX);
		railToRoad = Math.Min(railToRoad, Hypot(leg.X[i] - x, leg.Z[i] - railZ));
	}
}
Require(railToRoad >= TestRoute.HalfWidth + DressingPlan.RailCorridor + 20f, $"The rail runs {railToRoad:0} units from a road's centre line.");
foreach (var (remaining, speed) in new[] { (2400f, 60f), (1700f, 100f), (1700f, 130f), (1000f, 160f), (200f, 30f) })
{
	float stopTime = FinaleTimeline.StopTime(remaining, speed);
	float approach = FinaleTimeline.Approach(stopTime);
	float stand = FinaleTimeline.Arrival(approach);
	Require(approach <= FinaleTimeline.MaxApproach && (approach >= FinaleTimeline.MaxApproach - 1f || Math.Abs(stand - stopTime) < 0.05f),
		$"The train misses its stop time ({stand:0.00} s against {stopTime:0.00} s).");
	float previousLeft = approach;
	for (float t = 0f; t <= stand + 2f; t += 0.05f)
	{
		var (left, v) = FinaleTimeline.Train(approach, t);
		Require(left <= previousLeft + 1e-3f && v >= 0f && v <= FinaleTimeline.CruiseSpeed + 1e-3f, "The train backs up or speeds past its cruise.");
		previousLeft = left;
	}
	Require(FinaleTimeline.Train(approach, stand + 0.01f).Remaining == 0f, "The train doesn't stand at its stop.");
}
for (int pass = 0; pass < FinaleTimeline.FlyoverCount; pass++)
{
	float passTime = (pass + 0.5f) * FinaleTimeline.FlyoverPeriod;
	var approaching = FinaleTimeline.Flyover(passTime - 0.25f);
	var overhead = FinaleTimeline.Flyover(passTime);
	var departing = FinaleTimeline.Flyover(passTime + 0.25f);
	Require(Math.Abs(overhead.Ahead) < 0.01f && Math.Abs(overhead.Across) < 0.01f && overhead.Height == 31f &&
		approaching.Ahead > 0f && departing.Ahead < 0f && approaching.Across * departing.Across < 0f,
		$"Arctic flyover {pass + 1} missed the driver or did not approach from ahead.");
}
foreach (float arrival in new[] { FinaleTimeline.FlyoverDuration + 5.2f, 17f, 27f })
{
	float join = FinaleTimeline.EscortJoin(arrival);
	float approach = FinaleTimeline.Approach(arrival);
	var meet = FinaleTimeline.Train(approach, join);
	var escort = FinaleTimeline.Escort(meet.Remaining);
	Require(join > FinaleTimeline.FlyoverDuration && join < arrival && meet.Speed > 0f &&
		Math.Abs(escort.X - FinaleTimeline.StopX - meet.Remaining - FinaleTimeline.EscortGap) < 0.01f &&
		escort.Z == FinaleTimeline.RailZ, "The sleigh failed to meet the incoming train behind the engine.");
}
Console.WriteLine("Arctic flyovers: three alternating overhead passes and a moving train rendezvous checked.");

// Heights in game units from the kit GLBs' bounds (tools/arctic/models, tools/village/models), times 3.3.
var heights = new Dictionary<Scenery, float>
{
	[Scenery.IceShelf] = 7.9f, [Scenery.IceSpires] = 12.4f, [Scenery.Snowbank] = 3.3f, [Scenery.NorthPolePlatform] = 15f,
	[Scenery.BakeryFacade] = 23.4f, [Scenery.CandyCane] = 8.1f, [Scenery.ChristmasTree] = 15.9f, [Scenery.FenceSection] = 5f,
	[Scenery.GingerbreadCottage] = 18f, [Scenery.MarketStall] = 10.3f, [Scenery.MintCandyCane] = 12.1f, [Scenery.MintCottage] = 17.6f,
	[Scenery.NorthPole] = 41f, [Scenery.PlumCottage] = 20.1f, [Scenery.PostOfficeFacade] = 22.5f, [Scenery.PresentPallet] = 6.7f,
	[Scenery.SantasWorkshop] = 45.4f, [Scenery.SnowyFir] = 16.2f, [Scenery.SquareChristmasTree] = 34.8f, [Scenery.ToyShopFacade] = 22.1f,
	[Scenery.VillageLantern] = 17.1f, [Scenery.StreetLamp] = StreetLampMesh.PostHeight,
};
// Use the runtime planner with an incoming heading opposite the destination, plus a bunched crossing.
float maxYaw = 0f, maxError = 0f;
string yawLocation = "";
float closestLanding = float.PositiveInfinity, closestCrossing = float.PositiveInfinity, highestTow = 0f;
foreach (var destination in new[] { BossBrain.Zone.NorthPole, BossBrain.Zone.Village, BossBrain.Zone.Workshop })
{
	float grid = course.ZoneStart(destination);
	for (float departure = course.ZoneStart(destination - 1) + 70f; departure < grid - 180f; departure += 180f)
	{
		var pickups = new TowRules.FlightPickup?[TowRules.TransferSlots];
		for (int slot = 0; slot < pickups.Length; slot++)
		{
			var start = path.Sample(departure - (slot / 2) * 20f, -TowRules.TransferSlot(0f, slot).Lane);
			var heading = slot == 5 ? -start.Forward : start.Forward;
			pickups[slot] = new TowRules.FlightPickup(start.Point.x, 1.2f, start.Point.z, heading.x, heading.z, 55f + slot * 4f);
		}
		float duration = TowRules.AirCruiseTime(Vector3.Distance(path.Sample(departure).Point, path.Sample(grid).Point)) + 3f;
		var paths = path.PlanFlights(pickups, grid, duration);
		if (destination == BossBrain.Zone.NorthPole && departure == course.ZoneStart(destination - 1) + 70f)
		{
			float release = duration + TowRules.AirReleaseLead;
			(Vector3 Point, Vector3 Forward) Sample(int slot, float time)
			{
				if (time <= duration) return paths[slot].Sample(time);
				float progress = Mathf.Lerp(TowRules.AirLandingStart, 1f, Mathf.Clamp01((time - duration) / TowRules.AirReleaseLead));
				var spot = TowRules.TransferSlot(TowRules.AirLandingFront(grid, progress), slot);
				var road = path.Sample(spot.Distance + Math.Max(0f, time - release) * TowRules.TransferRolloutSpeed, spot.Lane);
				return (road.Point + Vector3.up * TowRules.AirLandingHeight(progress), road.Forward);
			}
			foreach (float delay in new[] { 0f, 0.14f })
			{
				float oldAngle = CheckTowVehicleClearance("North Pole", Sample, release, delay, adjusted: false);
				float newAngle = CheckTowVehicleClearance("North Pole", Sample, release, delay);
				Require(newAngle < 30.2f && newAngle < oldAngle - 3f,
					$"The tow visibility only improved from {oldAngle:0.0}° to {newAngle:0.0}°.");
			}
		}
		for (int slot = 0; slot < paths.Length; slot++)
		{
			var start = pickups[slot].Value;
			var first = paths[slot].Sample(0f).Point;
			var next = paths[slot].Sample(0.01f).Point;
			var motion = (next - first) / 0.01f;
			motion.y = 0f;
			Require(Vector3.Distance(first, new Vector3(start.X, start.Y, start.Z)) < 0.001f &&
				Vector3.Dot(motion.normalized, new Vector3(start.ForwardX, 0f, start.ForwardZ).normalized) > 0.99f,
				$"Tow into {destination} failed to take off in the car's direction, slot {slot}.");
			maxError = Math.Max(maxError, Math.Abs(motion.magnitude - start.Speed));
			for (float at = 0.32f; at < duration; at += 0.025f)
			{
				var sample = paths[slot].Sample(at);
				var lastHeading = paths[slot].Sample(at - 0.025f).Forward;
				float yaw = MathF.Acos(Math.Clamp(Vector3.Dot(sample.Forward, lastHeading), -1f, 1f)) * Mathf.Rad2Deg / 0.025f;
				if (yaw > maxYaw)
				{
					maxYaw = yaw;
					yawLocation = $"{destination} {departure:0} {at:0.00}/{duration:0.00} slot {slot}";
				}
				highestTow = Math.Max(highestTow, sample.Point.y);
				foreach (var piece in dressing)
				{
					var point = sample.Point;
					if (Math.Abs(piece.X - point.x) < 90f && Math.Abs(piece.Z - point.z) < 60f &&
						heights.TryGetValue(piece.Piece, out float top) && point.y < top * piece.Scale &&
						BoxGap(piece, point.x, point.z) < 3f)
					{
						throw new InvalidOperationException($"Tow into {destination} passed through {piece.Piece} from {departure:0} at {at:0.00}s.");
					}
				}
				for (int other = 0; other < slot; other++)
				{
					Vector3 separation = sample.Point - paths[other].Sample(at).Point;
					float horizontal = new Vector2(separation.x, separation.z).magnitude;
					if (horizontal < 12f)
					{
						closestCrossing = Math.Min(closestCrossing, Math.Abs(separation.y));
					}
				}
			}
			var approach = TowRules.TransferSlot(TowRules.AirApproach(grid), slot);
			var road = path.Sample(approach.Distance, approach.Lane);
			var end = paths[slot].Sample(duration);
			var beforeTouchdown = paths[slot].Sample(duration - 0.02f);
			Require(Vector3.Distance(end.Point, road.Point + Vector3.up * TowRules.AirApproachHeight) < 0.01f &&
				Vector3.Dot(end.Forward, road.Forward) > 0.98f && Vector3.Distance(end.Point, beforeTouchdown.Point) < 0.08f,
				$"Tow into {destination}, slot {slot}, did not flare smoothly onto the road.");
		}
	}
	for (int slot = 0; slot < TowRules.TransferSlots; slot++)
	{
		var spot = TowRules.TransferSlot(grid, slot);
		for (int other = 0; other < slot; other++)
		{
			var previous = TowRules.TransferSlot(grid, other);
			closestLanding = Math.Min(closestLanding, Vector3.Distance(path.Sample(spot.Distance, spot.Lane).Point,
				path.Sample(previous.Distance, previous.Lane).Point));
		}
	}
}
Require(closestLanding >= 14f && closestCrossing is >= 6.3f and < float.PositiveInfinity,
	$"Tow separation fell to {closestCrossing:0.0} vertically or {closestLanding:0.0} at the grid.");
Console.WriteLine($"Phase tow direction and synchronized approaches checked. Crossing clearance {closestCrossing:0.0}, peak {highestTow:0.0}.");

Require(maxError <= 5f && maxYaw <= 105f, $"Tow pickup speed changed by {maxError:0.0}; curve turned at {maxYaw:0} degrees/s, {yawLocation}.");
Console.WriteLine($"Max speed error {maxError:0.0}, peak instantaneous curve tangent yaw {maxYaw:0} degrees/s, {yawLocation}");
CheckCrossingDirections();
CheckArcticTow(path, course.ZoneStart(BossBrain.Zone.ArcticExit));
CheckWreckClearance();
CheckRearShots();
var (flight, flightArc) = FinaleTimeline.SleighFlight();
float lowest = float.PositiveInfinity, headroom = float.PositiveInfinity;
for (int i = 0; i < flight.Length; i++)
{
	var (fx, fy, fz) = flight[i];
	lowest = Math.Min(lowest, fy);
	foreach (var piece in dressing)
	{
		// The sleigh and team span about 4 m across and 11 m long: anything within 20 units of its line must sit well below it.
		if (piece.Piece != Scenery.RailSection && Math.Abs(piece.X - fx) < 300f && Math.Abs(piece.Z - fz) < 300f && BoxGap(piece, fx, fz) < 20f)
		{
			float top = (heights.TryGetValue(piece.Piece, out float h) ? h : 5f) * piece.Scale;
			headroom = Math.Min(headroom, fy - top);
		}
	}
}
var beside = flight[FinaleTimeline.SleighBesideEngine * FinaleTimeline.SleighSteps];
Require(lowest >= 20f, $"The sleigh dips to {lowest:0} units.");
Require(headroom >= 15f, $"The sleigh passes {headroom:0} units above a piece of scenery.");
Require(Math.Abs(beside.X - FinaleTimeline.StopX) < 200f && flightArc[^1] > 1500f, "The sleigh doesn't pass the standing locomotive.");
Console.WriteLine($"Arctic finale: locomotive {FinaleTimeline.StopX - TestRoute.FinishX:0} units past the finish, rail corridor {corridor:0.0}, " +
	$"rail {railToRoad:0} from the roads, sleigh at least {lowest:0} high and {headroom:0} above scenery, {flightArc[^1]:0} units of flight.");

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

if (args.Length > 5 && args[5] != "-")
{
	// The hall's shell for tools/workshop/hall.mjs: each box's eight corners (hall frame) and its palette index; the palette.
	var inv = CultureInfo.InvariantCulture;
	using var json = new StreamWriter(args[5]);
	json.Write("{\"palette\":[" + string.Join(",", WorkshopHall.Colours.Select(c => $"[\"#{c.Rgb:x6}\",{c.Glow.ToString(inv)}]")) + "],\"boxes\":[");
	json.Write(string.Join(",", WorkshopHall.Boxes().Select(b => "{\"p\":" + (int)b.Paint + ",\"c\":[" +
		string.Join(",", b.Corners().Select(c => string.Create(inv, $"{c.X:0.###},{c.Y:0.###},{c.Z:0.###}"))) + "]}")));
	json.Write("],\"lights\":[" + string.Join(",", WorkshopHall.Lights().Select(l => string.Create(inv, $"[{l.X},{l.Y},{l.Z},{l.Range},{l.Intensity}]"))) + "]}");
}

if (args.Length > 4 && args[4] != "-")
{
	// The street lamp for the preview: positions, a palette colour per vertex and the faces of its body and its glowing bulbs.
	var (body, bulbs) = StreetLampMesh.Build();
	var inv = CultureInfo.InvariantCulture;
	using var json = new StreamWriter(args[4]);
	string Part(StreetLampMesh.Builder part, bool glow) => "{\"v\":[" + string.Join(",", part.V.Select(v => string.Create(inv, $"{v.x:0.###},{v.y:0.###},{v.z:0.###}"))) +
		"],\"c\":[" + string.Join(",", part.Uv.Select(u => glow ? "-1" : ((int)(u.x * StreetLampMesh.Palette.Length)).ToString(inv))) +
		"],\"t\":[" + string.Join(",", part.T) + "]}";
	json.Write("{\"palette\":[" + string.Join(",", StreetLampMesh.Palette.Select(c => $"\"#{c.r:x2}{c.g:x2}{c.b:x2}\"")) +
		$"],\"bulb\":\"#{StreetLampMesh.Bulb.r:x2}{StreetLampMesh.Bulb.g:x2}{StreetLampMesh.Bulb.b:x2}\",\"body\":" + Part(body, false) + ",\"bulbs\":" + Part(bulbs, true) + "}");
}

if (args.Length > 3 && args[3] != "-")
{
	// The Arctic start as the preview draws it: grid slots, the parked truck's bumper, the wall and each fragment's pose over time.
	using var json = new StreamWriter(args[3]);
	var inv = CultureInfo.InvariantCulture;
	json.Write(string.Create(inv, $"{{\"wall\":[{IceWallPlan.WallDistance:0.##},{TestRoute.StartZ:0.##}],\"scale\":{IceWallPlan.Scale},\"truck\":{BossBrain.StartDistance:0.##},\"grid\":["));
	for (int slot = 0; slot < TestRoute.GridSize; slot++)
	{
		var g = TestRoute.GridSlot(slot);
		json.Write(string.Create(inv, $"{(slot > 0 ? "," : "")}[{g.x:0.##},{g.z:0.##}]"));
	}
	json.Write("],\"pieces\":[");
	for (int i = 0; i < IceWallPlan.Count; i++)
	{
		var (side, up) = IceWallPlan.Rest(i);
		var v = IceWallPlan.Launch(i);
		json.Write(string.Create(inv, $"{(i > 0 ? "," : "")}{{\"rest\":[{side:0.###},{up:0.###}],\"axis\":[{v.AxisX:0.###},{v.AxisY:0.###},{v.AxisZ:0.###}],\"poses\":["));
		for (int k = 0; k <= 400; k++)
		{
			var pose = IceWallPlan.Pose(i, k * 0.025f);
			json.Write(string.Create(inv, $"{(k > 0 ? "," : "")}[{pose.Side:0.###},{pose.Up:0.###},{pose.Forward:0.###},{pose.Angle:0.#}]"));
		}
		json.Write("]}");
	}
	json.WriteLine(string.Create(inv, $"],\"step\":0.025,\"breakDelay\":{IceWallPlan.BreakDelay:0.###},\"launchSpeed\":{BossBrain.LaunchSpeed}}}"));
}

if (args.Length > 2 && args[2] != "-")
{
	// The finale as the preview draws it: the train standing at the station and the sleigh's sampled line.
	using var json = new StreamWriter(args[2]);
	string[] cars = { "Locomotive", "Tender" };
	json.Write("{\"cars\":[");
	for (int car = 0; car <= lastCar; car++)
	{
		string name = car < 2 ? cars[car] : "Coach";
		json.Write(string.Create(CultureInfo.InvariantCulture,
			$"{(car > 0 ? "," : "")}[\"{name}\",{FinaleTimeline.StopX + FinaleTimeline.CarBehind(car):0.##},{FinaleTimeline.RailheadHeight:0.##},{railZ:0.##},-90]"));
	}
	json.Write("],\"flight\":[");
	for (int i = 0; i < flight.Length; i++)
	{
		json.Write(string.Create(CultureInfo.InvariantCulture, $"{(i > 0 ? "," : "")}[{flight[i].X:0.#},{flight[i].Y:0.#},{flight[i].Z:0.#}]"));
	}
	json.WriteLine(string.Create(CultureInfo.InvariantCulture, $"],\"steps\":{FinaleTimeline.SleighSteps}}}"));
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

static float CheckTowVehicleClearance(string section, Func<int, float, (Vector3 Point, Vector3 Forward)> sample,
	float landingEnd, float roomDelay, bool adjusted = true)
{
	const float Step = 0.02f;
	const int slots = TowRules.TransferSlots;
	var cars = new TowClearance.Vehicle[slots];
	var headings = new Vector3[slots];
	var tilts = new (float Pitch, float Bank)[slots];
	var previousCars = new Vector3[slots];
	var previousBucks = new Vector3[slots, 2];
	var corrections = new (float Lead, float Lift, float LiftSpeed)[slots];
	var previousForwards = new Vector3[slots];
	var bucks = new (TowClearance.Box Bounds, Vector3 Velocity)[2];
	int uncorrected = 0;
	float highestLift = 0f, sharpestRise = 0f, highestAngle = 0f;
	float longest = 0f, angleLead = 0f, angleLift = 0f;
	string riseAt = "";
	int frames = (int)((landingEnd + TowRules.DepartureTime) / Step);
	for (int frame = 0; frame <= frames; frame++)
	{
		float clock = frame * Step;
		for (int slot = 0; slot < slots; slot++)
		{
			float time = SlotTime(slot, clock);
			var (position, forward) = sample(slot, time);
			float yawStep = 0f;
			if (frame == 0 || time >= landingEnd)
			{
				headings[slot] = forward;
			}
			else
			{
				// Apply the same yaw limit as playback to the level aircraft poses without native Quaternion calls.
				float current = MathF.Atan2(headings[slot].x, headings[slot].z) * Mathf.Rad2Deg;
				float target = MathF.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
				yawStep = Math.Clamp(Mathf.DeltaAngle(current, target), -PhaseFlight.TurnRate * Step, PhaseFlight.TurnRate * Step);
				float yaw = (current + yawStep) * Mathf.Deg2Rad;
				headings[slot] = new Vector3(MathF.Sin(yaw), 0f, MathF.Cos(yaw));
			}
			Vector3 step = frame == 0 ? Vector3.zero : position - previousCars[slot];
			float level = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((landingEnd - time) / TowRules.AirReleaseLead));
			tilts[slot] = adjusted ? TowClearance.FlightTilt(step, yawStep, level, tilts[slot], Step) : default;
			cars[slot] = CarAt(position, headings[slot], step / Step, slot == 0 ? 1f : 1.5f, tilts[slot]);
			previousCars[slot] = position;
		}

		for (int slot = 0; slot < slots; slot++)
		{
			float time = SlotTime(slot, clock);
			float departedFor = time - landingEnd;
			if (departedFor >= TowRules.DepartureTime) continue;
			Vector3 root = previousCars[slot] + Vector3.up * 1.1f;
			var (forward, up, right) = TowClearance.FlightBasis(headings[slot], default);
			if (departedFor >= 0f)
			{
				var (position, tangent) = sample(slot, landingEnd);
				var (height, rise) = TowRules.DepartureRise(departedFor);
				root = position + tangent * (TowRules.DepartureSpeed * departedFor) + Vector3.up * (1.1f + height);
				right = Vector3.Cross(Vector3.up, tangent);
				forward = (tangent * TowRules.DepartureSpeed + Vector3.up * rise).normalized;
				up = Vector3.Cross(forward, right);
			}
			for (int buck = 0; buck < 2; buck++)
			{
				Vector3 offset = TowClearance.BuckOffset(buck);
				if (!adjusted) offset.z -= TowClearance.TeamLead - 16f;
				Vector3 nominal = root + right * offset.x + up * offset.y + forward * offset.z;
				TowClearance.Box bounds = TowClearance.Buck(nominal, right, up, forward);
				Vector3 velocity = frame == 0 ? Vector3.zero : Vector3.ClampMagnitude((nominal - previousBucks[slot, buck]) / Step, 500f);
				bucks[buck] = (bounds, velocity);
				previousBucks[slot, buck] = nominal;
			}
			var before = corrections[slot];
			Vector3 forwardRate = frame == 0 ? Vector3.zero : (forward - previousForwards[slot]) / Step;
			var current = TowClearance.Place(bucks, cars, forward, forwardRate, before, Step, adjusted && departedFor < 0f, frame == 0);
			previousForwards[slot] = forward;
			float lift = current.Lift;
			highestLift = Math.Max(highestLift, lift);
			longest = Math.Max(longest, current.Lead);
			if (frame > 0 && lift - before.Lift > sharpestRise)
			{
				sharpestRise = lift - before.Lift;
				riseAt = $"{clock:0.00}s slot {slot} ({before.Lift:0.00} -> {lift:0.00})";
			}
			foreach (var (bounds, _) in bucks)
			foreach (var car in cars)
			{
				if (BuckTouchesCar(bounds, car, 0f)) uncorrected++;
				var shifted = new TowClearance.Box(bounds.Center + forward * current.Lead, bounds.Right, bounds.Up, bounds.Forward);
				Require(!BuckTouchesCar(shifted, car, lift), $"The {section} tow pair crossed a car at {clock:0.00}s, slot {slot}, delay {roomDelay}.");
			}
			if (departedFor < 0f)
			{
				// HalfGripRefs' 0.419 Tokyo player Head is at y=2.02, z=-0.21; the camera sits another 0.01 back.
				Vector3 fromEye = bucks[0].Bounds.Center + forward * current.Lead + Vector3.up * lift - previousCars[slot] -
					Vector3.up * 2.02f + forward * 0.22f;
				float angle = MathF.Atan2(fromEye.y, Vector3.Dot(fromEye, forward)) * Mathf.Rad2Deg;
				if (angle > highestAngle) (highestAngle, angleLead, angleLift) = (angle, current.Lead, lift);
			}
			corrections[slot] = current;
		}
	}
	Require(adjusted || uncorrected > 0, "The tight North Pole tow did not reproduce the previous deer/car overlap.");
	Require(!adjusted || sharpestRise < 1.2f, $"The {section} tow climbed {sharpestRise:0.00} units in one step.");
	Console.WriteLine($"{section} tow at {roomDelay * 1000:0} ms ({(adjusted ? "new" : "old")}): {uncorrected} uncorrected overlaps, " +
		$"up to {longest:0.0} extra lead, {highestLift:0.0} lift, {sharpestRise:0.00} rise per step at {riseAt}; " +
		$"cockpit angle {highestAngle:0.0}° at lead {angleLead:0.0}, lift {angleLift:0.0}.");
	return highestAngle;

	float SlotTime(int slot, float clock) => Math.Max(0f, clock - (slot == 1 ? roomDelay : 0f));
}

static void CheckWreckClearance()
{
	Vector3 rigForward = new Vector3(0.6f, 0f, 0.8f);
	Vector3 rigRight = new Vector3(0.8f, 0f, -0.6f);
	var body = new TowClearance.Box(Vector3.up * 5f, rigRight * 7f, Vector3.up * 5f, rigForward * 26f);
	var wreck = new TowClearance.Vehicle(body, rigForward, Vector3.zero);
	Require(wreck.CoversReset(ResetCar(rigRight * 4f), 5f) &&
		wreck.CoversReset(ResetCar(rigForward * -33f), 5f) &&
		wreck.CoversReset(ResetCar(Vector3.up * 12f), 5f) &&
		!wreck.CoversReset(ResetCar(rigRight * 23f), 5f) &&
		!wreck.CoversReset(ResetCar(rigForward * -46f), 5f),
		"Reset clearance failed for the inside, roof, sides or rear of an angled trailer.");
	var obstacle = new[] { wreck };
	var bucks = new (TowClearance.Box Bounds, Vector3 Velocity)[2];
	(float Lead, float Lift, float LiftSpeed) clearance = default;
	float previous = 0f;
	for (int z = -85; z <= 85; z++)
	{
		Vector3 car = new Vector3(0f, 2.8f, z);
		float lift = TowClearance.WreckLift(car, obstacle);
		Require(Math.Abs(lift - previous) < 0.5f, "The car snapped vertically as it passed the wreck.");
		for (int buck = 0; buck < bucks.Length; buck++)
		{
			Vector3 root = car + Vector3.up * (1.1f + lift) + TowClearance.BuckOffset(buck);
			bucks[buck] = (TowClearance.Buck(root, Vector3.right, Vector3.up, Vector3.forward),
				new Vector3(0f, (lift - previous) * 50f, 50f));
		}
		clearance = TowClearance.Place(bucks, obstacle, Vector3.forward, Vector3.zero, clearance, 0.02f, attached: true);
		foreach (var (bounds, _) in bucks)
		{
			var ahead = new TowClearance.Box(bounds.Center + Vector3.forward * clearance.Lead, bounds.Right, bounds.Up, bounds.Forward);
			Require(!BuckTouchesCar(ahead, wreck, clearance.Lift), "A buck intersected the overturned rig.");
		}
		previous = lift;
		if (Mathf.Abs(Vector3.Dot(car, rigRight)) <= 7f && Mathf.Abs(Vector3.Dot(car, rigForward)) <= 26f)
		{
			Require(car.y + lift >= 15f, "The towed car failed to clear the overturned rig.");
		}
	}
	Require(previous == 0f, "The car stayed lifted after clearing the wreck.");
	Require(TowClearance.WreckLift(new Vector3(0f, 16f, 0f), obstacle) == 0f, "A car above the wreck climbed again.");
	Console.WriteLine("Trailer clearance: tow and reset footprints cleared the angled rig.");

	static TowClearance.Box ResetCar(Vector3 at) =>
		new TowClearance.Box(at, Vector3.right * 3.1f, Vector3.up * 2f, Vector3.forward * 7.8f);
}

static void CheckArcticTow(ChasePath path, float grid)
{
	float packStart = grid - 510f;
	float release = TowRules.RewardCruiseTime(TowRules.RewardApproach(grid) - packStart) + TowRules.ReleaseLead;
	var starts = new (float Distance, float Lane, float Speed, float SideSpeed)?[TowRules.TransferSlots];
	for (int slot = 0; slot < starts.Length; slot++)
	{
		var spot = TowRules.TransferSlot(packStart, slot);
		starts[slot] = (spot.Distance + 7f * slot, -spot.Lane, 48f + 3f * slot, 0f);
	}
	int lifts = TowRules.FormationLifts(starts);
	float angle = CheckTowVehicleClearance("Arctic exit", Sample, release, 0.14f);
	Require(angle < 30.2f, $"The Arctic tow lifted the team's center out of the cockpit at {angle:0.0}°.");

	(Vector3 Point, Vector3 Forward) Sample(int slot, float time)
	{
		var start = starts[slot].Value;
		var pickup = new TowRules.Pickup((start.Distance, start.Lane, TowRules.ReleaseHeight), (start.Speed, start.SideSpeed, 0f));
		float progress = TowRules.RewardProgress(0f, release, time);
		float front = TowRules.RewardFormationFront(packStart, grid, progress);
		var (distance, lane, height) = TowRules.TransferPose(pickup, front, slot, TowRules.LiftLevel(lifts, slot), progress, time);
		var road = path.Sample(distance + Math.Max(0f, time - release) * TowRules.RewardApproachSpeed, lane);
		return (road.Point + Vector3.up * height, road.Forward);
	}
}

static void CheckCrossingDirections()
{
	const float Step = 0.02f;
	(float Pitch, float Bank) tilt = default;
	for (int i = 0; i < 40; i++)
	{
		tilt = TowClearance.FlightTilt(new Vector3(0f, 0.18f, 2f), 0.6f, 1f, tilt, Step);
	}
	var basis = TowClearance.FlightBasis(Vector3.forward, tilt);
	Require(basis.Forward.y > 0.07f && basis.Right.y < -0.10f, "The car did not pitch up and bank into its tow turn.");
	Require(TowClearance.FlightTilt(Vector3.zero, 0f, 0f, tilt, Step) == default, "The car did not level out for release.");
	var vehicles = new TowClearance.Vehicle[1];
	var bucks = new (TowClearance.Box Bounds, Vector3 Velocity)[2];
	foreach (bool movingBuck in new[] { true, false })
	{
		(float Lead, float Lift, float LiftSpeed) clearance = default;
		bool anticipated = false, reachedCrossing = false;
		for (int frame = 0; frame < 100; frame++)
		{
			Vector3 moving = Vector3.right * (frame * Step * 48f - 28f);
			Vector3 velocity = Vector3.right * 48f;
			vehicles[0] = CarAt((movingBuck ? Vector3.zero : moving) + Vector3.forward * 16f, Vector3.forward,
				movingBuck ? Vector3.zero : velocity, 1.5f);
			Vector3 root = movingBuck ? moving : Vector3.zero;
			for (int buck = 0; buck < bucks.Length; buck++)
			{
				var bounds = TowClearance.Buck(root + TowClearance.BuckOffset(buck), Vector3.right, Vector3.up, Vector3.forward);
				bucks[buck] = (bounds, movingBuck ? velocity : Vector3.zero);
			}
			clearance = TowClearance.Place(bucks, vehicles, Vector3.forward, Vector3.zero, clearance, Step, attached: true);
			bool needsLift = BuckTouchesCar(bucks[0].Bounds, vehicles[0], 0f) || BuckTouchesCar(bucks[1].Bounds, vehicles[0], 0f);
			reachedCrossing |= needsLift;
			anticipated |= !reachedCrossing && (clearance.Lead > 0f || clearance.Lift > 0f);
			foreach (var (bounds, _) in bucks)
			{
				var shifted = new TowClearance.Box(bounds.Center + Vector3.forward * clearance.Lead, bounds.Right, bounds.Up, bounds.Forward);
				Require(!BuckTouchesCar(shifted, vehicles[0], clearance.Lift), "A tow pair and car overlapped during a perpendicular crossing.");
			}
		}
		Require(anticipated && reachedCrossing && clearance == default, "The tow pair failed to clear approaching traffic or settle after it passed.");
	}
	Console.WriteLine("Relative-motion clearance passed with a moving car or a moving buck.");
}

static void CheckRearShots()
{
	(float Distance, string Surface) Trace(float x, float y, float door, float reach = 100f)
	{
		const float Scale = 3.3f;
		var origin = new Vector3(x, y, -65f);
		var best = (Distance: reach, Surface: "clear");
		foreach (var (name, model, hinge, yaw) in new[]
		{
			("shell", BossModel.Trailer, Vector3.zero, 0f), ("frame", BossModel.RearFrame, Vector3.zero, 0f),
			("liner", BossModel.Blackout, Vector3.zero, 0f), ("deck", BossModel.Platform, Vector3.zero, 0f),
			("left leaf", BossModel.LeftDoor, BossModel.LeftHinge, BossModel.LeftAngle * door),
			("right leaf", BossModel.RightDoor, BossModel.RightHinge, 0f),
		})
		{
			using var reader = PackedMesh.Open(model);
			var vertices = new Vector3[reader.ReadUInt16()];
			float sin = MathF.Sin(yaw * Mathf.Deg2Rad), cos = MathF.Cos(yaw * Mathf.Deg2Rad);
			for (int i = 0; i < vertices.Length; i++)
			{
				float a = reader.ReadSingle(), b = reader.ReadSingle(), c = reader.ReadSingle();
				vertices[i] = (hinge + new Vector3(a * cos + c * sin, b, -a * sin + c * cos)) * Scale;
				reader.ReadBytes(20); // Normal and UV.
			}
			int submeshes = reader.ReadByte();
			float nearest = best.Distance;
			for (int sub = 0; sub < submeshes; sub++)
			{
				reader.ReadByte(); // Material.
				int indices = reader.ReadUInt16();
				for (int i = 0; i < indices; i += 3)
				{
					var a = vertices[reader.ReadUInt16()];
					var b = vertices[reader.ReadUInt16()];
					var c = vertices[reader.ReadUInt16()];
					ShotSurface.TestTriangle(origin, Vector3.forward, a, b, c, ref nearest);
				}
			}
			if (nearest < best.Distance) best = (nearest, name);
		}
		return best;
	}

	float oldStop = 65f + BossModel.LeftHinge.z * 3.3f + 6f;
	var (distance, surface) = Trace(-2f, 8f, 1f);
	Require(surface == "liner" && distance > oldStop,
		"The open bay shot stopped before the rendered liner.");
	Require(Trace(-2f, 8f, 0f).Surface == "left leaf" && Trace(-2f, 8f, 0.4f).Surface == "left leaf" &&
		Trace(-5.1f, 8f, 1f).Surface == "left leaf", "A rear shot missed the closed, ajar or swung-out door mesh.");
	Require(Trace(0.1f, 8f, 1f).Surface == "right leaf" && Trace(-4.05f, 8f, 1f).Surface == "frame" &&
		Trace(-2f, 8f, 1f, 18f).Surface == "clear", "A rear shot missed the right leaf or frame, or crossed its reach boundary.");
	Console.WriteLine($"Rear shot geometry passed: door poses and frame, open bay liner at {distance:0.00} (old cutoff {oldStop:0.00}), and limited reach.");
}

static TowClearance.Vehicle CarAt(Vector3 position, Vector3 heading, Vector3 velocity, float scale, (float Pitch, float Bank) tilt = default)
{
	var (forward, up, right) = TowClearance.FlightBasis(heading, tilt);
	var body = new TowClearance.Box(position + up * scale, right * (3.1f * scale), up * (2.55f * scale), forward * (7.8f * scale));
	return new TowClearance.Vehicle(body, heading, velocity);
}

static bool BuckTouchesCar(TowClearance.Box buck, TowClearance.Vehicle car, float lift)
{
	Vector3 delta = buck.Center + Vector3.up * lift - car.Body.Center;
	return Touches(car.Forward) && Touches(car.Side) && Touches(Vector3.up);

	bool Touches(Vector3 axis) => Math.Abs(Vector3.Dot(delta, axis)) < buck.Radius(axis) + car.Body.Radius(axis);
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
