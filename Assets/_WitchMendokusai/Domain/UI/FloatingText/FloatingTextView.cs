using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using WitchMendokusai.Presentation;

namespace WitchMendokusai
{
	[DefaultExecutionOrder(200)]
	public class FloatingTextView : MonoBehaviour
	{
		private const int INITIAL_POOL_SIZE = 16;
		private const int MAX_VISIBLE_TEXTS = 96;
		private const int STACK_LANES = 4;
		private readonly Stack<TextInstance> pool = new Stack<TextInstance>();
		private readonly List<ActiveText> active = new List<ActiveText>(MAX_VISIBLE_TEXTS);
		private UIRoot uiRoot;
		private InputManager inputManager;
		private Canvas canvas;
		public DamageTextSkin ActiveSkin { get; private set; }

		private sealed class TextInstance
		{
			public GameObject Prefab;
			public GameObject Object;
			public RectTransform Rect;
			public TextMeshProUGUI Label;
			// 상태이상 틱 숫자 옆 아이콘. 평소에는 꺼짐
			public Image Icon;
		}

		private struct ActiveText
		{
			public TextInstance Instance;
			public DamageTextSkin Skin;
			public Vector3 WorldPosition;
			public bool HasWorldPosition;
			public float Age;
			public int Lane;
			public ulong TargetId;
			// 상태이상 틱이면 그 종류 줄, 아니면 null
			public UnitStatusStyle Status;
			public float Phase;
			public bool IsCritical;
		}

		[Inject]
		public void Construct(UIRoot uiRoot, InputManager inputManager)
		{
			this.uiRoot = uiRoot;
			this.inputManager = inputManager;
			ActiveSkin = uiRoot.DamageTextSkin;
		}

		public void SetCanvas(Canvas source)
		{
			GameObject holder = new GameObject("CombatTextCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
			holder.transform.SetParent(uiRoot.transform, false);
			canvas = holder.GetComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.overrideSorting = true;
			canvas.sortingOrder = -1;
			canvas.targetDisplay = source.targetDisplay;
			CanvasScaler reference = source.GetComponent<CanvasScaler>();
			CanvasScaler scaler = holder.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = reference.uiScaleMode;
			scaler.referenceResolution = reference.referenceResolution;
			scaler.screenMatchMode = reference.screenMatchMode;
			scaler.matchWidthOrHeight = reference.matchWidthOrHeight;
			scaler.referencePixelsPerUnit = reference.referencePixelsPerUnit;
			scaler.scaleFactor = reference.scaleFactor;
		}

		private void Start()
		{
			for (int i = 0; i < INITIAL_POOL_SIZE; i++)
				pool.Push(CreateItem());
		}

		public void SetSkin(DamageTextSkin skin)
		{
			DamageTextSkin next = skin != null ? skin : uiRoot.DamageTextSkin;
			if (next == null || next.TextPrefab == null || next.TextPrefab.GetComponentInChildren<TextMeshProUGUI>(true) == null)
				throw new System.ArgumentException("Damage skin requires a TMP text prefab", nameof(skin));
			if (ActiveSkin == null || ActiveSkin.TextPrefab != next.TextPrefab)
			{
				foreach (TextInstance item in pool)
					Destroy(item.Object);
				pool.Clear();
			}
			ActiveSkin = next;
		}

		private TextInstance CreateItem()
		{
			GameObject prefab = ActiveSkin.TextPrefab;
			GameObject instance = Instantiate(prefab, canvas.transform, false);
			Animator animator = instance.GetComponent<Animator>();
			if (animator != null)
				animator.enabled = false;
			TextMeshProUGUI label = instance.GetComponentInChildren<TextMeshProUGUI>(true);
			TextMeshProUGUI source = prefab.GetComponentInChildren<TextMeshProUGUI>(true);
			label.rectTransform.localScale = source.rectTransform.localScale;
			label.rectTransform.anchoredPosition = source.rectTransform.anchoredPosition;
			label.raycastTarget = false;
			foreach (CanvasGroup group in instance.GetComponentsInChildren<CanvasGroup>(true))
				group.alpha = 1f;
			GameObject iconObject = new GameObject("Status icon", typeof(RectTransform), typeof(Image));
			iconObject.transform.SetParent(label.rectTransform, false);
			Image icon = iconObject.GetComponent<Image>();
			icon.raycastTarget = false;
			icon.preserveAspect = true;
			icon.enabled = false;
			instance.SetActive(false);
			return new TextInstance { Prefab = prefab, Object = instance, Rect = instance.GetComponent<RectTransform>(), Label = label, Icon = icon };
		}

		public IEnumerator AniTextUI(TextType textType, string message, Vector3? worldPosition = null, ulong targetId = 0)
		{
			Show(textType, message, worldPosition, targetId);
			yield break;
		}

		// 화상, 독 같은 상태이상 틱. 크리티컬처럼 색과 크기를 바꾸고 종류 아이콘을 붙임. 값은 UnitStatusConfig
		public void ShowStatusTick(UnitStatusType statusType, string message, Vector3? worldPosition, ulong targetId)
		{
			UnitStatusConfig config = ResourceManager.Instance.UnitStatus;
			TextInstance item = ShowItem(TextType.Normal, message, worldPosition, targetId);
			if (item == null)
				return;
			UnitStatusStyle style = config.Style(statusType);
			item.Label.color = style.TickTextColor;
			item.Label.fontSize = ActiveSkin.FontSize * style.TickTextScale;
			ActiveText text = active[active.Count - 1];
			text.Status = style;
			text.Phase = Random.value;
			active[active.Count - 1] = text;
			if (style.Icon == null)
				return;
			float fontSize = item.Label.fontSize;
			float iconSize = fontSize * config.TickTextIconSize;
			item.Icon.sprite = style.Icon;
			item.Icon.color = style.IconColor;
			item.Icon.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
			item.Icon.rectTransform.anchoredPosition = new Vector2(-(item.Label.preferredWidth * 0.5f + fontSize * config.TickTextIconGap + iconSize * 0.5f), 0f);
			item.Icon.enabled = true;
		}

		public void Show(TextType textType, string message, Vector3? worldPosition = null, ulong targetId = 0) => ShowItem(textType, message, worldPosition, targetId);

		private TextInstance ShowItem(TextType textType, string message, Vector3? worldPosition, ulong targetId)
		{
			if (GameConditionBridge.Get(GameConditionType.IsViewingUI))
				return null;
			if (worldPosition.HasValue)
			{
				for (int i = active.Count - 1; i >= 0; i--)
				{
					ActiveText text = active[i];
					bool sameTarget = targetId != 0 ? text.TargetId == targetId
						: text.TargetId == 0 && (text.WorldPosition - worldPosition.Value).sqrMagnitude < 4f;
					if (text.HasWorldPosition == false || sameTarget == false)
						continue;
					text.Lane++;
					if (text.Lane >= STACK_LANES)
						Retire(i);
					else
						active[i] = text;
				}
			}
			if (active.Count >= MAX_VISIBLE_TEXTS)
				Retire(0);
			TextInstance item = pool.Count > 0 ? pool.Pop() : CreateItem();
			bool isCritical = textType == TextType.Critical;
			string formatted = isCritical ? FormatCriticalText(ActiveSkin.CriticalPrefix, message) : message;
			item.Label.text = formatted;
			item.Label.fontStyle = isCritical ? FontStyles.Bold : FontStyles.Normal;
			item.Label.fontSize = ActiveSkin.FontSize * (isCritical ? ActiveSkin.CriticalScale : 1f);
			item.Label.color = textType switch
			{
				TextType.Critical => ActiveSkin.CriticalColor,
				TextType.Heal => ActiveSkin.HealColor,
				TextType.Warning => ActiveSkin.WarningColor,
				_ => ActiveSkin.NormalColor,
			};
			if (isCritical)
			{
				float fontSize = item.Label.fontSize;
				float iconSize = fontSize * 1.38f;
				Vector2 preferred = item.Label.GetPreferredValues(formatted);
				item.Icon.sprite = GetOrCreateCritIconSprite();
				item.Icon.color = Color.white;
				item.Icon.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
				item.Icon.rectTransform.anchoredPosition = new Vector2(ComputeCritIconOffsetX(preferred.x, fontSize, iconSize, 0.04f), 0f);
				item.Icon.enabled = true;
			}
			else
			{
				item.Icon.enabled = false;
			}
			item.Object.SetActive(true);
			active.Add(new ActiveText { Instance = item, Skin = ActiveSkin, WorldPosition = worldPosition.GetValueOrDefault(), HasWorldPosition = worldPosition.HasValue, TargetId = targetId, IsCritical = isCritical });
			return item;
		}

		private static Sprite critIconSprite;
		private static Texture2D critIconTexture;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetCritIconStatics()
		{
			critIconSprite = null;
			critIconTexture = null;
		}

		// 치명타 접두사 줄바꿈 제거 후 한 줄 표기 조합
		public static string FormatCriticalText(string prefix, string message)
		{
			string safeMessage = string.IsNullOrEmpty(message) ? string.Empty : message;
			if (string.IsNullOrEmpty(prefix))
				return safeMessage;
			string cleaned = prefix.Replace("\r", string.Empty).Replace("\n", string.Empty).Trim();
			return string.IsNullOrEmpty(cleaned) ? safeMessage : cleaned + safeMessage;
		}

		// 숫자 왼쪽 옆에 붙는 아이콘 가로 위치 계산
		public static float ComputeIconOffsetX(float preferredWidth, float fontSize, float iconSize, float gapFactor)
			=> -(Mathf.Max(0f, preferredWidth) * 0.5f + Mathf.Max(0f, fontSize) * Mathf.Max(0f, gapFactor) + Mathf.Max(0f, iconSize) * 0.5f);

		// 롤 스타일 치명타 아이콘 가로 위치 (숫자 오른쪽 바로 옆)
		public static float ComputeCritIconOffsetX(float preferredWidth, float fontSize, float iconSize, float gapFactor)
			=> Mathf.Max(0f, preferredWidth) * 0.5f + Mathf.Max(0f, fontSize) * Mathf.Max(0f, gapFactor) + Mathf.Max(0f, iconSize) * 0.36f;

		// 롤 스타일 두툼한 8각 치명타 폭발 아이콘 런타임 생성 (굵은 어두운 외곽선 + 주황 테두리 + 노란 백열 핵)
		private static Sprite GetOrCreateCritIconSprite()
		{
			if (critIconSprite != null)
				return critIconSprite;

			const int size = 64;
			critIconTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
			{
				name = "CritStarburstIcon",
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Bilinear
			};
			Color[] pixels = new Color[size * size];
			float half = (size - 1) * 0.5f;
			const int points = 8;
			float sector = (Mathf.PI * 2f) / points;
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float u = (x - half) / half;
					float v = (y - half) / half;
					float r = Mathf.Sqrt(u * u + v * v);
					float angle = Mathf.Atan2(v, u) + 0.22f;
					if (angle < 0f)
						angle += Mathf.PI * 2f;
					int sectorIndex = Mathf.FloorToInt(angle / sector);
					float local = (angle - sectorIndex * sector) / sector;
					// 삼각파(0 -> 1 -> 0)로 또렷한 8각 폭발 스파이크 실루엣 생성
					float spike = 1f - Mathf.Abs(local * 2f - 1f);
					float peakRadius = (sectorIndex % 2 == 0) ? 0.92f : 0.78f;
					float valleyRadius = 0.44f;
					float boundary = Mathf.Lerp(valleyRadius, peakRadius, spike * spike);

					float outlineAlpha = Mathf.Clamp01((boundary + 0.08f - r) * 14f);
					float fillMask = Mathf.Clamp01((boundary - 0.04f - r) * 16f);
					float innerCore = Mathf.Clamp01((0.46f - r) * 3.8f);

					Color outlineColor = new Color(0.14f, 0.03f, 0.02f, 1f);
					Color rimColor = new Color(1f, 0.34f, 0.14f, 1f);
					Color coreColor = new Color(1f, 0.93f, 0.45f, 1f);
					Color bodyColor = Color.Lerp(rimColor, coreColor, innerCore);
					Color finalColor = Color.Lerp(outlineColor, bodyColor, fillMask);
					finalColor.a = outlineAlpha;
					pixels[y * size + x] = finalColor;
				}
			}
			critIconTexture.SetPixels(pixels);
			critIconTexture.Apply(false, true);
			critIconSprite = Sprite.Create(critIconTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
			return critIconSprite;
		}

		// 피해 숫자 상승 진행도 (초반 빠르게 떠오르고 후반 천천히 머묾)
		public static float ComputeRiseProgress(float progress)
		{
			float clamped = Mathf.Clamp01(progress);
			float inverse = 1f - clamped;
			return 1f - inverse * inverse;
		}

		// 피해 숫자 초반 펀치 크기 배율 (치명타는 더 크게 튀어 오름)
		public static float ComputePopScale(bool isCritical, float progress, float impactScale, float criticalImpactScale)
		{
			float startScale = isCritical ? Mathf.Max(impactScale, criticalImpactScale) : impactScale;
			float popWindow = isCritical ? 0.22f : 0.18f;
			float t = Mathf.Clamp01(progress / popWindow);
			return Mathf.Lerp(startScale, 1f, t);
		}

		private void LateUpdate()
		{
			if (GameConditionBridge.Get(GameConditionType.IsViewingUI))
			{
				Clear();
				return;
			}
			Camera camera = ViewCameraResolver.Current;
			for (int i = active.Count - 1; i >= 0; i--)
			{
				ActiveText text = active[i];
				text.Age += Time.deltaTime;
				if (text.Age >= text.Skin.Lifetime || (text.HasWorldPosition && camera == null))
				{
					Retire(i);
					continue;
				}
				Vector3 screen = text.HasWorldPosition ? camera.WorldToScreenPoint(text.WorldPosition) : (Vector3)AimScreen.Position(inputManager);
				text.Instance.Object.SetActive(text.HasWorldPosition == false || screen.z > 0f);
				float progress = Mathf.Clamp01(text.Age / text.Skin.Lifetime);
				float spacing = text.Skin.LaneSpacing;
				float horizontal = text.Lane == 0 ? 0f : (text.Lane % 2 == 0 ? -spacing : spacing);
				RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screen, null, out Vector2 position);
				float rise = text.Skin.Rise * ComputeRiseProgress(progress);
				float alpha = 1f - Mathf.Clamp01((progress - 0.65f) / 0.35f);
				UnitStatusStyle status = text.Status;
				if (status != null)
				{
					// 상태이상 틱: 떠오르는 높이, 좌우 흔들림, 깜빡임이 종류마다 다름
					rise *= status.TickTextRiseScale;
					horizontal += status.TickTextSway * Mathf.Sin((text.Age * status.TickTextSwayRate + text.Phase) * Mathf.PI * 2f);
					alpha *= 1f - status.TickTextFlicker * (0.5f + 0.5f * Mathf.Sin((text.Age * status.TickTextFlickerRate + text.Phase) * Mathf.PI * 2f));
					Color iconColor = status.IconColor;
					iconColor.a *= alpha;
					text.Instance.Icon.color = iconColor;
				}
				else if (text.IsCritical && text.Instance.Icon.enabled)
				{
					text.Instance.Icon.color = new Color(1f, 1f, 1f, alpha);
				}
				text.Instance.Rect.anchoredPosition = position + new Vector2(horizontal, 18f + text.Lane * spacing + rise);
				text.Instance.Rect.localScale = Vector3.one * ComputePopScale(text.IsCritical, progress, text.Skin.ImpactScale, text.Skin.CriticalImpactScale);
				text.Instance.Label.alpha = alpha;
				active[i] = text;
			}
		}

		private void Retire(int index)
		{
			TextInstance item = active[index].Instance;
			item.Icon.enabled = false;
			item.Object.SetActive(false);
			if (ActiveSkin != null && item.Prefab == ActiveSkin.TextPrefab)
				pool.Push(item);
			else
				Destroy(item.Object);
			active.RemoveAt(index);
		}

		private void Clear()
		{
			for (int i = active.Count - 1; i >= 0; i--)
				Retire(i);
		}

		private void OnDisable() => Clear();
		private void OnDestroy()
		{
			Clear();
			pool.Clear();
			if (canvas != null)
				Destroy(canvas.gameObject);
		}
	}
}
