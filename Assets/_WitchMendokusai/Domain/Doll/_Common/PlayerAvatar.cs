using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 3D 모델의 머리에 모자를 붙일 자리. Parent 아래 로컬 좌표로 모자 아래 끝 가운데 (LocalBottom) 와 모자 가로 길이 (월드) </summary>
	public readonly struct HatMount
	{
		public readonly Transform Parent;
		public readonly Vector3 LocalBottom;
		public readonly float WorldWidth;

		public HatMount(Transform parent, Vector3 localBottom, float worldWidth)
		{
			Parent = parent;
			LocalBottom = localBottom;
			WorldWidth = worldWidth;
		}
	}

	/// <summary>
	/// 플레이어의 겉모습 표현 하나. 3D 모델 (Player 프리팹에 든 욘 또는 갈아 끼운 모델) 이나 2D 그림.
	/// 어느 표현인지는 Apply 로 한 번 정하고, 표현을 보고 갈리는 곳 (회전, 애니메이터, 1인칭 숨김) 은 여기 값을 읽음.
	/// 2D 전용이던 연동은 3D 쪽 짝이 있음: 상태이상 몸 색 (PlayerBodyColors), 상태이상 표시 기준 자리 (PlayerAvatarBody3D),
	/// 모자 (HatMount), 대시 잔상 (AvatarAfterimageDriver), 큰 포화 뒷모습 (PlayerObject.SetBackFacing)
	/// </summary>
	public sealed class PlayerAvatar
	{
		private readonly Transform builtInModel;
		private readonly Transform modelParent;
		private readonly List<Renderer> shownRenderers = new();
		private GameObject mountedModel;
		private PlayerAvatarModels.Entry model;
		private bool hatMountSearched;
		private bool hasHatMount;
		private HatMount hatMount;

		public PlayerAvatar(Transform builtInModel)
		{
			this.builtInModel = builtInModel;
			modelParent = builtInModel.parent;
		}

		/// <summary> 지금 이 표현과 모델이 이미 보이는지. 3D 면 같은 모델 Id 일 때만 true, 2D 면 모델은 상관없음. Apply 전에는 false </summary>
		public bool IsShowing(bool use3D, PlayerAvatarModels.Entry modelEntry)
			=> model != null && Is3D == use3D && (use3D == false || model.Id == modelEntry.Id);

		/// <summary> Apply 로 3D 를 골랐는지. Apply 전에는 false </summary>
		public bool Is3D { get; private set; }

		/// <summary> 지금 모델이 인형 색 (Doll 의 BodyTint) 을 받는지. Apply 전에는 false </summary>
		public bool TakesDollTint => model != null && model.TakesDollTint;

		/// <summary> 이동 방향으로 돌릴 3D 모델 뿌리. 2D 표현이거나 Apply 전에는 null </summary>
		public Transform ModelPivot { get; private set; }

		/// <summary> ModelPivot 의 Animator. 2D 표현이거나 Apply 전에는 null </summary>
		public Animator ModelAnimator { get; private set; }

		/// <summary> 처음부터 보이던 3D 렌더러. 2D 표현이면 빔. 1인칭 숨김이 켜고 끄는 대상이자 색 합성, 잔상, 경계 계산의 대상 </summary>
		public IReadOnlyList<Renderer> Renderers => shownRenderers;

		/// <summary> 표현을 정함. 2D 면 내장 모델도 끔. 3D 면 내장 모델 (IsBuiltIn) 또는 Prefab 을 끼움 </summary>
		public void Apply(bool use3D, PlayerAvatarModels.Entry modelEntry)
		{
			Is3D = use3D;
			model = modelEntry;
			hatMountSearched = false;
			hasHatMount = false;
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

			if (modelEntry.IsBuiltIn)
			{
				builtInModel.gameObject.SetActive(true);
				ModelPivot = builtInModel;
			}
			else
			{
				if (modelEntry.Prefab == null)
					throw new InvalidOperationException($"3D 모델 '{modelEntry.Id}' 에 Prefab 이 없음 (IsBuiltIn 도 꺼져 있음)");
				builtInModel.gameObject.SetActive(false);
				mountedModel = UnityEngine.Object.Instantiate(modelEntry.Prefab, modelParent);
				mountedModel.name = modelEntry.Prefab.name;
				mountedModel.transform.localPosition = modelEntry.Offset;
				mountedModel.transform.localRotation = Quaternion.identity;
				mountedModel.transform.localScale = Vector3.one * modelEntry.Scale;
				ModelPivot = mountedModel.transform;
			}

			ModelAnimator = ModelPivot.GetComponent<Animator>();
			if (ModelAnimator == null)
				throw new InvalidOperationException($"3D 모델 '{modelEntry.Id}' 의 뿌리에 Animator 가 없음");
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

		/// <summary> 보이는 렌더러 경계의 합. 3D 가 아니거나 렌더러가 없으면 false </summary>
		public bool TryGetBounds(out Bounds bounds)
		{
			bounds = default;
			bool found = false;
			foreach (Renderer modelRenderer in shownRenderers)
			{
				if (modelRenderer == null)
					continue;
				if (found)
					bounds.Encapsulate(modelRenderer.bounds);
				else
				{
					bounds = modelRenderer.bounds;
					found = true;
				}
			}
			return found;
		}

		/// <summary> 어느 카메라에든 보이는 렌더러가 하나라도 있는지. 화면 밖이거나 1인칭으로 숨겼으면 false </summary>
		public bool IsAnyVisible()
		{
			foreach (Renderer modelRenderer in shownRenderers)
			{
				if (modelRenderer != null && modelRenderer.isVisible)
					return true;
			}
			return false;
		}

		/// <summary>
		/// 모자를 붙일 자리. 머리 뼈 아래, 머리 위 끝 (렌더러 경계의 위 끝) 에서 모델 키 비율만큼 내린 곳.
		/// 머리 뼈를 못 찾으면 이유를 로그 한 줄 남기고 false (모자를 안 그림). 처음 부를 때 한 번 구해 둠
		/// </summary>
		public bool TryGetHatMount(out HatMount mount)
		{
			if (hatMountSearched == false)
			{
				hatMountSearched = true;
				hasHatMount = BuildHatMount(out hatMount);
			}
			mount = hasHatMount ? hatMount : default;
			return hasHatMount;
		}

		private bool BuildHatMount(out HatMount mount)
		{
			mount = default;
			if (Is3D == false || TryGetBounds(out Bounds bounds) == false)
				return false;
			Transform socket = AvatarHeadSocket.Find(ModelPivot, ModelAnimator, model.HeadBoneName, out string failureReason);
			if (socket == null)
			{
				Debug.LogWarning($"3D 모델 '{model.Id}' 모자를 건너뜀: {failureReason}");
				return false;
			}
			float height = bounds.size.y;
			Vector3 socketPosition = socket.position;
			Vector3 bottomWorld = new(socketPosition.x, bounds.max.y - model.HatSinkRatio * height, socketPosition.z);
			mount = new HatMount(socket, socket.InverseTransformPoint(bottomWorld), model.HatWidthRatio * height);
			return true;
		}
	}
}
