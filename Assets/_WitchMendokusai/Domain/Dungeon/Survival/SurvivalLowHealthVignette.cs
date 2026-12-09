using UnityEngine;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// 생존 판 화면 가장자리 빨강. 캔버스 하나에 이미지 둘 (가운데 투명 방사형 텍스처)
	// - 저체력 경고: 체력이 낮으면 맥동 (설정에서 끌 수 있음)
	// - 피격 번쩍임: 피격 직후 짙게, 잠깐 머문 뒤 사라짐 (PlayerHitFeel 이 Hit 호출). 저체력보다 안쪽까지 물듦
	// 후처리 Volume 은 이 카메라 설정에서 반영되지 않아 UI 로 (2026-11-12 MOIS2 실측)
	public class SurvivalLowHealthVignette : MonoBehaviour
	{
		private const int TEXTURE_SIZE = 256;

		private ResourceManager resourceManager;
		private PlayerProvider playerProvider;
		private Image image;
		private Image hitImage;
		private Texture2D edgeTexture;
		private Sprite edgeSprite;
		private Texture2D hitTexture;
		private Sprite hitSprite;
		private float weight;
		private float hitPeak;
		private float lastEdgeAlpha = -1f;
		private float lastHitAlpha = -1f;
		// 피격 뒤 경과 (FeelTime). 녹화 중에도 실제 속도
		private float hitAge = float.PositiveInfinity;

		private SurvivalFeelConfig Config => resourceManager.SurvivalFeel;

		public void Init(ResourceManager resourceManager, PlayerProvider playerProvider)
		{
			this.resourceManager = resourceManager;
			this.playerProvider = playerProvider;
			SurvivalFeelConfig config = Config;

			GameObject canvasObject = new("Low health vignette", typeof(Canvas));
			canvasObject.transform.SetParent(transform, false);
			Canvas canvas = canvasObject.GetComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = config.LowHealthSortingOrder;

			image = BuildEdgeImage("Edge", canvasObject.transform, config.LowHealthInnerRadius, config.LowHealthEdgePower, out edgeTexture, out edgeSprite);
			hitImage = BuildEdgeImage("Hit edge", canvasObject.transform, config.PlayerHit.EdgeInnerRadius, config.LowHealthEdgePower, out hitTexture, out hitSprite);
		}

		private void OnDestroy()
		{
			if (edgeSprite != null)
				Destroy(edgeSprite);
			if (edgeTexture != null)
				Destroy(edgeTexture);
			if (hitSprite != null)
				Destroy(hitSprite);
			if (hitTexture != null)
				Destroy(hitTexture);
		}

		/// <summary> 피격 직후 가장자리 번쩍임. 사라지는 중에 오면 더 짙은 쪽으로 다시 시작 </summary>
		public void Hit(float alpha)
		{
			float current = HitAlpha();
			hitPeak = Mathf.Clamp01(Mathf.Max(alpha, current));
			hitAge = 0f;
		}

		public float HitAlpha()
		{
			PlayerHitFeelSettings settings = Config.PlayerHit;
			float age = hitAge;
			if (hitPeak <= 0f || float.IsInfinity(age))
				return 0f;
			if (age <= settings.EdgeHoldSeconds)
				return hitPeak;
			float fade = Mathf.Clamp01((age - settings.EdgeHoldSeconds) / settings.EdgeFadeSeconds);
			return hitPeak * (1f - fade) * (1f - fade);
		}

		private static Image BuildEdgeImage(string imageName, Transform parent, float innerRadius, float power, out Texture2D texture, out Sprite sprite)
		{
			GameObject imageObject = new(imageName, typeof(RectTransform), typeof(Image));
			RectTransform rect = (RectTransform)imageObject.transform;
			rect.SetParent(parent, false);
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
			Image edgeImage = imageObject.GetComponent<Image>();
			edgeImage.raycastTarget = false;
			sprite = BuildEdgeSprite(innerRadius, power, out texture);
			edgeImage.sprite = sprite;
			edgeImage.color = Color.clear;
			return edgeImage;
		}

		private static Sprite BuildEdgeSprite(float innerRadius, float power, out Texture2D texture)
		{
			texture = new Texture2D(TEXTURE_SIZE, TEXTURE_SIZE, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "LowHealthEdge" };
			Color[] pixels = new Color[TEXTURE_SIZE * TEXTURE_SIZE];
			float half = (TEXTURE_SIZE - 1) * 0.5f;
			for (int y = 0; y < TEXTURE_SIZE; y++)
			{
				for (int x = 0; x < TEXTURE_SIZE; x++)
				{
					float dx = (x - half) / half;
					float dy = (y - half) / half;
					float distance = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Sqrt(2f);
					float alpha = Mathf.Pow(Mathf.Clamp01(Mathf.InverseLerp(innerRadius, 1f, distance)), power);
					pixels[y * TEXTURE_SIZE + x] = new Color(1f, 1f, 1f, alpha);
				}
			}
			texture.SetPixels(pixels);
			texture.Apply();
			return Sprite.Create(texture, new Rect(0, 0, TEXTURE_SIZE, TEXTURE_SIZE), new Vector2(0.5f, 0.5f));
		}

		// 저체력 경고 목표 세기 (체력이 낮을수록 심장 박동 속도 가속)
		public static float ComputeLowHealthTarget(float hpRatio, float threshold, float minWeight, float pulseDepth, float pulseSpeed, float time)
		{
			if (threshold <= 0f || hpRatio >= threshold)
				return 0f;
			float danger = Mathf.Clamp01(1f - hpRatio / threshold);
			float speed = pulseSpeed * Mathf.Lerp(1f, 1.6f, danger);
			float pulse = 1f - pulseDepth * (0.5f + 0.5f * Mathf.Sin(time * speed * Mathf.PI * 2f));
			return Mathf.Lerp(minWeight, 1f, danger) * pulse;
		}

		private void Update()
		{
			if (image == null)
				return;
			SurvivalFeelConfig config = Config;
			float target = 0f;
			PlayerObject player = playerProvider.CurrentObject;
			bool inRun = DungeonManager.Instance != null && DungeonManager.Instance.IsDungeon;
			if (config.LowHealthWarning && inRun && player != null && player.UnitStat[UnitStatType.HP_MAX] > 0)
			{
				float ratio = (float)player.UnitStat[UnitStatType.HP_CUR] / player.UnitStat[UnitStatType.HP_MAX];
				target = ComputeLowHealthTarget(ratio, config.LowHealthThreshold, config.LowHealthMinWeight, config.LowHealthPulseDepth, config.LowHealthPulseSpeed, Time.unscaledTime);
			}
			weight = Mathf.MoveTowards(weight, target, config.LowHealthFadeSpeed * Time.unscaledDeltaTime);
			float edgeAlpha = config.LowHealthColor.a * weight * config.LowHealthMaxAlpha;
			if (Mathf.Approximately(edgeAlpha, lastEdgeAlpha) == false)
			{
				lastEdgeAlpha = edgeAlpha;
				Color color = config.LowHealthColor;
				color.a = edgeAlpha;
				image.color = color;
			}

			float hitAlpha = config.PlayerHit.EdgeColor.a * (inRun ? HitAlpha() : 0f);
			hitAge += FeelTime.Delta;
			if (Mathf.Approximately(hitAlpha, lastHitAlpha) == false)
			{
				lastHitAlpha = hitAlpha;
				Color hitColor = config.PlayerHit.EdgeColor;
				hitColor.a = hitAlpha;
				hitImage.color = hitColor;
			}
		}
	}
}
