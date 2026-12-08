using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 3D 아바타 얼굴의 표정을 한 벌 부품 메시의 블렌드셰이프로 만듦. 부품 (눈 층, 입, 눈썹, 주름) 은 갈아 끼우지 않고 키 값만 바뀜
	/// - 표정표는 표정마다 쓸 키 이름 하나 (비우면 기본 얼굴). 표정이 바뀌면 키 값이 expressionSpeed 로 따라감
	/// - 깜빡임은 blink 키. 표정 중 깜빡임은 보정 키 "blink@표정" 에 (표정 값 x 깜빡임 값) 을 더 씀 (굽기의 rig.weights 와 같은 식)
	/// - 키가 부품마다 다 있지는 않음 (눈알은 blink 가 없음). 모든 부품에 없는 이름은 오류
	/// - 부품은 프리팹에서 꺼 두고 몸 렌더러를 따라 켬. 그래서 PlayerAvatar.Renderers (1인칭 숨김, 색 합성, 잔상) 에 안 들어가며, 몸의 색 (_BaseColor 속성 블록) 은 여기서 따라 씀
	/// - 눈을 거의 다 감으면 눈알 부품을 끔. 눈구멍 마스크가 닫혀도 곡면을 옆에서 보면 얇은 틈으로 흰자가 비침
	/// </summary>
	public sealed class AvatarFaceShapeDriver : AvatarFace
	{
		[Serializable]
		public sealed class Look
		{
			[field: SerializeField] public AvatarExpression Expression { get; private set; }
			[field: SerializeField, Tooltip("이 표정의 블렌드셰이프 이름. 비우면 기본 얼굴")] public string ShapeName { get; private set; }

			public Look(AvatarExpression expression, string shapeName)
			{
				Expression = expression;
				ShapeName = shapeName;
			}
		}

		private sealed class PartShapes
		{
			public SkinnedMeshRenderer Renderer;
			public int Blink;
			public int[] Pose;
			public int[] BlinkAtPose;
			public bool IsEyeball;
		}

		private static readonly int BASE_COLOR_ID = Shader.PropertyToID("_BaseColor");

		[SerializeField, Tooltip("얼굴 부품 전부 (눈 마스크 포함)")] private SkinnedMeshRenderer[] parts = Array.Empty<SkinnedMeshRenderer>();
		[SerializeField, Tooltip("부품 가운데 눈알 층 (흰자, 홍채, 동공, 하이라이트, 아래 눈꺼풀 선)")] private SkinnedMeshRenderer[] eyeballParts = Array.Empty<SkinnedMeshRenderer>();
		[SerializeField, Range(0.5f, 1f), Tooltip("깜빡임 세기가 이 값 이상이면 눈알 층을 끔")] private float eyesShutBlink = 0.85f;
		[SerializeField, Tooltip("스스로 깜빡이지 않는 표정. 눈물이 흐르는 표정은 감으면 고인 눈물이 눈꺼풀 위에 남음")] private AvatarExpression[] unblinkingExpressions = { AvatarExpression.Sad };
		[SerializeField, Tooltip("몸 렌더러. 꺼져 있으면 부품도 끄고 (1인칭 숨김), 이 렌더러의 색을 부품도 따라감")] private Renderer bodyRenderer;
		[SerializeField, Tooltip("표정표. 모든 표정이 한 번씩 있어야 함. 기쁨, 환희, 아픔은 아직 모양이 없어 기본 얼굴")]
		private Look[] looks =
		{
			new(AvatarExpression.Neutral, string.Empty),
			new(AvatarExpression.Happy, string.Empty),
			new(AvatarExpression.Joy, string.Empty),
			new(AvatarExpression.Determined, "determined"),
			new(AvatarExpression.Hurt, string.Empty),
			new(AvatarExpression.Surprised, "surprised"),
			new(AvatarExpression.Sad, "sad"),
		};
		[SerializeField, Tooltip("깜빡임 블렌드셰이프 이름. 표정 보정 키는 이 이름 뒤에 @표정")] private string blinkShapeName = "blink";
		[SerializeField, Min(0.1f), Tooltip("표정이 바뀔 때 키 값이 따라가는 빠르기 (초당 0 에서 1 사이 변화량)")] private float expressionSpeed = 8f;

		private readonly Dictionary<AvatarExpression, int> poseByExpression = new();
		private PartShapes[] partShapes;
		private float[] poseWeights;
		private MaterialPropertyBlock bodyBlock;
		private MaterialPropertyBlock partBlock;
		private Color shownTint = Color.white;
		private bool isInitialized;

		public IReadOnlyList<SkinnedMeshRenderer> Parts => parts;

		private void Awake() => EnsureInitialized();

		// 애니메이터가 자세를 쓴 뒤에
		private void LateUpdate() => Tick(Time.time, Time.deltaTime);

		/// <summary> 한 프레임. LateUpdate 가 부르고, 시험은 시각을 정해 직접 부름 </summary>
		public void Tick(float now, float deltaTime)
		{
			EnsureInitialized();
			AvatarExpression expression = UpdateExpression(now);
			int target = PoseOf(expression);
			for (int pose = 0; pose < poseWeights.Length; pose++)
				poseWeights[pose] = Mathf.MoveTowards(poseWeights[pose], pose == target ? 1f : 0f, expressionSpeed * deltaTime);
			Write(UpdateBlink(now, Array.IndexOf(unblinkingExpressions, expression) < 0));
		}

		/// <summary> 표정과 깜빡임 세기 (0 에서 1) 를 바로 씀. 시험과 화면 확인용이며 다음 Tick 이 덮음 </summary>
		public void Show(AvatarExpression expression, float blink)
		{
			EnsureInitialized();
			int target = PoseOf(expression);
			for (int pose = 0; pose < poseWeights.Length; pose++)
				poseWeights[pose] = pose == target ? 1f : 0f;
			Write(blink);
		}

		private int PoseOf(AvatarExpression expression)
		{
			if (poseByExpression.TryGetValue(expression, out int pose) == false)
				throw new InvalidOperationException($"{name}: 표정 {expression} 가 표정표에 없음");
			return pose;
		}

		private void EnsureInitialized()
		{
			if (isInitialized)
				return;
			if (parts.Length == 0 || bodyRenderer == null)
				throw new InvalidOperationException($"{name}: 얼굴 부품이나 몸 렌더러가 비어 있음");

			List<string> poseNames = new();
			poseByExpression.Clear();
			foreach (Look look in looks)
			{
				int pose = -1;
				if (string.IsNullOrEmpty(look.ShapeName) == false)
				{
					pose = poseNames.IndexOf(look.ShapeName);
					if (pose < 0)
					{
						pose = poseNames.Count;
						poseNames.Add(look.ShapeName);
					}
				}
				if (poseByExpression.ContainsKey(look.Expression))
					throw new InvalidOperationException($"{name}: 표정 {look.Expression} 가 표정표에 두 번 있음");
				poseByExpression.Add(look.Expression, pose);
			}

			HashSet<string> found = new();
			partShapes = new PartShapes[parts.Length];
			for (int partIndex = 0; partIndex < parts.Length; partIndex++)
			{
				SkinnedMeshRenderer part = parts[partIndex];
				if (part == null || part.sharedMesh == null)
					throw new InvalidOperationException($"{name}: 얼굴 부품 {partIndex} 번이 비어 있음");
				PartShapes shapes = new() { Renderer = part, Blink = Find(part, blinkShapeName, found), Pose = new int[poseNames.Count], BlinkAtPose = new int[poseNames.Count], IsEyeball = Array.IndexOf(eyeballParts, part) >= 0 };
				for (int pose = 0; pose < poseNames.Count; pose++)
				{
					shapes.Pose[pose] = Find(part, poseNames[pose], found);
					shapes.BlinkAtPose[pose] = Find(part, blinkShapeName + "@" + poseNames[pose], found);
				}
				partShapes[partIndex] = shapes;
			}
			foreach (string poseName in poseNames)
			{
				Require(found, poseName);
				Require(found, blinkShapeName + "@" + poseName);
			}
			Require(found, blinkShapeName);

			poseWeights = new float[poseNames.Count];
			bodyBlock = new MaterialPropertyBlock();
			partBlock = new MaterialPropertyBlock();
			isInitialized = true;
			ScheduleBlink();
		}

		private static int Find(SkinnedMeshRenderer part, string shapeName, HashSet<string> found)
		{
			int index = part.sharedMesh.GetBlendShapeIndex(shapeName);
			if (index >= 0)
				found.Add(shapeName);
			return index;
		}

		private void Require(HashSet<string> found, string shapeName)
		{
			if (found.Contains(shapeName) == false)
				throw new InvalidOperationException($"{name}: 어느 얼굴 부품에도 블렌드셰이프 '{shapeName}' 가 없음");
		}

		private void Write(float blink)
		{
			bool shown = bodyRenderer.enabled;
			foreach (PartShapes shapes in partShapes)
			{
				bool partShown = shown && (shapes.IsEyeball == false || blink < eyesShutBlink);
				if (shapes.Renderer.enabled != partShown)
					shapes.Renderer.enabled = partShown;
				SetWeight(shapes.Renderer, shapes.Blink, blink);
				for (int pose = 0; pose < poseWeights.Length; pose++)
				{
					SetWeight(shapes.Renderer, shapes.Pose[pose], poseWeights[pose]);
					SetWeight(shapes.Renderer, shapes.BlinkAtPose[pose], poseWeights[pose] * blink);
				}
			}
			FollowBodyTint();
		}

		private static void SetWeight(SkinnedMeshRenderer part, int shapeIndex, float weight)
		{
			if (shapeIndex < 0)
				return;
			// 키가 다 적용되는 값은 메시가 정함
			float fullWeight = part.sharedMesh.GetBlendShapeFrameWeight(shapeIndex, part.sharedMesh.GetBlendShapeFrameCount(shapeIndex) - 1);
			part.SetBlendShapeWeight(shapeIndex, weight * fullWeight);
		}

		// 피격 번쩍임, 상태이상, 옷 물들임은 몸 렌더러의 속성 블록에 써짐. 얼굴만 안 물들면 떠 보이므로 같은 색을 씀
		private void FollowBodyTint()
		{
			bodyRenderer.GetPropertyBlock(bodyBlock, 0);
			Color tint = bodyBlock.HasColor(BASE_COLOR_ID) ? bodyBlock.GetColor(BASE_COLOR_ID) : Color.white;
			if (tint == shownTint)
				return;
			shownTint = tint;
			foreach (PartShapes shapes in partShapes)
			{
				shapes.Renderer.GetPropertyBlock(partBlock);
				partBlock.SetColor(BASE_COLOR_ID, tint);
				shapes.Renderer.SetPropertyBlock(partBlock);
			}
		}
	}
}
