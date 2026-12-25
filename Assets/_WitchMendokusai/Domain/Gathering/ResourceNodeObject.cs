using System.Linq;
using UnityEngine;
using VContainer;
using static WitchMendokusai.WMHelper;

namespace WitchMendokusai
{
	public class ResourceNodeObject : UnitObject
	{
		[Header("_" + nameof(ResourceNodeObject))]
		[SerializeField] private Transform hpBar;

		public new ResourceNode UnitData => base.UnitData as ResourceNode;

		private GameLogic gameLogic;

		[Inject]
		public void Construct(TimeManager timeManager, UnitStatCalculator unitStatCalculator,
			ObjectPoolManager objectPoolManager, PlayerProvider playerProvider, GameLogic gameLogic)
		{
			this.gameLogic = gameLogic;
			SetBaseDeps(timeManager, unitStatCalculator, objectPoolManager, playerProvider);
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			SpriteRenderer.sprite = UnitData.Sprite;
			SpriteRenderer.sharedMaterial = UnitData.Material;
			hpBar.localScale = Vector3.one;
			hpBar.GetComponent<HpBarView>().SetBody(StatusBodies);
			hpBar.gameObject.SetActive(false);

			ObjectBufferManager.AddObject(ObjectType.ResourceNode, gameObject);
			Health.OnTakeDamage += HandleDamageEffects;
			Health.OnDied += HandleDeathEffects;
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			ObjectBufferManager.RemoveObject(ObjectType.ResourceNode, gameObject);
			StopAllCoroutines();
			hpBar.gameObject.SetActive(false);

			Health.OnTakeDamage -= HandleDamageEffects;
			Health.OnDied -= HandleDeathEffects;
		}

		private void Update()
		{
			if (hpBar == null || hpBar.gameObject.activeSelf == false)
				return;
			Camera viewCamera = ViewCameraResolver.Current;
			if (viewCamera == null)
				return;
			hpBar.LookAt(viewCamera.transform.position, Vector3.up);
			hpBar.rotation = Quaternion.Euler(0, hpBar.rotation.eulerAngles.y, 0);
		}

		private void HandleDamageEffects(DamageInfo damageInfo)
		{
			hpBar.localScale = new Vector3((float)UnitStat[UnitStatType.HP_CUR] / UnitStat[UnitStatType.HP_MAX], 1, 1);
			hpBar.gameObject.SetActive(true);
		}

		protected virtual void HandleDeathEffects()
		{
			DropLoot();
			StopAllCoroutines();
			gameObject.SetActive(false);
		}

		protected virtual void DropLoot()
		{
			gameLogic.SpawnLootItem(UnitData.Loots, transform.position);
		}

		public override void ReceiveDamage(DamageInfo damageInfo)
		{
			// equipmentData lookup — DataID 매핑 (DomainSDK Combat 격상, TASK-WM-089).
			EquipmentData equipmentData = damageInfo.equipmentDataId != DamageInfo.NO_DATA_ID
				? SOHelper.Get<ItemData>(damageInfo.equipmentDataId) as EquipmentData
				: null;

			bool isCorrectTool = UnitData.RequiredTool == EquipmentType.Default
				|| (equipmentData != null && equipmentData.EquipmentType == UnitData.RequiredTool);

			// 올바른 도구가 아니면 데미지 1/10, 최소 1
			if (isCorrectTool == false)
			{
				damageInfo.damage = Mathf.Max(1, damageInfo.damage / 10);
			}

			base.ReceiveDamage(damageInfo);
		}
	}
}