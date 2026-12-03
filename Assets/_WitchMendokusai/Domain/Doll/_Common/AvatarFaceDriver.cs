using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary> 3D 아바타 얼굴이 짓는 표정. 모양은 AvatarFaceDriver 의 표정표 (프리팹에 든 값) 가 정함 </summary>
	public enum AvatarExpression
	{
		Neutral = 0,
		Happy = 1,
		Joy = 2,
		Determined = 3,
		Hurt = 4,
		Surprised = 5,
		Sad = 6,
	}

	/// <summary>
	/// 3D 아바타의 얼굴 표정. 텍스처를 바꾸지 않고, 그림으로 칠한 얼굴 위에 덮는 눈, 눈썹, 입 메시 (블렌드셰이프) 를 켜서 표정을 만듦
	/// - 기본 표정 (Neutral) 은 덮개를 전부 꺼서 칠한 얼굴이 그대로 보임. 표정이 있거나 눈 깜빡임 순간에만 해당 덮개가 켜짐
	/// - 표정표는 표정마다 (블렌드셰이프 이름, 값) 목록. 이름이 어느 덮개 메시에 있는지는 Awake 에서 찾아 묶음 (없는 이름이면 바로 오류)
	/// - 값은 LateUpdate 에서 씀 (Animator 가 쓴 뒤). 몸 렌더러가 꺼지면 (1인칭 숨김) 덮개도 같이 꺼서 얼굴만 떠 있지 않게 함
	/// </summary>
	public sealed class AvatarFaceDriver : MonoBehaviour
	{
		[Serializable]
		public sealed class ShapeWeight
		{
			[field: SerializeField, Tooltip("블렌드셰이프 이름 (덮개 메시 중 하나에 있어야 함)")] public string ShapeName { get; private set; }
			[field: SerializeField, Range(0f, 1f)] public float Weight { get; private set; } = 1f;

			public ShapeWeight(string shapeName, float weight)
			{
				ShapeName = shapeName;
				Weight = weight;
			}
		}

		[Serializable]
		public sealed class Preset
		{
			[field: SerializeField] public AvatarExpression Expression { get; private set; }
			[field: SerializeField] public ShapeWeight[] Weights { get; private set; } = Array.Empty<ShapeWeight>();

			public Preset(AvatarExpression expression, params ShapeWeight[] weights)
			{
				Expression = expression;
				Weights = weights;
			}
		}

		private sealed class Channel
		{
			public SkinnedMeshRenderer Renderer;
			public float[] Current;
			public float[] Target;
			public float[] Resolved;
		}

		[SerializeField, Tooltip("눈, 눈썹, 입 덮개 메시. 처음에는 전부 꺼져 있어야 함")] private SkinnedMeshRenderer[] overlays = Array.Empty<SkinnedMeshRenderer>();
		[SerializeField, Tooltip("몸 렌더러. 이게 꺼져 있으면 덮개도 끔 (1인칭 숨김)")] private Renderer bodyRenderer;
		[SerializeField] private Preset[] presets = Array.Empty<Preset>();
		[SerializeField, Tooltip("눈 감김 블렌드셰이프 이름. 깜빡임이 이 값을 올림")] private string blinkShapeName = "Eye_Closed";
		[SerializeField, Tooltip("표정이 이 이름 중 하나를 쓰면 깜빡이지 않음 (이미 눈이 감겼거나 호를 그림)")] private string[] blinkSuppressShapeNames = Array.Empty<string>();
		[SerializeField, Min(0.1f)] private float blinkIntervalMinSeconds = 2.5f;
		[SerializeField, Min(0.1f)] private float blinkIntervalMaxSeconds = 5f;
		[SerializeField, Min(0.02f)] private float blinkDurationSeconds = 0.14f;
		[SerializeField, Min(1f), Tooltip("표정이 바뀔 때 값이 따라가는 빠르기 (초당)")] private float weightSpeed = 14f;
		[SerializeField, Range(0.001f, 0.2f), Tooltip("이 값보다 작으면 덮개를 끔")] private float visibleThreshold = 0.02f;

		private readonly List<Channel> channels = new();
		private readonly Dictionary<string, (int channel, int shape)> shapeLookup = new();
		private AvatarExpression baseExpression = AvatarExpression.Neutral;
		private AvatarExpression activeExpression = AvatarExpression.Neutral;
		private float flashUntil;
		private float nextBlinkTime;
		private float blinkStartTime;
		private bool isBlinking;
		private bool isInitialized;

		public AvatarExpression Current => activeExpression;

		private void Awake()
		{
			foreach (SkinnedMeshRenderer overlay in overlays)
			{
				int blendShapeCount = overlay.sharedMesh.blendShapeCount;
				Channel channel = new() { Renderer = overlay, Current = new float[blendShapeCount], Target = new float[blendShapeCount], Resolved = new float[blendShapeCount] };
				int channelIndex = channels.Count;
				channels.Add(channel);
				for (int shapeIndex = 0; shapeIndex < blendShapeCount; shapeIndex++)
					shapeLookup[overlay.sharedMesh.GetBlendShapeName(shapeIndex)] = (channelIndex, shapeIndex);
				overlay.enabled = false;
			}
			if (shapeLookup.ContainsKey(blinkShapeName) == false)
				throw new InvalidOperationException($"{name}: 깜빡임 블렌드셰이프 '{blinkShapeName}' 가 덮개 메시에 없음");
			foreach (Preset preset in presets)
			{
				foreach (ShapeWeight weight in preset.Weights)
				{
					if (shapeLookup.ContainsKey(weight.ShapeName) == false)
						throw new InvalidOperationException($"{name}: 표정 {preset.Expression} 의 블렌드셰이프 '{weight.ShapeName}' 가 덮개 메시에 없음");
				}
			}
			isInitialized = true;
			ScheduleBlink();
		}

		/// <summary> 평소 표정. Flash 가 끝나면 이 표정으로 돌아옴 </summary>
		public void SetBaseExpression(AvatarExpression expression)
		{
			baseExpression = expression;
			if (Time.time >= flashUntil)
				activeExpression = expression;
		}

		/// <summary> 정해진 시간만 표정을 덮어씀. 끝나면 평소 표정 </summary>
		public void Flash(AvatarExpression expression, float seconds)
		{
			activeExpression = expression;
			flashUntil = Time.time + seconds;
		}

		private void ScheduleBlink() => nextBlinkTime = Time.time + UnityEngine.Random.Range(blinkIntervalMinSeconds, blinkIntervalMaxSeconds);

		private bool TryFindPreset(AvatarExpression expression, out Preset found)
		{
			foreach (Preset preset in presets)
			{
				if (preset.Expression == expression)
				{
					found = preset;
					return true;
				}
			}
			found = null;
			return false;
		}

		private bool SuppressesBlink(Preset preset)
		{
			foreach (ShapeWeight weight in preset.Weights)
			{
				if (weight.Weight > 0f && Array.IndexOf(blinkSuppressShapeNames, weight.ShapeName) >= 0)
					return true;
			}
			return false;
		}

		private void LateUpdate()
		{
			if (isInitialized == false)
				return;
			float now = Time.time;
			if (activeExpression != baseExpression && now >= flashUntil)
				activeExpression = baseExpression;

			foreach (Channel channel in channels)
				Array.Clear(channel.Target, 0, channel.Target.Length);
			bool blinkAllowed = true;
			if (TryFindPreset(activeExpression, out Preset preset))
			{
				foreach (ShapeWeight weight in preset.Weights)
				{
					(int channel, int shape) slot = shapeLookup[weight.ShapeName];
					channels[slot.channel].Target[slot.shape] = weight.Weight;
				}
				blinkAllowed = SuppressesBlink(preset) == false;
			}
			else if (activeExpression != AvatarExpression.Neutral)
				throw new InvalidOperationException($"{name}: 표정 {activeExpression} 가 표정표에 없음");

			float blink = 0f;
			if (isBlinking == false && blinkAllowed && now >= nextBlinkTime)
			{
				isBlinking = true;
				blinkStartTime = now;
			}
			if (isBlinking)
			{
				float progress = (now - blinkStartTime) / blinkDurationSeconds;
				if (progress >= 1f)
				{
					isBlinking = false;
					ScheduleBlink();
				}
				else
					blink = 1f - Mathf.Abs(progress * 2f - 1f);
			}

			bool bodyShown = bodyRenderer == null || bodyRenderer.enabled;
			(int blinkChannel, int blinkShape) blinkSlot = shapeLookup[blinkShapeName];
			float step = weightSpeed * Time.deltaTime;
			for (int channelIndex = 0; channelIndex < channels.Count; channelIndex++)
			{
				Channel channel = channels[channelIndex];
				float strongest = 0f;
				for (int shapeIndex = 0; shapeIndex < channel.Current.Length; shapeIndex++)
				{
					channel.Current[shapeIndex] = Mathf.MoveTowards(channel.Current[shapeIndex], channel.Target[shapeIndex], step);
					float resolved = channel.Current[shapeIndex];
					if (channelIndex == blinkSlot.blinkChannel)
						resolved = shapeIndex == blinkSlot.blinkShape ? Mathf.Max(resolved, blink) : resolved * (1f - blink);
					channel.Resolved[shapeIndex] = resolved;
					strongest = Mathf.Max(strongest, resolved);
				}
				channel.Renderer.enabled = bodyShown && strongest > visibleThreshold;
				if (channel.Renderer.enabled == false)
					continue;
				for (int shapeIndex = 0; shapeIndex < channel.Resolved.Length; shapeIndex++)
					channel.Renderer.SetBlendShapeWeight(shapeIndex, channel.Resolved[shapeIndex] * 100f);
			}
		}
	}
}
