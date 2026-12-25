using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 지도 위 표식 하나의 모양, 색, 크기. 지도와 범례가 같은 것을 그려 둘이 어긋나지 않음.
	/// 동그라미는 내 인형과 둥지, 마름모는 마수, 네모는 자리. 흰 테두리는 지킬 곳, 붉은 테두리는 잠든 서식지
	/// </summary>
	public readonly struct TowerDefenseMapMark
	{
		private enum Shape
		{
			Circle = 0,
			Square = 1,
			Diamond = 2,
		}

		// 돌린 네모는 대각선이 길어 같은 크기로 보이게 줄임
		private const float DIAMOND_SIDE = 0.8f;

		private static readonly Color Guarded = new(1f, 1f, 1f, 0.95f);
		private static readonly Color Stopped = new(0.45f, 0.47f, 0.52f, 1f);

		private readonly Shape shape;
		private readonly Color fill;
		private readonly Color outline;
		private readonly float size;

		private TowerDefenseMapMark(Shape shape, Color fill, float size, Color outline = default)
		{
			this.shape = shape;
			this.fill = fill;
			this.size = size;
			this.outline = outline;
		}

		public static TowerDefenseMapMark Core(TowerDefenseStageSO stage) => new(Shape.Circle, stage.CoreTint, 8f, Guarded);
		public static TowerDefenseMapMark Outpost(TowerDefenseStageSO stage) => new(Shape.Square, stage.OutpostTint, 7f, Guarded);
		public static TowerDefenseMapMark Hero(TowerDefenseStageSO stage) => new(Shape.Circle, stage.HeroTint, 6f);
		public static TowerDefenseMapMark Doll(Color tint) => new(Shape.Circle, tint, 5f);
		public static TowerDefenseMapMark StoppedDoll() => new(Shape.Circle, Stopped, 5f);
		public static TowerDefenseMapMark Enemy(Color tint) => new(Shape.Diamond, tint, 5f);
		public static TowerDefenseMapMark Nest(TowerDefenseStageSO stage) => new(Shape.Circle, stage.NestTint, 10f);
		public static TowerDefenseMapMark SleepingLair(TowerDefenseStageSO stage) => new(Shape.Square, stage.LairSleepTint, 8f, stage.EnemyTint);
		public static TowerDefenseMapMark AwakeLair(TowerDefenseStageSO stage) => new(Shape.Square, stage.EnemyTint, 8f);

		/// <summary>땅 그림에 구워진 칸 (금빛 자리, 바위). 범례에서만 그림</summary>
		public static TowerDefenseMapMark Ground(Color color) => new(Shape.Square, color, 3f);

		/// <summary>모양을 입힘. 돌려쓰는 요소라 앞 표식의 값이 남지 않게 전부 다시 씀</summary>
		/// <returns>한 변의 길이. 가운데를 맞출 때 씀</returns>
		public float Draw(VisualElement element, float scale)
		{
			float side = size * scale * (shape == Shape.Diamond ? DIAMOND_SIDE : 1f);
			element.style.width = side;
			element.style.height = side;
			element.style.backgroundColor = fill;
			element.style.rotate = new UnityEngine.UIElements.Rotate(new Angle(shape == Shape.Diamond ? 45f : 0f, AngleUnit.Degree));

			float radius = shape == Shape.Circle ? side * 0.5f : 0f;
			element.style.borderTopLeftRadius = radius;
			element.style.borderTopRightRadius = radius;
			element.style.borderBottomLeftRadius = radius;
			element.style.borderBottomRightRadius = radius;

			float width = outline.a > 0f ? scale : 0f;
			element.style.borderLeftWidth = width;
			element.style.borderRightWidth = width;
			element.style.borderTopWidth = width;
			element.style.borderBottomWidth = width;
			element.style.borderLeftColor = outline;
			element.style.borderRightColor = outline;
			element.style.borderTopColor = outline;
			element.style.borderBottomColor = outline;
			return side;
		}
	}
}
