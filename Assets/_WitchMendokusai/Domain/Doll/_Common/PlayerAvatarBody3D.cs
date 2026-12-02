using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 플레이어 3D 표현의 IUnitBody3D 구현. 상태이상 표시의 기준 자리는 모델 렌더러 경계에서, 몸 물들임은 PlayerBodyColors 로, 둔화 잔상은 AvatarAfterimageDriver 로
	/// - 정렬값은 꺼진 2D 머리 그림 (sortingSource) 의 값을 그대로 써서 표시 그림이 2D 때와 같은 줄에 섬
	/// - 화면 밖이거나 1인칭으로 몸을 숨기면 렌더러가 안 보여서 표시도 같이 사라짐 (2D 의 isVisible 판정과 같은 뜻)
	/// </summary>
	public sealed class PlayerAvatarBody3D : IUnitBody3D
	{
		private readonly PlayerAvatar avatar;
		private readonly PlayerBodyColors colors;
		private readonly SpriteRenderer sortingSource;
		private readonly Transform unitTransform;
		private Vector3 lastTrailPosition;
		private bool hasTrailPosition;

		public PlayerAvatarBody3D(PlayerAvatar avatar, PlayerBodyColors colors, SpriteRenderer sortingSource, Transform unitTransform)
		{
			this.avatar = avatar;
			this.colors = colors;
			this.sortingSource = sortingSource;
			this.unitTransform = unitTransform;
		}

		public IReadOnlyList<Renderer> Renderers => avatar.Renderers;

		public Animator ModelAnimator => avatar.ModelAnimator;

		public bool TryGetFrame(UnitStatusConfig config, out StatusBodyFrame frame)
		{
			frame = default;
			if (avatar.IsAnyVisible() == false || avatar.TryGetBounds(out Bounds bounds) == false)
				return false;
			Vector3 center = bounds.center;
			Vector3 top = new(center.x, bounds.max.y, center.z);
			Vector3 bottom = new(center.x, bounds.min.y, center.z);
			float width = Mathf.Max(bounds.size.x, bounds.size.z) * config.BodyWidthRatio3D;
			frame = new StatusBodyFrame(bounds, unitTransform.position, top, bottom, width, sortingSource.sortingLayerID, sortingSource.sortingOrder);
			return true;
		}

		public void ApplyStatusLook(Color tint, Color rim, UnitStatusConfig config) => colors.SetStatus(tint, rim, config);

		public void ClearStatusLook() => colors.ClearStatus();

		public void EmitTrail(UnitStatusStyle style, UnitStatusConfig config)
		{
			Vector3 position = unitTransform.position;
			bool moved = hasTrailPosition && position != lastTrailPosition;
			lastTrailPosition = position;
			hasTrailPosition = true;
			if (moved == false)
				return;
			Color color = style.Tint;
			color.a = style.GhostAlpha;
			AvatarAfterimageLook look = AvatarAfterimageLook.Fading(color, style.GhostLagSeconds * config.TrailLifeInLags3D, config.TrailMaxParts3D);
			AvatarAfterimageDriver.Instance.Emit(avatar.Renderers, look);
		}
	}
}
