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
			[field: SerializeField, Tooltip("머리 뼈 이름 (모자가 붙는 자리). 비우면 휴머노이드 머리 뼈, 그다음 이름이 head 인 뼈를 찾음. 적었는데 없으면 오류")] public string HeadBoneName { get; private set; } = string.Empty;
			[field: SerializeField, Min(0.01f), Tooltip("모자 가로 길이. 모델 키 (렌더러 경계 높이) 의 비율")] public float HatWidthRatio { get; private set; } = 0.36f;
			[field: SerializeField, Range(-0.2f, 0.2f), Tooltip("모자 아래 끝이 머리 위 끝에서 내려가는 길이. 모델 키의 비율. 음수면 머리 위로 뜸. 모자 그림이 카메라를 보는 판이라 머리에 박히지 않게 아래 끝만 살짝 묻음")] public float HatSinkRatio { get; private set; } = 0.03f;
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
