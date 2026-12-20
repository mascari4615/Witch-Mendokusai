using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>증강 타워 디펜스의 겉모습. 그림, 색, 크기, 시점. 규칙 수치는 여기 없고 <see cref="Content"/> 글 파일에</summary>
	[CreateAssetMenu(menuName = "WM/AugmentDefense/Settings")]
	public sealed class AugmentDefenseSettings : ScriptableObject
	{
		[Serializable]
		public sealed class UnitArt : AugmentDefenseModelArt
		{
			public string Id;
		}

		[Serializable]
		public sealed class EnemyArt : AugmentDefenseModelArt
		{
			public AugmentDefenseEnemyKind Kind;
		}

		/// <summary>초상을 찍는 카메라와 조명</summary>
		[Serializable]
		public sealed class PortraitStudio
		{
			[field: SerializeField, Min(16)] public int TextureSize { get; private set; } = 256;
			[field: SerializeField, Range(1f, 90f)] public float FieldOfView { get; private set; } = 20f;
			[field: SerializeField, Range(-90f, 90f), Tooltip("정면에서 옆으로 돈 각도")] public float CameraYaw { get; private set; } = 18f;
			[field: SerializeField, Range(-30f, 60f), Tooltip("위에서 내려다보는 각도")] public float CameraPitch { get; private set; } = 8f;
			[field: SerializeField, Range(0.2f, 1f), Tooltip("캐릭터는 머리부터 키의 이만큼만 담음")] public float CharacterCrop { get; private set; } = 0.72f;
			[field: SerializeField, Min(1f), Tooltip("둘레에 두는 숨 (배율)")] public float Slack { get; private set; } = 1.08f;
			[field: SerializeField, Tooltip("카메라가 보는 쪽에서 아래로, 옆으로 돌린 빛의 각도")] public Vector3 LightAngles { get; private set; } = new(30f, -30f, 0f);
			[field: SerializeField] public Color LightColor { get; private set; } = Color.white;
			[field: SerializeField, Min(0f)] public float LightIntensity { get; private set; } = 1f;
			[field: SerializeField, Tooltip("그늘에도 고르게 드는 빛")] public Color AmbientColor { get; private set; } = new(0.55f, 0.55f, 0.6f);
		}

		[Serializable]
		public sealed class ToneColor
		{
			public AugmentDefenseTone Tone;
			public Color Color = Color.white;
		}

		[Serializable]
		public sealed class FamilyColor
		{
			public AugmentDefenseFamily Family;
			public Color Color = Color.white;
		}

		[Serializable]
		public sealed class TerrainColor
		{
			public string Id;
			public Color Color = Color.white;
		}

		[Serializable]
		public sealed class StatusTint
		{
			public Color Freeze = new(0.58f, 0.85f, 1f);
			public Color Vulnerable = new(0.84f, 0.7f, 0.91f);
			public Color ArmorBreak = new(0.95f, 0.81f, 0.54f);
			public Color Wet = new(0.55f, 0.85f, 0.84f);
			public Color Slow = new(0.73f, 0.9f, 0.95f);
			public Color Burn = new(1f, 0.74f, 0.62f);
		}

		[field: Header("Data")]
		[field: SerializeField] public TextAsset Content { get; private set; }
		[field: SerializeField] public TextAsset Courtyard { get; private set; }
		[field: SerializeField] public StyleSheet Style { get; private set; }
		[field: SerializeField, Min(1)] public int MaxSpeed { get; private set; } = 3;
		[field: SerializeField, Min(0)] public int ToastMilliseconds { get; private set; } = 1400;

		[field: Header("Art")]
		[field: SerializeField] public Material Solid { get; private set; }
		[field: SerializeField] public Material Shadow { get; private set; }
		[field: SerializeField] public Material Overlay { get; private set; }
		[field: SerializeField] public List<UnitArt> Units { get; private set; } = new();
		[field: SerializeField] public List<EnemyArt> Enemies { get; private set; } = new();
		[field: SerializeField] public PortraitStudio Portrait { get; private set; } = new();
		[field: SerializeField] public List<ToneColor> Tones { get; private set; } = new();
		[field: SerializeField] public List<FamilyColor> Families { get; private set; } = new();
		[field: SerializeField] public List<TerrainColor> Terrains { get; private set; } = new();
		[field: SerializeField] public StatusTint Status { get; private set; } = new();

		[field: Header("Field")]
		[field: SerializeField, Tooltip("전장 좌표 몇이 1m 인가")] public float UnitsPerMeter { get; private set; } = 50f;
		[field: SerializeField] public Vector2 GroundSize { get; private set; } = new(150f, 110f);
		[field: SerializeField] public Vector2 PaverSize { get; private set; } = new(2.4f, 1.2f);
		[field: SerializeField] public float PaverGap { get; private set; } = 0.035f;
		[field: SerializeField] public Color Grout { get; private set; } = new(0.6f, 0.61f, 0.5f);
		[field: SerializeField] public List<Color> Pavers { get; private set; } = new();
		[field: SerializeField] public Color Road { get; private set; } = new(0.86f, 0.8f, 0.64f);
		[field: SerializeField] public Color RoadEdge { get; private set; } = new(0.35f, 0.23f, 0.2f);
		[field: SerializeField] public float RoadEdgeWidth { get; private set; } = 0.06f;
		[field: SerializeField, Tooltip("적이 들어오는 쪽 화살표")] public Color EntryMark { get; private set; } = new(0.78f, 0.36f, 0.3f);
		[field: SerializeField, Min(0)] public int EntryMarkCount { get; private set; } = 3;
		[field: SerializeField, Tooltip("화살표 크기와 사이 간격 (m)")] public Vector2 EntryMarkSize { get; private set; } = new(0.5f, 0.6f);
		[field: SerializeField, Tooltip("겹친 바닥 면의 높이 (m). 바닥돌, 길, 그림자 순")] public Vector3 FloorLevels { get; private set; } = new(0.01f, 0.04f, 0.065f);
		[field: SerializeField] public Color Ink { get; private set; } = new(0.19f, 0.2f, 0.26f);
		[field: SerializeField] public Color ShadowColor { get; private set; } = new(0.2f, 0.28f, 0.3f, 0.5f);
		[field: SerializeField, Tooltip("해가 있는 쪽. 면의 밝기와 그림자 방향을 같이 정함")] public Vector3 SunDirection { get; private set; } = new(-10f, 22f, -9f);
		[field: SerializeField] public float SideTone { get; private set; } = 0.92f;
		[field: SerializeField] public float DarkTone { get; private set; } = 0.64f;
		[field: SerializeField] public float ObstacleHeight { get; private set; } = 0.42f;

		[field: Header("Gate")]
		[field: SerializeField] public Color GateStone { get; private set; } = new(0.77f, 0.7f, 0.55f);
		[field: SerializeField] public Color GateRing { get; private set; } = new(0.9f, 0.84f, 0.68f);
		[field: SerializeField] public Color GateCore { get; private set; } = new(0.78f, 0.24f, 0.3f);
		[field: SerializeField] public float GateRadius { get; private set; } = 0.62f;
		[field: SerializeField, Tooltip("길 끝에서 전장 안쪽으로 들인 거리")] public float GateInset { get; private set; } = 0.5f;

		[field: Header("Pieces")]
		[field: SerializeField, Tooltip("몸이 이보다 넓으면 키 대신 폭에 맞춤 (m)")] public float UnitMaxWidth { get; private set; } = 1.5f;
		[field: SerializeField, Tooltip("쏘지 않을 때 보는 쪽 (y 도). 카메라 쪽이 180")] public float UnitIdleYaw { get; private set; } = 165f;
		[field: SerializeField, Min(0f), Tooltip("쏜 뒤 대상 쪽을 보고 있는 초")] public float UnitAimSeconds { get; private set; } = 1.4f;
		[field: SerializeField, Tooltip("초당 도는 각도")] public float UnitTurnSpeed { get; private set; } = 540f;
		[field: SerializeField, Tooltip("공격이 나가는 높이 (m)")] public float UnitHandHeight { get; private set; } = 0.75f;
		[field: SerializeField] public Color UnitBase { get; private set; } = new(0.5f, 0.43f, 0.42f);
		[field: SerializeField] public float UnitBaseHeight { get; private set; } = 0.12f;
		[field: SerializeField, Tooltip("공격 순간 커지는 비율")] public float AttackPunch { get; private set; } = 0.12f;
		[field: SerializeField] public float AttackSeconds { get; private set; } = 0.16f;
		[field: SerializeField] public float HitSeconds { get; private set; } = 0.1f;
		[field: SerializeField] public Color HitColor { get; private set; } = new(1f, 0.66f, 0.6f);
		[field: SerializeField] public Vector2 HealthBarSize { get; private set; } = new(0.62f, 0.07f);
		[field: SerializeField] public Vector2 BossBarSize { get; private set; } = new(1.4f, 0.11f);
		[field: SerializeField] public Color HealthBack { get; private set; } = new(0.14f, 0.12f, 0.16f, 0.9f);
		[field: SerializeField] public Color HealthFill { get; private set; } = new(0.62f, 0.86f, 0.55f);
		[field: SerializeField] public Color BossFill { get; private set; } = new(0.93f, 0.42f, 0.4f);

		[field: Header("Placing")]
		[field: SerializeField] public Color GridLine { get; private set; } = new(0.79f, 0.91f, 0.8f, 0.2f);
		[field: SerializeField] public Color Valid { get; private set; } = new(0.64f, 0.89f, 0.68f, 0.85f);
		[field: SerializeField] public Color Invalid { get; private set; } = new(0.94f, 0.44f, 0.4f, 0.85f);
		[field: SerializeField] public Color Merge { get; private set; } = new(1f, 0.85f, 0.5f, 0.95f);
		[field: SerializeField] public float RangeLineWidth { get; private set; } = 0.06f;
		[field: SerializeField, Range(0f, 1f)] public float RangeFillAlpha { get; private set; } = 0.1f;

		[field: Header("Camera")]
		[field: SerializeField] public float TopDownPitch { get; private set; } = 89.9f;
		[field: SerializeField] public float TopDownSeconds { get; private set; } = 0.32f;
		[field: SerializeField, Tooltip("상단 막대가 가리는 높이 (화면 높이 비율)")] public float MarginTop { get; private set; } = 0.08f;
		[field: SerializeField, Tooltip("상점이 가리는 높이 (화면 높이 비율)")] public float MarginBottom { get; private set; } = 0.2f;
		[field: SerializeField, Tooltip("왼쪽 줄이 가리는 폭 (화면 높이 비율)")] public float MarginLeft { get; private set; } = 0.08f;
		[field: SerializeField] public float MarginRight { get; private set; } = 0.02f;
		[field: SerializeField, Tooltip("전장 둘레에 두는 숨 (배율)")] public float FrameSlack { get; private set; } = 1.14f;
		[field: SerializeField] public float MaxZoom { get; private set; } = 3f;
		[field: SerializeField] public float ZoomPerNotch { get; private set; } = 2.4f;
		[field: SerializeField] public float PanLimit { get; private set; } = 10f;

		public UnitArt Unit(string id) => Units.Find(art => art.Id == id);
		public EnemyArt Enemy(AugmentDefenseEnemyKind kind) => Enemies.Find(art => art.Kind == kind);
		public Color Tone(AugmentDefenseTone tone) => Tones.Find(look => look.Tone == tone).Color;
		public Color Family(AugmentDefenseFamily family) => Families.Find(look => look.Family == family).Color;
		public Color Terrain(string id) => Terrains.Find(look => look.Id == id).Color;

		/// <summary>전장 좌표를 무대 기준 자리로. 전장의 y 는 화면 아래로 자라고 무대의 z 는 뒤로 자람</summary>
		public Vector3 ToStage(AugmentDefenseField field, AugmentDefensePoint point, float height = 0f) => new(
			(float)(point.X - (field.Width / 2)) / UnitsPerMeter,
			height,
			(float)((field.Height / 2) - point.Y) / UnitsPerMeter);

		public AugmentDefensePoint ToField(AugmentDefenseField field, Vector3 position) => new(
			(position.x * UnitsPerMeter) + (field.Width / 2),
			(field.Height / 2) - (position.z * UnitsPerMeter));

		/// <summary>면의 방향에 따라 세 단계로 나뉘는 만화풍 밝기</summary>
		public Func<Vector3, Color> Shade(Color color) => normal =>
		{
			float facing = Vector3.Dot(normal, SunDirection.normalized);
			float tone = DarkTone;
			if (normal.y > 0.5f && facing > 0f)
				tone = 1f;
			else if (facing > 0f)
				tone = SideTone;
			return new Color(color.r * tone, color.g * tone, color.b * tone, color.a);
		};
	}
}
