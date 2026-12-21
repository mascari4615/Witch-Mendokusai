using UnityEngine;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WitchMendokusai
{
	// 강화 카드 3D 기울기의 수치. 기울기 각도는 CardTooltip.uss 의 --wm-cardtip-tilt
	[CreateAssetMenu(fileName = "CardTiltSettings", menuName = "WM/UI/" + nameof(CardTiltSettings))]
	public sealed class CardTiltSettings : ScriptableObject
	{
		[field: SerializeField, Tooltip("World Space 렌더 모드의 PanelSettings")] public PanelSettings PanelSettings { get; private set; }
		// PanelSettings 가 값을 공개하지 않아 자산에서 읽어 둠
		[field: SerializeField, HideInInspector] public float PixelsPerUnit { get; private set; } = 100f;
		[field: SerializeField, Tooltip("좁을수록 원근이 약함")] public float FieldOfView { get; private set; } = 30f;
		[field: SerializeField, Tooltip("목표 기울기를 따라가는 시간 (초)")] public float SmoothSeconds { get; private set; } = 0.08f;
		[field: SerializeField, Tooltip("카드 가장자리 계단 줄이기 (1, 2, 4, 8)")] public int AntiAliasing { get; private set; } = 4;
		[field: SerializeField, Tooltip("게임 카메라에 안 보이게 멀리 둔 무대 자리")] public Vector3 StagePosition { get; private set; } = new(-10000f, -10000f, 0f);

#if UNITY_EDITOR
		private void OnValidate()
		{
			if (PanelSettings != null)
				PixelsPerUnit = new SerializedObject(PanelSettings).FindProperty("m_PixelsPerUnit").floatValue;
		}
#endif
	}
}
