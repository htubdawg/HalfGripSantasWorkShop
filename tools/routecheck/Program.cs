using System.Reflection;
using System.Runtime.CompilerServices;
using HalfGripSantasWorkshop;
using UnityEngine;

var controls = TestRoute.ControlPoints().ToArray();
var samples = TestRoute.SampleOpen(controls, 10);
Require(samples.Count == (controls.Length - 1) * 10 + 1, "The sample count included a closing segment.");
Require((samples[0] - controls[0]).sqrMagnitude < .01f && (samples[^1] - controls[^1]).sqrMagnitude < .01f, "The open endpoints were displaced.");
var arc = new Dictionary<int, float> { [0] = 0f };
for (int i = 1; i < samples.Count; i++)
{
	float step = (samples[i] - samples[i - 1]).magnitude;
	Require(step > 0f && step < 5f, "Invalid or closing segment.");
	arc[i] = arc[i - 1] + step;
}
// Populate the same sampled data as the scene without starting Unity.
var stock = (PathManager)RuntimeHelpers.GetUninitializedObject(typeof(PathManager));
stock.sampledPoints = samples;
stock.segmentLengths = arc;
stock.trackLength = arc[samples.Count - 1];
typeof(PathManager).GetField("kdTree", BindingFlags.NonPublic | BindingFlags.Instance)!
	.SetValue(stock, new KDTree(samples));
var path = new ChasePath(stock);
Require(path.Length is > 19800 and < 26400, "Route is outside the 6–8 km target.");
Require((path.Sample(0).Point - new Vector3(0, 0, TestRoute.StartZ)).magnitude < .1f, "The signed start distance is wrong.");
Require((path.Sample(path.Length).Point - new Vector3(TestRoute.FinishX, 0, TestRoute.FinishZ)).magnitude < .1f, "The finish distance is wrong.");
Require((path.Sample(-1000).Point - samples[0]).sqrMagnitude < .01f, "Sampling behind staging wrapped to the finish.");
Require((path.Sample(path.Length + 1000).Point - samples[^1]).sqrMagnitude < .01f, "Sampling beyond runoff wrapped to the start.");
Require(path.Sample(-1000).Forward.x > .99f && path.Sample(path.Length + 1000).Forward.x > .99f,
	"Endpoint sampling lost the direction of travel.");
Require(Math.Abs(path.Project(samples[0]) + TestRoute.Staging) < .01f, "Staging projection was wrong.");
Require(Math.Abs(path.Project(samples[^1]) - path.Length - TestRoute.Runoff) < .01f, "Runoff projection was wrong.");
for (int slot = 0; slot < TestRoute.GridSize; slot++)
{
	Vector3 position = TestRoute.GridSlot(slot);
	float distance = path.Project(position);
	Require(distance is < 0f and > -100f, "Grid slot wasn't staged behind the start.");
	Require(Math.Abs(position.z - path.Sample(distance).Point.z) >= 10.9f, "A grid slot blocks the truck's center lane.");
}
float parkedTruck = new BossBrain(path.Length, 42).Distance;
Require(parkedTruck > -TestRoute.Staging + 55f && parkedTruck < path.Project(TestRoute.GridSlot(5)) - 30f,
	"The truck at the green light doesn't fit between the back of staging and the last grid row.");

var finish = new Vector3(TestRoute.FinishX, 0, TestRoute.FinishZ);
Vector3 before = finish - Vector3.right * 7, after = finish + Vector3.right * 10;
Require(TestRoute.CrossedFinish(before, after), "Forward crossing missed the finish.");
Require(TestRoute.CrossedFinish(before, finish), "Arriving exactly at the stripe missed the finish.");
Require(TestRoute.CrossedFinish(before + Vector3.forward * 30, after - Vector3.forward * 18), "A diagonal crossing on the road missed the finish.");
Require(!TestRoute.CrossedFinish(after, before) && !TestRoute.CrossedFinish(finish, finish), "Reversing or standing completed the chase.");
Require(!TestRoute.CrossedFinish(before + Vector3.forward * 30, after + Vector3.forward * 30), "Off-road crossing completed the chase.");
Require(!TestRoute.CrossedFinish(TestRoute.GridSlot(0), path.Sample(100).Point), "The starting stripe completed the chase.");

var (road, paint, snow) = TestRoute.BuildSurfaces(samples);
Require(road.Vertices.Count == (samples.Count - 1) * 4, "Road mesh closed the route.");
foreach (var surface in new[] { road, paint, snow })
	for (int i = 0; i < surface.Triangles.Count; i += 3)
	{
		Vector3 a = surface.Vertices[surface.Triangles[i]], b = surface.Vertices[surface.Triangles[i + 1]],
			c = surface.Vertices[surface.Triangles[i + 2]];
		Require(Vector3.Cross(b - a, c - a).y > 0f, "Mesh triangle was folded or degenerate.");
	}
for (float d = -100; d < path.Length + 700; d += 13f)
{
	var axis = path.Sample(d);
	Require(Math.Abs(path.Project(axis.Point) - d) < .15f, "Distance did not round-trip.");
	foreach (float lane in new[] { -9f, 9f })
	{
		var side = path.Sample(d, lane);
		Require(Math.Abs((side.Point - axis.Point).magnitude - 9f) < .03f &&
			Math.Abs(path.Project(side.Point) - d) < .5f, "Side lane left its intended line.");
	}
}
float hallAnchor = WorkshopStageLayout.Anchor(path.Length);
var hall = path.Sample(hallAnchor);
Require(hallAnchor + WorkshopStageLayout.Entrance > BossBrain.ZoneStart(BossBrain.Zone.Workshop, path.Length)
	&& hallAnchor + WorkshopStageLayout.Exit < BossBrain.ZoneStart(BossBrain.Zone.Finale, path.Length),
	"Factory interior overlapped another phase.");
for (float offset = WorkshopStageLayout.Entrance; offset <= WorkshopStageLayout.Exit; offset += 3f)
{
	var lane = path.Sample(hallAnchor + offset);
	Require((lane.Point - hall.Point - hall.Forward * offset).magnitude < .2f &&
		Vector3.Dot(hall.Forward, lane.Forward) > .999f,
		"The factory hall left the straight or encroached on the road.");
}
Require(WorkshopStageLayout.Partition - .625f > TestRoute.HalfWidth &&
	WorkshopStageLayout.Roof - 1.8f > 4.11f * 3.3f,
	"The partition or an overhead fixture can clip the truck or the driving lanes.");
Console.WriteLine($"{path.Length:F1} units start to finish; {samples.Count} samples; open endpoints, road mesh, lanes, factory clearance and finish checks passed.");

static void Require(bool condition, string message)
{
	if (!condition) throw new InvalidOperationException(message);
}
