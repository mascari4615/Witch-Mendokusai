using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>대화 얼굴 샷에 나오는 인물. 말하는 쪽은 크게 잡히고, 상대는 카메라 앞을 막으면 숨음</summary>
	public interface ITalkFigure
	{
		Transform Body { get; }
		Transform Head { get; }

		/// <summary>샷이 도는 동안의 표시. 끝나면 RestoreTalkVisibility</summary>
		void SetTalkVisible(bool isVisible);
		void RestoreTalkVisibility();
	}
}
