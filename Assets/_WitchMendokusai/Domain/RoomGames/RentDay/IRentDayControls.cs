using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>화면의 버튼이 부르는 조작. 되는지는 받는 쪽이 판단</summary>
	public interface IRentDayControls
	{
		void Take(int index);
		void Begin();
		void Reroll();
		void ToggleShop();
		void Discard(RentDayPiece piece);
		void Store(RentDayPiece piece);
		void StopPlacing();
		void OpenMenu();
		void Exit();

		/// <summary>처음부터. 두 번째 눌렀을 때만 불림</summary>
		void Restart();
		void Enter(RentDayMode mode);
		void KeepGoing();
		void GrabFromBench(RentDayPiece piece, VisualElement slot, PointerDownEvent pressed);
	}
}
