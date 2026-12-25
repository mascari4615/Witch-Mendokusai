using System;

namespace WitchMendokusai
{
	/// <summary>대화 선택지 한 줄</summary>
	public readonly struct TalkOption
	{
		public string Label { get; }
		/// <summary>오른쪽 끝의 짧은 상태 글. 없으면 빈 글자</summary>
		public string Note { get; }
		public Action Selected { get; }

		public TalkOption(string label, Action selected, string note = "")
		{
			Label = label;
			Selected = selected;
			Note = note;
		}
	}
}
