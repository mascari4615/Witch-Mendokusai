using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 캐릭터 하나의 눈물 굽기 결과. 눈물 패치 메시 (Head 뼈 자식) 와 짝을 이루는 숫자
	/// - 눈 모양: 눈 단위 공간 (눈 폭 1, y 아래로) 의 아래 눈꺼풀 선과 윗눈꺼풀 가장자리 (ARC_SAMPLES 개), 홍채, 눈물이 시작하는 자리
	/// - 경로: 머리 표면에 중력을 투영해 따라간 선의 길이와 경사 (GRAVITY_SAMPLES 개). 시간 흐름 (TearTimeline) 의 입력
	/// - 패치 메시 공간의 방향: 눈 좌표의 기울기, 얼굴의 오른쪽, 위, 앞, 빛. 에디터 설정 (AvatarTearSetup) 이 메시에서 맞춰 넣음
	/// 원본은 Blender 굽기 (memo facearch tools/tear_unity_bake.py) 가 쓴 JSON. 손 수정 대신 다시 굽기
	/// </summary>
	[CreateAssetMenu(fileName = "AvatarTearData", menuName = "WM/Avatar/Tear Data")]
	public sealed class AvatarTearData : ScriptableObject
	{
		public const int ARC_SAMPLES = 32;
		public const int GRAVITY_SAMPLES = 64;

		[Header("눈 (눈 단위 공간)")]
		[SerializeField, Tooltip("아래 눈꺼풀 선과 윗눈꺼풀 표본이 덮는 x 범위")] private Vector2 xRange;
		[SerializeField, Tooltip("아래 눈꺼풀 선의 y, xRange 를 고르게 나눈 곳마다")] private float[] lowerLid = new float[ARC_SAMPLES];
		[SerializeField, Tooltip("윗눈꺼풀 가장자리의 y, 같은 x 마다")] private float[] upperLid = new float[ARC_SAMPLES];
		[SerializeField, Tooltip("눈을 감았을 때 윗눈꺼풀 가장자리의 y, 같은 x 마다. 깜빡임 세기만큼 upperLid 에서 여기로 옮겨 씀")] private float[] shutLid = new float[ARC_SAMPLES];
		[SerializeField, Tooltip("홍채 중심 x, y 와 반지름")] private Vector3 iris;
		[SerializeField, Tooltip("눈물이 시작하는 아래 눈꺼풀 위의 점")] private Vector2 anchor;
		[SerializeField, Tooltip("오른쪽 칸 +1, 왼쪽 칸 -1")] private float side = 1f;
		[SerializeField, Min(1e-4f), Tooltip("눈 단위 하나의 길이 (굽기 단위)")] private float unitWidth = 1f;

		[Header("경로 (굽기 단위)")]
		[SerializeField, Min(1e-3f), Tooltip("아래 눈꺼풀에서 턱까지 경로 길이")] private float pathLength = 1f;
		[SerializeField, Tooltip("경로를 고르게 나눈 곳마다 표면 접선 방향 중력 (0 에서 1)")] private float[] gravity = new float[GRAVITY_SAMPLES];

		[Header("패치 메시 공간의 방향 (설정이 메시에서 맞춤)")]
		[SerializeField, Tooltip("메시 방향 한 굽기 단위만큼 움직일 때 눈 x 의 변화")] private Vector3 eyeGradientX;
		[SerializeField, Tooltip("메시 방향 한 굽기 단위만큼 움직일 때 눈 y 의 변화")] private Vector3 eyeGradientY;
		[SerializeField, Tooltip("캐릭터 얼굴의 오른쪽 (보는 사람의 오른쪽), 단위 벡터")] private Vector3 faceRight = Vector3.right;
		[SerializeField, Tooltip("얼굴의 위, 단위 벡터")] private Vector3 faceUp = Vector3.up;
		[SerializeField, Tooltip("얼굴의 앞 (보는 사람 쪽), 단위 벡터")] private Vector3 faceFront = Vector3.forward;
		[SerializeField, Tooltip("빛이 오는 쪽, 얼굴 기준 (오른쪽, 위, 앞). 눈 그림의 하이라이트처럼 왼쪽 위 앞")] private Vector3 lightInFace = new(-0.5f, 0.55f, 0.75f);

		public Vector2 XRange => xRange;
		public float[] LowerLid => lowerLid;
		public float[] UpperLid => upperLid;
		public float[] ShutLid => shutLid;
		public Vector3 Iris => iris;
		public Vector2 Anchor => anchor;
		public float Side => side;
		public float UnitWidth => unitWidth;
		public float PathLength => pathLength;
		public float[] Gravity => gravity;
		public Vector3 EyeGradientX => eyeGradientX;
		public Vector3 EyeGradientY => eyeGradientY;
		public Vector3 FaceRight => faceRight;
		public Vector3 FaceUp => faceUp;
		public Vector3 FaceFront => faceFront;

		/// <summary> 패치 메시 공간의 빛 방향 (단위 벡터) </summary>
		public Vector3 LightDirection => (faceRight * lightInFace.x + faceUp * lightInFace.y + faceFront * lightInFace.z).normalized;

		/// <summary> 표본 수와 범위가 셰이더와 시간 흐름이 기대하는 모양인지. 아니면 이유를 담아 바로 실패 </summary>
		public void Validate()
		{
			if (lowerLid == null || lowerLid.Length != ARC_SAMPLES || upperLid == null || upperLid.Length != ARC_SAMPLES || shutLid == null || shutLid.Length != ARC_SAMPLES)
				throw new InvalidOperationException($"{name}: 눈꺼풀 표본은 {ARC_SAMPLES} 개여야 함");
			bool shutLidBaked = false;
			foreach (float edge in shutLid)
				shutLidBaked |= edge != 0f;
			if (shutLidBaked == false)
				throw new InvalidOperationException($"{name}: 눈 감은 윗선이 구워지지 않음 (눈물 설정을 다시 돌릴 것)");
			if (gravity == null || gravity.Length != GRAVITY_SAMPLES)
				throw new InvalidOperationException($"{name}: 경사 표본은 {GRAVITY_SAMPLES} 개여야 함");
			if (xRange.y <= xRange.x)
				throw new InvalidOperationException($"{name}: 눈 x 범위가 비어 있음 ({xRange})");
			if (eyeGradientX.sqrMagnitude <= 0f || eyeGradientY.sqrMagnitude <= 0f)
				throw new InvalidOperationException($"{name}: 눈 좌표 기울기가 비어 있음 (설정을 다시 돌릴 것)");
		}

#if UNITY_EDITOR
		/// <summary> 에디터 설정 전용: 굽기 JSON 과 메시에서 맞춘 값으로 채움 </summary>
		public void EditorAssign(Vector2 bakedXRange, float[] bakedLowerLid, float[] bakedUpperLid, float[] bakedShutLid, Vector3 bakedIris, Vector2 bakedAnchor, float bakedSide, float bakedUnitWidth,
			float bakedPathLength, float[] bakedGravity, Vector3 fittedEyeGradientX, Vector3 fittedEyeGradientY, Vector3 fittedRight, Vector3 fittedUp, Vector3 fittedFront)
		{
			xRange = bakedXRange;
			lowerLid = bakedLowerLid;
			upperLid = bakedUpperLid;
			shutLid = bakedShutLid;
			iris = bakedIris;
			anchor = bakedAnchor;
			side = bakedSide;
			unitWidth = bakedUnitWidth;
			pathLength = bakedPathLength;
			gravity = bakedGravity;
			eyeGradientX = fittedEyeGradientX;
			eyeGradientY = fittedEyeGradientY;
			faceRight = fittedRight;
			faceUp = fittedUp;
			faceFront = fittedFront;
		}
#endif
	}
}
