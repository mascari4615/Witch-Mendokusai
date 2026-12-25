using UnityEngine;

namespace WitchMendokusai
{
	// 바닥 투영 상자의 높이 수치. Resources 의 GroundProjectionSettings 하나. 식은 GroundProjectionHeight
	[CreateAssetMenu(fileName = nameof(GroundProjectionSettings), menuName = "WM/Variable/" + nameof(GroundProjectionSettings))]
	public class GroundProjectionSettings : ScriptableObject
	{
		[field: SerializeField, Range(0f, 80f), Tooltip("걸을 수 있는 가장 가파른 경사 (도)")] public float MaxSlopeDegrees { get; private set; } = 40f;
		[field: SerializeField, Min(1f), Tooltip("상자 반 높이의 바깥 1/3 은 옅어지는 구간. 그 안쪽에 들게 키우는 배")] public float FadeMargin { get; private set; } = 1.5f;
		[field: SerializeField, Min(0f), Tooltip("아주 작은 표시도 울퉁불퉁한 바닥과 턱을 덮는 기본 높이 (m)")] public float BaseHeight { get; private set; } = 1f;
		[field: SerializeField, Min(0f), Tooltip("다른 층에 묻지 않게 막는 상한 (m)")] public float MaxHeight { get; private set; } = 24f;

		private static GroundProjectionSettings loaded;

		public static GroundProjectionSettings Load()
		{
			if (loaded == null)
				loaded = Resources.Load<GroundProjectionSettings>(nameof(GroundProjectionSettings));
			if (loaded == null)
				throw new System.InvalidOperationException($"Resources/{nameof(GroundProjectionSettings)} 없음");
			return loaded;
		}
	}
}
