using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 플레이어 몸 메시의 색 합성 자리. 인형 색, 옷 색, 상태이상 물들임과 테두리, 피격 번쩍임이 같은 재질 색 속성을 써서
	/// 따로 덮어쓰면 서로 지우므로 층마다 값만 받아 두고 바뀔 때마다 한 번에 합쳐 렌더러 속성 블록에 씀 (계산은 PlayerBodyColorMath)
	/// - Bind 로 렌더러를 정하면 재질마다 쉬는 색 (재질 자체의 색) 과 테두리 값을 읽어 둠. 2D 그림 (SpriteRenderer) 은 안 다룸
	/// - 테두리 속성 (_OutlineWidth, _OutlineTint) 이 있는 재질 (WM/Toon Surface) 은 상태이상 테두리를 그 속성으로, 없는 재질은 몸 색 섞기로 대신함
	/// </summary>
	public sealed class PlayerBodyColors
	{
		private static readonly int OUTLINE_WIDTH_ID = Shader.PropertyToID("_OutlineWidth");
		private static readonly int OUTLINE_TINT_ID = Shader.PropertyToID("_OutlineTint");

		private struct Slot
		{
			public Renderer Renderer;
			public int MaterialIndex;
			public int ColorId;
			public Color Rest;
			public bool HasOutline;
			public float RestOutlineWidth;
			public Color RestOutlineTint;
		}

		private readonly List<Slot> slots = new();
		private MaterialPropertyBlock block;

		private Color formTint = Color.white;
		private Color outfitTint = Color.white;
		private Color statusTint = Color.clear;
		private Color statusRim = Color.clear;
		private float rimWidth;
		private float rimBrightness = 1f;
		private float rimFallbackBlend;
		private Color flashColor = Color.white;
		private float flashWeight;

		public int SlotCount => slots.Count;

		/// <summary> 색을 입힐 렌더러를 정함. 앞의 속성 블록 값은 쉬는 색으로 되돌리고, 지금 층 값으로 다시 씀 </summary>
		public void Bind(IEnumerable<Renderer> renderers)
		{
			block ??= new MaterialPropertyBlock();
			slots.Clear();
			foreach (Renderer meshRenderer in renderers)
			{
				if (meshRenderer == null || meshRenderer is SpriteRenderer || meshRenderer is ParticleSystemRenderer)
					continue;
				Material[] materials = meshRenderer.sharedMaterials;
				for (int index = 0; index < materials.Length; index++)
				{
					Material material = materials[index];
					if (material == null)
						continue;
					string propertyName = PlayerBodyColorMath.ColorProperty(material.HasProperty(PlayerBodyColorMath.BASE_COLOR_NAME), material.HasProperty(PlayerBodyColorMath.COLOR_NAME));
					if (propertyName == null)
						continue;
					int colorId = Shader.PropertyToID(propertyName);
					bool hasOutline = material.HasProperty(OUTLINE_WIDTH_ID) && material.HasProperty(OUTLINE_TINT_ID);
					slots.Add(new Slot
					{
						Renderer = meshRenderer,
						MaterialIndex = index,
						ColorId = colorId,
						Rest = material.GetColor(colorId),
						HasOutline = hasOutline,
						RestOutlineWidth = hasOutline ? material.GetFloat(OUTLINE_WIDTH_ID) : 0f,
						RestOutlineTint = hasOutline ? material.GetColor(OUTLINE_TINT_ID) : Color.white,
					});
				}
			}
			Write();
		}

		/// <summary> 인형 기본 색과 판 중 형태 (변신) 색. 흰색이면 재질 원색 </summary>
		public void SetFormTint(Color tint)
		{
			formTint = tint;
			Write();
		}

		/// <summary> 옷 물들임 (옷장). 흰색이면 원색. 알파는 안 건드림 </summary>
		public void SetOutfitTint(Color tint)
		{
			outfitTint = new Color(tint.r, tint.g, tint.b, 1f);
			Write();
		}

		/// <summary> 상태이상 물들임 (알파가 세기) 과 테두리 (알파 0 이면 없음). 수치는 UnitStatusConfig 의 몸 3D 칸 </summary>
		public void SetStatus(Color tint, Color rim, UnitStatusConfig config)
		{
			statusTint = tint;
			statusRim = rim;
			rimWidth = config.RimOutlineWidth3D;
			rimBrightness = config.RimOutlineBrightness3D;
			rimFallbackBlend = config.RimTintBlend3D;
			Write();
		}

		public void ClearStatus()
		{
			if (statusTint.a <= 0f && statusRim.a <= 0f)
				return;
			statusTint = Color.clear;
			statusRim = Color.clear;
			Write();
		}

		/// <summary> 피격 번쩍임. 세기 0 이면 번쩍임 없음 </summary>
		public void SetFlash(Color color, float weight)
		{
			flashColor = color;
			flashWeight = Mathf.Clamp01(weight);
			Write();
		}

		/// <summary> 피격 번쩍임이 몸 색에 섞여 있는지 </summary>
		public bool IsFlashing => flashWeight > 0f;

		public void ClearFlash()
		{
			if (flashWeight <= 0f)
				return;
			flashWeight = 0f;
			Write();
		}

		private void Write()
		{
			if (block == null)
				return;
			for (int i = 0; i < slots.Count; i++)
			{
				Slot slot = slots[i];
				if (slot.Renderer == null)
					continue;
				slot.Renderer.GetPropertyBlock(block, slot.MaterialIndex);
				block.SetColor(slot.ColorId, PlayerBodyColorMath.Compose(slot.Rest, formTint, outfitTint, statusTint, statusRim, slot.HasOutline, rimFallbackBlend, flashColor, flashWeight));
				if (slot.HasOutline)
				{
					block.SetFloat(OUTLINE_WIDTH_ID, PlayerBodyColorMath.OutlineWidth(slot.RestOutlineWidth, statusRim, rimWidth));
					block.SetColor(OUTLINE_TINT_ID, PlayerBodyColorMath.OutlineTint(slot.RestOutlineTint, statusRim, rimBrightness));
				}
				slot.Renderer.SetPropertyBlock(block, slot.MaterialIndex);
			}
		}
	}
}
