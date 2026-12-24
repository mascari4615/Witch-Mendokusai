using System;

namespace WitchMendokusai
{
	/// <summary>규칙의 이름을 모형과 그림의 이름으로</summary>
	public static class NoWorkArt
	{
		public const int HOUSES = 6;
		public const int MAKERS = 3;
		private const float FACES_PER_SECOND = 2.5f;
		private const float ROLLING_FACES_PER_SECOND = 9f;

		public static string Id(NoWorkUpgradeKind kind) => kind switch
		{
			NoWorkUpgradeKind.Keyboard => "key",
			NoWorkUpgradeKind.WristSnap => "crit",
			NoWorkUpgradeKind.EnergyDrink => "can",
			NoWorkUpgradeKind.Cat => "cat",
			NoWorkUpgradeKind.Maker => "ai",
			NoWorkUpgradeKind.GraphicsCard => "gpu",
			NoWorkUpgradeKind.Promoter => "pr",
			NoWorkUpgradeKind.RobotCleaner => "robot",
			NoWorkUpgradeKind.ServerRoom => "rack",
			NoWorkUpgradeKind.GoldenToilet => "gold",
			NoWorkUpgradeKind.Satellite => "sat",
			NoWorkUpgradeKind.FishTank => "fish",
			_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
		};

		public static string ShopIcon(NoWorkUpgradeKind kind) => $"shop/{Id(kind)}";

		/// <summary>카드와 모니터에 번갈아 보일 두 장. sheet 는 face 나 screen</summary>
		public static string Maker(string sheet, int slot, NoWorkJobPhase phase, float clock)
		{
			float speed = phase == NoWorkJobPhase.Retrying ? ROLLING_FACES_PER_SECOND : FACES_PER_SECOND;
			int frame = (int)((clock + slot) * speed) % 2;
			return $"{sheet}/{slot % MAKERS}/{Mood(phase)}/{frame}";
		}

		private static string Mood(NoWorkJobPhase phase) => phase switch
		{
			NoWorkJobPhase.Ready => "ready",
			NoWorkJobPhase.Sold => "win",
			NoWorkJobPhase.Lost => "boom",
			_ => "work",
		};
	}
}
