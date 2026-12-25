using UnityEngine;
using Vector2 = WitchMendokusai.Numerics.Vector2;
// ★ 좌표는 판정 쪽 (TASK-WM-214) — 엔진으로 나갈 땐 자동, 엔진에서 받을 땐 캐스트.
using Vector3 = WitchMendokusai.Numerics.Vector3;
using Vector2Int = WitchMendokusai.Numerics.Vector2Int;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// TowerDefenseHudView 의 Boon 부분. 같은 클래스의 partial 조각이다. 상태(필드)는 TowerDefenseHudView.cs 를 본다.
	public partial class TowerDefenseHudView
	{
		// 카드 한 장. 셋을 비교하므로 그림, 이름, 효과 한 줄만
		private VisualElement MakeBoonCard(TowerDefenseBoon boon, System.Action onChosen)
		{
			Button card = MakeActionButton(string.Empty, onChosen);
			card.AddToClassList("wm-td-boon");
			card.Add(TowerDefenseIcon.Make(BoonIcon(boon.Kind), BoonColor(boon.Kind), 26));
			MenuWindow.Text(card, "wm-td-boon__name").text = boon.DisplayName;
			MenuWindow.Text(card, "wm-td-boon__note").text = boon.Note;
			return card;
		}

		// 종류마다 색·아이콘이 갈려야 세 장이 한눈에 구분된다(글자를 읽어야 알면 그건 목록이지 카드가 아니다).
		private static Color BoonColor(TowerDefenseBoonKind kind)
		{
			return kind switch
			{
				TowerDefenseBoonKind.Firepower => new Color(1f, 0.55f, 0.45f, 1f),
				TowerDefenseBoonKind.Income => new Color(0.42f, 0.92f, 0.68f, 1f),
				TowerDefenseBoonKind.Bounty => new Color(1f, 0.86f, 0.35f, 1f),
				TowerDefenseBoonKind.Life => new Color(1f, 0.62f, 0.9f, 1f),
				TowerDefenseBoonKind.Essence => new Color(0.7f, 0.6f, 1f, 1f),
				_ => new Color(0.62f, 0.82f, 1f, 1f),
			};
		}

		private static TowerDefenseIcon.Kind BoonIcon(TowerDefenseBoonKind kind)
		{
			return kind switch
			{
				TowerDefenseBoonKind.Firepower => TowerDefenseIcon.Kind.Burst,
				TowerDefenseBoonKind.Income => TowerDefenseIcon.Kind.Ring,
				TowerDefenseBoonKind.Bounty => TowerDefenseIcon.Kind.Diamond,
				TowerDefenseBoonKind.Life => TowerDefenseIcon.Kind.Core,
				TowerDefenseBoonKind.Essence => TowerDefenseIcon.Kind.Snow,
				_ => TowerDefenseIcon.Kind.Leaf,
			};
		}

		private VisualElement unlockPathBox;
		private int shownUnlockLevel = -1;

		/// <summary>
		/// 연구 길을 편다 — 「이미 연 것 · 다음에 열릴 것 · 그 뒤」 (WM-200).
		///
		/// ★ 표는 규칙층이 준 것 그대로다. 여기서 다시 계산하면 창이 약속한 것과 실제로 열리는 것이
		///   어긋나고, 그건 자원을 잘못 쓰게 만드는 거짓말이 된다.
		/// </summary>
		public void ShowUnlockPath(System.Collections.Generic.IReadOnlyList<TowerDefenseUnlockEntry> path, int researchLevel, float damageBonusPerLevel)
		{
			if (unlockPathBox == null)
				return;

			if (path == null || path.Count == 0)
			{
				unlockPathBox.style.display = DisplayStyle.None;
				return;
			}

			// 매 프레임 불림. 단계가 오를 때만 다시 만듦
			unlockPathBox.style.display = DisplayStyle.Flex;
			if (shownUnlockLevel == researchLevel && unlockPathBox.childCount > 0)
				return;
			shownUnlockLevel = researchLevel;
			unlockPathBox.Clear();

			MenuWindow.Text(unlockPathBox, "wm-td-unlock__head").text = "연구로 열리는 것";
			bool hasBonus = damageBonusPerLevel > 0f;
			if (hasBonus)
				MenuWindow.Text(unlockPathBox, "wm-td-unlock__bonus").text =
					"단계마다 모든 포탑 피해 +" + Mathf.RoundToInt(damageBonusPerLevel * 100f) + "%";

			// 이미 열린 것은 고르기 막대에 있음. 한 단계에 열리는 것은 한 줄에
			Label names = null;
			int rowLevel = researchLevel;
			foreach (TowerDefenseUnlockEntry entry in path)
			{
				if (entry.Level <= researchLevel)
					continue;
				if (entry.Level == rowLevel)
				{
					names.text += ", " + UnlockName(entry);
					continue;
				}
				// 새로 열리는 것이 없는 단계도 적음. 번호가 건너뛰면 빠뜨린 것처럼 보임
				for (int level = rowLevel + 1; level < entry.Level; level++)
					AddUnlockRow(level, level == researchLevel + 1, hasBonus ? "포탑 피해만 오른다" : "새로 열리는 것 없음");
				rowLevel = entry.Level;
				names = AddUnlockRow(entry.Level, entry.Level == researchLevel + 1, UnlockName(entry));
			}
			if (names == null)
				unlockPathBox.style.display = DisplayStyle.None;
		}

		private Label AddUnlockRow(int level, bool isNext, string text)
		{
			VisualElement row = MenuWindow.Part(unlockPathBox, "wm-td-unlock__row");
			row.EnableInClassList("wm-td-unlock__row--next", isNext);
			MenuWindow.Text(row, "wm-td-unlock__step").text = level + "단계";
			Label name = MenuWindow.Text(row, "wm-td-unlock__name");
			name.text = text;
			return name;
		}

		private static string UnlockName(TowerDefenseUnlockEntry entry)
		{
			return entry.Kind switch
			{
				TowerDefensePlaceableKind.Harvester => "채집 인형",
				TowerDefensePlaceableKind.Wall => "벽",
				TowerDefensePlaceableKind.Trap => "함정",
				TowerDefensePlaceableKind.Outpost => "전초기지",
				TowerDefensePlaceableKind.Generator => "발전 인형",
				TowerDefensePlaceableKind.Tower => "포탑 인형 " + (entry.TowerIndex + 1) + "종",
				_ => "?",
			};
		}
	}
}
