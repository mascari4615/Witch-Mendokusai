using System;
using System.Collections;
using UnityEngine;
using VContainer;
using Random = UnityEngine.Random;

namespace WitchMendokusai
{
	/// <summary>
	/// 기본 낚시 미니게임: 랜덤 대기 → 입질 신호(사운드 + 말풍선 "!") → 타이밍 입력 윈도우.
	/// IFishingMiniGame을 구현하므로 교체 시 이 컴포넌트만 바꾸면 된다.
	/// </summary>
	public class TimingFishingMiniGame : MonoBehaviour, IFishingMiniGame
	{
		[Header("_" + nameof(TimingFishingMiniGame))]
		[SerializeField] private Sprite biteSprite;
		[SerializeField] private CombatSfxEvent biteSfx = CombatSfxEvent.FishingBite;
		[SerializeField] private CombatSfxEvent missSfx = CombatSfxEvent.FishingMiss;
		[SerializeField] private string missMessage = "놓쳤다...";
		[SerializeField] private float missMessageDuration = 1.0f;

		private UIManager uiManager;
		private InputManager inputManager;

		[Inject]
		public void Construct(UIManager uiManager, InputManager inputManager)
		{
			this.uiManager = uiManager;
			this.inputManager = inputManager;
		}

		public IEnumerator Play(FishingContext context, Action<bool> onResult)
		{
			// 입질까지 랜덤 대기
			float biteDelay = Random.Range(context.Data.BiteDelayMin, context.Data.BiteDelayMax);
			yield return new WaitForSeconds(biteDelay);

			// 입질 신호
			CombatSfx.Play(biteSfx, context.Fisherman.position);

			uiManager.SpeechBubble.Show(context.Fisherman, biteSprite, context.Data.InputWindow);

			// 타이밍 입력 윈도우. 코루틴이 도중 중단돼도 입력 구독을 반드시 해제
			bool caught = false;
			Action onCatch = () => caught = true;
			inputManager.RegisterInputEvent(InputEventType.Submit, InputEventResponseType.Performed, onCatch);
			try
			{
				float elapsed = 0f;
				while (elapsed < context.Data.InputWindow && caught == false)
				{
					elapsed += Time.deltaTime;
					yield return null;
				}
			}
			finally
			{
				if (inputManager != null)
					inputManager.UnregisterInputEvent(InputEventType.Submit, InputEventResponseType.Performed, onCatch);
			}

			// 성공과 실패 피드백
			if (caught)
			{
				UiSfx.Play(UiSfxEvent.Confirm);
			}
			else
			{
				CombatSfx.Play(missSfx, context.Fisherman.position);

				if (string.IsNullOrEmpty(missMessage) == false)
					uiManager.SpeechBubble.Show(context.Fisherman, missMessage, missMessageDuration);
			}

			onResult(caught);
		}
	}
}
