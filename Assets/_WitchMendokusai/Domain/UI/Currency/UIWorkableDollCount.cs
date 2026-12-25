using System.Collections;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	// 지금 일할 수 있는 인형 수 / 전체 인형 수. 모양과 숨는 때는 CurrencyRowView
	public class UIWorkableDollCount : CurrencyRowView
	{
		private Coroutine coroutine;
		private WorkManager workManager;

		private DataManager dataManager;
		private SOManager soManager;

		protected override string KindClass => CurrencyRow.USS_DOLLS;

		[Inject]
		public void Construct(DataManager dataManager, SOManager soManager)
		{
			this.dataManager = dataManager;
			this.soManager = soManager;
			workManager = dataManager.WorkManager;
		}

		private void OnEnable()
		{
			coroutine = StartCoroutine(UpdateUI());
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			StopCoroutine(coroutine);
		}

		private IEnumerator UpdateUI()
		{
			WaitForSeconds wait = new(.1f);
			while (true)
			{
				yield return wait;

				if (dataManager.IsDataLoaded == false)
					continue;

				int workableDollCount = soManager.DollBuffer.Data.Count;
				workableDollCount -= workManager.GetWorkCount(WorkListType.DollWork) + workManager.GetWorkCount(WorkListType.DummyWork);
				Row.Value = $"{workableDollCount}/{soManager.DollBuffer.Data.Count}";
			}
		}
	}
}