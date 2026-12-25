using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>키 하나의 그림. 키보드는 글자가 든 흰 칸 (상호작용 표시와 같은 모양), 마우스는 누르는 쪽이 칠해진 마우스</summary>
	public static class KeyPicture
	{
		private const string USS_CAP = "wm-key-cap";
		private const string USS_CAP_NONE = "wm-key-cap--none";
		private const string USS_MOUSE = "wm-key-mouse";
		private const string MOUSE_LEFT = "<Mouse>/leftButton";
		private const string MOUSE_RIGHT = "<Mouse>/rightButton";
		private const string MOUSE_MIDDLE = "<Mouse>/middleButton";
		private const string MOUSE_SCROLL = "<Mouse>/scroll";

		public static VisualElement Create(string path) => path switch
		{
			MOUSE_LEFT => CreateMouse("left"),
			MOUSE_RIGHT => CreateMouse("right"),
			MOUSE_MIDDLE => CreateMouse("wheel"),
			MOUSE_SCROLL => CreateScroll(),
			_ => CreateCap(path),
		};

		private static VisualElement CreateCap(string path)
		{
			Label cap = new(KeybindFormat.FormatPath(path)) { pickingMode = PickingMode.Ignore };
			cap.AddToClassList(USS_CAP);
			cap.EnableInClassList(USS_CAP_NONE, string.IsNullOrEmpty(path));
			return cap;
		}

		private static VisualElement CreateMouse(string pressedPart)
		{
			VisualElement mouse = new() { pickingMode = PickingMode.Ignore };
			mouse.AddToClassList(USS_MOUSE);
			MenuWindow.Part(mouse, USS_MOUSE + "__" + pressedPart);
			return mouse;
		}

		private static VisualElement CreateScroll()
		{
			VisualElement mouse = CreateMouse("wheel");
			MenuWindow.Part(mouse, USS_MOUSE + "__arrow").AddToClassList(USS_MOUSE + "__arrow--up");
			MenuWindow.Part(mouse, USS_MOUSE + "__arrow").AddToClassList(USS_MOUSE + "__arrow--down");
			return mouse;
		}
	}
}
