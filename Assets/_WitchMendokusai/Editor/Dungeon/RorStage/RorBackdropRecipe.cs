using System;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 원경 층 설계. 놀이 구역 밖 먼 능선 띠와 먼 대형 구조물, 모두 충돌 없는 장식
	// 각도는 도, +x 가 0 이고 +z 쪽으로 늘어남. 거리는 Center 에서 잼
	// 굽기 RorBackdrop 이 능선마다 메시 하나를 짓고 재질은 층마다 하나 (안개색으로 바램이 다름)
	[Serializable]
	public sealed class RorBackdropRidge
	{
		public string Name = "ridge";
		[Tooltip("중심에서 능선까지 거리 (m)")] public float Distance = 400f;
		[Tooltip("능선이 서는 방위 가운데와 폭 (도). 폭 360 이면 한 바퀴")] public Vector2 Arc = new(0f, 360f);
		[Tooltip("봉우리 높이 최소와 최대 (m, 구름바다 면 기준)")] public Vector2 Height = new(50f, 110f);
		[Tooltip("밑면 높이 (m). 구름바다보다 낮으면 구름에 잠김")] public float BaseHeight = -60f;
		[Tooltip("봉우리 잡음 길이 (도). 작을수록 잘고 많음")] public float NoiseDegrees = 9f;
		[Tooltip("0 보다 크면 높이를 이 수의 계단으로 깎음 (계단식 절벽)")] public int TerraceSteps;
		[Range(0f, 1f), Tooltip("계단 모서리 부드러움. 0 이 칼날")] public float TerraceSoftness = 0.15f;
		[Range(0f, 1f), Tooltip("안개색으로 바랜 정도. 멀수록 큼")] public float Haze = 0.4f;
		[Tooltip("지층 띠 수 (세로)")] public int StrataRows = 9;
		[Range(0f, 0.6f), Tooltip("지층 띠 명암 흔들림")] public float StrataContrast = 0.22f;
		public Color RockLight = new(0.78f, 0.66f, 0.84f);
		public Color RockDark = new(0.52f, 0.40f, 0.62f);
		[Tooltip("윗면 풀과 이끼 색. 알파 0 이면 없음")] public Color Moss = new(0.60f, 0.70f, 0.42f, 0.6f);
		[Tooltip("높이 1 m 당 윗단이 바깥으로 물러나는 거리 (m). 0 이면 수직 절벽")] public float Lean = 0.35f;
		[Tooltip("각도 칸 수")] public int Segments = 220;
		public int Seed = 1;
	}

	// 먼 대형 구조물 하나. 꼴은 소품 메시 (아치, 고리, 기둥 등) 를 재사용
	[Serializable]
	public sealed class RorBackdropProp
	{
		public string Name = "far prop";
		public RorPropShape Shape = RorPropShape.Arch;
		[Tooltip("방위 (도)와 중심에서 거리 (m)")] public Vector2 Polar = new(0f, 420f);
		[Tooltip("폭, 높이, 깊이 (m)")] public Vector3 Size = new(120f, 80f, 16f);
		[Tooltip("밑 높이 (m, 구름바다 면 기준)")] public float BaseHeight = -40f;
		[Tooltip("앞면이 중심을 바라본 상태에서 더 돌리는 각도 (도)")] public float Yaw;
		[Range(0f, 1f)] public float Damage = 0.3f;
		[Range(0f, 1f), Tooltip("안개색으로 바랜 정도")] public float Haze = 0.5f;
		public Color Tint = new(0.80f, 0.70f, 0.78f);
		public int Seed = 1;
	}

	// 먼 큰 덩어리 군집 한 띠. 윗면이 평평하고 모서리가 둥근 단순한 기둥을 거리별로 겹쳐 세움
	// 면 수를 줄인 큰 형태가 주인공이고 색은 가까운 곳이 진하고 먼 곳은 안개색으로 수렴 (Haze)
	[Serializable]
	public sealed class RorBackdropMass
	{
		public string Name = "mass band";
		[Tooltip("중심에서 띠까지 거리 (m)와 앞뒤로 흩어지는 폭 (m)")] public Vector2 Distance = new(300f, 40f);
		[Tooltip("방위 가운데와 폭 (도). 폭 360 이면 한 바퀴")] public Vector2 Arc = new(90f, 360f);
		public int Count = 10;
		[Tooltip("기둥 높이 최소와 최대 (m)")] public Vector2 Height = new(120f, 260f);
		[Tooltip("기둥 지름 최소와 최대 (m)")] public Vector2 Width = new(60f, 130f);
		[Tooltip("밑 높이 (m, 구름바다 면 기준). 구름바다보다 낮으면 구름에 잠김")] public float BaseHeight = -60f;
		[Range(3, 16), Tooltip("둘레 변 수. 적을수록 큼직한 면")] public int Sides = 9;
		[Tooltip("세로 지층 칸 수")] public int Rows = 6;
		[Range(0f, 0.5f), Tooltip("둘레 모서리 흔들림. 클수록 울퉁불퉁")] public float Roughness = 0.12f;
		[Range(0f, 0.6f), Tooltip("꼭대기로 갈수록 좁아지는 정도")] public float Taper = 0.18f;
		[Range(0f, 0.4f), Tooltip("가운데가 부푸는 정도")] public float Bulge = 0.1f;
		[Range(0f, 0.6f), Tooltip("꼭대기 변마다 높이가 들쭉날쭉한 정도 (높이 비율). 클수록 부서진 윗면")] public float TopBreak = 0f;
		[Range(0f, 0.3f), Tooltip("지층 칸마다 안팎으로 튀어나오고 들어가는 정도. 계단 단면")] public float Ledge = 0f;
		[Range(0f, 0.3f), Tooltip("칸과 변마다 따로 흔들리는 정도. 세로 면이 울퉁불퉁해짐")] public float RowJitter = 0f;
		[Tooltip("앞뒤로 눌린 비율 최소와 최대. 1 이면 원형 단면")] public Vector2 Aspect = new(0.75f, 1.15f);
		[Range(0f, 1f), Tooltip("안개색으로 바랜 정도. 멀수록 큼")] public float Haze = 0.5f;
		[Range(0f, 0.6f), Tooltip("지층 띠 명암 흔들림")] public float StrataContrast = 0.12f;
		public Color RockLight = new(0.70f, 0.58f, 0.74f);
		public Color RockDark = new(0.42f, 0.32f, 0.50f);
		public int Seed = 1;
	}

	// 먼 침엽수 숲 한 줄. 원뿔 단을 쌓은 나무 여러 그루를 메시 하나로 합침
	[Serializable]
	public sealed class RorBackdropForest
	{
		public string Name = "forest";
		[Tooltip("중심에서 숲 줄까지 거리 (m)와 앞뒤로 흩어지는 폭 (m)")] public Vector2 Distance = new(320f, 40f);
		[Tooltip("방위 가운데와 폭 (도)")] public Vector2 Arc = new(90f, 120f);
		public int Count = 40;
		[Tooltip("나무 높이 최소와 최대 (m)")] public Vector2 Height = new(90f, 160f);
		[Tooltip("폭 / 높이")] public float WidthRatio = 0.22f;
		[Tooltip("원뿔 단 수")] public int Tiers = 6;
		[Tooltip("원뿔 둘레 변 수")] public int Sides = 7;
		[Tooltip("뿌리 높이 (m, 구름바다 면 기준)")] public float BaseHeight = 20f;
		[Range(0f, 1f), Tooltip("안개색으로 바랜 정도")] public float Haze = 0.6f;
		public Color RootColor = new(0.34f, 0.20f, 0.26f);
		public Color TipColor = new(0.60f, 0.36f, 0.36f);
		public int Seed = 1;
	}

	// 먼 절벽을 흘러내리는 폭포 띠 하나
	[Serializable]
	public sealed class RorBackdropFall
	{
		public string Name = "fall";
		[Tooltip("방위 (도)와 중심에서 거리 (m)")] public Vector2 Polar = new(60f, 236f);
		[Tooltip("위 폭, 아래 폭 (m)")] public Vector2 Width = new(10f, 24f);
		[Tooltip("꼭대기와 바닥 높이 (m, 구름바다 면 기준)")] public Vector2 Heights = new(60f, -30f);
		[Range(0f, 1f), Tooltip("안개색으로 바랜 정도")] public float Haze = 0.3f;
		public Color TopColor = new(1.00f, 0.94f, 0.88f);
		public Color BottomColor = new(1.00f, 0.84f, 0.76f);
		public int Seed = 1;
	}

	[Serializable]
	public sealed class RorBackdropRecipe
	{
		[Tooltip("방위와 거리를 재는 중심. 보통 섬 가운데")] public Vector2 Center;
		[Tooltip("해 방향에 따른 명암 강도")] public float LightStrength = 0.35f;
		public RorBackdropRidge[] Ridges = Array.Empty<RorBackdropRidge>();
		public RorBackdropProp[] Props = Array.Empty<RorBackdropProp>();
		public RorBackdropMass[] Masses = Array.Empty<RorBackdropMass>();
		public RorBackdropForest[] Forests = Array.Empty<RorBackdropForest>();
		public RorBackdropFall[] Falls = Array.Empty<RorBackdropFall>();
	}
}
