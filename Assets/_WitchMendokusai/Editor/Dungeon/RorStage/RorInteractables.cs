using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	// 땅 위에 정한 상호작용 물체 하나. 이름은 설계도 칸, 자산은 맵 오브젝트 자산 이름
	public readonly struct RorInteractableSpot
	{
		public readonly string Name;
		public readonly RorInteractableKind Kind;
		public readonly string AssetName;
		public readonly Vector3 Position;
		// 설계도 자리에서 옮긴 거리 (m). 0 이면 설계도 그대로
		public readonly float Shift;

		public RorInteractableSpot(string name, RorInteractableKind kind, string assetName, Vector3 position, float shift)
		{
			Name = name;
			Kind = kind;
			AssetName = assetName;
			Position = position;
			Shift = shift;
		}
	}

	// 텔레포터, 상자, 성소 자리를 스테이지 프리팹의 Interactables 아래 빈 표지로 심음. 굽기가 지형 뒤에 호출
	// 표지 이름이 맵 오브젝트 자산 이름 (Resources/MapObjects). 런타임이 표지를 읽어 배치하는 연결은 아직 없음
	public static class RorInteractables
	{
		public const string ROOT_NAME = "Interactables";
		public const float ENTRY_CLEAR_RADIUS = 12f;
		public const float SPAWN_CLEARANCE = 4f;
		public const float SPACING = 6f;
		public const float TELEPORTER_SPACING = 10f;
		public const float MAX_SLOPE = 0.45f;
		public const float TELEPORTER_MAX_SLOPE = 0.3f;
		public const float FOOTPRINT = 2f;
		public const float TELEPORTER_FOOTPRINT = 4f;
		public const float FOOTPRINT_MAX_STEP = 1f;
		public const float RAMP_MAX_WEIGHT = 0.05f;
		public const float TIER_TOLERANCE = 2f;
		public const float FLOATING_EDGE_MASK = 0.08f;
		public const int MIN_COUNT = 10;
		public const int MAX_COUNT = 14;
		public const float SNAP_RADIUS = 8f;
		private const float SNAP_STEP = 1f;
		private const int SNAP_ANGLES = 16;
		private const int FOOTPRINT_ANGLES = 8;
		private const float SLOPE_STEP = 1f;
		private const string ASSET_FOLDER = "Assets/_WitchMendokusai/Domain/Dungeon/MapObject/Resources/MapObjects/";

		// 상자 자산 (분류 Chest) 이 아직 없어 상자를 낳는 성소로 대신함. 상자 자산이 생기면 두 줄만 바꿈
		public static string AssetName(RorInteractableKind kind) => kind switch
		{
			RorInteractableKind.Teleporter => "MO_Teleporter",
			RorInteractableKind.SmallChest => "MO_LuckShrine",
			RorInteractableKind.LargeChest => "MO_BloodShrine",
			RorInteractableKind.BloodShrine => "MO_BloodShrine",
			RorInteractableKind.LuckShrine => "MO_LuckShrine",
			RorInteractableKind.HealSpring => "MO_HealSpring",
			RorInteractableKind.Challenge => "MO_Challenge",
			RorInteractableKind.HoldZone => "MO_HoldZone",
			RorInteractableKind.Scanner => "MO_Scanner",
			_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
		};

		public static void Place(Transform root, IRorStageField field, RorStageRecipe recipe)
		{
			List<RorInteractableSpot> spots = Resolve(field, recipe);
			Transform parent = new GameObject(ROOT_NAME).transform;
			parent.SetParent(root, false);
			foreach (RorInteractableSpot spot in spots)
			{
				string assetPath = ASSET_FOLDER + spot.AssetName + ".asset";
				if (AssetDatabase.LoadAssetAtPath<MapObjectData>(assetPath) == null)
					throw new InvalidOperationException($"{recipe.StageName}: 맵 오브젝트 자산 {assetPath} 없음");
				Transform anchor = new GameObject(spot.AssetName).transform;
				anchor.SetParent(parent, false);
				anchor.localPosition = spot.Position;
				if (spot.Shift > 0f)
					Debug.Log($"[{nameof(RorInteractables)}] {recipe.StageName} {spot.Name}: 금지 자리라 {spot.Shift:0.0}m 옮김");
			}
			Debug.Log($"[{nameof(RorInteractables)}] {recipe.StageName}: 상호작용 물체 {spots.Count}개");
		}

		// 설계도 자리를 검사해 땅 위 자리로. 금지 자리면 SNAP_RADIUS 안 가장 가까운 허용 자리, 없으면 예외
		public static List<RorInteractableSpot> Resolve(IRorStageField field, RorStageRecipe recipe)
		{
			ValidateBudget(recipe);
			List<RorInteractableSpot> spots = new();
			foreach (RorInteractableRecipe entry in recipe.Interactables)
			{
				if (entry.Kind == RorInteractableKind.Teleporter)
					spots.Add(ResolveOne(field, recipe, entry, spots));
			}
			foreach (RorInteractableRecipe entry in recipe.Interactables)
			{
				if (entry.Kind != RorInteractableKind.Teleporter)
					spots.Add(ResolveOne(field, recipe, entry, spots));
			}
			return spots;
		}

		public static void ValidateBudget(RorStageRecipe recipe)
		{
			int teleporters = 0;
			foreach (RorInteractableRecipe entry in recipe.Interactables)
			{
				if (entry.Kind == RorInteractableKind.Teleporter)
					teleporters++;
			}
			int others = recipe.Interactables.Length - teleporters;
			if (teleporters != 1)
				throw new InvalidOperationException($"{recipe.StageName}: 텔레포터 {teleporters}개, 1개여야 함");
			if (others < MIN_COUNT || others > MAX_COUNT)
				throw new InvalidOperationException($"{recipe.StageName}: 상자와 성소 {others}개, {MIN_COUNT}~{MAX_COUNT}개여야 함");
		}

		private static RorInteractableSpot ResolveOne(IRorStageField field, RorStageRecipe recipe, RorInteractableRecipe entry, List<RorInteractableSpot> placed)
		{
			bool teleporter = entry.Kind == RorInteractableKind.Teleporter;
			for (float radius = 0f; radius <= SNAP_RADIUS; radius += SNAP_STEP)
			{
				int angles = radius > 0f ? SNAP_ANGLES : 1;
				for (int i = 0; i < angles; i++)
				{
					float angle = Mathf.PI * 2f * i / angles;
					Vector2 point = entry.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
					if (IsAllowed(field, point, teleporter, out float height) == false)
						continue;
					if (IsSpaced(point, teleporter, placed) == false)
						continue;
					return new RorInteractableSpot(entry.Name, entry.Kind, AssetName(entry.Kind), new Vector3(point.x, height, point.y), radius);
				}
			}
			throw new InvalidOperationException($"{recipe.StageName}: {entry.Name} {entry.Position} 반경 {SNAP_RADIUS}m 안에 허용 자리 없음");
		}

		// 밟는 땅, 진입과 생성 자리 밖, 경사로 밖, 완만, 발치에 절벽 없음, 갈 수 있는 높이. 텔레포터는 가장 위 단
		public static bool IsAllowed(IRorStageField field, Vector2 point, bool teleporter, out float height)
		{
			RorStageRecipe recipe = field.Recipe;
			height = 0f;
			if (point.magnitude < ENTRY_CLEAR_RADIUS)
				return false;
			foreach (Vector2 spawn in recipe.SpawnPoints)
			{
				if (Vector2.Distance(point, spawn) < SPAWN_CLEARANCE)
					return false;
			}
			if (IsWalkable(field, point, out height) == false)
				return false;
			if (field.RampWeight(point, out float _, out float _) > RAMP_MAX_WEIGHT)
				return false;
			float topHeight = TopTierHeight(recipe);
			if (height > topHeight + TIER_TOLERANCE)
				return false;
			if (teleporter && height < topHeight - TIER_TOLERANCE)
				return false;
			float maxSlope = teleporter ? TELEPORTER_MAX_SLOPE : MAX_SLOPE;
			if (field.Slope(point, SLOPE_STEP) > maxSlope)
				return false;
			float footprint = teleporter ? TELEPORTER_FOOTPRINT : FOOTPRINT;
			for (int i = 0; i < FOOTPRINT_ANGLES; i++)
			{
				float angle = Mathf.PI * 2f * i / FOOTPRINT_ANGLES;
				Vector2 edge = point + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * footprint;
				if (IsWalkable(field, edge, out float edgeHeight) == false)
					return false;
				if (Mathf.Abs(edgeHeight - height) > FOOTPRINT_MAX_STEP)
					return false;
				if (field.Slope(edge, SLOPE_STEP) > maxSlope)
					return false;
			}
			return true;
		}

		// 부유섬은 주 덩이 가장자리 굴림 안쪽만 (위성 덩이는 장식이라 못 밟음), 바닥 격자는 둘레 벽 밖
		public static bool IsWalkable(IRorStageField field, Vector2 point, out float height)
		{
			if (field.TrySurface(point, out height, out float _) == false)
				return false;
			if (field is RorTerrainField)
				return RorTerrainField.Mask(field.Recipe.Main, point) > FLOATING_EDGE_MASK;
			if (field is RorGridField grid)
				return grid.InsideGrid(point) && grid.RimFactor(point) <= 0f;
			throw new InvalidOperationException($"{field.Recipe.StageName}: 지형 종류 {field.GetType().Name} 처리 없음");
		}

		public static float TopTierHeight(RorStageRecipe recipe)
		{
			float top = float.NegativeInfinity;
			foreach (RorTier tier in recipe.Tiers)
				top = Mathf.Max(top, tier.Height);
			return top;
		}

		private static bool IsSpaced(Vector2 point, bool teleporter, List<RorInteractableSpot> placed)
		{
			foreach (RorInteractableSpot spot in placed)
			{
				bool nearTeleporter = teleporter || spot.Kind == RorInteractableKind.Teleporter;
				float spacing = nearTeleporter ? TELEPORTER_SPACING : SPACING;
				if (Vector2.Distance(point, new Vector2(spot.Position.x, spot.Position.z)) < spacing)
					return false;
			}
			return true;
		}
	}
}
