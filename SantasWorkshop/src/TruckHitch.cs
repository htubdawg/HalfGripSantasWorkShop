using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Keeps the trailer on the fifth wheel and guides its tandem back onto the road after a turn or impact.</summary>
	internal sealed class TruckHitch
	{
		// Fifth wheel, pin stretch correction and raycast tyre grip adapted from htubdawg/HalfGripOpenWorld,
		// OpenWorld/src/TruckBody.cs at 008ce305da0c8991e85a5bee0bd0cc6b51bfc48e.
		// TrafficTrucks.cs at the same commit uses a 1,400 kg reference car for the game's mass scale.
		private const float ReferenceCarKg = 1400f, LoadedTrailerKg = 27000f;
		private const float StockCarMass = 1000f;
		private const float PitchLimit = 0.5f, YawLimit = 45f, RollLimit = 2f;
		private const float Stretch = 0.05f;
		private const float TyreRadius = 0.515f * BossTruck.Scale;
		private const float Travel = 0.65f;
		private const float Sag = 0.45f, DampingRatio = 0.45f;
		private const float CentreZ = -7f;
		// BossModel.TrailerWheels lists the four dual-tyre pairs in contact order.
		private static readonly Vector3[] Contacts = {
			DualContact(0), DualContact(2), DualContact(4), DualContact(6),
		};
		private static readonly Vector3 Pin = Vector3.up * (1.22f * BossTruck.Scale);
		// Move the hitch back on the tractor deck so the van's front corners clear the cab at high yaw.
		private static readonly Vector3 Deck = BossModel.Kingpin * BossTruck.Scale + Pin - Vector3.forward * (0.8f * BossTruck.Scale);
		private readonly Rigidbody tractor, trailer;
		private readonly int groundMask;
		private readonly float supportedMass, yawInertia;
		private Vector3 angles, lastGuide;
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
			float tandemZ = (Contacts[0].z + Contacts[2].z) * 0.5f;
			supportedMass = trailer.mass * trailer.centerOfMass.z / tandemZ;
			trailer.angularDamping = 0.5f;
			trailer.solverIterations = 16;
			trailer.solverVelocityIterations = 4;
			trailer.maxAngularVelocity = 5f;
			ConfigurableJoint joint = trailer.gameObject.AddComponent<ConfigurableJoint>();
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
			joint.angularZLimit = new SoftJointLimit { limit = RollLimit };
			joint.enableCollision = false;
			joint.enablePreprocessing = false;
		}

		internal static Vector3 Origin(Quaternion relative) => Deck - relative * Pin;

		internal void Place(Vector3 cabPosition, Quaternion cabRotation, Vector3 initialAngles, float speed, bool parked)
		{
			angles = Limit(initialAngles);
			Quaternion relative = Quaternion.Euler(angles);
			trailer.position = cabPosition + cabRotation * Origin(relative);
			trailer.rotation = cabRotation * relative;
			lastGuide = Vector3.zero;
			if (Simulates && !parked)
			{
				DriveBody();
				trailer.linearVelocity = trailer.rotation * Vector3.forward * speed;
				trailer.angularVelocity = Vector3.zero;
			}
		}

		internal void Follow(Vector3 cabPosition, Quaternion cabRotation, Vector3 remoteAngles, float dt)
		{
			angles = Vector3.Lerp(angles, Limit(remoteAngles), 14f * dt);
			Quaternion relative = Quaternion.Euler(angles);
			trailer.MovePosition(cabPosition + cabRotation * Origin(relative));
			trailer.MoveRotation(cabRotation * relative);
		}

		internal void Step(float dt, Vector3 guide)
		{
			DriveBody();
			GuideYaw(guide, dt);
			Quaternion invCab = Quaternion.Inverse(tractor.rotation);
			Vector3 raw = (invCab * trailer.rotation).eulerAngles;
			raw = new Vector3(Signed(raw.x), Signed(raw.y), Signed(raw.z));
			angles = Limit(raw);
			if ((raw - angles).sqrMagnitude > 0.0001f)
			{
				trailer.rotation = tractor.rotation * Quaternion.Euler(angles);
				Vector3 spin = invCab * trailer.angularVelocity;
				trailer.angularVelocity = tractor.rotation * new Vector3(
					StopOutward(spin.x, raw.x, angles.x), StopOutward(spin.y, raw.y, angles.y), StopOutward(spin.z, raw.z, angles.z));
			}

			Vector3 deck = tractor.position + tractor.rotation * Deck;
			Vector3 pin = trailer.position + trailer.rotation * Pin;
			Vector3 gap = deck - pin;
			if (gap.sqrMagnitude > Stretch * Stretch)
			{
				trailer.linearVelocity += tractor.GetPointVelocity(deck) - trailer.GetPointVelocity(pin);
				trailer.position += gap;
			}

			float massPerContact = supportedMass / Contacts.Length;
			float load = massPerContact * Mathf.Max(0f, -Physics.gravity.y);
			float spring = load / Sag;
			float damper = DampingRatio * 2f * Mathf.Sqrt(spring * massPerContact);
			foreach (Vector3 contact in Contacts)
			{
				Grip(contact, massPerContact, load, spring, damper, dt);
			}
		}

		private void GuideYaw(Vector3 guide, float dt)
		{
			Vector3 forward = Vector3.ProjectOnPlane(trailer.rotation * Vector3.forward, Vector3.up);
			float error = Vector3.SignedAngle(guide, forward, Vector3.up) * Mathf.Deg2Rad;
			float guideRate = lastGuide.sqrMagnitude > 0f
				? Vector3.SignedAngle(lastGuide, guide, Vector3.up) * Mathf.Deg2Rad / dt : 0f;
			lastGuide = guide;
			float limited = TrailerGuide.LimitError(error);
			Vector3 spin = trailer.angularVelocity;
			if (error != limited)
			{
				// Keep the rear on the road after a hard hit while allowing it to swing back under the damper.
				trailer.rotation = Quaternion.AngleAxis((limited - error) * Mathf.Rad2Deg, Vector3.up) * trailer.rotation;
				spin.y = TrailerGuide.LimitRate(error, limited, spin.y, guideRate);
				trailer.angularVelocity = spin;
			}
			float acceleration = TrailerGuide.YawAcceleration(limited, spin.y, guideRate);
			trailer.AddTorque(Vector3.up * (yawInertia * acceleration), ForceMode.Force);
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

		private void Grip(Vector3 contact, float mass, float load, float spring, float damper, float dt)
		{
			Vector3 top = trailer.position + trailer.rotation * (contact + Vector3.up * Travel);
			if (!Physics.Raycast(top, Vector3.down, out RaycastHit ground, TyreRadius + 2f * Travel, groundMask, QueryTriggerInteraction.Ignore))
			{
				return;
			}
			Vector3 velocity = trailer.GetPointVelocity(ground.point);
			float sag = Mathf.Clamp(ground.distance - Travel - TyreRadius, -Travel, Travel);
			float normal = Mathf.Clamp(load - spring * sag - damper * Vector3.Dot(velocity, ground.normal), 0f, 2f * load);
			Vector3 side = Vector3.Cross(ground.normal, trailer.rotation * Vector3.forward).normalized;
			float grip = Mathf.Clamp(-Vector3.Dot(velocity, side) * mass * 0.67f / dt, -0.95f * normal, 0.95f * normal);
			trailer.AddForceAtPosition(ground.normal * normal + side * grip, ground.point);
		}

		private static Vector3 DualContact(int first) => (BossModel.TrailerWheels[first] + BossModel.TrailerWheels[first + 1]) * (0.5f * BossTruck.Scale);

		private static float Signed(float degrees) => degrees > 180f ? degrees - 360f : degrees;
		private static Vector3 Limit(Vector3 value) => new Vector3(Mathf.Clamp(value.x, -PitchLimit, PitchLimit),
			Mathf.Clamp(value.y, -YawLimit, YawLimit), Mathf.Clamp(value.z, -RollLimit, RollLimit));
		private static float StopOutward(float speed, float raw, float limit) => speed * (raw - limit) > 0f ? 0f : speed;
	}
}
