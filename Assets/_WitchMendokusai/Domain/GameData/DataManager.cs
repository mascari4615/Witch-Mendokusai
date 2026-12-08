using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using VContainer;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	[DefaultExecutionOrder(-100)]
	public class DataManager : MonoBehaviour
	{
		public static DataManager Instance { get; private set; }

		public static bool TryGetExistingInstance(out DataManager mgr)
		{
			mgr = Instance;
			return mgr != null;
		}

		// γ P3-K — VContainer 관리로 이관. Construct 에서 주입 (TASK-WM-078, 2026-05-13).
		public SaveManager SaveManager { get; private set; }
		public WorkManager WorkManager { get; private set; }
		public QuestManager QuestManager { get; private set; }
		public GameStat GameStat { get; private set; } = new();
		public DungeonStat DungeonStat { get; private set; } = new();
		public readonly Dictionary<string, (Recipe recipe, int itemID)> CraftDic = new();

		public bool IsDataLoaded => SaveManager.IsDataLoaded;
		public SaveLoadOutcome LastLoadOutcome => SaveManager.LastLoadOutcome;

		public int CurDollID { get; set; }
		public int DummyDollCount { get; set; }
		public Dictionary<int, bool> IsRecipeUnlocked { get; set; } = new();
		/// <summary>레시피가 열린 아이템인가. 전에는 ItemData (SO) 가 DataManager.Instance 를 찾아 답하던 것</summary>
		public bool IsItemUnlocked(int itemId) => IsRecipeUnlocked.TryGetValue(itemId, out bool unlocked) && unlocked;
		// 마도 온실(TASK-WM-167) — 「봐줘야 진짜」 영구 표본 채집 기록(plantDataId → 채집됨). SaveManager 가
		// hasSpecimen ↔ 이 dict 직렬화(IsRecipeUnlocked 와 동형). 도감(PlantDiscoveryCategory)이 read.
		public Dictionary<int, bool> SpecimenCollected { get; set; } = new();
		// 갈래 저장 조각 (2026-09-06). 갈래 이름은 WM.App 의 FeatureManifest 만 앎 (Domain 은 FeatureRegistry). 개척 기록과 유물은 TowerDefenseSaveSlice
		private readonly List<IFeatureSaveSlice> featureSaves = FeatureRegistry.CreateSaveSlices();
		public IReadOnlyList<IFeatureSaveSlice> FeatureSaves => featureSaves;

		/// <summary>갈래가 자기 조각을 찾는 자리. 없으면 던짐. 목록에 안 실은 갈래는 저장도 안 되므로 조용히 넘기면 안 됨</summary>
		public T FeatureSave<T>() where T : class, IFeatureSaveSlice
		{
			foreach (IFeatureSaveSlice slice in featureSaves)
			{
				if (slice is T found)
				{
					return found;
				}
			}
			throw new InvalidOperationException($"{typeof(T).Name} 저장 조각이 없다. FeatureManifest 의 갈래가 CreateSaveSlice 로 내놓아야 함");
		}

		public string localDisplayName = "";

		private TimeManager timeManager;
		private DataLoader dataLoader;

		[Inject]
		public void Construct(TimeManager timeManager, DataLoader dataLoader, SaveManager saveManager, WorkManager workManager, QuestManager questManager, IEffectRunner effectRunner)
		{
			this.timeManager = timeManager;
			this.dataLoader = dataLoader;
			SaveManager = saveManager;
			WorkManager = workManager;
			QuestManager = questManager;
			// TASK-WM-107 Slice 2C-3/3-2 + TASK-WM-120 γ — 소유자 push (↔QuestManager·
			// ↔IEffectRunner·↔SaveManager 순환 회피, [Inject] pull X / static back-ref X).
			// IEffectRunner 주입은 3-1 후 EffectRunner↛DataManager 라 비순환 (EffectRunner→{SOMgr,Player,Pool}만).
			// SaveManager 는 WM-078 γ P3-K 의 lazy `DataManager.Instance` 를 본 push 로 대체 (WM-120).
			questManager.BindDataManager(this);
			effectRunner.BindDataManager(this);
			saveManager.BindDataManager(this);
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
		}

		private void OnDestroy()
		{
			if (WorkManager != null)
				timeManager?.RemoveCallback(WorkManager.TickEachWorks);
			if (Instance == this)
				Instance = null;
		}

		public IEnumerator Init()
		{
			Debug.Log($"{nameof(DataManager)} {nameof(Init)}");

			timeManager.RegisterCallback(WorkManager.TickEachWorks);

			yield return StartCoroutine(dataLoader.LoadData());

			ForEach<ItemData>(itemData =>
			{
				if (itemData.Recipes == null)
					return;

				foreach (Recipe recipe in itemData.Recipes)
					CraftDic[RecipeUtil.RecipeToString(recipe)] = (recipe, itemData.ID);
			});

			SaveManager.LoadLocalData();
		}

		private void OnApplicationQuit() => SaveManager.SaveData();

		public RunLoadout RunLoadout => runLoadout ??= new RunLoadout(this);
		private RunLoadout runLoadout;

		public List<EquipmentData> GetEquipmentData(int dollID)
		{
			Doll doll = GetDoll(dollID);
			List<EquipmentData> equipmentData = new()
			{
				doll.SignatureEquipment
			};

			foreach (Item item in doll.Equipment)
			{
				EquipmentData equipment = item?.Data as EquipmentData;
				equipmentData.Add(equipmentData.Contains(equipment) ? null : equipment);
			}

			return equipmentData;
		}

		public void SetCurDoll(int dollID)
		{
			CurDollID = dollID;
			SaveManager.SaveData();
		}

		/// <summary>세이브 초기화 (설정창). 로비에서만</summary>
		public void CreateNewGameData() => SaveManager.ResetToNewGame();
	}
}
