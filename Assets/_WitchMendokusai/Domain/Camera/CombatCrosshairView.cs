using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>
	/// 전투 시야 크로스헤어. 화면 중앙 고정, 중앙 조준 중 (CameraManager.IsCenterAimActive: 마우스 잠긴 자유 시점) 에만 보임
	/// 조준점을 따라 움직이지 않음. 퍼짐 표시는 정적 (탄 퍼짐 연동은 후속)
	/// UIRoot 가 만들어 HUD 층의 전체 화면 프레임에 붙임. 모양은 CombatCrosshair.uss
	/// </summary>
	public class CombatCrosshairView : MonoBehaviour
	{
		private const string USS_ROOT = "wm-crosshair";
		private const string USS_VISIBLE = USS_ROOT + "--visible";
		private const string USS_ENEMY = USS_ROOT + "--enemy";
		private const string USS_SKY = USS_ROOT + "--sky";
		private const string USS_DOT = USS_ROOT + "__dot";
		private const string USS_BAR = USS_ROOT + "__bar";
		private const string USS_BAR_UP = USS_BAR + "--up";
		private const string USS_BAR_DOWN = USS_BAR + "--down";
		private const string USS_BAR_LEFT = USS_BAR + "--left";
		private const string USS_BAR_RIGHT = USS_BAR + "--right";

		public StyleSheet Style { private get; set; }

		private VisualElement frameRoot;
		private VisualElement crosshair;

		private void OnDestroy()
		{
			if (frameRoot != null)
				frameRoot.RemoveFromHierarchy();
		}

		// UIRoot 재활성화 때 층 새로 생성. 붙은 층이 현재 HUD 층이 아니면 재구성
		private bool EnsureBuilt()
		{
			if (UIRoot.Instance == null || UIRoot.Instance.HudLayer == null)
				return false;
			VisualElement layer = UIRoot.Instance.HudLayer;
			if (frameRoot != null && frameRoot.parent == layer)
				return true;

			frameRoot?.RemoveFromHierarchy();
			if (layer.styleSheets.Contains(Style) == false)
				layer.styleSheets.Add(Style);

			// 중심은 안전 영역이 아니라 화면 전체 중앙 (카메라 중앙 레이와 같은 자리). 그래서 Content 가 아니라 Root 에 붙임
			FullScreenFrame frame = UIRoot.Instance.CreateFullScreenFrame(layer, "CombatCrosshair", persistent: true);
			frameRoot = frame.Root;
			frameRoot.pickingMode = PickingMode.Ignore;

			crosshair = new VisualElement { name = "Crosshair", pickingMode = PickingMode.Ignore };
			crosshair.AddToClassList(USS_ROOT);
			crosshair.Add(MakePart(USS_DOT));
			crosshair.Add(MakePart(USS_BAR, USS_BAR_UP));
			crosshair.Add(MakePart(USS_BAR, USS_BAR_DOWN));
			crosshair.Add(MakePart(USS_BAR, USS_BAR_LEFT));
			crosshair.Add(MakePart(USS_BAR, USS_BAR_RIGHT));
			frameRoot.Add(crosshair);
			return true;
		}

		private static VisualElement MakePart(params string[] classNames)
		{
			VisualElement part = new() { pickingMode = PickingMode.Ignore };
			foreach (string className in classNames)
				part.AddToClassList(className);
			return part;
		}

		private void LateUpdate()
		{
			if (EnsureBuilt() == false)
				return;

			bool isVisible = CameraManager.TryGetExistingInstance(out CameraManager cameraManager) && cameraManager.IsCenterAimActive;
			crosshair.EnableInClassList(USS_VISIBLE, isVisible);

			// 조준선이 적 위면 붉게 벌어지고, 아무것도 안 맞으면 (허공) 흐려짐
			CenterAimResult aim = default;
			bool hasAim = isVisible && cameraManager.TryGetCenterAim(out aim);
			bool isEnemy = hasAim && aim.HitEnemy;
			bool isSky = hasAim && aim.HitSurface == false;
			crosshair.EnableInClassList(USS_ENEMY, isEnemy);
			crosshair.EnableInClassList(USS_SKY, isSky);
		}
	}
}
