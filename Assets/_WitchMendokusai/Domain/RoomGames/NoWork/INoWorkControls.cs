using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>화면에서 누른 것을 받는 쪽. 지금 해도 되는 일인지는 받는 쪽이 정함</summary>
	public interface INoWorkControls
	{
		/// <summary>빨리. 자리는 패널 좌표</summary>
		void Hurry(Vector2 point);

		/// <summary>날이 모자라거나 잠겼으면 false</summary>
		bool Buy(NoWorkUpgradeKind kind);
		void Release(int slot);
		void Polish(int slot);
		void Spin();
		void TakePot();
		void StartMove();
		void ChoosePerk(NoWorkPerkKind kind);
		void StopAlarm();
		void Exit();
	}
}
