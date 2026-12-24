using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>방을 담는 구도</summary>
	[Serializable]
	public sealed class RoomFraming
	{
		[field: SerializeField, Tooltip("무대 기준 바라보는 자리")] public Vector3 Focus { get; private set; } = new(0f, 1.7f, 0f);
		[field: SerializeField, Tooltip("가로 화면에서 위아래로 담는 길이 (m)")] public float WideSpan { get; private set; } = 12.6f;
		[field: SerializeField, Tooltip("세로 화면에서 좌우로 담는 길이 (m)")] public float TallWidth { get; private set; } = 14.2f;
		[field: SerializeField, Tooltip("세로 화면에서 위아래로 담는 최소 길이 (m)")] public float TallSpan { get; private set; } = 11f;
		[field: SerializeField, Tooltip("가로 화면에서 시점을 옮기는 비율. x 는 화면 폭, y 는 화면 높이 기준")] public Vector2 WideShift { get; private set; } = new(0.05f, -0.085f);
		[field: SerializeField, Tooltip("세로 화면에서 시점을 옮기는 비율")] public Vector2 TallShift { get; private set; } = new(0f, -0.1f);
	}

	/// <summary>방 놀이의 시점. 아주 좁은 화각으로 멀리서 봐서 원근이 거의 없음. 무대가 45도 돌아 있어 카메라는 늘 정면</summary>
	public sealed class RoomCamera
	{
		private const float BACKDROP_SIZE = 200f;

		private readonly Transform stage;
		private readonly RoomFraming framing;
		private readonly float pitch;
		private readonly float backdropDistance;
		private readonly OverheadContentCameraController rig;
		private Renderer backdrop;

		public RoomCamera(Transform stage, RoomFraming framing, RoomGameSettings settings)
		{
			this.stage = stage;
			this.framing = framing;
			pitch = settings.Pitch;
			backdropDistance = settings.BackdropDistance;
			if (OverheadContentCameraController.TryGet(ContentCameraMode.RoomGame, out rig) == false)
				throw new InvalidOperationException("Camera 프리팹에 ContentCameraMode.RoomGame vcam 이 없음");
			Apply(0f, 0f);
		}

		/// <summary>집 바깥의 바탕. 본편 하늘과 월드를 가림</summary>
		public void SetBackdrop(RoomShapes shapes, Material plain, Color color)
		{
			if (backdrop == null)
			{
				backdrop = RoomShapes.AddRenderer(stage, shapes.Plate, plain);
				backdrop.name = "Backdrop";
				backdrop.transform.rotation = Quaternion.Euler(pitch - 90f, 0f, 0f);
				backdrop.transform.position = stage.position + (Quaternion.Euler(pitch, 0f, 0f) * Vector3.forward * backdropDistance);
				backdrop.transform.localScale = Vector3.one * BACKDROP_SIZE;
			}
			RoomModel.Tint(backdrop, color);
		}

		/// <summary>위아래로 담는 길이 (m)</summary>
		public float Span { get; private set; }

		/// <summary>lift 는 방이 떠오른 높이 (m), shake 는 흔드는 폭 (m)</summary>
		public void Apply(float lift, float shake)
		{
			float aspect = Screen.width / (float)Screen.height;
			bool isTall = aspect < 1f;
			Span = isTall ? Mathf.Max(framing.TallSpan, framing.TallWidth / aspect) : framing.WideSpan;
			Vector2 shift = isTall ? framing.TallShift : framing.WideShift;
			Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
			Vector3 focus = stage.TransformPoint(framing.Focus)
				+ (rotation * Vector3.right * ((shift.x * Span * aspect) + (UnityEngine.Random.Range(-0.5f, 0.5f) * shake)))
				+ (rotation * Vector3.up * ((shift.y * Span) - lift));
			float distance = Span / (2f * Mathf.Tan(rig.FieldOfView * Mathf.Deg2Rad / 2f));
			rig.SetOverride(1f, focus, distance, pitch);
		}

		public void Release() => rig.SetOverride(0f, stage.position, rig.Height, pitch);
	}
}
