namespace WitchMendokusai
{
	/// <summary>화면이 지금 보여 주는 단계. 규칙의 상태는 RentDayPhase</summary>
	public enum RentDayStep
	{
		Menu = 0,
		Choose = 1,

		/// <summary>보관함에서 고른 것을 놓을 칸을 고르는 중</summary>
		Place = 2,
		Drop = 3,
		Chain = 4,
		Count = 5,
		Night = 6,

		/// <summary>합쳐지는 것을 보여 주고 하루를 시작하기까지</summary>
		Wait = 7,
		Move = 8,
		Over = 9,
	}
}
