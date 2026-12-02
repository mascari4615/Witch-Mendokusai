using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 3D 모델에서 머리 자리 (모자가 붙는 뼈) 를 찾는 규칙
	/// - 순서: 모델 칸이 지정한 이름, 휴머노이드 머리 뼈, 스키닝 뼈 중 이름이 머리인 것, 모델 아래 어느 변환이든 이름이 머리인 것
	/// - 이름 규칙 (FindIndex): head 와 정확히 같으면 최우선, 앞에 접두어와 구분 글자 (mixamorig:Head, Bip01 Head, DEF-head) 가 붙은 head 는 그다음
	/// - Forehead 처럼 글자가 바로 붙은 이름과 HeadTop_End 같은 끝 뼈는 제외
	/// </summary>
	public static class AvatarHeadSocket
	{
		private const string HEAD_NAME = "head";

		/// <summary> 이름 목록에서 머리 자리의 번호. 같은 점수면 앞에 나온 것. 없으면 -1 </summary>
		public static int FindIndex(IReadOnlyList<string> names)
		{
			int bestIndex = -1;
			int bestScore = 0;
			for (int index = 0; index < names.Count; index++)
			{
				int score = Score(names[index]);
				if (score > bestScore)
				{
					bestScore = score;
					bestIndex = index;
				}
			}
			return bestIndex;
		}

		private static int Score(string name)
		{
			if (string.IsNullOrEmpty(name))
				return 0;
			string lowered = name.ToLowerInvariant();
			if (lowered == HEAD_NAME)
				return 2;
			if (lowered.EndsWith(HEAD_NAME, StringComparison.Ordinal) == false)
				return 0;
			// head 바로 앞이 글자나 숫자면 다른 낱말의 끝 (forehead)
			char before = lowered[lowered.Length - HEAD_NAME.Length - 1];
			return char.IsLetterOrDigit(before) ? 0 : 1;
		}

		/// <summary>
		/// 모델의 머리 자리. 못 찾으면 null 과 이유.
		/// 모델 칸이 이름을 지정했는데 없으면 설정 오류라 예외 (조용히 다른 곳에 붙이지 않음)
		/// </summary>
		public static Transform Find(Transform modelRoot, Animator animator, string explicitName, out string failureReason)
		{
			failureReason = null;
			if (string.IsNullOrEmpty(explicitName) == false)
			{
				foreach (Transform child in modelRoot.GetComponentsInChildren<Transform>(true))
				{
					if (string.Equals(child.name, explicitName, StringComparison.OrdinalIgnoreCase))
						return child;
				}
				throw new InvalidOperationException($"3D 모델 '{modelRoot.name}' 에 머리 뼈 '{explicitName}' 없음 (PlayerAvatarModels 의 HeadBoneName)");
			}

			if (animator != null && animator.isHuman)
			{
				Transform humanHead = animator.GetBoneTransform(HumanBodyBones.Head);
				if (humanHead != null)
					return humanHead;
			}

			List<Transform> bones = new();
			foreach (SkinnedMeshRenderer skinned in modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
			{
				foreach (Transform bone in skinned.bones)
				{
					if (bone != null && bones.Contains(bone) == false)
						bones.Add(bone);
				}
			}
			Transform found = PickByName(bones);
			if (found != null)
				return found;

			found = PickByName(new List<Transform>(modelRoot.GetComponentsInChildren<Transform>(true)));
			if (found != null)
				return found;

			failureReason = "휴머노이드 머리 뼈도 이름이 head 인 변환도 없음. PlayerAvatarModels 칸의 HeadBoneName 에 머리 뼈 이름을 적어야 모자가 붙음";
			return null;
		}

		private static Transform PickByName(List<Transform> candidates)
		{
			List<string> names = new(candidates.Count);
			foreach (Transform candidate in candidates)
				names.Add(candidate.name);
			int index = FindIndex(names);
			return index < 0 ? null : candidates[index];
		}
	}
}
