using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>인형 화면 오른쪽의 정보. 이름, 레벨, 고유 장비, 장비 세 칸, 능력치, 전환 버튼</summary>
	public class DollDetail : VisualElement
	{
		private const float PICTURE_MAX_SIZE = 72f;

		public DollEquipmentInventory Equipment { get; }
		public ItemGrid EquipmentGrid { get; }
		public DollStatList Stats { get; } = new();

		private readonly Label nameLabel;
		private readonly Label levelLabel;
		private readonly VisualElement signaturePicture;
		private readonly Label signatureName;
		private readonly Button switchButton;

		public DollDetail(Action onSwitch)
		{
			AddToClassList("wm-menu-doll-info");
			nameLabel = MenuWindow.Text(this, "wm-menu-doll-info__name");
			levelLabel = MenuWindow.Text(this, "wm-menu-doll-info__level");

			MenuWindow.Text(this, "wm-menu-doll-info__caption").text = "고유 장비";
			VisualElement signature = MenuWindow.Part(this, "wm-menu-doll-info__signature");
			signature.AddToClassList(MenuWindow.TILE_CLASS);
			VisualElement frame = MenuWindow.Part(signature, "wm-menu-doll-info__signature-frame");
			signaturePicture = MenuWindow.Part(frame, "wm-menu-doll__picture");
			signatureName = MenuWindow.Text(signature, "wm-menu-doll-info__signature-name");

			MenuWindow.Text(this, "wm-menu-doll-info__caption").text = "장비";
			Equipment = ScriptableObject.CreateInstance<DollEquipmentInventory>();
			Equipment.name = "DollEquipmentInventory(runtime)";
			EquipmentGrid = new MenuItemGrid(MenuWindowSettings.Load().EquipmentPictureScale, PICTURE_MAX_SIZE);
			EquipmentGrid.AddToClassList("wm-menu-doll-info__equipment");
			Add(EquipmentGrid);

			Add(Stats);

			switchButton = new Button(onSwitch);
			switchButton.AddToClassList(MenuWindow.TILE_CLASS);
			switchButton.AddToClassList("wm-menu-action");
			switchButton.AddToClassList("wm-menu-doll-info__switch");
			switchButton.AddToClassList(WMWindow.NAV_CLASS);
			MenuWindow.Text(switchButton, "wm-menu-doll-info__switch-label").text = "이 인형으로 전환";
			Add(switchButton);

			Equipment.BindDoll(null);
			EquipmentGrid.Bind(Equipment);
		}

		public void Dispose()
		{
			EquipmentGrid.Unbind();
			UnityEngine.Object.Destroy(Equipment);
		}

		/// <summary>다른 인형으로. 장비 칸이 가리키는 목록도 바뀜</summary>
		public void Bind(Doll doll)
		{
			Equipment.BindDoll(doll);
			nameLabel.text = doll.Name;
			levelLabel.text = doll.Exp > 0 ? $"Lv.{doll.Level}  Exp.{doll.Exp:N0}" : $"Lv.{doll.Level}";
			MenuItemGrid.SetPicture(signaturePicture, doll.SignatureEquipment.Sprite, MenuWindowSettings.Load().EquipmentPictureScale, PICTURE_MAX_SIZE);
			signatureName.text = doll.SignatureEquipment.Name;
			Stats.ScrollToTop();
		}

		public void SetSwitchable(bool isSwitchable) => switchButton.SetEnabled(isSwitchable);
	}
}
