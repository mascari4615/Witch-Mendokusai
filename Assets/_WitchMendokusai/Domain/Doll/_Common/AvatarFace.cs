using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 3D 아바타 얼굴의 표정 상태와 깜빡임 일정. 실제로 얼굴을 바꾸는 방법 (덮개 메시, 부품 그림 교체 등) 은 자식이 정함
	/// - 평소 표정 (SetBaseExpression) 과 정해진 시간만 덮는 표정 (Flash) 을 여기서 관리. AvatarReactionDriver 는 이 타입만 앎
	/// - 자식은 매 프레임 UpdateExpression 으로 지금 표정을, UpdateBlink 로 깜빡임 세기 (0 에서 1) 를 받아 얼굴에 씀
	/// </summary>
	public abstract class AvatarFace : MonoBehaviour
	{
		[SerializeField, Min(0.1f)] private float blinkIntervalMinSeconds = 2.5f;
		[SerializeField, Min(0.1f)] private float blinkIntervalMaxSeconds = 5f;
		[SerializeField, Min(0.02f)] private float blinkDurationSeconds = 0.14f;
		[SerializeField, Min(0f), Tooltip("평소 얼굴로 돌아온 뒤 화면의 얼굴이 따라오기까지 기다리는 시간. 자식이 키 값을 천천히 옮겨서, 바로 찍으면 이전 표정이 남음")] private float restSettleSeconds = 0.3f;

		private AvatarExpression baseExpression = AvatarExpression.Neutral;
		private AvatarExpression activeExpression = AvatarExpression.Neutral;
		private float flashUntil;
		private float nextBlinkTime;
		private float blinkStartTime;
		private bool isBlinking;
		// 평소 얼굴로 돌아온 (돌아올) 시각. 덮개 끝, 덮개 취소, 평소 표정 변경, 깜빡임 끝에서 갱신
		private float restSinceTime;

		public AvatarExpression Current => activeExpression;

		/// <summary> 지금 화면의 깜빡임 세기 (0 이면 눈 뜸, 1 이면 감김). 눈꺼풀에 붙는 것 (눈물) 이 읽음 </summary>
		public float Blink { get; protected set; }

		/// <summary> 덮어쓴 표정도 깜빡임도 없는 평소 얼굴인지. 초상처럼 한 장을 찍는 쪽이 이때를 기다림 </summary>
		/// 시간이 멈춘 동안은 덮개 시간도 화면의 얼굴도 멈춰 있어서, 시간이 다시 흐르고 얼굴이 따라온 뒤에야 참이 됨
		public bool IsAtRest => activeExpression == baseExpression && Blink <= 0f && Time.time >= restSinceTime + restSettleSeconds;

		/// <summary> 평소 표정. Flash 가 끝나면 이 표정으로 돌아옴 </summary>
		public void SetBaseExpression(AvatarExpression expression)
		{
			if (baseExpression != expression)
				restSinceTime = Mathf.Max(restSinceTime, Time.time);
			baseExpression = expression;
			if (Time.time >= flashUntil)
				activeExpression = expression;
		}

		/// <summary> 덮어쓰는 중인 표정을 바로 끊고 평소 표정으로. 죽음과 부활처럼 남은 덮개 시간을 기다리면 안 되는 때 </summary>
		public void CancelFlash()
		{
			flashUntil = 0f;
			activeExpression = baseExpression;
			restSinceTime = Time.time;
		}

		/// <summary> 정해진 시간만 표정을 덮어씀. 끝나면 평소 표정 </summary>
		public void Flash(AvatarExpression expression, float seconds)
		{
			activeExpression = expression;
			flashUntil = Time.time + seconds;
			restSinceTime = flashUntil;
		}

		/// <summary> 하던 깜빡임을 끊고 다음 시각을 새로 잡음. 자식이 준비를 마친 때와, 표정을 바꾸느라 눈을 감았다 뜰 때 부름 </summary>
		protected void ScheduleBlink()
		{
			isBlinking = false;
			nextBlinkTime = Time.time + Random.Range(blinkIntervalMinSeconds, blinkIntervalMaxSeconds);
		}

		/// <summary> 지금 표정. Flash 가 끝났으면 평소 표정으로 돌려놓고 돌려줌 </summary>
		protected AvatarExpression UpdateExpression(float now)
		{
			if (activeExpression != baseExpression && now >= flashUntil)
				activeExpression = baseExpression;
			return activeExpression;
		}

		/// <summary> 깜빡임 세기 (0 이면 눈 뜸, 1 이면 감김). blinkAllowed 가 false 면 새 깜빡임을 시작하지 않음 (이미 진행 중이면 끝까지) </summary>
		protected float UpdateBlink(float now, bool blinkAllowed) => Blink = AdvanceBlink(now, blinkAllowed);

		private float AdvanceBlink(float now, bool blinkAllowed)
		{
			if (isBlinking == false && blinkAllowed && now >= nextBlinkTime)
			{
				isBlinking = true;
				blinkStartTime = now;
			}
			if (isBlinking == false)
				return 0f;
			float progress = (now - blinkStartTime) / blinkDurationSeconds;
			if (progress >= 1f)
			{
				isBlinking = false;
				restSinceTime = Mathf.Max(restSinceTime, now);
				ScheduleBlink();
				return 0f;
			}
			return 1f - Mathf.Abs(progress * 2f - 1f);
		}
	}
}
