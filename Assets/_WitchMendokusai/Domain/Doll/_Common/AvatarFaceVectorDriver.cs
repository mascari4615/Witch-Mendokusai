using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 3D 아바타 얼굴의 표정을 벡터 부품 메시로 만듦. 눈, 눈썹, 입, 기호는 얼굴에서 띄운 작은 메시 (정점 색 평면) 이고,
	/// 표정표는 표정마다 켤 부품 목록과 눈꺼풀 닫힘 정도를 가짐
	/// - 부품은 시작할 때 전부 끄고 표정에 든 것만 켬 (FBX 는 켜짐 상태를 넘기지 못함)
	/// - 눈꺼풀은 눈 메시의 닫힘 키 (닫힘 0.33, 0.66, 0.85 같은 샘플 모양) 사이를 섞어 만듦. 값은 LateUpdate 에서 씀 (애니메이터가 구운 0 곡선을 매 프레임 쓴 뒤)
	/// - 표정에 눈 메시가 안 들면 (호 모양, X 눈) 깜빡이지 않음
	/// - 몸 렌더러가 꺼지면 (1인칭 숨김) 부품도 같이 끔. 부품은 이 구동자가 켜고 끄므로 몸 렌더러 목록 (PlayerAvatar.Renderers) 에 넣지 말 것
	/// - 얼굴 마스크 판 (눈썹을 앞머리 위로 내는 스텐실 판) 도 이 구동자가 맡음. 마스크가 필요한 부품 (눈썹) 이 켜진 표정이고 몸이 보일 때만 켜고, 시작할 때는 부품처럼 꺼서 PlayerAvatar.Renderers (잔상, 색 합성, 1인칭 숨김 대상) 에 안 들어가게 함
	/// </summary>
	public sealed class AvatarFaceVectorDriver : AvatarFace
	{
		[Serializable]
		public sealed class LidKey
		{
			[field: SerializeField, Tooltip("눈 메시의 블렌드셰이프 이름")] public string ShapeName { get; private set; }
			[field: SerializeField, Range(0.01f, 1f), Tooltip("그 키 100% 일 때 눈꺼풀이 닫힌 정도 (0 이면 활짝 뜸, 1 이면 완전히 감김)")] public float Closure { get; private set; }

			public LidKey(string shapeName, float closure)
			{
				ShapeName = shapeName;
				Closure = closure;
			}
		}

		[Serializable]
		public sealed class Look
		{
			[field: SerializeField] public AvatarExpression Expression { get; private set; }
			[field: SerializeField, Tooltip("이 표정에서 켤 부품. 눈 메시를 넣으면 깜빡임이 켜짐")] public Renderer[] VisibleParts { get; private set; } = Array.Empty<Renderer>();
			[field: SerializeField, Range(0f, 1f), Tooltip("이 표정의 눈꺼풀 닫힘 (눈 메시가 켜진 때만 쓰임)")] public float LidClosure { get; private set; }

			public Look(AvatarExpression expression, Renderer[] visibleParts, float lidClosure)
			{
				Expression = expression;
				VisibleParts = visibleParts;
				LidClosure = lidClosure;
			}
		}

		private sealed class ResolvedLook
		{
			public HashSet<Renderer> Visible;
			public float LidClosure;
			public bool HasEye;
			public bool UsesMask;
		}

		[SerializeField, Tooltip("표정표에 쓰는 모든 부품. 시작할 때 전부 끔")] private Renderer[] parts = Array.Empty<Renderer>();
		[SerializeField, Tooltip("눈 메시 (눈꺼풀 블렌드셰이프가 있는 것). 좌우 둘")] private SkinnedMeshRenderer[] eyes = Array.Empty<SkinnedMeshRenderer>();
		[SerializeField, Tooltip("눈꺼풀 닫힘 키. 닫힘 정도가 작은 것부터")] private LidKey[] lidKeys = Array.Empty<LidKey>();
		[SerializeField, Tooltip("표정표. 중립 (Neutral) 은 필수")] private Look[] looks = Array.Empty<Look>();
		[SerializeField, Tooltip("몸 렌더러. 이게 꺼져 있으면 부품도 끔 (1인칭 숨김)")] private Renderer bodyRenderer;
		[SerializeField, Tooltip("얼굴 마스크 판 (스텐실 값을 쓰는 렌더러). 비우면 마스크를 안 씀. 부품 목록에는 넣지 않음")] private Renderer faceMask;
		[SerializeField, Tooltip("마스크가 있어야 보이는 부품 (눈썹). 이 중 하나라도 켜진 표정에서만 마스크 판을 켬. 부품 목록의 부분집합")] private Renderer[] maskedParts = Array.Empty<Renderer>();
		[SerializeField, Min(1f), Tooltip("표정이 바뀔 때 눈꺼풀이 따라가는 빠르기 (초당 닫힘 정도)")] private float lidSpeed = 6f;

		private readonly Dictionary<AvatarExpression, ResolvedLook> resolvedLooks = new();
		private int[,] shapeIndices;
		private float[] keyClosures;
		private float[] keyWeights;
		private float lidCurrent = float.NaN;
		private AvatarExpression shownExpression;
		private bool shownBody;
		private bool hasShown;
		private bool isInitialized;

		private void Awake()
		{
			if (parts.Length == 0)
				throw new InvalidOperationException($"{name}: 얼굴 부품이 비어 있음");
			HashSet<Renderer> partSet = new();
			foreach (Renderer part in parts)
			{
				if (part == null)
					throw new InvalidOperationException($"{name}: 얼굴 부품 렌더러가 비어 있음");
				partSet.Add(part);
			}
			ResolveLidKeys();
			ResolveMask(partSet);
			foreach (Look look in looks)
			{
				foreach (Renderer visible in look.VisibleParts)
				{
					if (visible == null || partSet.Contains(visible) == false)
						throw new InvalidOperationException($"{name}: 표정 {look.Expression} 의 부품이 부품 목록에 없음");
				}
				ResolvedLook resolved = new() { Visible = new HashSet<Renderer>(look.VisibleParts), LidClosure = look.LidClosure };
				foreach (SkinnedMeshRenderer eye in eyes)
					resolved.HasEye |= resolved.Visible.Contains(eye);
				foreach (Renderer masked in maskedParts)
					resolved.UsesMask |= resolved.Visible.Contains(masked);
				if (resolvedLooks.ContainsKey(look.Expression))
					throw new InvalidOperationException($"{name}: 표정 {look.Expression} 가 표정표에 두 번 있음");
				resolvedLooks.Add(look.Expression, resolved);
			}
			if (resolvedLooks.ContainsKey(AvatarExpression.Neutral) == false)
				throw new InvalidOperationException($"{name}: 중립 표정이 표정표에 없음");
			foreach (Renderer part in parts)
				part.enabled = false;
			if (faceMask != null)
				faceMask.enabled = false;
			isInitialized = true;
			ScheduleBlink();
		}

		private void ResolveMask(HashSet<Renderer> partSet)
		{
			if (faceMask == null)
			{
				if (maskedParts.Length > 0)
					throw new InvalidOperationException($"{name}: 마스크가 필요한 부품이 있는데 얼굴 마스크 판이 비어 있음");
				return;
			}
			if (maskedParts.Length == 0)
				throw new InvalidOperationException($"{name}: 얼굴 마스크 판이 있는데 마스크가 필요한 부품이 비어 있음");
			if (partSet.Contains(faceMask))
				throw new InvalidOperationException($"{name}: 얼굴 마스크 판은 부품 목록에 넣지 않음");
			foreach (Renderer masked in maskedParts)
			{
				if (masked == null || partSet.Contains(masked) == false)
					throw new InvalidOperationException($"{name}: 마스크가 필요한 부품이 부품 목록에 없음");
			}
		}

		private void ResolveLidKeys()
		{
			if (eyes.Length == 0)
				throw new InvalidOperationException($"{name}: 눈 메시가 비어 있음");
			if (lidKeys.Length == 0)
				throw new InvalidOperationException($"{name}: 눈꺼풀 키가 비어 있음");
			keyClosures = new float[lidKeys.Length];
			keyWeights = new float[lidKeys.Length];
			shapeIndices = new int[eyes.Length, lidKeys.Length];
			for (int keyIndex = 0; keyIndex < lidKeys.Length; keyIndex++)
			{
				keyClosures[keyIndex] = lidKeys[keyIndex].Closure;
				if (keyIndex > 0 && keyClosures[keyIndex] <= keyClosures[keyIndex - 1])
					throw new InvalidOperationException($"{name}: 눈꺼풀 키가 닫힘 정도 순서가 아님 ({lidKeys[keyIndex].ShapeName})");
			}
			for (int eyeIndex = 0; eyeIndex < eyes.Length; eyeIndex++)
			{
				SkinnedMeshRenderer eye = eyes[eyeIndex];
				if (eye == null || eye.sharedMesh == null)
					throw new InvalidOperationException($"{name}: 눈 메시 {eyeIndex} 번이 비어 있음");
				for (int keyIndex = 0; keyIndex < lidKeys.Length; keyIndex++)
				{
					int shapeIndex = eye.sharedMesh.GetBlendShapeIndex(lidKeys[keyIndex].ShapeName);
					if (shapeIndex < 0)
						throw new InvalidOperationException($"{name}: 눈 메시 {eye.name} 에 블렌드셰이프 '{lidKeys[keyIndex].ShapeName}' 가 없음");
					shapeIndices[eyeIndex, keyIndex] = shapeIndex;
				}
			}
		}

		/// <summary>
		/// 눈꺼풀 닫힘 정도를 키 가중치로 바꿈. 첫 키 아래는 그 키를 비례로, 키 사이는 이웃한 둘을 섞고, 마지막 키 위는 마지막 키를 그대로 (최대 닫힘이 마지막 키)
		/// </summary>
		public static void ResolveLidWeights(IReadOnlyList<float> keyClosures, float closure, float[] weights)
		{
			Array.Clear(weights, 0, weights.Length);
			if (closure <= 0f)
				return;
			if (closure <= keyClosures[0])
			{
				weights[0] = closure / keyClosures[0];
				return;
			}
			int last = keyClosures.Count - 1;
			if (closure >= keyClosures[last])
			{
				weights[last] = 1f;
				return;
			}
			for (int keyIndex = 0; keyIndex < last; keyIndex++)
			{
				if (closure > keyClosures[keyIndex + 1])
					continue;
				float blend = (closure - keyClosures[keyIndex]) / (keyClosures[keyIndex + 1] - keyClosures[keyIndex]);
				weights[keyIndex] = 1f - blend;
				weights[keyIndex + 1] = blend;
				return;
			}
		}

		private void ApplyVisibility(ResolvedLook look, bool bodyShown)
		{
			foreach (Renderer part in parts)
				part.enabled = bodyShown && look.Visible.Contains(part);
			if (faceMask != null)
				faceMask.enabled = bodyShown && look.UsesMask;
		}

		private void LateUpdate()
		{
			if (isInitialized == false)
				return;
			float now = Time.time;
			AvatarExpression expression = UpdateExpression(now);
			if (resolvedLooks.TryGetValue(expression, out ResolvedLook look) == false)
				throw new InvalidOperationException($"{name}: 표정 {expression} 가 표정표에 없음");

			bool bodyShown = bodyRenderer == null || bodyRenderer.enabled;
			if (hasShown == false || expression != shownExpression || bodyShown != shownBody)
			{
				ApplyVisibility(look, bodyShown);
				shownExpression = expression;
				shownBody = bodyShown;
				hasShown = true;
			}

			float blink = UpdateBlink(now, look.HasEye);
			lidCurrent = float.IsNaN(lidCurrent) ? look.LidClosure : Mathf.MoveTowards(lidCurrent, look.LidClosure, lidSpeed * Time.deltaTime);
			float closure = Mathf.Max(lidCurrent, blink * keyClosures[keyClosures.Length - 1]);
			ResolveLidWeights(keyClosures, closure, keyWeights);
			for (int eyeIndex = 0; eyeIndex < eyes.Length; eyeIndex++)
			{
				if (eyes[eyeIndex].enabled == false)
					continue;
				for (int keyIndex = 0; keyIndex < keyWeights.Length; keyIndex++)
					eyes[eyeIndex].SetBlendShapeWeight(shapeIndices[eyeIndex, keyIndex], keyWeights[keyIndex] * 100f);
			}
		}
	}
}
