using System.Collections;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>
	/// 스테이지에 들어갈 때 위 가운데에 뜨는 이름 (월드, 던전). 새 호출이 오면 바로 바뀜. 모양은 NoticeBand.uss
	/// </summary>
	public class StagePopupView : MonoBehaviour
	{
		private const float HOLD_SECONDS = 2.0f;
		private const float TRANSITION_SECONDS = 0.35f;

		private NoticeBand band;
		private Coroutine current;

		private UIRoot uiRoot;

		[Inject]
		public void Construct(UIRoot uiRoot)
		{
			this.uiRoot = uiRoot;
		}

		private void Start()
		{
			band = new NoticeBand();
			band.AddToClassList(NoticeBand.USS_STAGE);
			uiRoot.OverlayLayer.Add(band);
		}

		private void OnDestroy()
		{
			band?.RemoveFromHierarchy();
		}

		public void Popup(Stage stage)
		{
			if (stage == null)
				return;

			if (current != null)
				StopCoroutine(current);
			current = StartCoroutine(Play(stage));
		}

		private IEnumerator Play(Stage stage)
		{
			// 던전 안이면 설명 자리에 그 던전이 쓰는 스테이지 이름
			(string place, string placeSub) = StagePlaceText.Of(stage);
			band.SetData(stage.Sprite, place, string.IsNullOrEmpty(placeSub) ? stage.Description : placeSub);
			band.SetActive(true);
			yield return WaitCache.GetRealtime(HOLD_SECONDS);
			band.SetActive(false);
			yield return WaitCache.GetRealtime(TRANSITION_SECONDS);
			current = null;
		}
	}
}
