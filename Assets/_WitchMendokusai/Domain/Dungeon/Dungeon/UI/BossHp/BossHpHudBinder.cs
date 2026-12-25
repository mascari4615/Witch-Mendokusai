using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 살아 있는 보스를 찾아 위 가운데 체력 막대 (BossHpEntry) 에 값을 옮김. 던전 HUD (UIDungeonRuntime) 가 소유
	// 여럿이면 너비를 나눠 나란히. 막대가 아래로 늘지 않아 다른 HUD 자리를 침범하지 않음
	public class BossHpHudBinder
	{
		public const string USS_ROOT = "wm-boss-hp";
		// 둘 이상. 전체를 넓히고 글자를 조금 줄임
		public const string USS_SHARED = USS_ROOT + "--shared";
		public const int MAX_SHOWN = 3;

		private readonly VisualElement hud = new() { name = "BossHpHud", pickingMode = PickingMode.Ignore };
		private readonly Dictionary<MonsterObject, BossHpEntry> entries = new();
		private readonly List<MonsterObject> gone = new();
		private bool needsScan;

		public VisualElement Hud => hud;

		public BossHpHudBinder() => hud.AddToClassList(USS_ROOT);

		public void Attach()
		{
			if (hud.parent != null)
				return;
			UIRoot.Instance.HudLayer.Add(hud);
			EventBusBridge.Subscribe<BossSpawnedEvent>(OnBossSpawned);
			EventBusBridge.Subscribe<BossPhaseChangedEvent>(OnBossPhaseChanged);
			needsScan = true;
		}

		public void Detach()
		{
			if (hud.parent == null)
				return;
			EventBusBridge.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
			EventBusBridge.Unsubscribe<BossPhaseChangedEvent>(OnBossPhaseChanged);
			hud.RemoveFromHierarchy();
			hud.Clear();
			entries.Clear();
		}

		public void SetVisible(bool isVisible) => hud.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

		public void Refresh()
		{
			if (hud.parent == null)
				return;
			foreach (KeyValuePair<MonsterObject, BossHpEntry> pair in entries)
			{
				if (IsLivingBoss(pair.Key))
					pair.Value.SetRatio(HealthRatioOf(pair.Key));
				else
					gone.Add(pair.Key);
			}
			foreach (MonsterObject boss in gone)
			{
				entries[boss].Leave();
				entries.Remove(boss);
				// 자리가 없어 못 보이던 보스
				needsScan = true;
			}
			gone.Clear();
			if (needsScan)
				Scan();
		}

		// 몬스터 전체를 훑으므로 보스가 나오거나 사라진 때만
		private void Scan()
		{
			needsScan = false;
			foreach (GameObject monster in ObjectBufferManager.GetObjects(ObjectType.Monster))
			{
				if (entries.Count >= MAX_SHOWN)
					break;
				if (monster == null || monster.TryGetComponent(out MonsterObject boss) == false || entries.ContainsKey(boss) || IsLivingBoss(boss) == false)
					continue;
				BossHpEntry entry = new(boss.UnitData.DisplayName, PhaseCountOf(boss.UnitData));
				entry.SetRatio(HealthRatioOf(boss));
				entries.Add(boss, entry);
				hud.Add(entry);
			}
			hud.EnableInClassList(USS_SHARED, entries.Count > 1);
		}

		private static bool IsLivingBoss(MonsterObject monster)
			=> monster != null && monster.gameObject.activeInHierarchy && monster.UnitData.Type == MonsterType.Boss && monster.UnitStat[UnitStatType.HP_CUR] > 0;

		private static int PhaseCountOf(Monster boss) => boss.Attack is PhaseMonsterAttack attack ? attack.Phases.Count : 1;

		private static float HealthRatioOf(MonsterObject monster)
			=> Mathf.Clamp01((float)monster.UnitStat[UnitStatType.HP_CUR] / Mathf.Max(1, monster.UnitStat[UnitStatType.HP_MAX]));

		private void OnBossSpawned(BossSpawnedEvent evt) => needsScan = true;

		private void OnBossPhaseChanged(BossPhaseChangedEvent evt)
		{
			List<BossHpEntry> sameKind = new();
			foreach (KeyValuePair<MonsterObject, BossHpEntry> pair in entries)
			{
				if (pair.Key.UnitData == evt.Monster)
					sameKind.Add(pair.Value);
			}
			BossHpEntry changed = FindPhaseOwner(sameKind, evt.PhaseNumber);
			changed?.SetPhase(evt.PhaseNumber);
		}

		/// <summary>사건에는 보스 종류만 실려 옴. 같은 종류가 여럿이면 아직 그 단계가 아닌 것 중 체력이 가장 적은 쪽</summary>
		public static BossHpEntry FindPhaseOwner(IReadOnlyList<BossHpEntry> sameKind, int phase)
		{
			BossHpEntry owner = null;
			foreach (BossHpEntry entry in sameKind)
			{
				if (entry.Phase >= phase)
					continue;
				if (owner == null || entry.Ratio < owner.Ratio)
					owner = entry;
			}
			return owner;
		}
	}
}
