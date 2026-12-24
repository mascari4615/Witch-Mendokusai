using System.IO;
using Newtonsoft.Json;

namespace WitchMendokusai.Tests
{
	/// <summary>게임이 읽는 RentDayContent.json 을 시험도 그대로 읽음 (사본 없음)</summary>
	public static class RentDayContentFile
	{
		private const string CONTENT_PATH = "Assets/_WitchMendokusai/Domain/RoomGames/RentDay/RentDayContent.json";
		private const string REPLAY_PATH = "Assets/_WitchMendokusai/Tests/EditMode/Portable/RentDay/RentDayReplays.json";

		public static RentDayContent Load() => JsonConvert.DeserializeObject<RentDayContent>(File.ReadAllText(Find(CONTENT_PATH)));

		public static string ReplayPath => Find(REPLAY_PATH);

		private static string Find(string relativePath)
		{
			DirectoryInfo at = new DirectoryInfo(Directory.GetCurrentDirectory());
			while (at != null)
			{
				if (Directory.Exists(Path.Combine(at.FullName, "Assets", "_WitchMendokusai")))
					return Path.Combine(at.FullName, relativePath);
				at = at.Parent;
			}
			throw new DirectoryNotFoundException("저장소 뿌리를 못 찾음, cwd=" + Directory.GetCurrentDirectory());
		}
	}
}
