using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭 본문에 끼우는 묶음 셋을 한 줄 호출로 모음 (SettingView.cs 가 500줄 상한이라 호출 한 줄만 둠)
	// 순서: 시점, 캐릭터, 개발자. 데이터 묶음 앞에 놓임
	public partial class SettingView
	{
		private void BuildExtraSettings(VisualElement content)
		{
			BuildCameraSettings(content);
			BuildPlayerModelSettings(content);
			BuildDeveloperSettings(content);
		}
	}
}
