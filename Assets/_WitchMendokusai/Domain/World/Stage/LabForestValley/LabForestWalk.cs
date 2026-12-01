using UnityEngine;
using UnityEngine.InputSystem;

namespace WitchMendokusai
{
	public sealed class LabForestWalk : MonoBehaviour
	{
		public const float Start = 2f;
		public const float Outlook = 41f;
		public const float Shade = 10f;
		public const float Bend = 24f;

		[SerializeField] private Collider ground;
		[SerializeField] private Transform walker;
		[SerializeField] private Camera playCamera;
		[SerializeField] private LabForestLook lighting;

		private static readonly int Move = Animator.StringToHash("MOVE");
		private Animator animationPlayer;
		private float progress = Start;
		private float offset;
		private float yaw;
		private float pitch;
		private bool guided;
		private bool baseline;
		private float walkedDistance;
		private InputAction moveInput;
		private InputAction lookInput;
		private InputAction orbitInput;
		private InputAction guideInput;
		private InputAction comparisonInput;
		private InputAction shadeInput;
		private InputAction bendInput;
		private InputAction outlookInput;

		public float Progress => progress;
		public float WalkedDistance => walkedDistance;
		public bool Guided => guided;

		public void Configure(Collider floor, Transform actor, Camera camera, LabForestLook sceneLighting)
		{
			ground = floor;
			walker = actor;
			playCamera = camera;
			lighting = sceneLighting;
			PlaceAt(Start);
		}

		public static float TrailX(float z) => 4.2f * Mathf.Sin((z - 3f) * 0.10f) + 0.10f * z;

		public void StartGuidedWalk()
		{
			PlaceAt(Start);
			walkedDistance = 0f;
			guided = true;
		}

		public void PlaceAt(float station)
		{
			guided = false;
			progress = Mathf.Clamp(station, Start, Outlook);
			offset = 0f;
			yaw = 0f;
			pitch = 0f;
			FrameCamera();
		}

		public void ShowBaseline(bool value)
		{
			baseline = value;
			lighting.Apply(value);
		}

		private void Awake()
		{
			animationPlayer = walker.GetComponentInChildren<Animator>();
			moveInput = new InputAction("Preview move", InputActionType.Value);
			moveInput.AddCompositeBinding("2DVector(mode=2)")
				.With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
				.With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
			lookInput = new InputAction("Preview look", InputActionType.Value, "<Mouse>/delta");
			orbitInput = new InputAction("Preview orbit", InputActionType.Button, "<Mouse>/rightButton");
			guideInput = new InputAction("Guide walk", InputActionType.Button, "<Keyboard>/space");
			comparisonInput = new InputAction("Compare materials", InputActionType.Button, "<Keyboard>/tab");
			shadeInput = new InputAction("Preview shade", InputActionType.Button, "<Keyboard>/1");
			bendInput = new InputAction("Preview bend", InputActionType.Button, "<Keyboard>/2");
			outlookInput = new InputAction("Preview outlook", InputActionType.Button, "<Keyboard>/3");
		}

		private InputAction[] controls;

		private void OnEnable()
		{
			controls ??= new[] { moveInput, lookInput, orbitInput, guideInput, comparisonInput, shadeInput, bendInput, outlookInput };
			foreach (InputAction control in controls)
				control.Enable();
		}

		private void OnDisable()
		{
			foreach (InputAction control in controls)
				control.Disable();
		}

		private void OnDestroy()
		{
			foreach (InputAction control in controls)
				control.Dispose();
		}

		private void Update()
		{
			if (guideInput.WasPressedThisFrame())
				StartGuidedWalk();
			if (comparisonInput.WasPressedThisFrame())
				ShowBaseline(baseline == false);
			if (shadeInput.WasPressedThisFrame())
				PlaceAt(Shade);
			if (bendInput.WasPressedThisFrame())
				PlaceAt(Bend);
			if (outlookInput.WasPressedThisFrame())
				PlaceAt(Outlook);

			Vector2 movement = moveInput.ReadValue<Vector2>();
			float forward = guided ? 1f : movement.y;
			if (guided == false)
			{
				offset = Mathf.Clamp(offset + movement.x * 2.5f * Time.deltaTime, -1.5f, 1.5f);
			}
			if (orbitInput.IsPressed())
			{
				Vector2 delta = lookInput.ReadValue<Vector2>() * 0.13f;
				yaw = Mathf.Clamp(yaw + delta.x, -155f, 155f);
				pitch = Mathf.Clamp(pitch - delta.y, -20f, 30f);
			}

			float next = Mathf.Clamp(progress + forward * 3.8f * Time.deltaTime, Start, Outlook);
			walkedDistance += Vector2.Distance(new Vector2(TrailX(next), next), new Vector2(TrailX(progress), progress));
			if (animationPlayer) animationPlayer.SetBool(Move, Mathf.Abs(next - progress) > .0001f);
			progress = next;
			if (progress >= Outlook)
				guided = false;
			FrameCamera();
		}

		private void FrameCamera()
		{
			Vector3 feet = OnGround(progress, offset);
			float heading = Mathf.Atan2(TrailX(progress + 1f) - TrailX(progress - 1f), 2f) * Mathf.Rad2Deg;
			walker.SetPositionAndRotation(feet, Quaternion.Euler(0f, heading, 0f));

			float reveal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Bend, Outlook, progress));
			float framing = Mathf.Lerp(heading, -23f, reveal);
			Quaternion orbit = Quaternion.Euler(Mathf.Lerp(12f, 4f, reveal) + pitch, framing + yaw, 0f);
			Vector3 focus = feet + Vector3.up * Mathf.Lerp(1.55f, 1.68f, reveal);
			Vector3 lens = focus + orbit * new Vector3(0.47f, 0.15f, Mathf.Lerp(-4.9f, -4.18f, reveal));
			if (ground.Raycast(new Ray(lens + Vector3.up * 10f, Vector3.down), out RaycastHit hit, 24f))
				lens.y = Mathf.Max(lens.y, hit.point.y + 0.45f);
			playCamera.transform.SetPositionAndRotation(lens, orbit);
		}

		private Vector3 OnGround(float z, float lateral)
		{
			Vector3 point = new(TrailX(z) + lateral, 40f, z);
			return ground.Raycast(new Ray(point, Vector3.down), out RaycastHit hit, 80f)
				? hit.point
				: new Vector3(point.x, 12f, z);
		}
	}
}
