using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	// 크기 비교 진열. 몬스터, 플레이어 모델, 소품을 키 순으로 줄 세우고 이름과 잰 높이 (u) 를 붙임. 정본 memo/wm/design/art/scale-canon.md
	// 몬스터는 기존 진열 임대 (허수아비) 로 세우고, 플레이어 모델과 소품은 프리팹을 그대로 세움 (동작 없음)
	public sealed partial class DevShowcase
	{
		private const string SCALE_MARK_NAME = "ScaleMark ";

		private bool scaleMode;
		private Camera scaleCamera;
		private float scaleLineStartX;
		private float scaleLineEndX;
		private float scaleLineY;
		private float scaleLineZ;
		private float scaleCameraX;
		private Texture2D scaleCheckerTexture;
		private float sceneryElapsed;
		private readonly List<Renderer> hiddenScenery = new();
		private readonly List<MeadowGrass> hiddenGrass = new();

		// 키가 같으면 이름 순. 잰 값이 없으면 0
		private sealed class ScaleEntry
		{
			public string Name;
			public float Height;
			public Monster Monster;
			public GameObject Prefab;
			public float PrefabScale = 1f;
		}

		/// <summary> 크기 비교 진열판으로 이동 </summary>
		public void EnterScale()
		{
			scaleMode = true;
			EnterDungeon();
		}

		private void LayoutScaleLineup(Vector3 origin)
		{
			AddLabel(CellPosition(origin, data.Origin.x, cursorForward), $"{data.ScaleSectionTitle}. 기준 인물 {data.ReferenceHeight:0.0#} u", data.SectionLabelScale, data.SectionLabelColor, data.SectionLabelOffset);
			cursorForward += data.SectionTitleGap;

			// 한 줄. 전부 키 순 (작은 것부터), 구분은 이름표 첫 줄 앞 표식
			List<ScaleEntry> entries = new();
			entries.AddRange(AvatarEntries());
			entries.AddRange(MonsterEntries());
			entries.AddRange(PropEntries());
			LayoutScaleLine(origin, entries);
		}

		private List<ScaleEntry> AvatarEntries()
		{
			List<ScaleEntry> entries = new();
			foreach (PlayerAvatarModels.Entry entry in PlayerAvatarModels.Load().Entries)
			{
				if (entry.Prefab == null)
					continue;
				entries.Add(new ScaleEntry { Name = entry.DisplayName, Prefab = entry.Prefab, PrefabScale = entry.Scale });
			}
			return entries;
		}

		private List<ScaleEntry> MonsterEntries()
		{
			List<ScaleEntry> entries = new();
			foreach (Monster monster in DisplayMonsters())
				entries.Add(new ScaleEntry { Name = monster.Type == MonsterType.Boss ? monster.Name + data.BossSuffix : monster.Name, Monster = monster, Prefab = monster.Prefab });
			return entries;
		}

		private string ScalePropLabel(string prefabName)
		{
			foreach (DevShowcaseNameLabel nameLabel in data.ScaleNameLabels)
			{
				if (nameLabel.PrefabName == prefabName && string.IsNullOrEmpty(nameLabel.Label) == false)
					return nameLabel.Label;
			}
			return prefabName;
		}

		private List<ScaleEntry> PropEntries()
		{
			List<ScaleEntry> entries = new();
			foreach (GameObject prop in data.ScaleProps)
			{
				if (prop != null)
					entries.Add(new ScaleEntry { Name = ScalePropLabel(prop.name), Prefab = prop });
			}
			return entries;
		}

		// 한 줄 (영상 방식). 키 순으로 x 방향 일렬, 눈금자는 처음과 일정 칸마다, 기준 높이선은 줄 전체
		private void LayoutScaleLine(Vector3 origin, List<ScaleEntry> entries)
		{
			entries.RemoveAll(entry => IsSkippedByName(entry.Name));
			foreach (ScaleEntry entry in entries)
				entry.Height = MeasurePrefabHeight(entry);
			entries.Sort((left, right) =>
			{
				int byHeight = left.Height.CompareTo(right.Height);
				return byHeight != 0 ? byHeight : string.CompareOrdinal(left.Name, right.Name);
			});

			LogScaleTable(entries);
			float forward = cursorForward;
			float width = Mathf.Max(0, entries.Count - 1) * data.ScaleSpacing;
			AddReferenceLine(CellPosition(origin, data.Origin.x, forward), width + data.ScaleSpacing);
			for (int index = 0; index < entries.Count; index++)
			{
				float right = data.Origin.x + index * data.ScaleSpacing;
				if (index % data.ScaleRulerEvery == 0)
					AddRuler(CellPosition(origin, right - data.ScaleSpacing * 0.5f, forward));
				PlaceScaleEntry(entries[index], CellPosition(origin, right, forward));
			}
			BuildScaleView(CellPosition(origin, data.Origin.x, forward), CellPosition(origin, data.Origin.x + width, forward));
			cursorForward += data.ScaleRowSpacing + data.SectionGap;
		}

		// 줄 전용 옆모습 카메라와 바닥 띠. 카메라는 주인공 x 를 따라 줄 안에서만 움직임 (걸으면 넘어감)
		private void BuildScaleView(Vector3 start, Vector3 end)
		{
			scaleLineStartX = start.x;
			scaleLineEndX = end.x;
			scaleLineY = start.y;
			scaleLineZ = start.z;
			scaleCameraX = start.x;

			GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
			ground.name = "Scale ground";
			Object.Destroy(ground.GetComponent<Collider>());
			ground.transform.SetParent(root.transform, false);
			float length = end.x - start.x + data.ScaleSpacing * 2f;
			ground.transform.position = new Vector3((start.x + end.x) * 0.5f, start.y - 0.05f, start.z + data.ScaleBackdropDistance - data.ScaleGroundDepth * 0.5f);
			ground.transform.localScale = new Vector3(length, 0.1f, data.ScaleGroundDepth);
			ApplyChecker(ground, length, data.ScaleGroundDepth);

			GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
			wall.name = "Scale backdrop";
			Object.Destroy(wall.GetComponent<Collider>());
			wall.transform.SetParent(root.transform, false);
			float wallHeight = data.ScaleViewHeight + data.ScaleViewBottom;
			wall.transform.position = new Vector3((start.x + end.x) * 0.5f, start.y + wallHeight * 0.5f, start.z + data.ScaleBackdropDistance);
			wall.transform.localScale = new Vector3(length, wallHeight, 0.1f);
			ApplyChecker(wall, length, wallHeight);
			HideWorldScenery();

			GameObject cameraObject = new GameObject("Scale camera");
			cameraObject.transform.SetParent(root.transform, false);
			scaleCamera = cameraObject.AddComponent<Camera>();
			scaleCamera.orthographic = false;
			scaleCamera.fieldOfView = data.ScaleCameraFov;
			scaleCamera.clearFlags = CameraClearFlags.SolidColor;
			scaleCamera.backgroundColor = data.ScaleBackgroundColor;
			scaleCamera.nearClipPlane = 0.3f;
			scaleCamera.farClipPlane = 400f;
			Camera main = Camera.main;
			scaleCamera.depth = main != null ? main.depth + 1f : 10f;
			UpdateScaleCamera(true);
		}

		// 체크무늬 면. 한 칸 ScaleCheckerSize u, 질감은 런타임에 만든 2x2 점 필터
		private void ApplyChecker(GameObject piece, float width, float height)
		{
			if (scaleCheckerTexture == null)
			{
				scaleCheckerTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "ScaleChecker" };
				scaleCheckerTexture.SetPixels(new[] { data.ScaleCheckerA, data.ScaleCheckerB, data.ScaleCheckerB, data.ScaleCheckerA });
				scaleCheckerTexture.Apply();
			}
			MeshRenderer renderer = piece.GetComponent<MeshRenderer>();
			if (data.PadMaterial != null)
				renderer.sharedMaterial = data.PadMaterial;
			Material material = renderer.material;
			material.color = Color.white;
			material.mainTexture = scaleCheckerTexture;
			material.mainTextureScale = new Vector2(width / (data.ScaleCheckerSize * 2f), height / (data.ScaleCheckerSize * 2f));
		}

		// 진열 동안 월드 풀과 바닥 조각을 가림 (이름 조각 목록). 풀과 바닥은 풀링이라 틱마다 다시 훑음. 판 정리 때 되돌림
		private void HideWorldScenery()
		{
			foreach (Renderer sceneryRenderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
			{
				if (sceneryRenderer.enabled == false || sceneryRenderer.transform.IsChildOf(root.transform) || IsScenery(sceneryRenderer) == false)
					continue;
				sceneryRenderer.enabled = false;
				hiddenScenery.Add(sceneryRenderer);
			}
			foreach (MeadowGrass grass in Object.FindObjectsByType<MeadowGrass>(FindObjectsInactive.Exclude))
			{
				if (grass.enabled)
				{
					grass.enabled = false;
					hiddenGrass.Add(grass);
				}
			}
		}

		// 본체나 조상 중 하나의 이름에 목록 조각이 들면 월드 장식
		private bool IsScenery(Renderer sceneryRenderer)
		{
			for (Transform node = sceneryRenderer.transform; node != null; node = node.parent)
			{
				foreach (string part in data.ScaleHideNameParts)
				{
					if (string.IsNullOrEmpty(part) == false && node.name.Contains(part))
						return true;
				}
			}
			return false;
		}

		private void RestoreWorldScenery()
		{
			foreach (Renderer sceneryRenderer in hiddenScenery)
				if (sceneryRenderer != null)
					sceneryRenderer.enabled = true;
			foreach (MeadowGrass grass in hiddenGrass)
				if (grass != null)
					grass.enabled = true;
			hiddenScenery.Clear();
			hiddenGrass.Clear();
		}

		// 매 틱. 주인공 x 를 부드럽게 따라감
		private void UpdateScaleCamera(bool snap = false)
		{
			if (scaleCamera == null)
				return;
			sceneryElapsed += Time.unscaledDeltaTime;
			if (sceneryElapsed >= data.MaintenanceSeconds)
			{
				sceneryElapsed = 0f;
				HideWorldScenery();
				// 진열 동안 자동 공격을 걷음 (탄과 효과가 화면에 섞이지 않게)
				DevCombatTools.EquipOnly(null);
			}
			PlayerObject player = playerProvider.CurrentObject;
			float target = player != null ? Mathf.Clamp(player.UnitMovement.Position.x, scaleLineStartX, scaleLineEndX) : scaleCameraX;
			scaleCameraX = snap ? target : Mathf.Lerp(scaleCameraX, target, 0.15f);
			Vector3 position = new Vector3(scaleCameraX, scaleLineY + data.ScaleCameraHeight, scaleLineZ - data.ScaleCameraDistance);
			Vector3 lookTarget = new Vector3(scaleCameraX, scaleLineY + data.ScaleLookHeight, scaleLineZ);
			scaleCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookTarget - position));
		}

		// 개발용 더미 같은 이름 조각은 줄에서 뺌
		private bool IsSkippedByName(string entryName)
		{
			foreach (string part in data.ScaleSkipNameParts)
			{
				if (string.IsNullOrEmpty(part) == false && entryName.Contains(part))
					return true;
			}
			return false;
		}

		private void PlaceScaleEntry(ScaleEntry entry, Vector3 position)
		{
			MonsterCell monsterCell = null;
			if (entry.Monster != null)
			{
				monsterCell = new MonsterCell { Monster = entry.Monster, Home = position };
				monsterCells.Add(monsterCell);
			}
			else
			{
				GameObject instance = Object.Instantiate(entry.Prefab, root.transform);
				instance.transform.position = position;
				// 카메라 (뒤에서 앞을 봄) 쪽을 보게 돌림
				instance.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
				instance.transform.localScale = instance.transform.localScale * entry.PrefabScale;
				instance.name = SCALE_MARK_NAME + entry.Name;
				RemoveColliders(instance);
			}
			AddLabel(position, ScaleLabelText(entry), data.LabelScale, ScaleLabelColor(entry), data.LabelOffset);
		}

		// 크기 표 (정렬된 순서). 정본 scale-canon.md 의 수치는 이 표에서 옮김
		private void LogScaleTable(List<ScaleEntry> sorted)
		{
			System.Text.StringBuilder table = new();
			foreach (ScaleEntry entry in sorted)
				table.AppendLine($"{entry.Name} / {entry.Height:0.00} u / {entry.Height / data.ReferenceHeight * 100f:0}%");
			Debug.Log($"[{nameof(DevShowcase)}] 키 표 (기준 {data.ReferenceHeight:0.0#} u)" + System.Environment.NewLine + table);
		}

		private string ScaleLabelText(ScaleEntry entry)
		{
			float ratio = data.ReferenceHeight <= 0f ? 0f : entry.Height / data.ReferenceHeight * 100f;
			return $"{entry.Name}\n{entry.Height:0.00} u ({ratio:0}%)";
		}

		// 기준 인물보다 크면 노랑, 작으면 흰색. 몸체를 못 잰 것은 회색
		private Color ScaleLabelColor(ScaleEntry entry)
		{
			if (entry.Height <= 0f)
				return Color.gray;
			return entry.Height > data.ReferenceHeight ? data.ScaleTallColor : data.LabelColor;
		}

		// 모델을 켜지 않은 부모 밑에 세워 높이만 재고 지움 (깨우기 함수가 돌지 않음).
		// 몬스터는 몸이 BodyPrefab3D 에 있고 나올 때 몬스터 루트 밑에 붙으므로, 그 모델을 몬스터 루트 배율로 잼 (소환하지 않음)
		private float MeasurePrefabHeight(ScaleEntry entry)
		{
			GameObject model = entry.Prefab;
			float scale = entry.PrefabScale;
			if (entry.Monster != null)
			{
				GameObject body = MonsterViewSettings.ResolveBody(entry.Monster.BodyPrefab3D);
				if (body != null)
				{
					model = body;
					scale = entry.Prefab.transform.localScale.y;
				}
			}
			GameObject scratch = new GameObject("ScaleMeasureScratch");
			scratch.SetActive(false);
			try
			{
				GameObject instance = Object.Instantiate(model, scratch.transform);
				instance.transform.position = Vector3.zero;
				instance.transform.rotation = Quaternion.identity;
				instance.transform.localScale = instance.transform.localScale * scale;
				return ScaleMeasure.BodyHeight(instance);
			}
			finally
			{
				Object.DestroyImmediate(scratch);
			}
		}

		private static void RemoveColliders(GameObject instance)
		{
			foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
				Object.Destroy(collider);
		}

		// 줄 왼쪽 눈금자. 1 u 마다 띠, 2 u 마다 숫자
		private void AddRuler(Vector3 position)
		{
			int bands = Mathf.CeilToInt(data.RulerHeight);
			for (int band = 0; band < bands; band++)
			{
				float low = band;
				float high = Mathf.Min(band + 1f, data.RulerHeight);
				GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
				piece.name = "Ruler band " + band;
				Object.Destroy(piece.GetComponent<Collider>());
				piece.transform.SetParent(root.transform, false);
				piece.transform.position = position + Vector3.up * ((low + high) * 0.5f);
				piece.transform.localScale = new Vector3(data.RulerWidth, high - low, data.RulerWidth);
				ApplyColor(piece, band % 2 == 0 ? data.RulerColorA : data.RulerColorB);
				if (band % 2 == 0)
					AddLabel(position, (band + 1).ToString(), data.LabelScale * 0.6f, data.LabelColor, new Vector3(-data.RulerWidth * 2f, high, 0f));
			}
		}

		// 기준 인물 키 높이의 가로선
		private void AddReferenceLine(Vector3 position, float width)
		{
			GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
			line.name = "Reference line";
			Object.Destroy(line.GetComponent<Collider>());
			line.transform.SetParent(root.transform, false);
			line.transform.position = position + new Vector3(width * 0.5f - data.ScaleSpacing * 0.5f, data.ReferenceHeight, 0f);
			line.transform.localScale = new Vector3(width, data.ReferenceLineThickness, data.ReferenceLineThickness);
			ApplyColor(line, data.ReferenceLineColor);
		}

		private void ApplyColor(GameObject piece, Color color)
		{
			MeshRenderer renderer = piece.GetComponent<MeshRenderer>();
			if (data.PadMaterial != null)
				renderer.sharedMaterial = data.PadMaterial;
			renderer.material.color = color;
		}
	}
}
