using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WitchMendokusai.Tests
{
	// 월드 입력 전략의 포인터 게이트. Tab 해방 중과 포인터 UI 가 열린 동안 월드 클릭이 공격이나 스킬로 안 나가고 시선이 안 돎
	// UIManager.HasPointerPanel 은 어떤 패널 묶음이 커서를 풀게 하는지
	public class PointerGateTests
	{
		private sealed class FakeConditions : IGameConditionBridge
		{
			public readonly HashSet<GameConditionType> Active = new();
			public bool this[GameConditionType conditionType] => Active.Contains(conditionType);
			public bool IsGameConditionAny(params GameConditionType[] conditions) => conditions.Any(condition => Active.Contains(condition));
		}

		private sealed class FakePanel : IUIPanel
		{
			public string Name => "fake";
			public UnityEngine.Sprite PanelIcon => null;
			public bool IsFullscreen { get; set; }
			public void Init(IUIPanelGroup group) { }
			public void SetActive(bool newActive) { }
			public void SetNPC(NPCObject npc) { }
			public void UpdateUI() { }
		}

		private sealed class FakeGroup : IUIPanelGroup
		{
			public bool IsPanelOpen { get; set; }
			public IUIPanel CurrentPanel { get; set; }
			public bool CanBeClosedByCancelInput => true;
			public bool TryGetCurPanel(out IUIPanel panel)
			{
				panel = CurrentPanel;
				return CurrentPanel != null;
			}
			public void Init() { }
			public void ClosePanel() { }
		}

		private FakeConditions conditions;

		[SetUp]
		public void SetUp()
		{
			conditions = new FakeConditions();
			GameConditionBridge.Register(conditions);
		}

		[TearDown]
		public void TearDown() => GameConditionBridge.Register(null);

		private static Func<bool> FindCondition(InputStrategyWorld strategy, InputEventType eventType, InputEventResponseType responseType)
			=> strategy.InputRegisterDataList.Single(data => data.InputEventType == eventType && data.InputEventResponseType == responseType).Condition;

		[TestCase(InputEventType.Click0)]
		[TestCase(InputEventType.Click1)]
		public void World_click_is_blocked_while_tab_is_held(InputEventType eventType)
		{
			InputStrategyWorld strategy = new(null, null, null);
			Func<bool> canExecute = FindCondition(strategy, eventType, InputEventResponseType.Get);
			Assert.IsTrue(canExecute());

			conditions.Active.Add(GameConditionType.IsFreeCursorHeld);
			Assert.IsFalse(canExecute());
		}

		[TestCase(InputEventType.Click0)]
		[TestCase(InputEventType.Click1)]
		public void World_click_is_blocked_while_pointer_ui_is_open(InputEventType eventType)
		{
			InputStrategyWorld strategy = new(null, null, null);
			Func<bool> canExecute = FindCondition(strategy, eventType, InputEventResponseType.Get);

			conditions.Active.Add(GameConditionType.IsPointerUIOpen);
			Assert.IsFalse(canExecute());
		}

		// 이동과 점프는 Tab 이나 창과 무관하게 계속 (자동 공격과 이동은 그대로)
		[Test]
		public void Jump_and_move_ignore_tab_and_pointer_ui()
		{
			InputStrategyWorld strategy = new(null, null, null);
			Func<bool> canJump = FindCondition(strategy, InputEventType.Jump, InputEventResponseType.Performed);
			conditions.Active.Add(GameConditionType.IsFreeCursorHeld);
			conditions.Active.Add(GameConditionType.IsPointerUIOpen);
			Assert.IsTrue(canJump());

			Assert.IsTrue(strategy.TryGetAxisReturnConditions(InputAxisType.Move, out GameConditionType[] moveConditions));
			CollectionAssert.DoesNotContain(moveConditions, GameConditionType.IsPointerUIOpen);
		}

		[Test]
		public void Look_axis_stops_while_pointer_ui_is_open()
		{
			InputStrategyWorld strategy = new(null, null, null);
			Assert.IsTrue(strategy.TryGetAxisReturnConditions(InputAxisType.Look, out GameConditionType[] lookConditions));
			CollectionAssert.Contains(lookConditions, GameConditionType.IsPointerUIOpen);
		}

		[Test]
		public void Fullscreen_panel_group_counts_as_pointer_ui()
		{
			List<IUIPanelGroup> groups = new() { new FakeGroup { IsPanelOpen = true, CurrentPanel = new FakePanel { IsFullscreen = true } } };
			Assert.IsTrue(UIManager.HasPointerPanel(groups));
		}

		// 던전 진행 표시 같은 전체화면 아닌 패널은 열려 있어도 커서를 안 풂
		[Test]
		public void Non_fullscreen_panel_group_does_not_count()
		{
			List<IUIPanelGroup> groups = new() { new FakeGroup { IsPanelOpen = true, CurrentPanel = new FakePanel { IsFullscreen = false } } };
			Assert.IsFalse(UIManager.HasPointerPanel(groups));
		}

		// 솥 지도처럼 현재 패널 기록이 없는 채 열린 묶음
		[Test]
		public void Open_group_without_current_panel_counts_as_pointer_ui()
		{
			List<IUIPanelGroup> groups = new() { new FakeGroup { IsPanelOpen = true } };
			Assert.IsTrue(UIManager.HasPointerPanel(groups));
		}

		[Test]
		public void Closed_groups_do_not_count()
		{
			List<IUIPanelGroup> groups = new()
			{
				new FakeGroup { IsPanelOpen = false },
				new FakeGroup { IsPanelOpen = false, CurrentPanel = new FakePanel { IsFullscreen = true } }
			};
			Assert.IsFalse(UIManager.HasPointerPanel(groups));
		}
	}
}
