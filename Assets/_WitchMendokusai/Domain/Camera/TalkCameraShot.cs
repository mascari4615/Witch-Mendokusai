using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace WitchMendokusai
{
	/// <summary>말하는 사람의 얼굴을 크게 잡는 샷의 수치. 자리 계산은 CameraManager.TalkFocus</summary>
	[Serializable]
	public sealed class TalkCameraShot
	{
		[field: SerializeField, Tooltip("머리 뼈에서 머리 가운데까지 (m)")] public float HeadCenterHeight { get; private set; } = 0.31f;
		[field: SerializeField, Tooltip("머리 가운데가 놓일 화면 자리. 0~1, 왼쪽 아래가 0")] public Vector2 HeadViewportPosition { get; private set; } = new(0.38f, 0.5f);
		[field: SerializeField, Range(10f, 90f)] public float FieldOfView { get; private set; } = 35f;
		[field: SerializeField, Min(0.1f), Tooltip("카메라에서 머리까지 깊이 (m)")] public float Distance { get; private set; } = 2.14f;
		[field: SerializeField, Tooltip("내려다보는 각 (도)")] public float Pitch { get; private set; } = 4f;
		[field: SerializeField, Range(0f, 80f), Tooltip("얼굴 정면에서 옆으로 비낀 각 (도). 막히면 반대쪽도 봄")] public float SideAngle { get; private set; } = 15f;
		[field: SerializeField, Min(0.1f), Tooltip("벽 앞으로 당길 때 남길 최소 깊이 (m). 시작할 때 이만큼도 없으면 이 샷을 안 씀")] public float MinimumDistance { get; private set; } = 1.2f;
		[field: SerializeField, Min(0.01f), Tooltip("벽 검사 구체 반지름 (m)")] public float WallProbeRadius { get; private set; } = 0.2f;
		[field: SerializeField, Min(0f), Tooltip("벽과 카메라 사이 여유 (m)")] public float WallPadding { get; private set; } = 0.05f;
		[field: SerializeField, FormerlySerializedAs("<PlayerHideDistance>k__BackingField"), Min(0f), Tooltip("듣는 사람이 카메라에서 이 거리 (m) 안에 들면 숨김. 얼굴 앞을 막지 않게")] public float ListenerHideDistance { get; private set; } = 2f;
	}
}
