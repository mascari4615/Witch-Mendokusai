using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	// NPC가 다루는 UI 정보
	[Serializable]
	public struct NPCPanelInfo
	{
		public NPCPanelType Type;
		public List<DataSO> DataSOs;
	}

	[CreateAssetMenu(fileName = nameof(NPC), menuName = "WM/Variable/" + nameof(Unit) + "/" + nameof(NPC))]
	public class NPC : Unit
	{
		[field: Header("_" + nameof(NPC))]
		[field: SerializeField] public List<NPCPanelInfo> PanelInfos { get; private set; }
		[field: SerializeField] public List<QuestSO> QuestData { get; private set; }
		[field: Tooltip("상점 구매가를 0 으로 처리. 아이템 구매가는 그대로")]
		[field: SerializeField] public bool IsShopFree { get; private set; }
		[field: Tooltip("개발 빌드에서만 보이는 NPC. 릴리스 빌드에서는 배치돼 있어도 꺼짐")]
		[field: SerializeField] public bool DevBuildOnly { get; private set; }

		[field: Tooltip("3D 로 보일 때의 모델 (PlayerAvatarModels 의 Id). 비우면 2D 그림")]
		[field: SerializeField] public string AvatarModelId { get; private set; }
		[field: Tooltip("3D 모델이 플레이어 쪽으로 돌아보는 데 걸리는 부드러움 (초)")]
		[field: SerializeField, Min(0.01f)] public float FacePlayerSmoothTime { get; private set; } = 0.25f;

		public List<ItemDataBuffer> ItemDataBuffers
		{
			get
			{
				List<ItemDataBuffer> buffers = new();
				if (PanelInfos == null)
					return buffers;
				for (int i = 0; i < PanelInfos.Count; i++)
				{
					if (PanelInfos[i].Type != NPCPanelType.Shop || PanelInfos[i].DataSOs == null)
						continue;
					List<DataSO> dataSOs = PanelInfos[i].DataSOs;
					for (int j = 0; j < dataSOs.Count; j++)
					{
						if (dataSOs[j] is ItemDataBuffer buffer)
							buffers.Add(buffer);
					}
				}
				return buffers;
			}
		}

		private const char ROLE_SEPARATOR = '_';

		// 데이터 이름 "이름_역할" 을 나눈 두 쪽. 발밑 이름표 (NPCNameplateView) 와 상호작용 표시 (InteractPromptView) 가 씀
		public string DisplayName => Name.IndexOf(ROLE_SEPARATOR) > 0 ? Name.Substring(0, Name.IndexOf(ROLE_SEPARATOR)) : Name;
		public string RoleName => Name.IndexOf(ROLE_SEPARATOR) > 0 ? Name.Substring(Name.IndexOf(ROLE_SEPARATOR) + 1) : string.Empty;

		public int GetShopPrice(ItemData itemData) => IsShopFree ? 0 : itemData.PurchasePrice;

		public List<NPCPanelType> GetPanelTypeList()
		{
			List<NPCPanelType> types = new();
			if (PanelInfos == null)
				return types;
			for (int i = 0; i < PanelInfos.Count; i++)
				types.Add(PanelInfos[i].Type);
			return types;
		}
	}
}