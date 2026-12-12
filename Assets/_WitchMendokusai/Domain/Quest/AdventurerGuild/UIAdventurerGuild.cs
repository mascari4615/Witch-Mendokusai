using System.Collections;
using UnityEngine;

namespace WitchMendokusai
{
	public class UIAdventurerGuild : UIPanel
	{
		[field: Header("_" + nameof(UIAdventurerGuild))]
		private Coroutine loop;

		public override bool IsFullscreen => true;

		protected override void OnInit()
		{
		}

		public override void UpdateUI()
		{
		}

		protected override void OnOpen()
		{
			if (loop != null)
				StopCoroutine(loop);
			loop = StartCoroutine(Loop());
		}

		protected override void OnClose()
		{
			if (loop != null)
				StopCoroutine(loop);
		}

		private static readonly WaitForSeconds LoopWait = new(0.05f);

		private IEnumerator Loop()
		{
			while (true)
			{
				UpdateUI();
				yield return LoopWait;
			}
		}
	}
}