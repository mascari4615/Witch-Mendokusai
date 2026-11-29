using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 욘의 집 부엌. 요리 화면 (CookPage) 의 굽기 부탁을 받아 바늘 하나를 돌림
	// - 입력은 낚시 화면 (UIFishingPanel) 을 그대로 씀: 누르기 하나, 그만두기, 닫으면 그만
	// - 막대는 낚시 HUD 막대 (알맞은 칸 포함) 를 그대로 씀
	// - 그만두면 재료는 그대로 (Sim.Cook 은 다 구운 때만)
	public sealed partial class HomeRoom
	{
		[Header("Cook")]
		[Tooltip("다 된 뒤 결과 글을 보이는 초. 지나면 부엌 화면으로 돌아감")]
		[SerializeField] private float cookResultSeconds = 1.2f;

		private CookTiming cookTiming;
		private string cookId = string.Empty;
		private float cookResultTimer;
		private bool cookFinished;
		private string cookResultLine = string.Empty;
		// 같이 먹기는 새 식당 화면에서 고름. 지금은 혼자
		private static readonly string[] NO_COMPANIONS = { };

		private string CookRole()
		{
			return $"요리, 포만감 {Sim.Satiety} / {Sim.SatietyMax}";
		}

		private void BeginCook(string id)
		{
			if (cookTiming != null || Sim.CanCook(id).Ok == false)
				return;
			cookId = id;
			cookTiming = Sim.StartCookTiming();
			cookFinished = false;
			cookResultTimer = 0f;
			cookResultLine = string.Empty;
			manager.Hud.ShowDuel(true);
			manager.Hud.SetCook(cookTiming, Sim.Catalog.Get<CookDef>(id).Name, cookFinished, cookResultLine);
			// 누르는 순간만 셈. 떼는 것은 굽기에 뜻이 없어 빈 동작
			manager.Panels.Fishing.Bind(PressCook, () => { }, EndCook, StopCook);
			manager.Panels.Show(HomesteadPanelType.Fishing);
			manager.Panels.Fishing.ShowButton("누르기");
		}

		private void PressCook()
		{
			if (cookTiming == null)
				return;
			cookTiming.Press();
		}

		private void Update()
		{
			if (cookTiming == null)
				return;
			cookTiming.Step(Time.deltaTime);
			if (cookTiming.IsOver && cookFinished == false)
			{
				cookFinished = true;
				// 굽는 사이 재료가 줄 수 있음 (세이브를 다시 읽음 등). 그때는 아무것도 안 나오고 실패 글과 소리
				HomesteadResult cooked = Sim.Cook(cookId, cookTiming.IsWellDone);
				cookResultLine = cooked.Ok ? EatCooked() : "재료가 모자라 못 만들었습니다";
				if (cooked.Ok)
					manager.Save();
				UiSfx.Play(cooked.Ok == false ? UiSfxEvent.PurchaseFail : cookTiming.IsWellDone ? UiSfxEvent.LevelUp : UiSfxEvent.Purchase);
			}
			manager.Hud.SetCook(cookTiming, Sim.Catalog.Get<CookDef>(cookId).Name, cookFinished, cookResultLine);
			if (cookFinished == false)
				return;
			cookResultTimer += Time.deltaTime;
			if (cookResultTimer >= cookResultSeconds)
				FinishCook();
		}

		// 다 만들면 바로 하나를 먹음. 배부르면 창고로 (덤은 늘 창고)
		private string EatCooked()
		{
			string output = Sim.Catalog.Get<CookDef>(cookId).Output;
			string made = cookTiming.IsWellDone ? "잘 됐습니다! 하나 더" : "다 됐습니다";
			if (Sim.CanEat(output).Ok == false)
				return $"{made}. 배가 불러 창고에";
			Sim.Eat(output, NO_COMPANIONS);
			return $"{made}. 먹었습니다 (포만감 {Sim.Satiety} / {Sim.SatietyMax})";
		}

		// 다 되면 부엌 화면으로 돌아감. 같은 요리를 이어 하기 좋게
		private void FinishCook()
		{
			StopCook();
			manager.Panels.Show(HomesteadPanelType.Cook);
		}

		// 화면을 닫으면 EndCook 이 뒤따름
		private void StopCook()
		{
			if (cookTiming == null)
				return;
			if (manager != null && manager.Panels != null && manager.Panels.CurPanelType == HomesteadPanelType.Fishing)
				manager.Panels.ClosePanel();
			EndCook();
		}

		private void EndCook()
		{
			if (cookTiming == null)
				return;
			cookTiming = null;
			cookId = string.Empty;
			if (manager != null && manager.Hud != null)
				manager.Hud.ShowDuel(false);
		}
	}
}
