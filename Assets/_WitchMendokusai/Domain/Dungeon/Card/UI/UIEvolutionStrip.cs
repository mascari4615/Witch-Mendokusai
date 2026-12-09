using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// 덱 탭 아래 진화 진행 표시. 장착 장비로 가능한 진화만 표시
	public class UIEvolutionStrip : MonoBehaviour
	{
		[SerializeField] private SurvivalUITheme theme;
		[SerializeField] private GameObject root;
		[SerializeField] private TextMeshProUGUI label;
		[SerializeField] private Transform chipsParent;
		[SerializeField] private GameObject chipTemplate;
		[SerializeField] private string readyText = "준비";
		[SerializeField] private string ownedText = "완료";
		[SerializeField] private string blockedText = "막힘";
		[SerializeField] private string progressFormat = "{0}/{1}";
		[SerializeField] private Color blockedColor = new(0.886f, 0.345f, 0.298f, 1f);
		[SerializeField] private Color nearReadyColor = new(1f, 0.82f, 0.35f, 1f);
		[SerializeField] private Color progressColor = Color.white;

		private sealed class ChipEntry
		{
			public GameObject Root;
			public Image Icon;
			public TextMeshProUGUI State;
		}

		private readonly List<ChipEntry> chips = new();
		private bool termAttached;

		private ChipEntry RentChip(int index)
		{
			if (index < chips.Count)
			{
				ChipEntry cached = chips[index];
				cached.Root.SetActive(true);
				return cached;
			}
			GameObject chip = Instantiate(chipTemplate, chipsParent);
			chip.SetActive(true);
			ChipEntry entry = new()
			{
				Root = chip,
				Icon = chip.transform.Find("[Image] Icon").GetComponent<Image>(),
				State = chip.transform.Find("[Text] State").GetComponent<TextMeshProUGUI>(),
			};
			chips.Add(entry);
			return entry;
		}

		public void Set(IReadOnlyList<CardEvolutionProgress> progressList)
		{
			chipTemplate.SetActive(false);
			root.SetActive(progressList.Count > 0);
			if (termAttached == false)
			{
				termAttached = true;
				UITermIcon.Attach(label, theme, SurvivalTerm.Evolution);
			}

			for (int i = 0; i < progressList.Count; i++)
			{
				CardEvolutionProgress progress = progressList[i];
				ChipEntry chip = RentChip(i);
				chip.Icon.sprite = progress.Card.Sprite;
				chip.State.text = Describe(progress);
				bool nearReady = IsNearReady(progress.Current, progress.Required, progress.IsOwned, progress.IsReady, progress.IsBlocked);
				chip.State.color = progress.IsBlocked ? blockedColor : progress.IsReady ? theme.MaxColor : nearReady ? nearReadyColor : progressColor;
			}
			for (int i = progressList.Count; i < chips.Count; i++)
				chips[i].Root.SetActive(false);
		}

		// 진화 조건이 1단계만 남은 임박 상태 판정
		public static bool IsNearReady(int current, int required, bool isOwned, bool isReady, bool isBlocked)
			=> isOwned == false && isReady == false && isBlocked == false && required > 1 && current == required - 1;

		private string Describe(CardEvolutionProgress progress)
		{
			if (progress.IsOwned)
				return ownedText;
			if (progress.IsReady)
				return readyText;
			if (progress.IsBlocked)
				return blockedText;
			return string.Format(progressFormat, progress.Current, progress.Required);
		}
	}
}
