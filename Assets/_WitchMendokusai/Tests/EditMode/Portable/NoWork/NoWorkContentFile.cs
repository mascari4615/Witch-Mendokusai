using System.IO;
using Newtonsoft.Json;

namespace WitchMendokusai.Tests
{
	/// <summary>게임이 읽는 NoWorkContent.json 을 시험도 그대로 읽음 (사본 없음)</summary>
	public static class NoWorkContentFile
	{
		private const string CONTENT_PATH = "Assets/_WitchMendokusai/Domain/RoomGames/NoWork/NoWorkContent.json";
		private const string REPLAY_PATH = "Assets/_WitchMendokusai/Tests/EditMode/Portable/NoWork/NoWorkReplays.json";

		/// <summary>부를 때마다 새로 읽음. 시험이 수치를 바꿔도 다른 시험에 안 샘</summary>
		public static NoWorkContent Load() => JsonConvert.DeserializeObject<NoWorkContent>(Text);

		public static string Text => File.ReadAllText(Find(CONTENT_PATH));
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
