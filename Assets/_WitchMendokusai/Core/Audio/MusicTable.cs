using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 장면 상태마다 틀 FMOD 음악. 장면 이름으로 상태를 정하는 표도 같이 둠
	[CreateAssetMenu(fileName = nameof(MusicTable), menuName = "WM/MusicTable")]
	public class MusicTable : ScriptableObject
	{
		[Serializable]
		public class Entry
		{
			[SerializeField] private MusicState state;
			[SerializeField, Tooltip("FMOD 음악 이벤트 경로. 비우면 음악을 멈추고 조용히 둠 (승패 징글 뒤 등)")] private string eventPath = string.Empty;
			[SerializeField, Tooltip("곡이 끝나면 처음부터 다시")] private bool loop = true;

			[SerializeField, Tooltip("같은 상태의 곡 풀에 더할 FMOD 음악 이벤트 경로. 위 경로가 풀의 첫 곡이고 여기는 나머지. 곡이 바뀔 때 풀에서 하나를 고름")] private List<string> extraEventPaths = new();

			public MusicState State => state;
			public string EventPath => eventPath;
			public bool Loop => loop;
			public IReadOnlyList<string> ExtraEventPaths => extraEventPaths;

			// 이 상태에서 고를 수 있는 곡 전체. 기본 경로가 첫 곡, 빈 문자열 제외. 모두 비면 빈 풀 (조용히 둠)
			public IReadOnlyList<string> PoolEventPaths
			{
				get
				{
					List<string> pool = new();
					if (string.IsNullOrEmpty(eventPath) == false)
						pool.Add(eventPath);
					if (extraEventPaths != null)
					{
						foreach (string extraPath in extraEventPaths)
						{
							if (string.IsNullOrEmpty(extraPath) == false)
								pool.Add(extraPath);
						}
					}
					return pool;
				}
			}
		}

		[Serializable]
		public class SceneEntry
		{
			[SerializeField] private string sceneName = string.Empty;
			[SerializeField] private MusicState state;

			public string SceneName => sceneName;
			public MusicState State => state;
		}

		[SerializeField] private List<Entry> entries = new();
		[SerializeField, Tooltip("이 장면이 열리면 이 상태로. 표에 없는 장면 (로딩 등) 은 음악을 바꾸지 않음")] private List<SceneEntry> scenes = new();

		public IReadOnlyList<Entry> Entries => entries;

		public bool TryGetEntry(MusicState state, out Entry entry)
		{
			foreach (Entry each in entries)
			{
				if (each.State == state)
				{
					entry = each;
					return true;
				}
			}
			entry = null;
			return false;
		}

		public bool TryGetSceneState(string sceneName, out MusicState state)
		{
			foreach (SceneEntry each in scenes)
			{
				if (each.SceneName == sceneName)
				{
					state = each.State;
					return true;
				}
			}
			state = default;
			return false;
		}
	}
}
