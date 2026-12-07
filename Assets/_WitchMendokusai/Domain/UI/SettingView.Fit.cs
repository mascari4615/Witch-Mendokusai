using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 설정창 기준 화면 (USS 1920x1080) 을 안전 영역에 맞추는 배치
	// left, top 을 쓰면 GeometryChangedEvent 가 다시 오므로, 값이 거의 같으면 쓰기 생략으로 되먹임 차단
	// 레이아웃 반올림으로 resolvedStyle 크기가 1919.61 과 1920.02 사이를 오가며 10회 안에 안정되지 않던 문제 정리
	public partial class SettingView
	{
		private static readonly float FIT_TOLERANCE = 0.01f;

		private float appliedFitScale = float.NaN;
		private float appliedFitLeft = float.NaN;
		private float appliedFitTop = float.NaN;

		// USS의 기준 화면을 가로와 세로에 함께 맞추고 남은 공간 중앙에 배치
		private void FitStage()
		{
			if (stage == null)
				return;
			float width = Mathf.Round(stage.resolvedStyle.width);
			float height = Mathf.Round(stage.resolvedStyle.height);
			if (width <= 0f || height <= 0f)
				return;

			float scale = Mathf.Min(safeContent.resolvedStyle.width / width, safeContent.resolvedStyle.height / height);
			float left = (safeContent.resolvedStyle.width - width * scale) * .5f;
			float top = (safeContent.resolvedStyle.height - height * scale) * .5f;
			if (IsSameFit(scale, left, top))
				return;

			appliedFitScale = scale;
			appliedFitLeft = left;
			appliedFitTop = top;
			stage.style.scale = new Scale(new Vector3(scale, scale, 1f));
			stage.style.left = left;
			stage.style.top = top;
		}

		private bool IsSameFit(float scale, float left, float top)
			=> Mathf.Abs(scale - appliedFitScale) < FIT_TOLERANCE * 0.01f
				&& Mathf.Abs(left - appliedFitLeft) < FIT_TOLERANCE
				&& Mathf.Abs(top - appliedFitTop) < FIT_TOLERANCE;
	}
}
