using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 3D 아바타의 볼에 흐르는 눈물을 켜고 움직임. 얼굴 표정 (AvatarFace.Current) 이 우는 표정이면 켜고, 운 지 몇 초인지로 시간 흐름 (TearTimeline) 을 읽어 셰이더에 씀
	/// - 표정을 정하지 않고 읽기만 함. AvatarFace, AvatarReactionDriver 는 이 구동자를 모름
	/// - 우는 표정이 시작된 순간이 0 초. 그래서 늘 고임이 차오르는 것부터 보임
	/// - 눈 위의 물은 눈꺼풀에 가려지므로 얼굴의 깜빡임 세기 (AvatarFace.Blink) 도 읽음. 얼굴이 그 프레임 값을 정한 뒤에 돌도록 실행 순서를 뒤로
	/// - 몸 렌더러가 꺼지면 (1인칭 숨김) 같이 끔. 눈물 렌더러는 이 구동자가 켜고 끄므로 프리팹에서 꺼 둠 (PlayerAvatar.Renderers 에 안 들어가게)
	/// - 그리기 값은 TearPropertyWriter 가 MaterialPropertyBlock 으로 씀 (재질 복제 없음)
	/// </summary>
	[DefaultExecutionOrder(1)]
	public sealed class AvatarTearDriver : MonoBehaviour
	{
		[SerializeField, Tooltip("표정을 읽을 얼굴")] private AvatarFace face;
		[SerializeField, Tooltip("눈물 패치 (Head 뼈 자식, 셰이더 WM/Avatar Tear)")] private Renderer tearRenderer;
		[SerializeField, Tooltip("몸 렌더러. 꺼져 있으면 눈물도 끔 (1인칭 숨김)")] private Renderer bodyRenderer;
		[SerializeField, Tooltip("이 캐릭터의 눈물 굽기 값")] private AvatarTearData data;
		[SerializeField, Tooltip("이 표정일 때 눈물을 흘림")] private AvatarExpression cryingExpression = AvatarExpression.Sad;
		[SerializeField] private TearTimelineSettings timeline = new();

		private TearTimeline tearTimeline;
		private TearPropertyWriter writer;
		private MaterialPropertyBlock bodyBlock;
		private readonly TearFrame frame = new();
		private bool isCrying;
		private float cryingSince;
		private bool isInitialized;

		/// <summary> 지금 눈물이 보이는지 (우는 표정이고 몸이 보임) </summary>
		public bool IsShowing => tearRenderer != null && tearRenderer.enabled;

		private void Awake()
		{
			if (face == null || tearRenderer == null || bodyRenderer == null || data == null)
				throw new InvalidOperationException($"{name}: 얼굴, 눈물 렌더러, 몸 렌더러, 눈물 굽기 값 중 비어 있는 것이 있음");
			data.Validate();
			tearTimeline = new TearTimeline(data.PathLength, data.Gravity, timeline);
			writer = new TearPropertyWriter(data, timeline.Amount, tearTimeline.BaseRadius);
			bodyBlock = new MaterialPropertyBlock();
			tearRenderer.enabled = false;
			isInitialized = true;
		}

		private void LateUpdate()
		{
			if (isInitialized == false)
				return;
			Tick(Time.time);
		}

		/// <summary> 시각 now 기준으로 켜고 끄고 값을 씀. LateUpdate 가 부르고, 시험과 화면 확인은 시각을 정해 직접 부름 </summary>
		public void Tick(float now)
		{
			bool crying = face.Current == cryingExpression;
			if (crying && isCrying == false)
				cryingSince = now;
			isCrying = crying;
			bool show = crying && bodyRenderer.enabled;
			if (tearRenderer.enabled != show)
				tearRenderer.enabled = show;
			if (show)
				Show(now - cryingSince);
		}

		/// <summary> 운 지 tearSeconds 초 된 눈물을 씀 (켜고 끄지는 않음) </summary>
		public void Show(float tearSeconds)
		{
			tearTimeline.Evaluate(tearSeconds, frame);
			writer.Write(tearRenderer, frame, tearSeconds, face.Blink, AvatarCameraFade.Read(bodyRenderer, bodyBlock));
		}

		/// <summary> 한 바퀴 길이 (초). 화면 확인이 고를 시각의 기준 </summary>
		public float Period => tearTimeline.Period;
	}
}
