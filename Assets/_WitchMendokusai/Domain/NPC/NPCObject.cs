using VContainer;

namespace WitchMendokusai
{
	public class NPCObject : UnitObject, IInteractable
	{
		public NPC Data => UnitData as NPC;

		private UIManager uiManager;

		[Inject]
		public void Construct(UIManager uiManager, TimeManager timeManager, UnitStatCalculator unitStatCalculator,
			ObjectPoolManager objectPoolManager, PlayerProvider playerProvider)
		{
			this.uiManager = uiManager;
			SetBaseDeps(timeManager, unitStatCalculator, objectPoolManager, playerProvider);
		}

		private bool isBaseStarted;

		protected override void Start()
		{
			// 개발 빌드 전용 NPC (개발 상점 등) 는 개발 기능이 꺼져 있으면 숨김. 설정에서 켜고 끄면 바로 보이거나 숨음
			DevContent.Changed += SyncDevVisibility;
			if (IsHiddenByDevFeature)
			{
				gameObject.SetActive(false);
				return;
			}
			StartBase();
		}

		private bool IsHiddenByDevFeature => Data != null && Data.DevBuildOnly && DevContent.IsEnabled(DevFeature.DevStages) == false;

		// 숨겨서 못 한 시작을 처음 보이는 때 한 번만 함
		private void StartBase()
		{
			if (isBaseStarted)
				return;
			isBaseStarted = true;
			base.Start();
			if (string.IsNullOrEmpty(Data.AvatarModelId) == false)
				gameObject.AddComponent<NPCModel3D>().Mount(this, playerProvider);
		}

		private void SyncDevVisibility()
		{
			bool shouldHide = IsHiddenByDevFeature;
			if (shouldHide == (gameObject.activeSelf == false))
				return;
			gameObject.SetActive(shouldHide == false);
			if (shouldHide == false)
				StartBase();
		}

		protected override void OnDestroy()
		{
			DevContent.Changed -= SyncDevVisibility;
			base.OnDestroy();
		}

		public void OnInteract()
		{
			uiManager.NPC.SetPanel(NPCPanelType.NPC, this);
		}
	}
}
