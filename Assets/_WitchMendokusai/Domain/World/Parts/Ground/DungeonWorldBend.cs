using UnityEngine;

namespace WitchMendokusai
{
	// 던전 (생존 맵) 의 둥근 지평선 값 소유자. 마을의 VillageLook 과 같은 전역 값 (_WM_WorldBend) 을 쥠
	// 값은 SurvivalFeelConfig 가 가짐. 스테이지가 켜질 때 넣고 꺼질 때 0 으로 되돌림 (GroundGenerator 의 OnEnable, OnDisable)
	// 몸이 셰이더 밖에 있는 것 (몬스터 발, 바닥 그림자) 은 Drop 으로 같은 만큼 내림
	public static class DungeonWorldBend
	{
		private static readonly int WORLD_BEND = Shader.PropertyToID("_WM_WorldBend");
		private static readonly int WORLD_BEND_FREE = Shader.PropertyToID("_WM_WorldBendFree");

		private static float ownedBend;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() => ownedBend = 0f;

		public static void Apply(SurvivalFeelConfig config)
		{
			if (config == null || config.UseWorldBend == false || config.BendShader == null || config.WorldBend <= 0f)
				return;
			ownedBend = config.WorldBend;
			Shader.SetGlobalFloat(WORLD_BEND, config.WorldBend);
			Shader.SetGlobalFloat(WORLD_BEND_FREE, config.WorldBendFree);
		}

		// 다른 스테이지 (마을) 가 먼저 켜서 값을 덮었으면 그 값은 건드리지 않음
		public static void Release()
		{
			if (ownedBend > 0f && Mathf.Approximately(Shader.GetGlobalFloat(WORLD_BEND), ownedBend))
				Shader.SetGlobalFloat(WORLD_BEND, 0f);
			ownedBend = 0f;
		}

		// WMWorldBend.hlsl 의 WMWorldBend 와 같은 식. 카메라에서 수평으로 멀수록 땅이 내려간 만큼 (m, 양수)
		public static float Drop(Vector3 position)
		{
			float bend = Shader.GetGlobalFloat(WORLD_BEND);
			if (bend <= 0f)
				return 0f;
			Camera view = ViewCameraResolver.Current;
			if (view == null)
				return 0f;
			Vector3 cameraPosition = view.transform.position;
			float distance = Mathf.Sqrt((position.x - cameraPosition.x) * (position.x - cameraPosition.x) + (position.z - cameraPosition.z) * (position.z - cameraPosition.z));
			float excess = Mathf.Max(0f, distance - Shader.GetGlobalFloat(WORLD_BEND_FREE));
			return bend * excess * excess;
		}
	}
}
