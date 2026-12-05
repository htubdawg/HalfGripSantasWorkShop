using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Keeps the trailer on the fifth wheel and guides its tandem back onto the road after a turn or impact.</summary>
	internal sealed class TruckHitch
	{
		// Fifth wheel, pin stretch correction and raycast tyre grip adapted from htubdawg/HalfGripOpenWorld,
		// OpenWorld/src/TruckBody.cs at 008ce305da0c8991e85a5bee0bd0cc6b51bfc48e.
		// TrafficTrucks.cs at the same commit uses a 1,400 kg reference car for the game's mass scale.
		// Two loaded-van equivalents make the chase trailer harder for a car to knock sideways.
		private const float ReferenceCarKg = 1400f, LoadedTrailerKg = 54000f;
		private const float StockCarMass = 1000f;
		private const float PitchLimit = 0.5f, YawLimit = 45f, RoadRoll = 8f, HallRoll = 2f;
		private const float TyreRadius = 0.515f * BossTruck.Scale;
		private const float Travel = 0.65f;
		private const float RayLift = 2f * Travel;
		private const float Sag = 0.45f, DampingRatio = 0.45f;
		private const float CentreZ = -7f;
		// BossModel.TrailerWheels lists the four dual-tyre pairs in contact order.
		private static readonly Vector3[] Contacts = {
			DualContact(0), DualContact(2), DualContact(4), DualContact(6),
		};
		private static readonly Vector3 Pin = Vector3.up * (1.22f * BossTruck.Scale);
		// Move the hitch back on the tractor deck so the van's front corners clear the cab at high yaw.
		private static readonly Vector3 Deck = BossModel.Kingpin * BossTruck.Scale + Pin - Vector3.forward * (0.8f * BossTruck.Scale);
		private static readonly float TandemWheelbase = -(Contacts[0].z + Contacts[2].z) * 0.5f;
		private readonly Rigidbody tractor, trailer;
		private readonly int groundMask;
		private readonly float supportedMass, yawInertia;
		private readonly ConfigurableJoint joint;
		private float rollLimit = RoadRoll;
		private Vector3 angles, guideForward, guidePin;
		internal bool Simulates { get; }
		internal Vector3 Angles => angles;

		internal TruckHitch(Rigidbody tractor, Rigidbody trailer, int groundLayer, Rigidbody player, bool simulates)
		{
			this.tractor = tractor;
			this.trailer = trailer;
			groundMask = 1 << groundLayer;
			Simulates = simulates;
			if (!simulates)
			{
				return;
			}

			foreach (Collider collider in trailer.GetComponents<Collider>())
			{
				// Wheel and chassis boxes can otherwise grab the floor as the suspension rolls under cornering.
				collider.excludeLayers |= groundMask;
			}

			float carMass = player != null ? player.mass : StockCarMass;
			trailer.mass = carMass * LoadedTrailerKg / ReferenceCarKg;
			trailer.centerOfMass = new Vector3(0f, 2f, CentreZ) * BossTruck.Scale;
			// Model the loaded van's inertia independently of the hollow shell and door colliders.
			Vector3 size = new Vector3(2.6f, 3.2f, 16.2f) * BossTruck.Scale;
			Vector3 squared = Vector3.Scale(size, size);
			trailer.inertiaTensorRotation = Quaternion.identity;
			trailer.inertiaTensor = trailer.mass / 12f * new Vector3(
				squared.y + squared.z, squared.x + squared.z, squared.x + squared.y);
			Vector3 centerFromPin = trailer.centerOfMass - Pin;
			// The trailer swings about the locked kingpin. Include the mass moving sideways around it.
			yawInertia = trailer.inertiaTensor.y + trailer.mass * (centerFromPin.x * centerFromPin.x + centerFromPin.z * centerFromPin.z);
			supportedMass = -trailer.mass * trailer.centerOfMass.z / TandemWheelbase;
			trailer.angularDamping = 0.5f;
			trailer.solverIterations = 16;
			trailer.solverVelocityIterations = 4;
			trailer.maxAngularVelocity = 5f;
			joint = trailer.gameObject.AddComponent<ConfigurableJoint>();
			joint.connectedBody = tractor;
			joint.autoConfigureConnectedAnchor = false;
			joint.anchor = Pin;
			joint.connectedAnchor = Deck;
			joint.axis = Vector3.right;
			joint.secondaryAxis = Vector3.up;
			joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Locked;
			joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Limited;
			joint.lowAngularXLimit = new SoftJointLimit { limit = -PitchLimit };
			joint.highAngularXLimit = new SoftJointLimit { limit = PitchLimit };
			joint.angularYLimit = new SoftJointLimit { limit = YawLimit };
			joint.angularZLimit = new SoftJointLimit { limit = RoadRoll };
			// Let the joint solve contact and suspension together. Only project the pin after a large separation.
			joint.projectionMode = JointProjectionMode.PositionAndRotation;
			joint.projectionDistance = 0.35f;
			joint.projectionAngle = 180f;
			joint.enableCollision = false;
			joint.enablePreprocessing = false;
		}

		internal static Vector3 Origin(Quaternion relative) => Deck - relative * Pin;

		internal void Place(Vector3 cabPosition, Quaternion cabRotation, Vector3 initialAngles, float speed, bool parked)
		{
			angles = initialAngles;
			Quaternion relative = Quaternion.Euler(angles);
			trailer.position = cabPosition + cabRotation * Origin(relative);
			trailer.rotation = cabRotation * relative;
			guidePin = cabPosition + cabRotation * Deck;
			guideForward = Vector3.ProjectOnPlane(trailer.rotation * Vector3.forward, Vector3.up).normalized;
			if (Simulates && !parked)
			{
				DriveBody();
				trailer.linearVelocity = trailer.rotation * Vector3.forward * speed;
				trailer.angularVelocity = Vector3.zero;
			}
		}

		/// <summary>Use the same axle trajectory at sprint speed while the trailer's collision body follows the guide.</summary>
		internal void GuideSprint(Vector3 cabPosition, Quaternion cabRotation, float dt)
		{
			if (!trailer.isKinematic)
			{
				trailer.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
				trailer.isKinematic = true;
			}
			AdvanceGuide(cabPosition, cabRotation);
			float yaw = Vector3.SignedAngle(cabRotation * Vector3.forward, guideForward, Vector3.up);
			angles = Vector3.MoveTowards(angles, new Vector3(0f, yaw, 0f), 150f * dt);
			Quaternion relative = Quaternion.Euler(angles);
			trailer.MovePosition(cabPosition + cabRotation * Origin(relative));
			trailer.MoveRotation(cabRotation * relative);
		}

		internal bool Guided => Simulates && trailer.isKinematic;

		internal void Follow(Vector3 cabPosition, Quaternion cabRotation, Vector3 remoteAngles, float dt)
		{
			angles = Vector3.Lerp(angles, remoteAngles, 14f * dt);
			Quaternion relative = Quaternion.Euler(angles);
			trailer.MovePosition(cabPosition + cabRotation * Origin(relative));
			trailer.MoveRotation(cabRotation * relative);
		}

		internal void Step(float dt, Vector3 cabPosition, Quaternion cabRotation, bool nearHall)
		{
			DriveBody();
			float targetRoll = nearHall ? HallRoll : RoadRoll;
			if (rollLimit != targetRoll)
			{
				rollLimit = Mathf.MoveTowards(rollLimit, targetRoll, 18f * dt);
				joint.angularZLimit = new SoftJointLimit { limit = rollLimit };
			}
			// This is the only steering correction. A second lateral tyre force would also fight the joint for yaw.
			Vector3 previousGuide = guideForward;
			AdvanceGuide(cabPosition, cabRotation);
			Vector3 forward = Vector3.ProjectOnPlane(trailer.rotation * Vector3.forward, Vector3.up);
			float error = Vector3.SignedAngle(previousGuide, forward, Vector3.up) * Mathf.Deg2Rad;
			float guideRate = Vector3.SignedAngle(previousGuide, guideForward, Vector3.up) * Mathf.Deg2Rad / dt;
			float acceleration = TrailerGuide.YawAcceleration(error, trailer.angularVelocity.y, guideRate);
			trailer.AddTorque(Vector3.up * (yawInertia * acceleration), ForceMode.Force);
			Quaternion invCab = Quaternion.Inverse(tractor.rotation);
			Vector3 raw = (invCab * trailer.rotation).eulerAngles;
			angles = new Vector3(Signed(raw.x), Signed(raw.y), Signed(raw.z));

			float massPerContact = supportedMass / Contacts.Length;
			float load = massPerContact * Mathf.Max(0f, -Physics.gravity.y);
			float spring = load / Sag;
			float damper = DampingRatio * 2f * Mathf.Sqrt(spring * massPerContact);
			foreach (Vector3 contact in Contacts)
			{
				Support(contact, load, spring, damper);
			}
		}

		private void AdvanceGuide(Vector3 cabPosition, Quaternion cabRotation)
		{
			Vector3 pin = cabPosition + cabRotation * Deck;
			Vector3 movement = pin - guidePin;
			guidePin = pin;
			var (x, z) = TrailerGuide.FollowPin(guideForward.x, guideForward.z, movement.x, movement.z, TandemWheelbase);
			Vector3 ahead = cabRotation * Vector3.forward;
			float yaw = Vector3.SignedAngle(ahead, new Vector3(x, 0f, z), Vector3.up);
			guideForward = Quaternion.AngleAxis(Mathf.Clamp(yaw, -YawLimit, YawLimit), Vector3.up) * ahead;
		}

		private void DriveBody()
		{
			if (trailer.isKinematic)
			{
				trailer.isKinematic = false;
				trailer.useGravity = true;
				trailer.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
			}
		}

		private void Support(Vector3 contact, float load, float spring, float damper)
		{
			Vector3 top = trailer.position + trailer.rotation * contact + Vector3.up * RayLift;
			if (!Physics.Raycast(top, Vector3.down, out RaycastHit ground, TyreRadius + RayLift + Travel, groundMask, QueryTriggerInteraction.Ignore))
			{
				return;
			}
			Vector3 velocity = trailer.GetPointVelocity(ground.point);
			float sag = Mathf.Clamp(ground.distance - RayLift - TyreRadius, -Travel, Travel);
			float normal = Mathf.Clamp(load - spring * sag - damper * Vector3.Dot(velocity, ground.normal), 0f, 2f * load);
			trailer.AddForceAtPosition(ground.normal * normal, ground.point);
		}

		private static Vector3 DualContact(int first) => (BossModel.TrailerWheels[first] + BossModel.TrailerWheels[first + 1]) * (0.5f * BossTruck.Scale);

		private static float Signed(float degrees) => degrees > 180f ? degrees - 360f : degrees;
	}
}
