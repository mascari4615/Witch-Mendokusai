using System;
using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> NPC 의 2D 그림을 3D 모델로 바꾸고 플레이어 쪽을 보게 함. 모델과 배율은 PlayerAvatarModels 가 정본 </summary>
	public sealed class NPCModel3D : MonoBehaviour, ITalkFigure
	{
		private NPCObject npcObject;
		private PlayerProvider playerProvider;
		private Transform model;

		/// <summary>머리 뼈. 대화 카메라가 얼굴 높이를 재는 기준</summary>
		public Transform Head { get; private set; }
		public Transform Body => transform;

		public void Mount(NPCObject owner, PlayerProvider provider)
		{
			npcObject = owner;
			playerProvider = provider;
			PlayerAvatarModels.Entry entry = PlayerAvatarModels.Load().Entries.FirstOrDefault(candidate => candidate.Id == owner.Data.AvatarModelId);
			if (entry == null || entry.Prefab == null)
				throw new InvalidOperationException($"NPC '{owner.Data.Name}' 의 3D 모델 '{owner.Data.AvatarModelId}' 이 목록에 없음");

			// 몸 그림만 끔. 머리 위 표시와 발밑 표시는 NPCMarker 쪽이라 남김
			Transform spriteBody = owner.SpriteRenderer.transform;
			foreach (SpriteRenderer sprite in spriteBody.GetComponentsInChildren<SpriteRenderer>(true))
				sprite.enabled = false;

			// 플레이어 전용 반응 (피격, 승리) 은 NPC 에 없음. 꺼진 자리에서 만들어 켜지기 전에 뗌
			GameObject holder = new("Model3D");
			holder.transform.SetParent(owner.transform, false);
			holder.SetActive(false);
			model = Instantiate(entry.Prefab, holder.transform).transform;
			if (model.TryGetComponent(out AvatarReactionDriver reactionDriver))
				DestroyImmediate(reactionDriver);
			holder.SetActive(true);
			model.localPosition = entry.Offset;
			model.localScale = Vector3.one * entry.Scale;
			Head = AvatarHeadSocket.Find(model, model.GetComponentInChildren<Animator>(true), entry.HeadBoneName, out string failureReason);
			if (Head == null)
				throw new InvalidOperationException($"NPC '{owner.Data.Name}' 의 3D 모델 머리 자리 없음: {failureReason}");
		}

		// 표정 구동자가 부품의 enabled 를 켜고 끄므로 다른 스위치를 씀
		public void SetTalkVisible(bool isVisible)
		{
			foreach (Renderer modelRenderer in model.GetComponentsInChildren<Renderer>(true))
				modelRenderer.forceRenderingOff = isVisible == false;
		}

		public void RestoreTalkVisibility() => SetTalkVisible(true);

		private void LateUpdate()
		{
			if (model == null || playerProvider.CurrentObject == null)
				return;
			Vector3 toPlayer = playerProvider.CurrentObject.transform.position - model.position;
			toPlayer.y = 0f;
			if (toPlayer.sqrMagnitude < 0.0001f)
				return;
			float blend = 1f - Mathf.Exp(-Time.deltaTime / npcObject.Data.FacePlayerSmoothTime);
			model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(toPlayer, Vector3.up), blend);
		}
	}
}
