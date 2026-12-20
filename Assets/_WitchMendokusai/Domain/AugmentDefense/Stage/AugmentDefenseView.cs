using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 시점. 평소에는 안뜰 전체가 HUD 사이에 들어오게 맞추고, 자리를 고르는 동안에는 바로 위로 올라감.
	/// 내려다보기가 끝나면 사용자가 보던 확대와 자리로 돌아감 (리그가 그 값을 그대로 쥐고 있음)
	/// </summary>
	public sealed class AugmentDefenseView
	{
		private readonly AugmentDefenseSettings settings;
		private readonly AugmentDefenseField field;
		private readonly Vector3 center;
		private readonly OverheadContentCameraController rig;
		private Vector2Int fittedScreen;
		private float blend;

		public AugmentDefenseView(AugmentDefenseSettings settings, AugmentDefenseField field, Vector3 center)
		{
			this.settings = settings;
			this.field = field;
			this.center = center;
			if (OverheadContentCameraController.TryGet(ContentCameraMode.AugmentDefense, out rig) == false)
				throw new System.InvalidOperationException("Camera 프리팹에 ContentCameraMode.AugmentDefense vcam 이 없음");
			Fit();
		}

		public void Tick(bool isPlacing, float deltaTime)
		{
			if (fittedScreen != new Vector2Int(Screen.width, Screen.height))
				Fit();
			blend = Mathf.MoveTowards(blend, isPlacing ? 1f : 0f, deltaTime / settings.TopDownSeconds);
			(Vector3 focus, float distance) = Frame(settings.TopDownPitch);
			rig.SetOverride(Mathf.SmoothStep(0f, 1f, blend), focus, distance, settings.TopDownPitch);
		}

		public void Fit()
		{
			fittedScreen = new Vector2Int(Screen.width, Screen.height);
			(Vector3 focus, float distance) = Frame(rig.Pitch);
			rig.SetFocusBounds(center, settings.PanLimit);
			rig.ConfigureZoom(distance / settings.MaxZoom, distance, settings.ZoomPerNotch);
			rig.ResetView(focus, 0f, distance);
		}

		public void Zoom(float notches) => rig.ResetView(rig.Focus, rig.Yaw, rig.Height - (notches * settings.ZoomPerNotch));

		public void Release() => rig.SetOverride(0f, center, rig.Height, settings.TopDownPitch);

		// 전장이 HUD 가 안 가리는 네모 안에 들어오는 거리. 남는 쪽은 둘레 건물이 채움
		private (Vector3 Focus, float Distance) Frame(float pitch)
		{
			float tilt = Mathf.Sin(pitch * Mathf.Deg2Rad);
			float aspect = Screen.width / (float)Screen.height;
			float width = (float)field.Width / settings.UnitsPerMeter;
			float depth = (float)field.Height / settings.UnitsPerMeter * tilt;
			float freeWidth = aspect - settings.MarginLeft - settings.MarginRight;
			float freeHeight = 1f - settings.MarginTop - settings.MarginBottom;
			float span = Mathf.Max(width / freeWidth, depth / freeHeight) * settings.FrameSlack;
			float distance = span / (2f * Mathf.Tan(rig.FieldOfView * Mathf.Deg2Rad / 2f));
			Vector3 shift = new(
				(settings.MarginRight - settings.MarginLeft) / 2f * span,
				0f,
				(settings.MarginTop - settings.MarginBottom) / 2f * span / tilt);
			return (center + shift, distance);
		}
	}
}
