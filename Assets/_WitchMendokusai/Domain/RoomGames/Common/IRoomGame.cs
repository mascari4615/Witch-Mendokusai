using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>방 놀이 하나. 들고남과 카메라, 저장 자리는 모드 컨트롤러가 맡고 여기는 놀이만</summary>
	public interface IRoomGame : IDisposable
	{
		void Tick(float seconds);

		/// <summary>카메라가 자리를 잡은 뒤. 글과 표시를 그 화면에 맞춤</summary>
		void LateTick(float seconds, Camera camera);

		/// <summary>숫자 키. 0 부터</summary>
		void PressNumber(int index);
		void PressSkip();
		void PressCancel();
	}

	/// <summary>방 놀이가 받는 것</summary>
	public sealed class RoomGameContext
	{
		public RoomGameSettings Settings { get; set; }
		public UIRoot UiRoot { get; set; }

		/// <summary>무대. 놀이가 만든 것은 전부 이 아래</summary>
		public Transform Stage { get; set; }
		public RoomModelLibrary Models { get; set; }
		public RoomIcons Icons { get; set; }
		public RoomShapes Shapes { get; set; }

		public Action Exit { get; set; }

		/// <summary>이름으로 적어 둔 글을 읽음. 없으면 빈 글</summary>
		public Func<string, string> Load { get; set; }

		/// <summary>이름으로 글을 적어 둠. 파일로 남기는 것은 Flush</summary>
		public Action<string, string> Store { get; set; }
		public Action Flush { get; set; }
	}
}
