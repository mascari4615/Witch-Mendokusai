using System;
using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 목록 한 칸. 칸 격자와 줄 목록이 같이 씀
	public sealed class HomesteadEntry
	{
		public string Id { get; set; } = string.Empty;
		public Sprite Icon { get; set; }
		// 칸 격자에서는 안 보임 (상세의 제목)
		public string Name { get; set; } = string.Empty;
		// 이름 옆 한마디. 가진 수, 단계, 남은 시간
		public string State { get; set; } = string.Empty;
		// 없는 것, 잠긴 것
		public bool IsDim { get; set; }
		// 지금 할 수 있는 일이 있음
		public bool IsMarked { get; set; }
		// 아직 못 본 것. 그림자로만
		public bool IsUnknown { get; set; }
		public Func<HomesteadDetail> Detail { get; set; }
	}

	public sealed class HomesteadDetail
	{
		public string Title { get; set; } = string.Empty;
		public string Note { get; set; } = string.Empty;
		public Sprite Icon { get; set; }
		public List<string> Lines { get; } = new();
		public List<HomesteadCostLine> Costs { get; } = new();
		// 0 보다 작으면 막대 없음
		public float Bar { get; set; } = -1f;
		public string BarText { get; set; } = string.Empty;
		public List<HomesteadAction> Actions { get; } = new();
		// 첫 할 일이 노란 큰 버튼인지. 고르는 답이나 사람처럼 앞뒤가 없으면 false
		public bool HasPrimary { get; set; } = true;
	}

	public sealed class HomesteadCostLine
	{
		public Sprite Icon { get; set; }
		public string Name { get; set; } = string.Empty;
		public int Have { get; set; }
		public int Need { get; set; }
		public bool IsEnough => Have >= Need;
	}

	public sealed class HomesteadAction
	{
		public string Label { get; set; } = string.Empty;
		// 0 이면 값 없음
		public int Nyang { get; set; }
		public HomesteadResult Can { get; set; } = HomesteadResult.Success;
		// 막혔을 때 큰 버튼에 쓸 짧은 이유. 비면 규칙의 사유로
		public string BlockedText { get; set; } = string.Empty;
		public Func<HomesteadResult> Run { get; set; }
		public UiSfxEvent Sound { get; set; } = UiSfxEvent.Confirm;
	}

	// 화면 하나의 내용. 화면 틀 (UIHomesteadPanel) 은 하나뿐이고 내용만 갈림
	public interface IHomesteadPage
	{
		string Title { get; }
		Sprite Icon { get; }
		IReadOnlyList<string> Tabs { get; }
		Sprite TabIcon(int tab);
		// 이 탭에서 칸 격자로 보일지. 아니면 줄 목록
		bool IsGrid(int tab);
		List<HomesteadEntry> Entries(int tab);
		// 제목 옆 한마디. 회관 공사 칸이나 길드 레벨
		string Status { get; }
		// 냥이 오가는 화면만 지갑을 보임
		bool HasWallet { get; }
		string EmptyText(int tab);
		// 비었을 때 채우러 갈 탭. 없으면 음수
		int EmptyTab(int tab);
	}
}
