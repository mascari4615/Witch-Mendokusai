using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 고를 수 있는 플레이어 3D 모델 목록. Resources 에 하나 (RemainsSettings 와 같은 꼴). 첫 칸이 기본 모델
	// 모델을 더하려면 줄 하나 추가. 애니메이터는 bool MOVE 를 가진 컨트롤러여야 함 (DollAnimator 가 대기와 걷기를 이 값으로 구동)
	[CreateAssetMenu(fileName = nameof(PlayerAvatarModels), menuName = "WM/Player/Avatar Models")]
	public class PlayerAvatarModels : ScriptableObject
	{
		[Serializable]
		public sealed class Entry
		{
			[field: SerializeField, Tooltip("저장 키. 한 번 정하면 바꾸지 않음 (바꾸면 저장된 선택이 기본으로 돌아감)")] public string Id { get; private set; }
			[field: SerializeField, Tooltip("설정창에 보이는 이름")] public string DisplayName { get; private set; }
			[field: SerializeField, Tooltip("켜면 Player 프리팹에 들어 있는 모델 (욘). 이때 Prefab 은 비움")] public bool IsBuiltIn { get; private set; }
			[field: SerializeField, Tooltip("갈아 끼울 모델. Animator 가 뿌리에 있어야 함")] public GameObject Prefab { get; private set; }
			[field: SerializeField, Min(0.01f), Tooltip("모델 크기 배율. 모델마다 원본 키가 달라 여기서 맞춤")] public float Scale { get; private set; } = 1f;
			[field: SerializeField, Tooltip("발 자리에서 모델 뿌리까지의 어긋남. 발이 뜨거나 묻힐 때만")] public Vector3 Offset { get; private set; }
		}

		[SerializeField, Tooltip("첫 칸이 기본 모델")] private Entry[] entries;

		public IReadOnlyList<Entry> Entries => entries;

		private static PlayerAvatarModels loaded;

		public static PlayerAvatarModels Load()
		{
			if (loaded == null)
				loaded = Resources.Load<PlayerAvatarModels>(nameof(PlayerAvatarModels));
			if (loaded == null)
				throw new InvalidOperationException($"Resources/{nameof(PlayerAvatarModels)} 없음");
			return loaded;
		}

		/// <summary> 쓸 모델 칸 번호. 개발 모드가 꺼져 있거나 저장된 Id 가 목록에 없으면 기본 (0) </summary>
		public int ResolveIndex(bool isDevContentShown, string storedId)
		{
			if (isDevContentShown == false)
				return 0;
			for (int index = 0; index < entries.Length; index++)
			{
				if (entries[index].Id == storedId)
					return index;
			}
			return 0;
		}

		public Entry Resolve(bool isDevContentShown, string storedId) => entries[ResolveIndex(isDevContentShown, storedId)];
	}
}
