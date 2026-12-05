using UnityEngine;

namespace HalfGripSantasWorkshop
{
	/// <summary>Keeps the trailer on the scripted tractor's fifth wheel and lets the tyres and collisions steer its tandem.</summary>
	internal sealed class TruckHitch
	{
		// Fifth wheel, pin stretch correction and raycast tyre grip adapted from htubdawg/HalfGripOpenWorld,
		// OpenWorld/src/TruckBody.cs at 008ce305da0c8991e85a5bee0bd0cc6b51bfc48e.
		private const float PitchLimit = 0.5f, YawLimit = 75f, RollLimit = 2f;
		private const float Stretch = 0.05f;
		private const float TyreRadius = 0.515f * BossTruck.Scale;
		private const float Travel = 0.65f;
		private const float Sag = 0.45f;
		private static readonly Vector3 Tandem = new Vector3(0.96f, 0.515f, -12.99f) * BossTruck.Scale;
		private static readonly Vector3 Pin = Vector3.up * (1.22f * BossTruck.Scale);
		// Move the hitch back on the tractor deck so the van's front corners clear the cab at high yaw.
		private static readonly Vector3 Deck = BossModel.Kingpin * BossTruck.Scale + Pin - Vector3.forward * (0.8f * BossTruck.Scale);
		private readonly Rigidbody tractor, trailer;
		private readonly int groundMask;
		private Vector3 angles;
		internal bool Simulates { get; }
		internal Vector3 Angles => angles;

		internal TruckHitch(Rigidbody tractor, Rigidbody trailer, int groundLayer, bool simulates)
		{
			this.tractor = tractor;
			this.trailer = trailer;
			groundMask = 1 << groundLayer;
			Simulates = simulates;
			if (!simulates)
			{
				return;
			}

			trailer.mass = 12f;
			trailer.centerOfMass = new Vector3(0f, 2f, -7f) * BossTruck.Scale;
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

		internal void Step(float dt)
		{
			DriveBody();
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

			Grip(-Tandem.x, dt);
			Grip(Tandem.x, dt);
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

		private void Grip(float x, float dt)
		{
			Vector3 top = trailer.position + trailer.rotation * new Vector3(x, Tandem.y + Travel, Tandem.z);
			if (!Physics.Raycast(top, Vector3.down, out RaycastHit ground, TyreRadius + 2f * Travel, groundMask, QueryTriggerInteraction.Ignore))
			{
				return;
			}
			Vector3 velocity = trailer.GetPointVelocity(ground.point);
			float sag = Mathf.Clamp(ground.distance - Travel - TyreRadius, -Travel, Travel);
			float load = trailer.mass * Physics.gravity.magnitude * 0.27f;
			float normal = Mathf.Clamp(load * (1f - sag / Sag) - trailer.mass * Vector3.Dot(velocity, ground.normal), 0f, 2f * load);
			Vector3 side = Vector3.Cross(ground.normal, trailer.rotation * Vector3.forward).normalized;
			float grip = Mathf.Clamp(-Vector3.Dot(velocity, side) * trailer.mass * 0.18f / dt, -0.95f * normal, 0.95f * normal);
			trailer.AddForceAtPosition(ground.normal * normal + side * grip, ground.point);
		}

		private static float Signed(float degrees) => degrees > 180f ? degrees - 360f : degrees;
		private static Vector3 Limit(Vector3 value) => new Vector3(Mathf.Clamp(value.x, -PitchLimit, PitchLimit),
			Mathf.Clamp(value.y, -YawLimit, YawLimit), Mathf.Clamp(value.z, -RollLimit, RollLimit));
		private static float StopOutward(float speed, float raw, float limit) => speed * (raw - limit) > 0f ? 0f : speed;
	}
}
