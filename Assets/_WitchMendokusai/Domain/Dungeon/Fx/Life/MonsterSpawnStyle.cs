using System;
using System.Collections;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 몬스터 등장 연출 한 종류. 몸이 작게 시작해 살짝 넘쳤다가 제 크기로 돌아오고, 발밑에 짧은 먼지 고리
	/// - 곡선의 가로축은 전부 진행도 0 ~ 1
	/// - 몸 크기는 MonsterLifeFx 가 지정한 트랜스폼에만 곱함 (피격 부풀림, 정예 배율이 쓰는 트랜스폼과 다른 것)
	/// - 미리보기 (fx 명령, 우클릭 Preview) 는 PreviewSprite 로 재생
	/// </summary>
	[CreateAssetMenu(fileName = "Spawn_0_New", menuName = "WM/CombatFx/Monster Spawn Style")]
	public class MonsterSpawnStyle : CombatFx, IGroundPuffStyle
	{
		private const string PREVIEW_KEY = "MonsterSpawnPreview";

		[field: Header("몸 튕김")]
		[field: SerializeField, Min(0f), Tooltip("튕김이 끝날 때까지 걸리는 시간 (초). 0 이면 튕김 없음")]
		public float PopSeconds { get; private set; } = 0.26f;
		[SerializeField, Tooltip("가로 배율. 끝 값은 1")]
		private AnimationCurve widthCurve = new(new Keyframe(0f, 0.6f), new Keyframe(0.45f, 1.1f), new Keyframe(1f, 1f));
		[SerializeField, Tooltip("세로 배율. 끝 값은 1")]
		private AnimationCurve heightCurve = new(new Keyframe(0f, 0.6f), new Keyframe(0.45f, 1.1f), new Keyframe(1f, 1f));

		[field: Header("몸 높이 움직임")]
		[field: SerializeField, Tooltip("몸 높이 오프셋 (월드 단위). 가로축은 진행도 (PopSeconds 동안), 끝 값은 0. 음수는 땅 속에서 솟음, 양수는 위에서 내려옴")]
		public AnimationCurve OffsetYCurve { get; private set; } = AnimationCurve.Constant(0f, 1f, 0f);

		[field: Header("입자")]
		[field: SerializeField, Tooltip("등장 순간에 터뜨리는 입자 묶음들. 비우면 입자 없음")]
		public SpawnParticleBurst[] Bursts { get; private set; } = Array.Empty<SpawnParticleBurst>();

		[field: Header("발밑 먼지 고리")]
		[field: SerializeField, Tooltip("고리를 그릴 재질 (WM/GroundPuff 셰이더). 비우면 고리 없음")]
		public Material PuffMaterial { get; private set; }
		[field: SerializeField, Min(0.01f), Tooltip("고리가 사라질 때까지 걸리는 시간 (초)")]
		public float PuffSeconds { get; private set; } = 0.32f;
		[field: SerializeField, Min(1), Tooltip("동시에 떠 있을 수 있는 고리 수. 넘으면 새 고리는 생략")]
		public int MaxPuffs { get; private set; } = 32;
		[field: SerializeField, Min(0f), Tooltip("고리의 최대 반지름 (월드 단위)")]
		public float PuffRadius { get; private set; } = 0.9f;
		[field: SerializeField, Tooltip("반지름 비율. 1 이면 PuffRadius")]
		public AnimationCurve PuffRadiusCurve { get; private set; } = AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1f);
		[field: SerializeField, Tooltip("가운데 빈 정도. 0 꽉 찬 원판, 1 에 가까울수록 가는 고리")]
		public AnimationCurve PuffHollowCurve { get; private set; } = AnimationCurve.Linear(0f, 0f, 1f, 0.8f);
		[field: SerializeField, Tooltip("투명도 비율")]
		public AnimationCurve PuffAlphaCurve { get; private set; } = AnimationCurve.Linear(0f, 1f, 1f, 0f);
		[field: SerializeField, Tooltip("고리 색. 알파는 최대 진하기")]
		public Color PuffColor { get; private set; } = new(1f, 0.98f, 0.92f, 0.7f);
		[field: SerializeField, Range(0.01f, 1f), Tooltip("고리 가장자리의 부드러움")]
		public float PuffSoftness { get; private set; } = 0.25f;
		[field: SerializeField, Tooltip("바닥에서 띄우는 높이. 바닥과 겹쳐 깜빡이지 않게")]
		public float PuffGroundOffset { get; private set; } = 0.03f;

		[field: Header("솟는 빛기둥")]
		[field: SerializeField, Tooltip("기둥을 그릴 재질 (WM/SpawnBeam 셰이더). 비우면 기둥 없음")]
		public Material BeamMaterial { get; private set; }
		[field: SerializeField, Min(0.01f), Tooltip("기둥이 사라질 때까지 걸리는 시간 (초)")]
		public float BeamSeconds { get; private set; } = 0.7f;
		[field: SerializeField, Min(1), Tooltip("동시에 떠 있을 수 있는 기둥 수. 넘으면 새 기둥은 생략")]
		public int MaxBeams { get; private set; } = 24;
		[field: SerializeField, Min(0f), Tooltip("기둥 반지름 (월드 단위)")]
		public float BeamRadius { get; private set; } = 0.55f;
		[field: SerializeField, Min(0f), Tooltip("기둥 높이 (월드 단위). 큰 몸은 배율만큼 더 높음")]
		public float BeamHeight { get; private set; } = 3.4f;
		[field: SerializeField, Min(0f), Tooltip("기둥 아래 끝을 땅속에 묻는 깊이. 경사에서 기둥이 뜨지 않게")]
		public float BeamSink { get; private set; } = 0.35f;
		[field: SerializeField, ColorUsage(true, true), Tooltip("기둥 색 (HDR). 알파는 최대 진하기")]
		public Color BeamColor { get; private set; } = new(0.55f, 1.1f, 1.6f, 0.6f);
		[field: SerializeField, Tooltip("자란 높이 비율. 가로축은 진행도")]
		public AnimationCurve BeamHeightCurve { get; private set; } = new(new Keyframe(0f, 0f, 0f, 6f), new Keyframe(0.3f, 1f, 0.3f, 0.3f), new Keyframe(1f, 1f));
		[field: SerializeField, Tooltip("반지름 비율. 끝으로 갈수록 가늘어짐")]
		public AnimationCurve BeamRadiusCurve { get; private set; } = new(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.25f));
		[field: SerializeField, Tooltip("투명도 비율")]
		public AnimationCurve BeamAlphaCurve { get; private set; } = new(new Keyframe(0f, 0f, 0f, 8f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f));
		[field: SerializeField, Tooltip("밝은 띠의 높이 위치 (0 바닥, 1 꼭대기). 올라가며 높이를 보여 줌")]
		public AnimationCurve BeamBandCurve { get; private set; } = AnimationCurve.EaseInOut(0f, 0f, 0.8f, 1.1f);
		[field: SerializeField, Min(0.1f), Tooltip("위로 갈수록 옅어지는 정도. 클수록 아래만 진함")]
		public float BeamFadePower { get; private set; } = 1.4f;
		[field: SerializeField, Min(0.01f), Tooltip("밝은 띠 두께 (기둥 높이에 대한 비율)")]
		public float BeamBandWidth { get; private set; } = 0.1f;
		[field: SerializeField, Min(0f), Tooltip("밝은 띠 세기")]
		public float BeamBandStrength { get; private set; } = 0.9f;

		[Header("미리보기")]
		[SerializeField, Tooltip("미리보기에서 튕길 그림")] private Sprite previewSprite;
		[SerializeField, Min(0.01f), Tooltip("미리보기 그림 크기 배율")] private float previewSize = 1f;
		[SerializeField, Min(0f), Tooltip("튕김이 끝난 뒤 미리보기 그림이 남는 시간 (초)")] private float previewHoldSeconds = 0.6f;

		/// <summary> 진행도 (0 ~ 1) 의 몸 크기 배율. 기준 크기에 곱해 씀 </summary>
		public Vector3 EvaluatePop(float progress)
		{
			float width = widthCurve.Evaluate(progress);
			return new Vector3(width, heightCurve.Evaluate(progress), width);
		}

		/// <summary> 진행도 (0 ~ 1) 의 몸 높이 오프셋. 팝 대상의 기준 위치에 더해 씀 </summary>
		public float EvaluateOffsetY(float progress) => OffsetYCurve.Evaluate(progress);

		/// <summary> 입자 묶음 재생. 묶음이 없으면 생략 </summary>
		public void PlayBursts(Vector3 groundPosition, float sizeMultiplier)
		{
			if (Bursts.Length > 0)
				MonsterLifeFxDriver.Instance.AddBursts(groundPosition, this, sizeMultiplier);
		}

		/// <summary> 발밑 고리만 재생. 상한을 넘었거나 재질이 비었으면 생략 </summary>
		public void PlayPuff(Vector3 groundPosition, float sizeMultiplier)
		{
			if (PuffMaterial != null)
				MonsterLifeFxDriver.Instance.AddPuff(groundPosition, this, sizeMultiplier);
		}

		/// <summary> 땅에서 솟는 빛기둥 재생. 상한을 넘었거나 재질이 비었으면 생략 </summary>
		public void PlayBeam(Vector3 groundPosition, float sizeMultiplier)
		{
			if (BeamMaterial != null)
				MonsterLifeFxDriver.Instance.AddBeam(groundPosition, this, sizeMultiplier);
		}

		/// <summary> 미리보기. 플레이어 앞 Radius 거리에 PreviewSprite 를 세우고 튕김 </summary>
		// 미리보기 전용. 플레이어 뒤에 가려지지 않게 카메라 기준 오른쪽에 놓음 (실제 몬스터는 MonsterLifeFx 경로)
		private static Vector3 PreviewSide()
		{
			Vector3 side = Camera.main.transform.right;
			side.y = 0f;
			return side.normalized;
		}

		protected override Action Play(CombatFxRunner runner, CombatFxContext context)
		{
			Vector3 position = context.Position + PreviewSide() * context.Radius;
			MonsterLifeFxDriver driver = MonsterLifeFxDriver.Instance;
			int puffId = PuffMaterial != null ? driver.AddPuff(position, this, previewSize) : MonsterLifeFxDriver.NONE;
			PlayBeam(position, previewSize);
			PlayBursts(position, previewSize);

			GameObject body = runner.Rent(PREVIEW_KEY, CreatePreviewBody);
			body.GetComponent<SpriteRenderer>().sprite = previewSprite;
			body.transform.SetPositionAndRotation(position, Camera.main.transform.rotation);

			return runner.Run(PreviewRoutine(body.transform), () =>
			{
				runner.Return(PREVIEW_KEY, body);
				if (driver != null)
					driver.StopPuff(puffId);
			});
		}

		private static GameObject CreatePreviewBody()
		{
			GameObject body = new(PREVIEW_KEY);
			body.AddComponent<SpriteRenderer>();
			return body;
		}

		private IEnumerator PreviewRoutine(Transform body)
		{
			Vector3 baseScale = Vector3.one * previewSize;
			Vector3 basePosition = body.position;
			float elapsed = 0f;
			while (elapsed < PopSeconds)
			{
				body.localScale = Vector3.Scale(baseScale, EvaluatePop(elapsed / PopSeconds));
				body.position = basePosition + Vector3.up * EvaluateOffsetY(elapsed / PopSeconds) * previewSize;
				yield return null;
				elapsed += Time.deltaTime;
			}
			body.localScale = baseScale;
			body.position = basePosition;
			yield return new WaitForSeconds(previewHoldSeconds);
		}
	}
}
