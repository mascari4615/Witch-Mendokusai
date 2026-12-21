using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 생활 규칙 (HomesteadSim) 과 게임을 잇는 자리
	// - 벽시계가 흐른 만큼 규칙의 시간을 밂. 던전에 있는 동안에도 흐름
	// - 던전 귀환, 보스 처치, 구출을 규칙에 알림. 기다리는 구출 열쇠를 던전에 적어 둠
	// - 화면 묶음 (UIHomestead) 과 알림 (HomesteadHud) 을 처음 쓸 때 만듦
	public sealed class HomesteadManager : MonoBehaviour
	{
		[Tooltip("한 번에 흐른 것으로 볼 최대 분. 넘으면 시각을 새로 맞춘 것")]
		[SerializeField] private int maxStepMinutes = 240;
		private const string RESOURCE_FOLDER = "Homestead";
		private const int MINUTES_PER_HOUR = 60;

		public static HomesteadManager Instance { get; private set; }

		public static bool TryGetExistingInstance(out HomesteadManager mgr)
		{
			mgr = Instance;
			return mgr != null;
		}

		private DataManager dataManager;
		private SOManager soManager;
		private GameEventManager gameEventManager;
		private IObjectResolver container;
		private IEffectRunner effectRunner;
		private PlayerProvider playerProvider;

		public HomesteadSim Sim { get; private set; }
		public UIHomestead Panels { get; private set; }
		public HomesteadHud Hud { get; private set; }
		public HomesteadCostumeDresser Dresser { get; private set; }
		private UIManager uiManager;
		private const int DUNGEON_KEEPER_NPC_ID = 1;

		private long lastClockMinutes = -1;
		// 다음 판에 둘 갇힌 사람. 주민이 오면 다시 셈
		private string rescueWanted = string.Empty;

		[Inject]
		public void Construct(DataManager dataManager, SOManager soManager, GameEventManager gameEventManager, IObjectResolver container, IEffectRunner effectRunner, PlayerProvider playerProvider)
		{
			this.playerProvider = playerProvider;
			this.dataManager = dataManager;
			this.soManager = soManager;
			this.gameEventManager = gameEventManager;
			this.container = container;
			this.effectRunner = effectRunner;
		}

		// 집 부엌에서 굽기를 부탁함. 욘의 집 방 (HomeRoom) 이 붙어 있는 동안 받아 바늘을 띄움
		public event Action<string> CookRequested = delegate { };

		public void RequestCook(string cookId) => CookRequested(cookId);

		// 집 솥에서 지도를 부탁함. 욘의 집 방이 받아 솥 지도를 빌림. 결과 한 줄은 솥 화면이 보임
		public event Action<string> BrewRequested = delegate { };

		public void RequestBrew(string brewId) => BrewRequested(brewId);

		public string BrewNews { get; set; } = string.Empty;

		// 세이브가 통째로 바뀌어 (처음부터 다시) 규칙을 새로 세움. 마을이 떠 있으면 몸을 다시 지음
		public event Action Rebuilt = delegate { };

		private HomesteadState SavedState => dataManager.FeatureSave<HomesteadSaveSlice>().State;

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
		}

		private void Start()
		{
			BuildSim();
			gameEventManager.RegisterCallback(GameEventType.OnDungeonReturn, OnDungeonReturn);
			gameEventManager.RegisterCallback(GameEventType.OnDungeonStart, OnDungeonStart);
			EventBusBridge.Subscribe<BossKilledEvent>(OnBossKilled);
			EventBusBridge.Subscribe<CaptiveRescuedEvent>(OnCaptiveRescued);
			StageManager.OnStageChanged += OnStageChanged;
		}

		private void BuildSim()
		{
			HomesteadCatalog catalog = TakeCatalog();
			HomesteadState state = SavedState;
			List<string> dropped = HomesteadRepair.DropUnknown(state, catalog);
			if (dropped.Count > 0)
				Debug.LogWarning($"[{nameof(HomesteadManager)}] 자료에 없는 이름을 세이브에서 뺌: {string.Join(", ", dropped)}");
			List<string> granted = HomesteadRepair.CatchUp(state, catalog);
			if (granted.Count > 0)
				Debug.Log($"[{nameof(HomesteadManager)}] 이미 받은 이정표의 옷을 세이브에 더함: {string.Join(", ", granted)}");
			Sim = new HomesteadSim(catalog, state, new HomesteadPurse(soManager.ItemInventory, dataManager.GameStat), new System.Random());
			Sim.RefreshRequests();
			Dresser = new HomesteadCostumeDresser(Sim);
			Sim.Arrived += _ => RecountRescue();
			RecountRescue();
			lastClockMinutes = -1;
		}

		private void OnDestroy()
		{
			if (gameEventManager != null)
			{
				gameEventManager.UnregisterCallback(GameEventType.OnDungeonReturn, OnDungeonReturn);
				gameEventManager.UnregisterCallback(GameEventType.OnDungeonStart, OnDungeonStart);
			}
			EventBusBridge.Unsubscribe<BossKilledEvent>(OnBossKilled);
			EventBusBridge.Unsubscribe<CaptiveRescuedEvent>(OnCaptiveRescued);
			StageManager.OnStageChanged -= OnStageChanged;
			Dresser?.Dispose();
			DisposeScreens();
			if (Instance == this)
				Instance = null;
		}

		private void DisposeScreens()
		{
			if (Panels != null)
			{
				Panels.Dispose();
				Destroy(Panels.gameObject);
			}
			if (Hud != null)
				Destroy(Hud);
			Panels = null;
			Hud = null;
		}

		// 풀에 남은 스테이지는 옛 월드의 것을 쥐고 있음. 지금 월드 것으로 다시
		public void InjectInto(GameObject target) => container.InjectGameObject(target);

		// 로딩 화면이 미리 읽어 둔 자료. 한 번 꺼내 쓰면 비움
		private static Task<HomesteadCatalog> preloadedCatalog;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() => preloadedCatalog = null;

		/// <summary>자료 글을 읽어 작업 스레드에서 풀기 시작. 월드가 열릴 때 기다리지 않게 로딩 화면이 부름</summary>
		public static void PreloadCatalog()
		{
			List<string> texts = LoadCatalogTexts();
			preloadedCatalog = Task.Run(() => HomesteadCatalogJson.Load(texts));
		}

		private static HomesteadCatalog TakeCatalog()
		{
			Task<HomesteadCatalog> preloaded = preloadedCatalog;
			preloadedCatalog = null;
			return preloaded != null ? preloaded.GetAwaiter().GetResult() : LoadCatalog();
		}

		public static HomesteadCatalog LoadCatalog() => HomesteadCatalogJson.Load(LoadCatalogTexts());

		private static List<string> LoadCatalogTexts()
		{
			TextAsset[] files = Resources.LoadAll<TextAsset>(RESOURCE_FOLDER);
			Array.Sort(files, (first, second) => string.CompareOrdinal(first.name, second.name));
			List<string> texts = new();
			foreach (TextAsset file in files)
				texts.Add(file.text);
			return texts;
		}

		private void Update()
		{
			if (SavedState != Sim.State)
			{
				Dresser.Dispose();
				DisposeScreens();
				BuildSim();
				Rebuilt();
			}
			// 던전 관리자는 던전 씬에만 있어 있을 때마다 적음. 판 시작의 배치가 읽음
			if (DungeonManager.TryGetExistingInstance(out DungeonManager dungeonManager))
				dungeonManager.RescueWanted = rescueWanted;
			if (WorldClock.TryGetExistingInstance(out WorldClock clock) == false)
				return;
			long now = ClockMinutes(clock);
			// 세계 시각이 늦게 붙어 크게 건너뛴 것은 흐른 시간이 아님
			if (lastClockMinutes >= 0 && now - lastClockMinutes <= maxStepMinutes)
				Sim.AdvanceMinutes(now - lastClockMinutes);
			lastClockMinutes = now;
		}

		private static long ClockMinutes(WorldClock clock)
		{
			long days = ((long)(clock.Year - 1) * clock.Config.SeasonsPerYear + clock.Season) * clock.Config.DaysPerSeason + (clock.Day - 1);
			return (days * clock.Config.HoursPerDay + clock.Hour) * MINUTES_PER_HOUR + clock.Minute;
		}

		public int Season => WorldClock.TryGetExistingInstance(out WorldClock clock) ? clock.Season : 0;
		public int Hour => WorldClock.TryGetExistingInstance(out WorldClock clock) ? clock.Hour : 0;
		public int Minute => WorldClock.TryGetExistingInstance(out WorldClock clock) ? clock.Minute : 0;

		public long CalendarDay => WorldClock.TryGetExistingInstance(out WorldClock clock) ? ClockMinutes(clock) / Sim.Catalog.Tuning.MinutesPerDay : Sim.Day;

		public bool CanRest => Sim.CanRest(CalendarDay);

		// 생활 시간을 아침까지 밂. 하늘의 시각은 세계가 주므로 그대로
		public HomesteadResult RestUntilMorning()
		{
			HomesteadResult result = Sim.Rest(CalendarDay, Sim.MinutesUntilMorning(Hour, Minute));
			if (result.Ok)
				Save();
			return result;
		}

		public void Save() => dataManager.SaveManager.SaveData();

		// 욘의 집 안과 박물관 안에 들어서면 방을 붙임
		private void OnStageChanged(Stage stage, StageObject stageObject)
		{
			if (stage is WorldStage == false)
				return;
			if (stage.ID == HomeRoom.STAGE_ID)
				HomeRoom.Attach(this, stageObject);
			else if (stage.ID == MuseumRoom.STAGE_ID)
				MuseumRoom.Attach(this, stageObject);
		}

		private void OnDungeonReturn()
		{
			Sim.NotifyExpedition();
			Sim.RefreshRequests();
			Save();
		}

		// 먹은 음식들의 버프를 검. 판 시작의 Init 과 강화 뒤라 이 판에만 걸리고, 다음 판의 Init 이 걷음
		// 결과창에서 바로 다시 하는 판도 이 신호가 오지만 먹은 것이 이미 비어 아무것도 안 함
		private void OnDungeonStart()
		{
			ApplyFamiliar();
			ApplyOmen();
			DrinkPotion();
			List<CookDef> meals = Sim.EatMeals();
			if (meals.Count == 0)
				return;
			foreach (CookDef meal in meals)
			{
				effectRunner.ApplyEffect(new EffectInfo
				{
					Type = EffectType.UnitStat,
					Data = SOHelper.GetUnitStatData(MealStat(meal.Buff)),
					ArithmeticOperator = ArithmeticOperator.Add,
					Value = meal.Value,
				});
			}
			// 줍는 거리는 능력치가 바뀌어도 알림이 없어 직접 다시 잼
			playerProvider.Current.UpdatePickupRange();
			Save();
			Debug.Log($"[{nameof(HomesteadManager)}] 먹은 음식 {meals.Count}개: {string.Join(", ", meals.ConvertAll(meal => $"{meal.Output} {meal.Buff} +{meal.Value}"))}");
		}

		// 선반 물약도 식탁과 같은 때 같은 길로. 둘 다 걸림
		private void DrinkPotion()
		{
			BrewDef potion = Sim.DrinkPotion();
			if (potion == null)
				return;
			effectRunner.ApplyEffect(new EffectInfo
			{
				Type = EffectType.UnitStat,
				Data = SOHelper.GetUnitStatData(PotionStat(potion.Effect)),
				ArithmeticOperator = ArithmeticOperator.Add,
				Value = potion.Value,
			});
			Save();
			Debug.Log($"[{nameof(HomesteadManager)}] 선반 물약 {potion.Output}: {potion.Effect} +{potion.Value}");
		}

		// 데려간 사역마. 식탁처럼 판 시작 Init 뒤에 걸어 이 판에만, 비우지 않아 다음 판에도 다시 걸림
		private void ApplyFamiliar()
		{
			FamiliarDef familiar = Sim.FamiliarForRun();
			if (familiar == null)
				return;
			effectRunner.ApplyEffect(new EffectInfo
			{
				Type = EffectType.UnitStat,
				Data = SOHelper.GetUnitStatData(UnitStatType.PICKUP_RADIUS_BONUS),
				ArithmeticOperator = ArithmeticOperator.Add,
				Value = familiar.Pickup,
			});
			// 줍기 반경은 스탯이 바뀌어도 알림이 없어 직접 다시 잼 (강화 뒤 GameManager 와 같은 호출)
			container.Resolve<PlayerProvider>().Current.UpdatePickupRange();
			Debug.Log($"[{nameof(HomesteadManager)}] 사역마 {familiar.Id}: 줍기 반경 +{familiar.Pickup}%");
		}

		// 오늘의 점 (별 보는 언덕). 음식과 따로 한 판만
		private void ApplyOmen()
		{
			ConstellationDef omen = Sim.TakeOmen();
			if (omen == null)
				return;
			ApplyStat(OmenStat(omen.Omen), omen.Value);
			Save();
			Debug.Log($"[{nameof(HomesteadManager)}] 오늘의 점 {omen.Id}: {omen.Omen} +{omen.Value}");
		}

		private void ApplyStat(UnitStatType stat, int value) => effectRunner.ApplyEffect(new EffectInfo
		{
			Type = EffectType.UnitStat,
			Data = SOHelper.GetUnitStatData(stat),
			ArithmeticOperator = ArithmeticOperator.Add,
			Value = value,
		});

		public static UnitStatType OmenStat(OmenBuff buff)
		{
			switch (buff)
			{
				case OmenBuff.Pickup:
					return UnitStatType.PICKUP_RADIUS_BONUS;
				case OmenBuff.Gold:
					return UnitStatType.GOLD_BONUS;
				case OmenBuff.Crit:
					return UnitStatType.CRITICAL_CHANCE;
				default:
					throw new ArgumentOutOfRangeException(nameof(buff), buff, null);
			}
		}

		public static UnitStatType MealStat(MealBuff buff)
		{
			switch (buff)
			{
				case MealBuff.Move:
					return UnitStatType.MOVEMENT_SPEED_BONUS;
				case MealBuff.Regen:
					return UnitStatType.HP_REGENERATION;
				case MealBuff.Exp:
					return UnitStatType.EXP_BONUS;
				case MealBuff.Revive:
					return UnitStatType.REVIVE_COUNT;
				case MealBuff.Pickup:
					return UnitStatType.PICKUP_RADIUS_BONUS;
				default:
					throw new ArgumentOutOfRangeException(nameof(buff), buff, null);
			}
		}

		// 퍼센트 능력치는 그대로 퍼센트 (줍기 범위, 쿨타임 감소, 피해, 회피, 냥), 되살림은 횟수
		public static UnitStatType PotionStat(PotionEffect effect)
		{
			switch (effect)
			{
				case PotionEffect.Pickup:
					return UnitStatType.PICKUP_RADIUS_BONUS;
				case PotionEffect.Cooldown:
					return UnitStatType.COOLTIME_BONUS;
				case PotionEffect.Damage:
					return UnitStatType.DAMAGE_BONUS;
				case PotionEffect.Dodge:
					return UnitStatType.DODGE;
				case PotionEffect.Gold:
					return UnitStatType.GOLD_BONUS;
				case PotionEffect.Revive:
					return UnitStatType.REVIVE_COUNT;
				default:
					throw new ArgumentOutOfRangeException(nameof(effect), effect, null);
			}
		}

		private void OnBossKilled(BossKilledEvent killed) => Sim.NotifyEvent(HomesteadSim.BOSS_EVENT);

		// 쓰러져 돌아와도 구출은 그대로 (벌 없음). 새로 온 사람은 귀환 소식에 뜸
		private void OnCaptiveRescued(CaptiveRescuedEvent rescued)
		{
			HomesteadResult result = Sim.NotifyRescue(rescued.Key);
			if (result.Ok == false)
				Debug.LogWarning($"[{nameof(HomesteadManager)}] 기다리지 않는 구출 {rescued.Key}: {result.Failure}");
		}

		// 기다리는 구출 중 첫째 하나만. 한 판에 갇힌 사람은 하나
		private void RecountRescue()
		{
			List<string> wanted = Sim.WantedRescues();
			rescueWanted = wanted.Count > 0 ? wanted[0] : string.Empty;
		}

		// 화면은 마을에 처음 들어설 때. 로비와 던전만 오가는 판에는 만들지 않음
		public void EnsureScreens(UIManager uiManager, UIRoot uiRoot)
		{
			this.uiManager = uiManager;
			if (Hud != null)
				return;
			Hud = uiRoot.gameObject.AddComponent<HomesteadHud>();
			Hud.Build(uiRoot, this);
			GameObject panelObject = new(nameof(UIHomestead));
			panelObject.transform.SetParent(transform, false);
			Panels = panelObject.AddComponent<UIHomestead>();
			container.InjectGameObject(panelObject);
			Panels.Open(this);
		}

		// 생활 UI 에서 재료가 부족할 때 바로 던전 입장 창을 염
		public void OpenDungeonEntrance()
		{
			if (uiManager == null || uiManager.NPC == null)
				return;
			NPC keeper = SOHelper.Get<NPC>(DUNGEON_KEEPER_NPC_ID);
			if (keeper == null)
				return;
			if (Panels != null)
				Panels.Show(HomesteadPanelType.None);
			uiManager.NPC.OpenDungeonEntrance(keeper);
		}
	}
}
