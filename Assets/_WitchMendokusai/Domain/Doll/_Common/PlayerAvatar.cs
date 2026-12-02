using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 플레이어의 겉모습 표현 하나. 3D 모델 (Player 프리팹에 든 욘 또는 갈아 끼운 모델) 이나 2D 그림.
	/// 어느 표현인지는 Apply 로 한 번 정하고, 표현을 보고 갈리는 곳 (회전, 애니메이터, 1인칭 숨김) 은 여기 값을 읽음.
	/// 2D 전용 연동 (모자, 잔상, 상태이상, 피격 번쩍임) 은 2D 묶음이 꺼지면 그림이 없어 조용히 비고, 3D 쪽 대응은 아직 없음
	/// </summary>
	public sealed class PlayerAvatar
	{
		private readonly Transform builtInModel;
		private readonly Transform modelParent;
		private readonly List<Renderer> shownRenderers = new();
		private GameObject mountedModel;

		public PlayerAvatar(Transform builtInModel)
		{
			this.builtInModel = builtInModel;
			modelParent = builtInModel.parent;
		}

		/// <summary> Apply 로 3D 를 골랐는지. Apply 전에는 false </summary>
		public bool Is3D { get; private set; }

		/// <summary> 이동 방향으로 돌릴 3D 모델 뿌리. 2D 표현이거나 Apply 전에는 null </summary>
		public Transform ModelPivot { get; private set; }

		/// <summary> ModelPivot 의 Animator. 2D 표현이거나 Apply 전에는 null </summary>
		public Animator ModelAnimator { get; private set; }

		/// <summary> 표현을 정함. 2D 면 내장 모델도 끔. 3D 면 내장 모델 (IsBuiltIn) 또는 Prefab 을 끼움 </summary>
		public void Apply(bool use3D, PlayerAvatarModels.Entry model)
		{
			Is3D = use3D;
			shownRenderers.Clear();
			if (mountedModel != null)
				UnityEngine.Object.Destroy(mountedModel);
			mountedModel = null;
			ModelPivot = null;
			ModelAnimator = null;

			if (use3D == false)
			{
				builtInModel.gameObject.SetActive(false);
				return;
			}

			if (model.IsBuiltIn)
			{
				builtInModel.gameObject.SetActive(true);
				ModelPivot = builtInModel;
			}
			else
			{
				if (model.Prefab == null)
					throw new InvalidOperationException($"3D 모델 '{model.Id}' 에 Prefab 이 없음 (IsBuiltIn 도 꺼져 있음)");
				builtInModel.gameObject.SetActive(false);
				mountedModel = UnityEngine.Object.Instantiate(model.Prefab, modelParent);
				mountedModel.name = model.Prefab.name;
				mountedModel.transform.localPosition = model.Offset;
				mountedModel.transform.localRotation = Quaternion.identity;
				mountedModel.transform.localScale = Vector3.one * model.Scale;
				ModelPivot = mountedModel.transform;
			}

			ModelAnimator = ModelPivot.GetComponent<Animator>();
			if (ModelAnimator == null)
				throw new InvalidOperationException($"3D 모델 '{model.Id}' 의 뿌리에 Animator 가 없음");
			// 처음부터 꺼져 있던 렌더러 (숨겨 둔 부품) 는 1인칭 숨김이 켜지 않게 빼 둠
			foreach (Renderer modelRenderer in ModelPivot.GetComponentsInChildren<Renderer>(true))
			{
				if (modelRenderer.enabled)
					shownRenderers.Add(modelRenderer);
			}
		}

		/// <summary> 1인칭이면 자기 몸을 숨김. 3D 모델만 (2D 그림은 PlayerObject 가 따로) </summary>
		public void SetSelfVisible(bool visible)
		{
			foreach (Renderer modelRenderer in shownRenderers)
				modelRenderer.enabled = visible;
		}
	}
}
