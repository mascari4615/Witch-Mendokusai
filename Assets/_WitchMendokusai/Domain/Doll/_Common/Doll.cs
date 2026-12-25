using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

namespace WitchMendokusai
{
	[CreateAssetMenu(fileName = nameof(Doll), menuName = "WM/Variable/" + nameof(Unit) +"/"+ nameof(Doll))]
	public class Doll : Unit, ISavable<DollSaveData>
	{
		public const int DUMMY_ID = 4444;

		[field: Header("_" + nameof(Doll))]
		// 고유 장비 : 인형이 고정적으로 장착하고 있는 장비
		[field: SerializeField] public EquipmentData SignatureEquipment { get; private set; }
		// 기본 장비 : 인형을 얻을 때 기본적으로 장착되어 있는 장비들
		[field: SerializeField] public List<EquipmentData> DefaultEquipments { get; private set; }
		// 몸체 모델 색 배율. 흰색이면 모델 원색
		[field: SerializeField] public Color BodyTint { get; private set; } = Color.white;
		[field: SerializeField, Tooltip("3D 몸. PlayerAvatarModels 의 Id. 비우면 목록의 첫 모델에 몸체 색 배율만")] public string AvatarModelId { get; private set; } = string.Empty;
		// 고유 패시브. 없으면 null
		[field: SerializeField] public DollPassiveData Passive { get; private set; }
		// 숙련 막대와 조각 배치. 없으면 null
		[field: SerializeField] public DollMasteryData Mastery { get; private set; }
		// 형태 (변신). 트리 노드 form 칸이 Key 로 가리킴
		[field: SerializeField] public List<DollFormData> Forms { get; private set; } = new();
		// 옛 시험 인형. 자산은 다른 콘텐츠가 참조하므로 두고 인형 창과 조작 대상에서만 뺌
		[field: SerializeField] public bool IsTestOnly { get; private set; }
		[field: SerializeField, Tooltip("인형 창의 큰 그림. 비우면 얼굴 그림을 씀")] public Sprite Illustration { get; private set; }

		public const int EQUIPMENT_SLOT_COUNT = 3;
		private const int REQUIRED_BODY_SPRITE_COUNT = 2;

		// 없는 형태는 트리와 인물 자료가 어긋난 것. 조용히 넘기지 않음
		public DollFormData FindForm(string key)
		{
			DollFormData form = Forms.Find(candidate => candidate != null && candidate.Key == key);
			if (form == null)
				throw new InvalidOperationException($"인형 {name} 에 형태 {key} 없음");
			return form;
		}

		// 조작 인형 조건: 시험 전용 아님, 머리와 몸 스프라이트, 고유 장비
		public bool IsControllable => ID != DUMMY_ID && IsTestOnly == false && Sprites != null && Sprites.Count >= REQUIRED_BODY_SPRITE_COUNT && SignatureEquipment != null;

		// 인형의 레벨과 경험치 (던전 내 일시적 레벨과 경험치와는 별개)
		[field: NonSerialized] public int Level { get; private set; } = 1;
		[field: NonSerialized] public int Exp { get; private set; } = 0;
		// 현재 장착 장비 (인형이 직접 소유). 시그니처 장비는 별개 (SignatureEquipment 필드).
		[field: NonSerialized] public List<Item> Equipment { get; private set; } = new() { null, null, null };

		public DollSaveData CreateDefaultSaveData()
		{
			DollSaveData saveData = new()
			{
				DollID = ID,
				Level = 1,
				Exp = 0,
				Equipment = new()
			};

			int slotIndex = 0;
			foreach (EquipmentData equipmentData in DefaultEquipments)
			{
				if (slotIndex >= EQUIPMENT_SLOT_COUNT)
					break;
				saveData.Equipment.Add(new DollEquipmentSlotSaveData(slotIndex, equipmentData.CreateItem()));
				slotIndex++;
			}
			return saveData;
		}

		public void Load(DollSaveData dollData)
		{
			Level = dollData.Level;
			Exp = dollData.Exp;

			Equipment = new List<Item> { null, null, null };
			if (dollData.Equipment != null)
			{
				foreach (DollEquipmentSlotSaveData slot in dollData.Equipment)
				{
					if (slot.SlotIndex < 0 || slot.SlotIndex >= EQUIPMENT_SLOT_COUNT)
					{
						Debug.LogWarning($"Doll {ID} 장비 슬롯 인덱스 {slot.SlotIndex} 범위 초과");
						continue;
					}
					ItemData itemData = SOHelper.GetItemData(slot.ItemID);
					if (itemData == null)
						continue;
					Equipment[slot.SlotIndex] = new Item(slot.Guid, itemData, 1);
				}
			}
		}

		public DollSaveData Save()
		{
			List<DollEquipmentSlotSaveData> equipmentSave = new();
			for (int i = 0; i < Equipment.Count; i++)
			{
				if (Equipment[i] == null)
					continue;
				equipmentSave.Add(new DollEquipmentSlotSaveData(i, Equipment[i]));
			}
			return new DollSaveData
			{
				DollID = ID,
				Level = Level,
				Exp = Exp,
				Equipment = equipmentSave
			};
		}
	}
}