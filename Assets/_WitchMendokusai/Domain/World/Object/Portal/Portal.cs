using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	public class Portal : MonoBehaviour
	{
		[field: SerializeField] public Transform TpPos { get; private set; }
		[field: SerializeField] public Stage TargetStage { get; private set; }
		[field: SerializeField] private int targetPortalIndex = -1;
		[Tooltip("이 포털만의 화면 전환. 비우면 UIFxSettings.portalWipe")]
		[SerializeField] private UIWipe wipe;

		private UIManager uiManager;
		private StageManager stageManager;

		[Inject]
		public void Construct(UIManager uiManager, StageManager stageManager)
		{
			this.uiManager = uiManager;
			this.stageManager = stageManager;
		}

		// 개발 전용 스테이지로 가는 포털은 개발 기능이 꺼져 있으면 숨김. 숨은 포털도 설정이 바뀌면 다시 보이도록 Awake 에서 구독
		private bool IsHiddenByDevFeature => TargetStage != null && TargetStage.DevOnly && DevContent.IsEnabled(DevFeature.DevStages) == false;

		private void Awake() => DevContent.Changed += SyncDevVisibility;

		private void OnDestroy() => DevContent.Changed -= SyncDevVisibility;

		private void OnEnable()
		{
			if (IsHiddenByDevFeature)
				gameObject.SetActive(false);
		}

		private void SyncDevVisibility() => gameObject.SetActive(IsHiddenByDevFeature == false);

		public void OnTriggerEnter(Collider other)
		{
			if (other.CompareTag("Player"))
			{
				uiManager.Transition.Transition(
					aDuringTransition: () =>
					{
						stageManager.LoadStage(TargetStage, targetPortalIndex);
					},
					aWhenEnd: () =>
					{
						uiManager.StagePopup(TargetStage);
					},
					overrideWipe: wipe).Forget();
			}
		}

		public void Active()
		{
			gameObject.layer = 0;
		}
	}
}
