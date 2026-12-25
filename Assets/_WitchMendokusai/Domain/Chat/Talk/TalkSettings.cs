using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>NPC 대화 화면의 수치. 자리와 글자 크기, 색은 TalkMenu.uss</summary>
	[CreateAssetMenu(fileName = nameof(TalkSettings), menuName = "WM/UI/" + nameof(TalkSettings))]
	public class TalkSettings : ScriptableObject
	{
		[field: Header("대사")]
		[field: SerializeField, Min(0.001f), Tooltip("한 글자씩 찍히는 간격 (초)")] public float SecondsPerCharacter { get; private set; } = 0.05f;

		[field: SerializeField, Min(0.5f), Tooltip("줄 간격. 글자 크기의 배수. USS 에 줄 간격 속성이 없어 여기")] public float LineHeight { get; private set; } = 1.47f;

		[field: Header("선택지")]
		[field: SerializeField, Min(0f), Tooltip("선택지가 뜬 뒤 첫 줄을 고르기까지 (초). 대사를 넘긴 키가 바로 고르지 않게")] public float OptionFocusDelay { get; private set; } = 0.15f;

		[field: Header("아래 어둠")]
		[field: SerializeField] public Color FadeColor { get; private set; } = new(0.016f, 0.016f, 0.027f);
		[field: SerializeField, Tooltip("위 (0) 에서 아래 (1) 로 내려가며 어두워지는 정도")] public AnimationCurve FadeOpacity { get; private set; } = new(new Keyframe(0f, 0f, 1.727f, 1.727f), new Keyframe(0.44f, 0.76f, 1.727f, 1.154f), new Keyframe(0.57f, 0.91f, 1.154f, 0.116f), new Keyframe(1f, 0.96f, 0.116f, 0.116f));
		[field: SerializeField, Min(1f), Tooltip("어둠의 높이. 화면 아래에서 이름 위 끝까지의 배수. 대사가 길면 같이 높아짐")] public float FadeHeightRatio { get; private set; } = 1.8f;
		[field: SerializeField, Min(2)] public int FadeTextureHeight { get; private set; } = 128;

		[field: Header("카메라")]
		[field: SerializeField] public TalkCameraShot CameraShot { get; private set; } = new();
	}
}
