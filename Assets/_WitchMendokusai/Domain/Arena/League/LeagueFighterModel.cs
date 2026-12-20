using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>선수의 3D 모델을 세움. 무대와 얼굴 촬영이 같은 모델을 씀</summary>
	public static class LeagueFighterModel
	{
		/// <param name="holder">모델을 담을 빈 물체. 꺼져 있어야 함 (켜지기 전에 떼는 부품이 있음)</param>
		public static Transform Create(Transform holder, string modelId)
		{
			PlayerAvatarModels.Entry entry = Find(modelId);
			Transform model = UnityEngine.Object.Instantiate(entry.Prefab, holder).transform;
			// 플레이어 체력을 따라가는 반응은 떼고 쓰는 쪽이 직접 움직임
			if (model.TryGetComponent(out AvatarReactionDriver reactionDriver))
			{
				UnityEngine.Object.DestroyImmediate(reactionDriver);
			}
			model.localPosition = entry.Offset;
			model.localScale = Vector3.one * entry.Scale;
			return model;
		}

		public static PlayerAvatarModels.Entry Find(string modelId)
		{
			foreach (PlayerAvatarModels.Entry entry in PlayerAvatarModels.Load().Entries)
			{
				if (entry.Id == modelId && entry.Prefab != null)
				{
					return entry;
				}
			}
			throw new InvalidOperationException($"선수의 3D 모델 '{modelId}' 이 목록에 없음");
		}
	}
}
