using System.Collections;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	// 가진 냥 전체. 모양과 숨는 때는 CurrencyRowView
	public class UINyang : CurrencyRowView
	{
		private int curValue;
		private Coroutine coroutine;

		private DataManager dataManager;
		private GameStat subscribedStat;

		protected override string KindClass => CurrencyRow.USS_NYANG;

		[Inject]
		public void Construct(DataManager dataManager)
		{
			this.dataManager = dataManager;
		}

		private void Start()
		{
			Row.Value = "0";
			subscribedStat = dataManager.GameStat;
			subscribedStat.AddListener(GameStatType.NYANG, UpdateNyang);
			UpdateNyang();
		}

		// 통계는 씬보다 오래 삶. 안 풀면 사라진 화면이 냥 변경을 계속 들음
		private void OnDestroy() => subscribedStat?.RemoveListener(GameStatType.NYANG, UpdateNyang);

		private void UpdateNyang()
		{
			if (coroutine != null)
				StopCoroutine(coroutine);
			coroutine = StartCoroutine(UpdateGoldCoroutine());
		}

		private IEnumerator UpdateGoldCoroutine()
		{
			int targetValue = dataManager.GameStat[GameStatType.NYANG];
			while (curValue != targetValue)
			{
				curValue = (int)Mathf.Ceil(Mathf.SmoothStep(curValue, targetValue, .5f));
				if (curValue - targetValue < 3)
					curValue = targetValue;

				Row.Value = curValue.ToString("N0");
				yield return null;
			}
		}
	}
}