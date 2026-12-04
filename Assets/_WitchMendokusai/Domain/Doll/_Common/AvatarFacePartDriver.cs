using System;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 3D 아바타 얼굴의 표정을 부품별 그림 교체로 만듦. 눈, 눈썹, 입은 얼굴에 얹은 작은 별도 메시이고, 표정이 바뀌면 그 메시에 붙은 그림만 바꿔 끼움
	/// - 표정표 (Look) 는 표정마다 부품 순서대로 그림 한 장씩. 깜빡임은 눈 부품만 감은 눈 그림으로 잠깐 덮음
	/// - 그림은 MaterialPropertyBlock 으로 씀 (재질을 복제하지 않음). 다른 구동자 (몸 색, 번쩍임) 의 블록 값은 읽어서 유지
	/// - 표정이 눈을 이미 감았거나 호로 그렸으면 (blinkSuppressExpressions) 깜빡이지 않음
	/// - 부품 렌더러는 처음부터 켜져 있으므로 1인칭 숨김 등 몸 렌더러 목록 (PlayerAvatar.Renderers) 이 같이 끄고 켬
	/// </summary>
	public sealed class AvatarFacePartDriver : AvatarFace
	{
		public enum PartKind
		{
			Eye = 0,
			Brow = 1,
			Mouth = 2,
		}

		[Serializable]
		public sealed class Part
		{
			[field: SerializeField] public Renderer Renderer { get; private set; }
			[field: SerializeField] public PartKind Kind { get; private set; }

			public Part(Renderer renderer, PartKind kind)
			{
				Renderer = renderer;
				Kind = kind;
			}
		}

		[Serializable]
		public sealed class Look
		{
			[field: SerializeField] public AvatarExpression Expression { get; private set; }
			[field: SerializeField, Tooltip("parts 와 같은 순서, 같은 개수")] public Texture2D[] Textures { get; private set; } = Array.Empty<Texture2D>();

			public Look(AvatarExpression expression, Texture2D[] textures)
			{
				Expression = expression;
				Textures = textures;
			}
		}

		[SerializeField, Tooltip("눈, 눈썹, 입 부품 메시와 종류")] private Part[] parts = Array.Empty<Part>();
		[SerializeField, Tooltip("표정마다 부품별 그림. 중립 (Neutral) 은 필수")] private Look[] looks = Array.Empty<Look>();
		[SerializeField, Tooltip("깜빡임 순간의 그림. parts 와 같은 순서, 눈 종류 부품만 쓰임")] private Texture2D[] blinkTextures = Array.Empty<Texture2D>();
		[SerializeField, Tooltip("이 표정이면 깜빡이지 않음 (눈을 이미 감았거나 호를 그림)")] private AvatarExpression[] blinkSuppressExpressions = Array.Empty<AvatarExpression>();
		[SerializeField, Tooltip("그림이 붙은 재질의 텍스처 속성 이름")] private string textureProperty = "_BaseMap";
		[SerializeField, Range(0.05f, 0.95f), Tooltip("깜빡임 세기가 이 값을 넘는 동안 눈을 감은 그림으로 바꿈")] private float blinkClosedThreshold = 0.25f;

		private MaterialPropertyBlock block;
		private Texture2D[] shown;
		private int textureId;
		private bool isInitialized;

		private void Awake()
		{
			if (parts.Length == 0)
				throw new InvalidOperationException($"{name}: 얼굴 부품이 비어 있음");
			foreach (Part part in parts)
			{
				if (part.Renderer == null)
					throw new InvalidOperationException($"{name}: 얼굴 부품 렌더러가 비어 있음");
			}
			if (blinkTextures.Length != parts.Length)
				throw new InvalidOperationException($"{name}: 깜빡임 그림 {blinkTextures.Length} 장이 부품 {parts.Length} 개와 다름");
			bool hasNeutral = false;
			foreach (Look look in looks)
			{
				if (look.Textures.Length != parts.Length)
					throw new InvalidOperationException($"{name}: 표정 {look.Expression} 의 그림 {look.Textures.Length} 장이 부품 {parts.Length} 개와 다름");
				for (int index = 0; index < look.Textures.Length; index++)
				{
					if (look.Textures[index] == null)
						throw new InvalidOperationException($"{name}: 표정 {look.Expression} 의 {index} 번 그림이 비어 있음");
				}
				hasNeutral |= look.Expression == AvatarExpression.Neutral;
			}
			if (hasNeutral == false)
				throw new InvalidOperationException($"{name}: 중립 표정이 표정표에 없음");
			for (int index = 0; index < parts.Length; index++)
			{
				if (parts[index].Kind == PartKind.Eye && blinkTextures[index] == null)
					throw new InvalidOperationException($"{name}: 눈 부품 {index} 번의 깜빡임 그림이 비어 있음");
			}

			block = new MaterialPropertyBlock();
			textureId = Shader.PropertyToID(textureProperty);
			shown = new Texture2D[parts.Length];
			isInitialized = true;
			ScheduleBlink();
		}

		private Look FindLook(AvatarExpression expression)
		{
			foreach (Look look in looks)
			{
				if (look.Expression == expression)
					return look;
			}
			throw new InvalidOperationException($"{name}: 표정 {expression} 가 표정표에 없음");
		}

		private void Show(int partIndex, Texture2D texture)
		{
			if (shown[partIndex] == texture)
				return;
			shown[partIndex] = texture;
			Renderer partRenderer = parts[partIndex].Renderer;
			partRenderer.GetPropertyBlock(block);
			block.SetTexture(textureId, texture);
			partRenderer.SetPropertyBlock(block);
		}

		private void LateUpdate()
		{
			if (isInitialized == false)
				return;
			float now = Time.time;
			AvatarExpression expression = UpdateExpression(now);
			Look look = FindLook(expression);
			float blink = UpdateBlink(now, Array.IndexOf(blinkSuppressExpressions, expression) < 0);
			bool eyesClosed = blink > blinkClosedThreshold;
			for (int index = 0; index < parts.Length; index++)
				Show(index, eyesClosed && parts[index].Kind == PartKind.Eye ? blinkTextures[index] : look.Textures[index]);
		}
	}
}
