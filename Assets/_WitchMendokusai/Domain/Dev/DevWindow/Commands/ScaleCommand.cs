using System.Collections.Generic;
using System.Linq;

namespace WitchMendokusai
{
	/// <summary>
	/// scale , 크기 비교 진열판으로 이동. 플레이어 모델, 몬스터, 소품을 키 순으로 세우고 이름과 잰 높이 (u) 를 붙임.
	/// </summary>
	public class ScaleCommand : IDevCommand
	{
		public string Name => "scale";
		public string Usage => "scale";

		public void Execute(DevCommandContext context, string[] args)
		{
			if (DungeonManagerBridge.IsDungeon)
			{
				context.LogError("이미 판 안. 판을 끝낸 뒤 들어가기");
				return;
			}
			DevWindowController.Instance.Showcase.EnterScale();
			context.LogSuccess("크기 비교 진열 이동 요청");
			DevWindowController.Instance.CloseWindow();
		}

		public IEnumerable<string> Suggest(string[] partial) => Enumerable.Empty<string>();
	}
}
