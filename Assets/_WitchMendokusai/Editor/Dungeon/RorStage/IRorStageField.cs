using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 설계도의 높이 함수 공통 꼴. 제어 질감, 굽기, 시험이 지형 종류를 몰라도 되게
	public interface IRorStageField
	{
		RorStageRecipe Recipe { get; }

		float TierHeight(Vector2 point);

		// 가장 영향이 센 경사 하나의 가중치, 높이, 길 위 위치 (0~1)
		float RampWeight(Vector2 point, out float rampHeight, out float along);

		// 높이가 있는 면이면 true. rock 은 바위 질감 비율
		bool TrySurface(Vector2 point, out float height, out float rock);

		float Slope(Vector2 point, float step);

		Rect WorldRect(float margin);
	}

	public static class RorStageField
	{
		public static IRorStageField Create(RorStageRecipe recipe)
		{
			if (recipe.Kind == RorStageKind.Floating)
				return new RorTerrainField(recipe);
			return new RorGridField(recipe);
		}
	}
}
