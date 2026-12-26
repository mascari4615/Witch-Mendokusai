using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 3D 아바타 얼굴의 표정을 한 벌 부품 메시의 블렌드셰이프로 만듦. 부품 (눈 층, 입, 눈썹, 주름) 은 갈아 끼우지 않고 키 값만 바뀜
	/// - 표정표는 표정마다 쓸 키 이름 하나 (비우면 기본 얼굴). 표정이 바뀌면 키 값이 expressionSpeed 로 따라감
	/// - 깜빡임은 blink 키. 표정 중 깜빡임은 보정 키 "blink@표정" 에 (표정 값 x 깜빡임 값) 을 더 씀 (굽기의 rig.weights 와 같은 식)
	/// - 눈을 이미 감은 표정 (closedEyeExpressions) 은 깜빡이지 않음
	/// - 감은 눈 표정으로 들어가고 나올 때는 키를 섞지 않음. 뜬 눈과 섞인 중간 모양은 선이 갈라짐. 눈꺼풀을 먼저 감고, 다 감긴 칸에서 표정을 바꾸고, 새 표정이 뜬 눈이면 다시 뜸
	/// - 키가 부품마다 다 있지는 않음 (눈알은 blink 가 없음). blink 키가 어느 부품에도 없으면 오류 (얼굴이 아님)
	/// - 표정 키 (포즈와 blink@포즈 한 쌍) 가 어느 부품에도 없는 표정, 표정표에 없는 표정은 한 번만 경고하고 기본 얼굴. 캐릭터마다 FBX 가 가진 표정 수가 달라도 안 죽음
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
		[SerializeField, Tooltip("몸 렌더러. 꺼져 있으면 부품도 끄고 (1인칭 숨김), 이 렌더러의 색을 부품도 따라감")] private Renderer bodyRenderer;
		[SerializeField, Tooltip("표정표. 표정마다 한 줄 (같은 표정이 두 번이면 오류). 표에 없거나 키가 FBX 에 없는 표정은 기본 얼굴. 기본 값은 표정 이름의 소문자 (DefaultLooks)")]
		private Look[] looks = DefaultLooks();
		[SerializeField, Tooltip("깜빡임 블렌드셰이프 이름. 표정 보정 키는 이 이름 뒤에 @표정")] private string blinkShapeName = "blink";
		[SerializeField, Tooltip("눈을 이미 감은 표정 (호, > <). 깜빡이지 않고, 눈꺼풀이 감긴 칸에서 한 번에 바뀜. 감은 선을 또 감기거나 뜬 눈과 섞으면 선이 찢어짐")] private AvatarExpression[] closedEyeExpressions = Array.Empty<AvatarExpression>();
		[SerializeField, Min(0.1f), Tooltip("표정이 바뀔 때 키 값이 따라가는 빠르기 (초당 0 에서 1 사이 변화량)")] private float expressionSpeed = 8f;
		[SerializeField, Min(0.01f), Tooltip("감은 눈 표정으로 바뀌기 전에 눈꺼풀을 감는 시간 (초)")] private float lidCloseSeconds = 0.06f;
		[SerializeField, Min(0.01f), Tooltip("감은 눈 표정에서 나온 뒤 눈꺼풀을 뜨는 시간 (초)")] private float lidOpenSeconds = 0.1f;

		private readonly Dictionary<AvatarExpression, int> poseByExpression = new();
		private readonly HashSet<string> warned = new();
		private PartShapes[] partShapes;
		private float[] poseWeights;
		private bool[] isClosedPose;
		// 얼굴이 따라가는 표정. 감은 눈 표정으로 바뀔 때는 눈꺼풀이 다 감길 때까지 이전 표정에 머묾
		private int shownPose = -1;
		// 표정을 바꾸려고 감은 정도 (0 이면 안 감음). 저절로 하는 깜빡임과 따로
		private float lidShut;
		private MaterialPropertyBlock bodyBlock;
		private MaterialPropertyBlock partBlock;
		private Color shownTint = Color.white;
		private float shownFade;
		private bool isInitialized;

		public IReadOnlyList<SkinnedMeshRenderer> Parts => parts;

		/// <summary> 얼굴 FBX 의 블렌드셰이프 이름 규칙: 표정 이름의 소문자. 기본 표정 (Neutral) 은 키가 없는 기본 얼굴 </summary>
		public static string DefaultShapeName(AvatarExpression expression) => expression == AvatarExpression.Neutral ? string.Empty : expression.ToString().ToLowerInvariant();

		/// <summary> 표정 열거형 전부에 규칙 이름을 붙인 표. 새 표정이 열거형에 생기면 따라 늘어남 </summary>
		public static Look[] DefaultLooks()
		{
			AvatarExpression[] expressions = (AvatarExpression[])Enum.GetValues(typeof(AvatarExpression));
			Look[] defaults = new Look[expressions.Length];
			for (int index = 0; index < expressions.Length; index++)
				defaults[index] = new Look(expressions[index], DefaultShapeName(expressions[index]));
			return defaults;
		}

		private void Awake() => EnsureInitialized();

		// 애니메이터가 자세를 쓴 뒤에
		private void LateUpdate() => Tick(Time.time, Time.deltaTime);

		/// <summary> 한 프레임. LateUpdate 가 부르고, 시험은 시각을 정해 직접 부름 </summary>
		public void Tick(float now, float deltaTime)
		{
			EnsureInitialized();
			int target = PoseOf(UpdateExpression(now));
			float blink = UpdateBlink(now, true);
			AdvancePose(target, blink, deltaTime);
			for (int pose = 0; pose < poseWeights.Length; pose++)
				poseWeights[pose] = Mathf.MoveTowards(poseWeights[pose], pose == shownPose ? 1f : 0f, expressionSpeed * deltaTime);
			Write(IsClosed(shownPose) ? 0f : Mathf.Max(blink, lidShut));
		}

		private bool IsClosed(int pose) => pose >= 0 && isClosedPose[pose];

		// 따라갈 표정과 눈꺼풀을 한 프레임 옮김. 시간이 멈춰 있으면 얼굴도 그대로
		private void AdvancePose(int target, float blink, float deltaTime)
		{
			if (deltaTime <= 0f)
				return;
			if (target != shownPose && IsClosed(shownPose))
			{
				// 이미 감은 눈이라 바로 바꿈. 새 표정이 뜬 눈이면 감긴 채로 시작해 다음 프레임부터 뜸
				SnapPose(target);
				lidShut = IsClosed(target) ? 0f : 1f;
				// 뜨는 도중에 저절로 하는 깜빡임이 겹치면 눈꺼풀이 떨림
				ScheduleBlink();
				return;
			}
			if (IsClosed(target) && target != shownPose)
			{
				// 다 감긴 칸을 한 번 보인 다음 프레임에 바꿈
				if (lidShut >= 1f)
				{
					SnapPose(target);
					lidShut = 0f;
					ScheduleBlink();
					return;
				}
				// 깜빡이던 중이면 그만큼 감긴 데서 이어 감음
				lidShut = Mathf.MoveTowards(Mathf.Max(lidShut, blink), 1f, deltaTime / lidCloseSeconds);
				return;
			}
			shownPose = target;
			lidShut = Mathf.MoveTowards(lidShut, 0f, deltaTime / lidOpenSeconds);
		}

		private void SnapPose(int target)
		{
			shownPose = target;
			for (int pose = 0; pose < poseWeights.Length; pose++)
				poseWeights[pose] = pose == target ? 1f : 0f;
		}

		/// <summary> 표정과 깜빡임 세기 (0 에서 1) 를 바로 씀. 시험과 화면 확인용이며 다음 Tick 이 덮음 </summary>
		public void Show(AvatarExpression expression, float blink)
		{
			EnsureInitialized();
			SnapPose(PoseOf(expression));
			lidShut = 0f;
			Write(blink);
		}

		// 표정표에 없는 표정은 기본 얼굴 (-1)
		private int PoseOf(AvatarExpression expression)
		{
			if (poseByExpression.TryGetValue(expression, out int pose))
				return pose;
			WarnOnce($"{name}: 표정 {expression} 가 표정표에 없어 기본 얼굴로 둠");
			return -1;
		}

		private void WarnOnce(string message)
		{
			if (warned.Add(message))
				Debug.LogWarning(message);
		}

		private void EnsureInitialized()
		{
			if (isInitialized)
				return;
			if (parts.Length == 0 || bodyRenderer == null)
				throw new InvalidOperationException($"{name}: 얼굴 부품이나 몸 렌더러가 비어 있음");

			List<string> poseNames = new();
			Dictionary<AvatarExpression, int> declaredPose = new();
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
				if (declaredPose.ContainsKey(look.Expression))
					throw new InvalidOperationException($"{name}: 표정 {look.Expression} 가 표정표에 두 번 있음");
				declaredPose.Add(look.Expression, pose);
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
			Require(found, blinkShapeName);
			// 포즈 키와 보정 키 (blink@포즈) 가 한 쌍으로 있어야 쓸 수 있는 표정. 없으면 기본 얼굴
			bool[] usable = new bool[poseNames.Count];
			for (int pose = 0; pose < poseNames.Count; pose++)
			{
				usable[pose] = found.Contains(poseNames[pose]) && found.Contains(blinkShapeName + "@" + poseNames[pose]);
				if (usable[pose] == false)
					WarnOnce($"{name}: 표정 키 '{poseNames[pose]}' 나 '{blinkShapeName}@{poseNames[pose]}' 가 어느 얼굴 부품에도 없어 기본 얼굴로 둠");
			}
			poseByExpression.Clear();
			foreach (KeyValuePair<AvatarExpression, int> declared in declaredPose)
				poseByExpression.Add(declared.Key, declared.Value >= 0 && usable[declared.Value] ? declared.Value : -1);

			poseWeights = new float[poseNames.Count];
			isClosedPose = new bool[poseNames.Count];
			foreach (AvatarExpression expression in closedEyeExpressions)
			{
				if (poseByExpression.TryGetValue(expression, out int pose) && pose >= 0)
					isClosedPose[pose] = true;
			}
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
			Blink = blink;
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
			FollowBody();
		}

		private static void SetWeight(SkinnedMeshRenderer part, int shapeIndex, float weight)
		{
			if (shapeIndex < 0)
				return;
			// 키가 다 적용되는 값은 메시가 정함
			float fullWeight = part.sharedMesh.GetBlendShapeFrameWeight(shapeIndex, part.sharedMesh.GetBlendShapeFrameCount(shapeIndex) - 1);
			part.SetBlendShapeWeight(shapeIndex, weight * fullWeight);
		}

		// 피격 번쩍임, 상태이상, 옷 물들임은 몸 렌더러의 속성 블록에 써짐. 얼굴만 안 물들면 떠 보이므로 같은 색을 씀. 카메라가 가까울 때의 점무늬 비움도 같음
		private void FollowBody()
		{
			float fade = AvatarCameraFade.Read(bodyRenderer, bodyBlock);
			Color tint = bodyBlock.HasColor(BASE_COLOR_ID) ? bodyBlock.GetColor(BASE_COLOR_ID) : Color.white;
			if (tint == shownTint && Mathf.Approximately(fade, shownFade))
				return;
			shownTint = tint;
			shownFade = fade;
			foreach (PartShapes shapes in partShapes)
			{
				shapes.Renderer.GetPropertyBlock(partBlock);
				partBlock.SetColor(BASE_COLOR_ID, tint);
				AvatarCameraFade.Set(partBlock, fade);
				shapes.Renderer.SetPropertyBlock(partBlock);
			}
		}
	}
}
