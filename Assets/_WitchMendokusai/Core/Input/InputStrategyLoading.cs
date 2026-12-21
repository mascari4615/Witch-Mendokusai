using System.Collections.Generic;

namespace WitchMendokusai
{
	public class InputStrategyLoading : InputStrategyBase
	{
		public override List<InputRegisterData> InputRegisterDataList { get; } = new List<InputRegisterData>()
		{
			// Loading은 딱히 입력 받을 것이 없음
			// 나중에 Addressable 다운 받을 거 많아지면, 미니게임 같은 거 넣을 수는 있을 듯 - KarmoDDrine 2025-08-08
		};

		// 새 씬의 창들이 단축키를 등록한 뒤에도 로딩 화면이 덮고 있음. 뒤에서 창이 열리지 않게 전부 막음
		public override bool BlocksComponentEvent(InputEventType eventType) => true;

		// 입력 조건도 없음 - KarmoDDrine 2026-01-12
		protected override Dictionary<InputEventType, GameConditionType[]> EventReturnConditions => new();
		protected override Dictionary<InputAxisType, GameConditionType[]> AxisReturnConditions => new();
	}
}