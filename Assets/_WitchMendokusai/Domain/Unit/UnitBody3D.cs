using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 상태이상 표시 (머리 위 칸, 작은 효과, 별 고리) 의 기준이 되는 몸 자리. 2D 그림은 스프라이트에서, 3D 모델은 렌더러 경계에서 구함
	/// - Top, Bottom: 눈에 보이는 몸의 위 끝과 아래 끝 (월드). Width: 몸 폭. SortPoint: 정렬 기준점 (발밑)
	/// - SortingLayerId, SortingOrder: 표시 그림이 몸과 같은 줄에 서게 하는 정렬값
	/// </summary>
	public readonly struct StatusBodyFrame
	{
		public readonly Bounds Bounds;
		public readonly Vector3 SortPoint;
		public readonly Vector3 Top;
		public readonly Vector3 Bottom;
		public readonly float Width;
		public readonly int SortingLayerId;
		public readonly int SortingOrder;

		public StatusBodyFrame(Bounds bounds, Vector3 sortPoint, Vector3 top, Vector3 bottom, float width, int sortingLayerId, int sortingOrder)
		{
			Bounds = bounds;
			SortPoint = sortPoint;
			Top = top;
			Bottom = bottom;
			Width = width;
			SortingLayerId = sortingLayerId;
			SortingOrder = sortingOrder;
		}
	}

	/// <summary>
	/// 2D 그림 대신 3D 모델로 보이는 유닛 (플레이어 3D 표현) 의 연결 구멍.
	/// 2D 그림 (StatusBodies) 이 꺼져 있어도 상태이상 표시, 몸 물들임, 대시 잔상이 3D 렌더러에 나오게 함. 2D 유닛은 null
	/// </summary>
	public interface IUnitBody3D
	{
		/// <summary> 보이는 3D 렌더러. 1인칭이면 꺼져 있음 </summary>
		IReadOnlyList<Renderer> Renderers { get; }

		/// <summary> 모델의 Animator. 얼음과 기절이 포즈를 멈출 때 씀 </summary>
		Animator ModelAnimator { get; }

		/// <summary> 상태이상 표시의 기준 자리. 화면 밖이나 1인칭이라 안 보이면 false </summary>
		bool TryGetFrame(UnitStatusConfig config, out StatusBodyFrame frame);

		/// <summary> 상태이상 몸 물들임 (알파가 세기) 과 테두리 (알파 0 이면 없음) </summary>
		void ApplyStatusLook(Color tint, Color rim, UnitStatusConfig config);

		void ClearStatusLook();

		/// <summary> 둔화 잔상. 움직였을 때만 지금 모습 복사본 하나를 남김 </summary>
		void EmitTrail(UnitStatusStyle style, UnitStatusConfig config);
	}
}
