using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	// NPC Unit이 사용 중
	public enum NPCPanelType
	{
		None = -1,

		NPC = 0,
		Shop = 1,
		DungeonEntrance = 2,
		Pot = 3,
		Anvil = 4,
		Furnace = 5,
		CraftingTable = 6,
		Upgrade = 7,
		Lab = 8,
		CauldronMap = 9, // TASK-WM-174 5b-5 — 솥 속의 지도(공존, 기존 Pot 과 별개)
		Hub = 10,        // TASK-WM-195 — 티메토 「게임 속 게임」 진입 허브 (append-only, Count 앞)
		AspectPuzzle = 11, // 성질 놀이 (육각 종이, 번갈아). 임시 화면

		Count = 12,
	}

	public class UINPC : UIPanelGroup<NPCPanelType>
	{
		[SerializeField] private ShopUISettings shopSettings;
		[SerializeField] private AspectPuzzleSettings aspectPuzzleSettings;
		[SerializeField] private CraftSettings craftSettings;
		[SerializeField] private SurvivalUITheme upgradeTheme;

		[Inject]
		public void Construct(UIManager uiManager) => SetUIManager(uiManager);

		public override bool CanBeClosedByCancelInput => true;
		public override NPCPanelType DefaultPanel => NPCPanelType.None;

		// init-order-ok: NPC 메뉴와 연구 창은 씬과 프리팹에 미리 배치
		// 코드 생성 0건, 찾는 시점에 항상 존재 (전수 확인 2026-08-08, TASK-WM-212)
		// Init 호출은 모든 깨우기 뒤 (UIPanelGroup.Start)
		public override void Init()
		{
			Panels[NPCPanelType.NPC] = FindAnyObjectByType<UINPCMenu>(FindObjectsInactive.Include);

			ShopPanel shop = UIManager.CreateToolkitPanel<ShopPanel>();
			shop.SetSettings(shopSettings);
			Panels[NPCPanelType.Shop] = shop;
			Panels[NPCPanelType.DungeonEntrance] = UIManager.CreateToolkitPanel<DungeonEntrancePanel>();
			Panels[NPCPanelType.Pot] = UIManager.CreateToolkitPanel<UIPotToolkit>(); // WM-113 S2: 구 빈 uGUI UIPot 스텁 → Toolkit (잠복크래시 해소·substrate first-use)
			Panels[NPCPanelType.CauldronMap] = UIManager.CreateToolkitPanel<UICauldronMapPanel>(); // TASK-WM-174 5b-5: 솥 속의 지도(공존)
			foreach (CraftSettings.Station station in craftSettings.Stations)
			{
				CraftPanel craft = UIManager.CreateToolkitPanel<CraftPanel>();
				craft.SetStation(craftSettings, station);
				Panels[station.Panel] = craft;
			}
			UpgradePanel upgrade = UIManager.CreateToolkitPanel<UpgradePanel>();
			upgrade.SetTheme(upgradeTheme);
			Panels[NPCPanelType.Upgrade] = upgrade;
			Panels[NPCPanelType.Lab] = FindAnyObjectByType<UILab>(FindObjectsInactive.Include);
			Panels[NPCPanelType.Hub] = UIManager.CreateToolkitPanel<UIMinigameHubToolkit>(); // TASK-WM-195 — 미니게임 허브(DungeonEntrance 동형 코드-스폰)

			UIAspectPuzzlePanel aspectPuzzle = UIManager.CreateToolkitPanel<UIAspectPuzzlePanel>();
			aspectPuzzle.SetSettings(aspectPuzzleSettings);
			Panels[NPCPanelType.AspectPuzzle] = aspectPuzzle;
		}

		// NPC 몸 없이 그 NPC 의 던전 입장 창을 엶 (마을 시련소)
		public void OpenDungeonEntrance(NPC source)
		{
			((DungeonEntrancePanel)Panels[NPCPanelType.DungeonEntrance]).UseDungeonsOf(source);
			SetPanel(NPCPanelType.DungeonEntrance);
		}
	}
}