using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WitchMendokusai
{
	// 몬스터 몸에 붙는 효과 (MonsterBodyFxStyle) 를 그림. MonsterObject 가 켜질 때 스타일을 걸고 종이 바뀌면 다시 걺
	// 프리팹 하나를 여러 종이 나눠 쓰는 풀 몸이라 만든 조각은 재사용
	public sealed class MonsterBodyFx : MonoBehaviour
	{
		private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
		private static readonly int SHAPE_ID = Shader.PropertyToID("_Shape");
		private static readonly int BLOB_ID = Shader.PropertyToID("_Blob");
		// GroundPuff 셰이더의 안쪽 빈 비율. 음수면 가운데까지 참
		private const float FILLED = -1f;
		// 번짐과 바닥은 모든 몸 그림보다 먼저. 거리 정렬에 맡기면 몸을 덮음
		private const int UNDER_BODIES = -1;
		// 투영한 바닥은 전리품 그림 (-2) 보다도 먼저. 그림은 깊이에 없어서 나중에 그리면 그 위에 칠해짐
		private const int GROUND_ORDER = -10;
		private const float GOLDEN = 0.618034f;

		private static Mesh discMesh;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() => discMesh = null;

		private readonly List<SpriteRenderer> pieces = new();
		private MonsterBodyFxStyle style;
		private MeshRenderer glow;
		private MeshRenderer ground;
		private MaterialPropertyBlock properties;
		private float seed;

		public void Show(MonsterBodyFxStyle newStyle)
		{
			style = newStyle;
			seed = Random.value;
			enabled = true;

			if (style.HasGlow && glow == null)
				glow = CreateDisc("BodyGlow", DiscMesh(), UNDER_BODIES);
			SetShown(glow, style.HasGlow);
			if (style.HasGround && ground == null)
				ground = CreateDisc("BodyGround", GroundProjectionMesh.Box, GROUND_ORDER);
			SetShown(ground, style.HasGround);

			int count = style.HasPieces ? style.PieceCount : 0;
			while (pieces.Count < count)
				pieces.Add(CreatePiece(pieces.Count));
			for (int i = 0; i < pieces.Count; i++)
				pieces[i].gameObject.SetActive(i < count);
			LateUpdate();
		}

		public void Hide()
		{
			style = null;
			SetShown(glow, false);
			SetShown(ground, false);
			foreach (SpriteRenderer piece in pieces)
				piece.gameObject.SetActive(false);
			enabled = false;
		}

		private void LateUpdate()
		{
			if (style == null)
				return;
			Camera mainCamera = Camera.main;
			if (mainCamera == null)
				return;
			Transform view = mainCamera.transform;
			float time = Time.time;
			if (style.HasGlow)
			{
				float pulse = 1f - style.GlowPulseDepth * 0.5f * (1f + Mathf.Sin((time * style.GlowPulseRate + seed) * Mathf.PI * 2f));
				// 카메라 쪽으로 반지름만큼 당김. 화면 자리는 같고 아래쪽이 땅에 잘리지 않음
				Vector3 body = transform.position + Vector3.up * style.GlowHeight;
				Vector3 center = body + (view.position - body).normalized * style.GlowRadius;
				DrawDisc(glow, center, view.rotation, style.GlowRadius, style.GlowColor, pulse);
			}
			if (style.HasGround)
				DrawGround();
			if (style.HasPieces)
				DrawPieces(view, time);
		}

		// 바닥 원은 상자로 지형에 투영. 땅이 휜 만큼은 셰이더가 되돌림
		private void DrawGround()
		{
			Vector3 foot = transform.position + Vector3.up * style.GroundLift;
			(float height, float drop) = new GroundBlobBox(style.GroundMaterial).Fit(style.GroundRadius);
			Transform box = ground.transform;
			box.SetPositionAndRotation(foot + Vector3.down * drop, Quaternion.identity);
			float diameter = style.GroundRadius * 2f;
			box.localScale = Vector3.Scale(ComputeSafeInverseScale(box.parent.lossyScale, 1f), new Vector3(diameter, height, diameter));
			ground.sharedMaterial = style.GroundMaterial;
			properties ??= new MaterialPropertyBlock();
			properties.Clear();
			properties.SetColor(COLOR_ID, style.GroundColor);
			properties.SetVector(BLOB_ID, new Vector4(foot.y, style.Softness, 0f, 0f));
			ground.SetPropertyBlock(properties);
		}

		private void DrawDisc(MeshRenderer disc, Vector3 center, Quaternion rotation, float radius, Color color, float alphaScale)
		{
			disc.transform.SetPositionAndRotation(center, rotation);
			SetWorldScale(disc.transform, radius * 2f);
			disc.sharedMaterial = style.DiscMaterial;
			color.a *= alphaScale;
			properties ??= new MaterialPropertyBlock();
			properties.Clear();
			properties.SetColor(COLOR_ID, color);
			properties.SetVector(SHAPE_ID, new Vector4(FILLED, style.Softness, 0f, 0f));
			disc.SetPropertyBlock(properties);
		}

		private void DrawPieces(Transform view, float time)
		{
			float spriteSize = Mathf.Max(0.01f, style.PieceSprite.bounds.size.y);
			for (int i = 0; i < style.PieceCount; i++)
			{
				(int cycle, float progress) = style.PieceCycle(i, time, seed);
				SpriteRenderer piece = pieces[i];
				float alpha = style.PieceAlpha(progress);
				piece.enabled = alpha > 0f;
				if (piece.enabled == false)
					continue;
				// 주기마다 자리를 바꿈. 난수 상태 없이 번호에서 계산
				float across = Mathf.Repeat((cycle * 2 + i) * GOLDEN + seed, 1f) - 0.5f;
				float upward = Mathf.Repeat((cycle * 3 + i * 5) * GOLDEN + seed * 0.5f, 1f);
				Vector3 position = transform.position + view.right * (across * style.PieceArea.x) + view.up * (upward * style.PieceArea.y) - view.forward * style.PieceDepth;
				piece.transform.SetPositionAndRotation(position, view.rotation);
				SetWorldScale(piece.transform, style.PieceSize / spriteSize);
				piece.sprite = style.PieceSprite;
				piece.sharedMaterial = style.PieceMaterial;
				Color color = style.PieceColor;
				color.a *= alpha;
				piece.color = color;
			}
		}

		// 몸 루트 배율이 달라도 효과 크기는 스타일 값 그대로 (0 배율 NaN 방어)
		private static void SetWorldScale(Transform target, float size)
		{
			Vector3 parent = target.parent.lossyScale;
			target.localScale = ComputeSafeInverseScale(parent, size);
		}

		// 부모 배율이 0에 가까워도 무한대나 NaN 없이 안전한 역배율 계산
		public static Vector3 ComputeSafeInverseScale(Vector3 parentScale, float size) => new(
			Mathf.Abs(parentScale.x) > 0.0001f ? size / parentScale.x : 0f,
			Mathf.Abs(parentScale.y) > 0.0001f ? size / parentScale.y : 0f,
			Mathf.Abs(parentScale.z) > 0.0001f ? size / parentScale.z : 0f);

		private MeshRenderer CreateDisc(string discName, Mesh mesh, int sortingOrder)
		{
			GameObject discObject = new(discName);
			discObject.transform.SetParent(transform, false);
			discObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer disc = discObject.AddComponent<MeshRenderer>();
			disc.shadowCastingMode = ShadowCastingMode.Off;
			disc.receiveShadows = false;
			disc.sortingOrder = sortingOrder;
			return disc;
		}

		private SpriteRenderer CreatePiece(int index)
		{
			GameObject pieceObject = new($"BodyPiece {index}");
			pieceObject.transform.SetParent(transform, false);
			SpriteRenderer piece = pieceObject.AddComponent<SpriteRenderer>();
			piece.shadowCastingMode = ShadowCastingMode.Off;
			piece.receiveShadows = false;
			return piece;
		}

		private static void SetShown(MeshRenderer disc, bool shown)
		{
			if (disc != null)
				disc.gameObject.SetActive(shown);
		}

		private static Mesh DiscMesh()
		{
			if (discMesh != null)
				return discMesh;
			discMesh = new Mesh { name = "MonsterBodyFxDisc", hideFlags = HideFlags.HideAndDontSave };
			discMesh.SetVertices(new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) });
			discMesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
			discMesh.SetTriangles(new[] { 0, 2, 1, 2, 3, 1 }, 0);
			discMesh.RecalculateBounds();
			return discMesh;
		}
	}
}
