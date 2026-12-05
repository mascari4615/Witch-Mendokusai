using System;
using System.Collections.Generic;

namespace WitchMendokusai
{
	/// <summary> 퀵 메뉴의 하위 항목 하나. 지금 값인지 묻는 함수와 적용하는 함수를 가짐 </summary>
	public sealed class QuickMenuOption
	{
		public QuickMenuOption(string label, string note, Func<bool> isCurrent, Action apply)
		{
			Label = label;
			Note = note;
			IsCurrent = isCurrent;
			Apply = apply;
		}

		public string Label { get; }
		public string Note { get; }
		public Func<bool> IsCurrent { get; }
		public Action Apply { get; }
	}

	/// <summary> 퀵 메뉴의 상위 메뉴 하나 (카메라, 공격). 안에 하위 항목 여럿 </summary>
	public sealed class QuickMenuCategory
	{
		public QuickMenuCategory(string label, IReadOnlyList<QuickMenuOption> options)
		{
			Label = label;
			Options = options;
		}

		public string Label { get; }
		public IReadOnlyList<QuickMenuOption> Options { get; }
	}

	/// <summary>
	/// 퀵 메뉴 (Tab 꾹) 에 어떤 상위 메뉴와 하위 항목이 있는지 한 곳에서 정함. 새 항목은 여기에 상위 메뉴 하나 더하면 됨.
	/// 메뉴가 열릴 때마다 새로 만듦 (플레이어가 없는 화면에서는 플레이어가 필요한 상위 메뉴를 뺌)
	/// </summary>
	public static class QuickMenuCatalog
	{
		public static List<QuickMenuCategory> Build()
		{
			List<QuickMenuCategory> categories = new() { BuildCamera() };
			if (PlayerProvider.TryGetExistingInstance(out PlayerProvider provider) && provider.HasPlayer)
				categories.Add(BuildAttack(provider.Current));
			return categories;
		}

		private static QuickMenuCategory BuildCamera()
		{
			List<QuickMenuOption> options = new();
			foreach (CameraViewPreset preset in CameraViewPresets.ALL)
			{
				CameraViewPreset captured = preset;
				options.Add(new QuickMenuOption(
					CameraViewPresets.Name(captured),
					CameraViewPresets.Note(captured),
					() => CameraViewPresets.Current == captured,
					() => CameraViewPresetSwitch.Apply(captured)));
			}
			return new QuickMenuCategory("카메라", options);
		}

		// 자동 공격은 가장 가까운 적을 겨눔, 수동 공격은 마우스로 직접 겨눔 (Player.IsAutoAim). 옛 Y 키 전환의 퀵 메뉴판
		private static QuickMenuCategory BuildAttack(Player player)
		{
			List<QuickMenuOption> options = new()
			{
				new QuickMenuOption("자동 공격", "가장 가까운 적을 자동으로 겨눕니다.", () => player.IsAutoAim, () => player.SetAutoAim(true)),
				new QuickMenuOption("수동 공격", "마우스로 직접 겨눕니다.", () => player.IsAutoAim == false, () => player.SetAutoAim(false)),
			};
			return new QuickMenuCategory("공격", options);
		}
	}
}
