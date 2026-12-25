using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 일반 DataSO 팝업 (퀘스트 완료 등). 동시에 여러 개 호출되면 순서대로 표시. 모양과 움직임은 NoticeBand.uss
	/// </summary>
	public class PopupView : MonoBehaviour
	{
		private const float HOLD_SECONDS = 1.5f;
		private const float TRANSITION_SECONDS = 0.25f;
		private const string QUEST_COMPLETED = "퀘스트 완료";

		private readonly Queue<DataSO> queue = new();

		private NoticeBand band;
		private bool playing;

		private UIRoot uiRoot;

		[Inject]
		public void Construct(UIRoot uiRoot)
		{
			this.uiRoot = uiRoot;
		}

		private void Start()
		{
			band = new NoticeBand();
			uiRoot.OverlayLayer.Add(band);
		}

		private void OnDestroy()
		{
			band?.RemoveFromHierarchy();
		}

		public void Popup(DataSO data)
		{
			if (data == null)
				return;

			queue.Enqueue(data);
			if (playing == false)
				StartCoroutine(PlayQueue());
		}

		private IEnumerator PlayQueue()
		{
			playing = true;
			WaitForSecondsRealtime hold = new(HOLD_SECONDS);
			WaitForSecondsRealtime transition = new(TRANSITION_SECONDS);

			while (queue.Count > 0)
			{
				DataSO data = queue.Dequeue();
				// 퀘스트 설명은 할 일을 적은 긴 글이라 끝난 뒤에는 쓸모없음
				band.SetData(data.Sprite, data.Name, data is QuestSO ? QUEST_COMPLETED : data.Description);
				band.SetActive(true);
				yield return hold;
				band.SetActive(false);
				yield return transition;
			}

			playing = false;
		}
	}
}
