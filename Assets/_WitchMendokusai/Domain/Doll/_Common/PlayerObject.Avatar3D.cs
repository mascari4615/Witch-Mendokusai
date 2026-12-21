using System;
using UnityEngine;

namespace WitchMendokusai
{
	// 3D 모델 표현 (PlayerAvatar) 쪽 연동. 2D 그림 전용으로 만든 연출 (상태이상, 모자, 대시 잔상, 피격 번쩍임, 큰 포화 뒷모습) 이 3D 에도 나오게 잇는 자리
	public partial class PlayerObject
	{
		private readonly PlayerBodyColors bodyColors = new();
		private PlayerAvatarBody3D body3D;
		private bool isBackFacing;
		private readonly AvatarCameraFade cameraFade = new();

		[Header("Camera Fade")]
		[SerializeField, Tooltip("카메라가 인물 경계 상자에서 이 거리 안으로 들어오면 점무늬로 비우기 시작")] private float cameraFadeStartDistance = 0.7f;
		[SerializeField, Tooltip("이 거리 안에서는 인물을 다 비움")] private float cameraFadeEndDistance = 0.3f;

		/// <summary> 3D 아바타 몸 반응 알림 (승리 등). 아바타의 AvatarReactionDriver 가 받음. 2D 표현이면 받는 쪽이 없음 </summary>
		public event Action<AvatarReaction> OnAvatarReaction = delegate { };

		public void ReactAvatar(AvatarReaction reaction) => OnAvatarReaction(reaction);

		/// <summary> 표현이나 3D 모델이 바뀐 직후 (설정을 바꿔 그 자리에서 다시 입을 때). 모델에 붙은 것 (모자) 을 새 모델에 다시 붙이는 쪽이 받음 </summary>
		public event Action OnAvatarApplied = delegate { };

		/// <summary> 3D 모델이 보이는 표현인지. 투기장 인형 (표현이 프리팹에 고정) 은 false </summary>
		public bool IsAvatar3D => body3D != null;

		// 2D 그림 대신 3D 모델이 보이면 상태이상 표시, 대시 잔상이 모델 렌더러를 씀
		public override IUnitBody3D Body3D => body3D;

		/// <summary> 지금 보이는 3D 모델의 뿌리. 이동 방향으로 도는 쪽이라 멀티플레이 방향 동기가 읽음. 2D 표현이면 null </summary>
		public Transform ModelPivot => avatar != null ? avatar.ModelPivot : null;

		/// <summary>
		/// 3D 모델이 평소 모습인지 (피격 번쩍임, 덮어쓴 표정, 깜빡임 없음). 초상을 찍는 쪽이 이때를 기다림.
		/// 시간이 멈춘 동안 (결과창에서 돌아온 직후) 은 표정 덮개 시간도 멈춰 맞은 얼굴이 남아 있음
		/// </summary>
		public bool IsAvatarAtRest
		{
			get
			{
				if (bodyColors.IsFlashing)
					return false;
				AvatarFace face = avatar != null && avatar.ModelPivot != null ? avatar.ModelPivot.GetComponentInChildren<AvatarFace>() : null;
				return face == null || face.IsAtRest;
			}
		}

		/// <summary> 3D 모델의 모자 자리. 머리 뼈를 못 찾으면 false (이유는 PlayerAvatar 가 로그로 남김) </summary>
		public bool TryGetHatMount(out HatMount mount)
		{
			mount = default;
			return IsAvatar3D && avatar.TryGetHatMount(out mount);
		}

		// 표현이 정해진 직후 한 번. 합성기에 렌더러를 묶고 (투기장 인형은 프리팹의 메시), 3D 면 상태이상 표시 연결을 만듦
		private void BindBodyColors()
		{
			if (avatar == null)
			{
				bodyColors.Bind(MeshParent.GetComponentsInChildren<Renderer>(true));
				return;
			}
			bodyColors.Bind(avatar.Renderers);
			cameraFade.MarkDirty();
			body3D = avatar.Is3D ? new PlayerAvatarBody3D(avatar, bodyColors, headRenderer, transform) : null;
		}

		// 카메라가 가까우면 3D 모델을 점무늬로 비움. 카메라 이동이 끝난 뒤의 값을 쓰려고 LateUpdate 에서
		private void UpdateCameraFade()
		{
			Camera camera = Camera.main;
			if (IsAvatar3D == false || camera == null || avatar.TryGetBounds(out Bounds bounds) == false)
				return;
			cameraFade.Update(avatar.Renderers, bounds, camera.transform.position, cameraFadeStartDistance, cameraFadeEndDistance);
		}

		/// <summary>
		/// 큰 포화 동안 3D 모델이 등 뒤 시점을 향하게 함 (2D 는 SwapHead 로 뒷머리 그림). 훑기 시점이 끝나면 저절로 풀림.
		/// 이동 방향으로 도는 PlayerRotation 보다 늦게 (LateUpdate) 덮어써서 포화 중 방향 입력이 있어도 등을 보임
		/// </summary>
		public void SetBackFacing(bool back) => isBackFacing = back && IsAvatar3D;

		private void LateUpdate()
		{
			UpdateCameraFade();
			if (isBackFacing == false)
				return;
			if (CameraManager.TryGetExistingInstance(out CameraManager cameraManager) == false || cameraManager.IsSweepView == false)
			{
				isBackFacing = false;
				return;
			}
			avatar.ModelPivot.rotation = Quaternion.LookRotation(cameraManager.SweepForward, Vector3.up);
		}
	}
}
