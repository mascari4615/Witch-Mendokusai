using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 공개 연출의 그림. 상자 (없으면 마름모) 가 떨며 빛을 모으고, 멎었다가, 열리며 터짐
	// 자리와 크기는 Reward.uss, 언제 무엇이 보이는지는 RewardRevealBeats
	public class RewardRevealStage : VisualElement
	{
		private const string ROOT = "wm-reveal";
		private const float ENTER_OVERSHOOT = 1.7f;
		private const float CHARGE_SCALE = 0.14f;
		private const float TREMBLE_PIXELS = 7f;
		private const float TREMBLE_SPEED = 62f;
		// 멈춤 동안 움츠린 크기와 어두워짐
		private const float HOLD_SCALE = 0.93f;
		private const float VEIL_OPACITY = 0.55f;
		private const float GLOW_OPACITY = 0.75f;
		private const float SOURCE_OUT_SECONDS = 0.28f;
		private const float SOURCE_OUT_SCALE = 1.25f;
		private const float LID_RISE_PERCENT = -55f;
		private const float RING_SECONDS = 0.42f;
		private const float RING_FROM = 0.25f;
		private const float RING_TO = 3f;
		private const float FLASH_SECONDS = 0.24f;
		private const float FLASH_OPACITY = 0.34f;

		private readonly VisualElement veil;
		private readonly VisualElement glow;
		private readonly VisualElement source;
		private readonly VisualElement bodyImage;
		private readonly VisualElement lid;
		private readonly VisualElement lidImage;
		private readonly VisualElement ring;
		private readonly VisualElement flash;

		public RewardSparkLayer Sparks { get; }

		public RewardRevealStage()
		{
			AddToClassList(ROOT);
			pickingMode = PickingMode.Ignore;
			veil = AddPart(this, new VisualElement(), "veil");
			glow = AddPart(this, new VisualElement(), "glow");
			glow.style.backgroundImage = new StyleBackground(UIFxTextures.Glow);
			ring = AddPart(this, new VisualElement(), "ring");
			source = AddPart(this, new VisualElement(), "source");
			AddPart(source, new VisualElement(), "gem");
			VisualElement body = AddPart(source, new VisualElement(), "body");
			bodyImage = AddPart(body, new VisualElement(), "body-image");
			lid = AddPart(source, new VisualElement(), "lid");
			lidImage = AddPart(lid, new VisualElement(), "lid-image");
			flash = AddPart(this, new VisualElement(), "flash");
			Sparks = AddPart(this, new RewardSparkLayer(), "sparks");
			this.Query<VisualElement>().ForEach(element => element.pickingMode = PickingMode.Ignore);
			Hide();
		}

		public void Prepare(Color tint, Sprite sourceSprite)
		{
			bool hasSprite = sourceSprite != null;
			EnableInClassList($"{ROOT}--gem", hasSprite == false);
			StyleBackground image = hasSprite ? new StyleBackground(sourceSprite) : new StyleBackground(StyleKeyword.None);
			bodyImage.style.backgroundImage = image;
			lidImage.style.backgroundImage = image;
			glow.style.unityBackgroundImageTintColor = tint;
			UIFxTween.SetBorder(ring, 3f, tint);
			flash.style.backgroundColor = tint;
			VisualElement gem = source.Q(className: $"{ROOT}__gem");
			UIFxTween.SetBorder(gem, 2f, tint);
			Sparks.RemoveAll();
		}

		// 카드 줄의 가운데. 이 층의 좌표
		public void PlaceAt(Vector2 center)
		{
			foreach (VisualElement part in new[] { glow, ring, source })
			{
				part.style.left = center.x;
				part.style.top = center.y;
			}
		}

		public void Pose(float time, RewardRevealBeats beats, float enterSeconds, float lidDegrees)
		{
			float charge = Mathf.Clamp01(time / Mathf.Max(UIFxTween.MIN_DURATION, beats.HoldAt));
			charge *= charge;
			bool isHeld = time >= beats.HoldAt;
			bool isBurst = time >= beats.BurstAt;
			float sinceBurst = time - beats.BurstAt;
			float sourceOut = Mathf.Clamp01(sinceBurst / SOURCE_OUT_SECONDS);

			float enter = UIFxTween.OutBack(Mathf.Clamp01(time / enterSeconds), ENTER_OVERSHOOT);
			float scale = isBurst ? Mathf.Lerp(1f + CHARGE_SCALE, SOURCE_OUT_SCALE, UIFxTween.OutCubic(sourceOut))
				: isHeld ? HOLD_SCALE
				: enter * (1f + CHARGE_SCALE * charge);
			float tremble = isHeld ? 0f : charge * TREMBLE_PIXELS;
			source.style.scale = new Scale(new Vector3(scale, scale, 1f));
			source.style.translate = new Translate(Mathf.Sin(time * TREMBLE_SPEED) * tremble, Mathf.Cos(time * TREMBLE_SPEED * 1.3f) * tremble * 0.5f);
			source.style.opacity = isBurst ? 1f - sourceOut * sourceOut : Mathf.Clamp01(time / enterSeconds);

			float open = isBurst ? UIFxTween.OutCubic(sourceOut) : 0f;
			lid.style.rotate = UIFxTween.Degrees(-lidDegrees * open);
			lid.style.translate = new Translate(0f, Length.Percent(LID_RISE_PERCENT * open));

			float glowScale = isBurst ? 1f + sourceOut : 0.55f + 0.45f * charge;
			glow.style.scale = new Scale(new Vector3(glowScale, glowScale, 1f));
			glow.style.opacity = isBurst ? 1f - sourceOut : GLOW_OPACITY * charge;

			veil.style.opacity = isBurst ? VEIL_OPACITY * (1f - sourceOut) : isHeld ? VEIL_OPACITY : VEIL_OPACITY * 0.5f * charge;

			float ringProgress = Mathf.Clamp01(sinceBurst / RING_SECONDS);
			float ringScale = Mathf.Lerp(RING_FROM, RING_TO, UIFxTween.OutCubic(ringProgress));
			ring.style.scale = new Scale(new Vector3(ringScale, ringScale, 1f));
			ring.style.opacity = isBurst ? 1f - ringProgress : 0f;
			flash.style.opacity = isBurst ? FLASH_OPACITY * (1f - Mathf.Clamp01(sinceBurst / FLASH_SECONDS)) : 0f;
		}

		// 불꽃은 수명까지 남김
		public void Hide()
		{
			foreach (VisualElement part in new[] { veil, glow, source, ring, flash })
				part.style.opacity = 0f;
		}

		private static T AddPart<T>(VisualElement parent, T child, string part) where T : VisualElement
		{
			child.AddToClassList($"{ROOT}__{part}");
			parent.Add(child);
			return child;
		}
	}
}
