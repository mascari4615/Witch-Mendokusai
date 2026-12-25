using UnityEngine;

namespace WitchMendokusai
{
	// 배경 고정, 채움만 화면 왼쪽 끝 기준 축소. 루트 크기는 바 전체 크기 전용
	// - 몬스터 바 판은 Y 180도 돌아 있어 로컬 왼쪽이 화면 오른쪽 (2026-11-07 MOIS2 Play 실측). 카메라 기준으로 끝 선택
	// 비스듬히 보는 시점 (3D) 에서는 머리 위에 서서 카메라를 봄. 위에서 보는 시점 (2D) 은 프리팹대로 발밑에 눕힘
	// 바는 지형, 소품, 다른 몸 위에 늘 그려짐 (HpBarOverlay 재질, 루트의 SortingGroup)
	// 몸이 지형 뒤로 완전히 숨으면 바도 숨김. 몸의 한 군데라도 보이면 바 전체를 그림
	public class HpBarView : MonoBehaviour
	{
		[SerializeField] private Transform fill;
		[SerializeField] private SpriteRenderer fillRenderer;
		[SerializeField] private SpriteRenderer backgroundRenderer;
		[Header("Body cover")]
		[SerializeField, Tooltip("몸을 가리는 것으로 칠 층. 유닛 층은 빼서 다른 몬스터 뒤에서는 바가 보임")] private LayerMask coverMask = 1;
		[SerializeField, Min(0.02f), Tooltip("가림을 다시 재는 간격 (초)")] private float coverCheckInterval = 0.25f;
		[SerializeField, Min(1), Tooltip("이만큼 잇달아 다 가려져야 숨김. 능선에서 깜빡이지 않게")] private int hideAfterChecks = 2;
		[SerializeField, Range(0f, 1f), Tooltip("재는 점을 몸 경계에서 안으로 들이는 비율. 1 이면 경계 끝")] private float coverSampleReach = 0.8f;

		[Header("Stand")]
		[SerializeField, Range(0f, 90f), Tooltip("카메라가 이 각도보다 덜 내려다보면 머리 위에 세움")] private float standBelowPitch = 45f;
		[SerializeField, Min(0f), Tooltip("머리 끝에서 바까지 띄움 (m)")] private float headGap = 0.05f;

		private Vector3 lyingPosition;
		private Quaternion lyingRotation;
		private bool isStanding;
		private float shownRatio = 1f;

		// 몸. 가림을 재고 머리 위 자리를 잡음. 비어 있으면 프리팹 자리에 늘 보임
		private Renderer[] body;
		private float nextCoverCheckTime;
		private int coveredChecks;

		private Vector3 fillBaseScale;
		private Vector3 fillBasePosition;
		private bool cached;

		public void SetRatio(float ratio)
		{
			if (fill == null || fillRenderer == null || fillRenderer.sprite == null || fill.parent == null)
				return;

			CacheBase();
			float clamped = HpBarLayout.Clamp(ratio);
			shownRatio = clamped;
			float fullWidth = fillRenderer.sprite.bounds.size.x * fillRenderer.transform.localScale.x * fillBaseScale.x;
			fill.localScale = new Vector3(fillBaseScale.x * clamped, fillBaseScale.y, fillBaseScale.z);
			float offset = HpBarLayout.FillOffset(clamped, fullWidth) * HpBarLayout.ScreenLeftSign(fill.parent.right, CameraRight());
			fill.localPosition = new Vector3(fillBasePosition.x + offset, fillBasePosition.y, fillBasePosition.z);
		}

		/// <summary> 가림을 잴 몸 렌더러. 몸이 바뀔 때마다 다시 넘김 </summary>
		public void SetBody(Renderer[] bodyRenderers) => body = bodyRenderers;

		private void OnEnable()
		{
			nextCoverCheckTime = 0f;
			// 켜진 직후 첫 판정은 바로 따름. 벽 뒤에서 맞은 몬스터의 바가 잠깐 뜨지 않게
			coveredChecks = hideAfterChecks - 1;
			SetDrawn(true);
		}

		private void LateUpdate()
		{
			if (body == null)
				return;
			FollowView();
			if (Time.unscaledTime < nextCoverCheckTime)
				return;
			// 여러 바가 같은 프레임에 몰리지 않게 흩음
			nextCoverCheckTime = Time.unscaledTime + coverCheckInterval * Random.Range(0.8f, 1.2f);
			coveredChecks = IsBodyCovered() ? Mathf.Min(coveredChecks + 1, hideAfterChecks) : 0;
			SetDrawn(coveredChecks < hideAfterChecks);
		}

		private void OnDisable() => LieDown();

		private void FollowView()
		{
			Camera camera = ViewCameraResolver.Current;
			if (camera == null || TryGetBodyBounds(out Bounds bounds) == false || HpBarLayout.IsStanding(camera.transform.forward, standBelowPitch) == false)
			{
				LieDown();
				return;
			}
			bool wasLying = isStanding == false;
			if (wasLying)
			{
				lyingPosition = transform.localPosition;
				lyingRotation = transform.localRotation;
				isStanding = true;
			}
			Transform view = camera.transform;
			Vector3 head = new(bounds.center.x, bounds.max.y + headGap, bounds.center.z);
			transform.SetPositionAndRotation(head, HpBarLayout.StandingRotation(view.forward, view.up));
			// 누웠을 때와 좌우가 뒤집힐 수 있어 채움의 고정 끝을 다시 잡음
			if (wasLying)
				SetRatio(shownRatio);
		}

		private void LieDown()
		{
			if (isStanding == false)
				return;
			isStanding = false;
			transform.SetLocalPositionAndRotation(lyingPosition, lyingRotation);
			SetRatio(shownRatio);
		}

		// 켜고 끄기 (SetActive) 는 유닛 쪽 규칙이 쥐고 있어 건드리지 않고 그리기만 멈춤
		private void SetDrawn(bool isDrawn)
		{
			fillRenderer.forceRenderingOff = isDrawn == false;
			backgroundRenderer.forceRenderingOff = isDrawn == false;
		}

		private bool IsBodyCovered()
		{
			Camera camera = ViewCameraResolver.Current;
			if (camera == null || TryGetBodyBounds(out Bounds bounds) == false)
				return false;
			Transform view = camera.transform;
			for (int i = 0; i < HpBarCover.SAMPLE_COUNT; i++)
			{
				Vector3 point = HpBarCover.SamplePoint(bounds, view.right, coverSampleReach, i);
				Vector3 eye = HpBarCover.Eye(view.position, view.forward, point, camera.orthographic);
				if (Physics.Linecast(eye, point, coverMask, QueryTriggerInteraction.Ignore) == false)
					return false;
			}
			return true;
		}

		private bool TryGetBodyBounds(out Bounds bounds)
		{
			bounds = default;
			bool found = false;
			foreach (Renderer part in body)
			{
				if (part == null || part.enabled == false)
					continue;
				if (found)
					bounds.Encapsulate(part.bounds);
				else
					bounds = part.bounds;
				found = true;
			}
			return found;
		}

		// 카메라 없는 순간 (씬 전환 중 생성) 은 로컬 왼쪽 기준. 다음 피격 때 다시 계산
		private static Vector3 CameraRight()
		{
			Camera camera = ViewCameraResolver.Current;
			return camera != null ? camera.transform.right : Vector3.right;
		}

		private void CacheBase()
		{
			if (cached)
				return;
			fillBaseScale = fill.localScale;
			fillBasePosition = fill.localPosition;
			cached = true;
		}
	}

	// 몸이 가려졌는지 재는 점. 위, 가운데, 화면 왼쪽과 오른쪽, 아래 순서
	public static class HpBarCover
	{
		public const int SAMPLE_COUNT = 5;

		public static Vector3 SamplePoint(Bounds bounds, Vector3 cameraRight, float reach, int index)
		{
			float side = Mathf.Max(bounds.extents.x, bounds.extents.z) * reach;
			float height = bounds.extents.y * reach;
			return index switch
			{
				0 => bounds.center + Vector3.up * height,
				1 => bounds.center,
				2 => bounds.center - cameraRight * side,
				3 => bounds.center + cameraRight * side,
				_ => bounds.center - Vector3.up * height,
			};
		}

		// 그 점을 보는 시선의 시작. 직교 카메라는 시선이 나란해 점마다 다름
		public static Vector3 Eye(Vector3 cameraPosition, Vector3 cameraForward, Vector3 point, bool isOrthographic)
			=> isOrthographic ? point - cameraForward * Vector3.Dot(point - cameraPosition, cameraForward) : cameraPosition;
	}

	public static class HpBarLayout
	{
		public static bool IsStanding(Vector3 cameraForward, float standBelowPitch) => Mathf.Asin(Mathf.Clamp(-cameraForward.y, -1f, 1f)) * Mathf.Rad2Deg < standBelowPitch;

		// 바는 로컬 XZ 평면에 그려짐. +z 를 화면 위로, +y 를 카메라 쪽으로
		public static Quaternion StandingRotation(Vector3 cameraForward, Vector3 cameraUp) => Quaternion.LookRotation(cameraUp, -cameraForward);

		public static float Clamp(float ratio) => float.IsNaN(ratio) ? 0f : Mathf.Clamp01(ratio);

		// 가운데 기준 크기 변화를 왼쪽 끝 고정으로 바꾸는 이동량
		public static float FillOffset(float ratio, float fullWidth) => -(1f - Clamp(ratio)) * fullWidth * 0.5f;

		// 바의 로컬 +x 가 화면 오른쪽이면 1, 반대면 -1. FillOffset 에 곱해 화면 왼쪽 끝 고정
		public static float ScreenLeftSign(Vector3 barRight, Vector3 cameraRight) => Vector3.Dot(barRight, cameraRight) < 0f ? -1f : 1f;
	}
}
