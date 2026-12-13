using UnityEngine;
using UnityEngine.UI;

namespace WitchMendokusai
{
	// uGUI 모달(업그레이드·카드 선택 창) 뒤에 실시간 흐림(CustomBlurFeature) + 어두운 딤 막을 붙이는 공용 부품
	public sealed class UIDimBlurBackdrop : MonoBehaviour
	{
		private RawImage blurImage;
		private Image dimImage;
		private bool isBlurRequested;

		private static readonly Color BlurTint = new(0.76f, 0.78f, 0.84f, 1f);
		private static readonly Color DimOverlayWithBlur = new(0.04f, 0.05f, 0.09f, 0.42f);
		private static readonly Color DimOverlayFallback = new(0.04f, 0.05f, 0.09f, 0.66f);

		public static UIDimBlurBackdrop AttachTo(Transform panelHost)
		{
			if (panelHost == null)
				return null;

			Transform existing = panelHost.Find("[Backdrop] DimBlur");
			if (existing != null && existing.TryGetComponent(out UIDimBlurBackdrop found))
				return found;

			GameObject host = new("[Backdrop] DimBlur", typeof(RectTransform));
			host.transform.SetParent(panelHost, false);
			host.transform.SetSiblingIndex(0);
			StretchFull((RectTransform)host.transform);

			UIDimBlurBackdrop backdrop = host.AddComponent<UIDimBlurBackdrop>();
			backdrop.BuildLayers();
			return backdrop;
		}

		private void BuildLayers()
		{
			GameObject blurObj = new("BlurFeed", typeof(RectTransform), typeof(RawImage));
			blurObj.transform.SetParent(transform, false);
			StretchFull((RectTransform)blurObj.transform);
			blurImage = blurObj.GetComponent<RawImage>();
			blurImage.raycastTarget = false;
			blurImage.color = BlurTint;
			blurImage.enabled = false;

			GameObject dimObj = new("DimTint", typeof(RectTransform), typeof(Image));
			dimObj.transform.SetParent(transform, false);
			StretchFull((RectTransform)dimObj.transform);
			dimImage = dimObj.GetComponent<Image>();
			dimImage.raycastTarget = false;
			dimImage.color = DimOverlayFallback;
		}

		private void OnEnable()
		{
			RefreshBlurRequest(true);
			ApplyVisuals();
		}

		private void OnDisable()
		{
			RefreshBlurRequest(false);
		}

		private void OnDestroy()
		{
			RefreshBlurRequest(false);
		}

		private void LateUpdate()
		{
			RefreshBlurRequest(gameObject.activeInHierarchy);
			ApplyVisuals();
		}

		private void RefreshBlurRequest(bool wantActive)
		{
			bool shouldRequest = wantActive && UIEffects.Enabled;
			if (shouldRequest && isBlurRequested == false)
			{
				isBlurRequested = true;
				BlurRequest.Add();
			}
			else if (shouldRequest == false && isBlurRequested)
			{
				isBlurRequested = false;
				BlurRequest.Remove();
			}
		}

		private void ApplyVisuals()
		{
			if (blurImage == null || dimImage == null)
				return;

			RenderTexture blurTex = isBlurRequested ? CustomBlurFeature.ActiveOutput : null;
			bool hasBlur = blurTex != null;
			blurImage.enabled = hasBlur;
			if (hasBlur && blurImage.texture != blurTex)
				blurImage.texture = blurTex;
			dimImage.color = hasBlur ? DimOverlayWithBlur : DimOverlayFallback;
		}

		private static void StretchFull(RectTransform rect)
		{
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
			rect.localScale = Vector3.one;
		}
	}
}
