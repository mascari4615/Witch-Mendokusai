using System;
using UnityEngine.UIElements;
using WitchMendokusai.DomainSDK.Idle;
using BigNumberText = WitchMendokusai.Numerics.BigNumberText;

namespace WitchMendokusai.Idle.UI
{
	public sealed class GoldDetailsController
	{
		private readonly VisualElement popup;
		private readonly ModalController modalController;
		private readonly UIContentSO content;
		private readonly Label amount;
		private readonly Label income;
		private string lastAmountText;
		private string lastIncomeText;

		public GoldDetailsController(VisualElement popup, ModalController modalController, UIContentSO content)
		{
			this.popup = popup;
			this.modalController = modalController;
			this.content = content;
			amount = popup.RequireQ<Label>("gold-amount");
			income = popup.RequireQ<Label>("gold-income");
			modalController.Register(popup, Close);
			popup.RequireQ<Button>("gold-close").clicked += Close;
		}

		public void Open(Action beforeOpen)
		{
			beforeOpen();
			modalController.Show(popup);
		}

		public void Close()
		{
			modalController.Hide(popup);
		}

		public void Render(IdleSnapshot snapshot)
		{
			string nextAmount = content.GoldAmountText(BigNumberText.Format(snapshot.Resource));
			if (nextAmount != lastAmountText)
			{
				lastAmountText = nextAmount;
				amount.text = nextAmount;
			}
			string nextIncome = content.GoldIncomeText(BigNumberText.Format(snapshot.IncomePerSecond));
			if (nextIncome != lastIncomeText)
			{
				lastIncomeText = nextIncome;
				income.text = nextIncome;
			}
		}
	}
}
