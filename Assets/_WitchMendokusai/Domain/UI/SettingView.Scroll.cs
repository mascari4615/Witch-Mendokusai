using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 묶음 탭 본문의 세로 스크롤. 본문이 판 높이를 넘어도 화면 밖으로 잘리지 않게 함
	public partial class SettingView
	{
		// 본문을 세로 스크롤로 감쌈. 넘칠 때만 스크롤바가 나오고, 키보드 이동과 휠 모두 선택 틀이 따라감
		private VisualElement WrapInScroll(VisualElement body)
		{
			VisualElement wrapper = new VisualElement();
			ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
			scroll.AddToClassList("wm-setting-scroll");
			scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
			scroll.Add(body);
			wrapper.Add(scroll);
			FollowFocus(scroll);
			return wrapper;
		}
	}
}
