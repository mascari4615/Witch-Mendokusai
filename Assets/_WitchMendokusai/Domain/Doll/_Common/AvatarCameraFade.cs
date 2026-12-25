using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 카메라가 인물에 가까워지면 인물을 점무늬로 비움 (올려다보거나 줌인할 때 카메라가 몸 속에 들어가 안 깨지게).
	/// 거리는 카메라에서 인물 경계 상자까지. startDistance 안에서 비우기 시작해 endDistance 에서 다 비움
	/// 값은 렌더러마다 _WM_AvatarFade 로 넣고, 몸, 얼굴 부품, 눈물 셰이더 (WMAvatarFade.hlsl) 가 같은 점무늬로 버림
	/// 얼굴 부품과 눈물은 처음에 꺼져 있어 렌더러 목록에 없음. 각 구동자가 켜면서 몸의 값을 Read 로 따라감
	/// 상태이상 몸 색 (PlayerBodyColors) 과 같은 재질 슬롯의 속성 블록을 읽고 쓰므로 서로 덮어쓰지 않음
	/// </summary>
	public sealed class AvatarCameraFade
	{
		private static readonly int FADE_ID = Shader.PropertyToID("_WM_AvatarFade");

		private readonly List<Material> materials = new();
		// MaterialPropertyBlock 은 MonoBehaviour 생성자 (필드 초기값) 에서 만들 수 없어 처음 쓸 때 만듦
		private MaterialPropertyBlock block;
		private float appliedFade;
		private bool forceWrite = true;

		/// <summary> 거리 하나에 대한 비움 비율. start 이상이면 0, end 이하면 1, 사이는 직선 </summary>
		public static float Coverage(float distance, float startDistance, float endDistance)
			=> Mathf.Clamp01((startDistance - distance) / Mathf.Max(startDistance - endDistance, 0.0001f));

		/// <summary> 몸 렌더러에 써진 비움 비율. block 은 읽기용으로 덮어씀 </summary>
		public static float Read(Renderer body, MaterialPropertyBlock block)
		{
			body.GetPropertyBlock(block, 0);
			return block.HasFloat(FADE_ID) ? block.GetFloat(FADE_ID) : 0f;
		}

		/// <summary> 비움 비율을 속성 블록에 넣음 </summary>
		public static void Set(MaterialPropertyBlock block, float fade) => block.SetFloat(FADE_ID, fade);

		/// <summary> 렌더러 목록이 바뀐 뒤 (모델 교체) 다음 갱신에서 현재 값을 다시 씀 </summary>
		public void MarkDirty() => forceWrite = true;

		public void Update(IReadOnlyList<Renderer> renderers, Bounds bounds, Vector3 cameraPosition, float startDistance, float endDistance)
		{
			float distance = Vector3.Distance(cameraPosition, bounds.ClosestPoint(cameraPosition));
			float fade = Coverage(distance, startDistance, endDistance);
			if (forceWrite == false && Mathf.Approximately(fade, appliedFade))
				return;
			if (forceWrite && fade <= 0f && appliedFade <= 0f)
			{
				forceWrite = false;
				return;
			}
			Write(renderers, fade);
			appliedFade = fade;
			forceWrite = false;
		}

		private void Write(IReadOnlyList<Renderer> renderers, float fade)
		{
			block ??= new MaterialPropertyBlock();
			for (int rendererIndex = 0; rendererIndex < renderers.Count; rendererIndex++)
			{
				Renderer renderer = renderers[rendererIndex];
				if (renderer == null)
					continue;
				renderer.GetSharedMaterials(materials);
				for (int materialIndex = 0; materialIndex < materials.Count; materialIndex++)
				{
					renderer.GetPropertyBlock(block, materialIndex);
					block.SetFloat(FADE_ID, fade);
					renderer.SetPropertyBlock(block, materialIndex);
				}
			}
		}
	}
}
