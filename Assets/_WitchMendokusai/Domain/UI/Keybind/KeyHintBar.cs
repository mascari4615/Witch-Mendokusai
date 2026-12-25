using System.Text;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>키 안내 한 칸. 키는 입력 경로 ("<Mouse>/leftButton"), 경로가 아니면 그 글자 그대로 ("WASD", "끌기")</summary>
	public readonly struct KeyHintItem
	{
		public readonly string Action;
		public readonly string[] Keys;

		public KeyHintItem(string action, params string[] keys)
		{
			Action = action;
			Keys = keys;
		}
	}

	/// <summary>키 그림과 짧은 말이 나란한 안내 줄. 칸 사이는 여백으로 갈림. 모양은 KeyHintBar.uss</summary>
	public sealed class KeyHintBar : VisualElement
	{
		private const string BLOCK = "wm-key-hints";

		private string shown;

		public KeyHintBar()
		{
			pickingMode = PickingMode.Ignore;
			AddToClassList(BLOCK);
		}

		/// <summary>매 프레임 불러도 바뀔 때만 다시 만듦. subject 는 맨 앞의 큰 글 (손에 든 것, 안 되는 까닭)</summary>
		public void Show(string subject, params KeyHintItem[] items)
		{
			string stamp = Stamp(subject, items);
			if (stamp == shown)
				return;
			shown = stamp;
			Clear();
			if (string.IsNullOrEmpty(subject) == false)
				MenuWindow.Text(this, BLOCK + "__subject").text = subject;
			foreach (KeyHintItem item in items)
			{
				VisualElement part = MenuWindow.Part(this, BLOCK + "__item");
				part.Add(CreateKeys(item.Keys));
				MenuWindow.Text(part, BLOCK + "__action").text = item.Action;
			}
		}

		/// <summary>작은 키 그림들. 버튼 안에도 씀</summary>
		public static VisualElement CreateKeys(params string[] keys)
		{
			VisualElement row = new() { pickingMode = PickingMode.Ignore };
			row.AddToClassList(BLOCK + "__keys");
			foreach (string key in keys)
				row.Add(KeyPicture.Create(key));
			return row;
		}

		private static string Stamp(string subject, KeyHintItem[] items)
		{
			StringBuilder text = new(subject);
			foreach (KeyHintItem item in items)
				text.Append('|').Append(item.Action).Append(':').AppendJoin(',', item.Keys);
			return text.ToString();
		}
	}
}
