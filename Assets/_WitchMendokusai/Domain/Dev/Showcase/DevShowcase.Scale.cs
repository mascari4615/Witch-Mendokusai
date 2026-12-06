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

			LayoutScaleRow(origin, "플레이어 모델", AvatarEntries());
			LayoutScaleRow(origin, "몬스터", MonsterEntries());
			LayoutScaleRow(origin, "소품과 자연물", PropEntries());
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

		private List<ScaleEntry> PropEntries()
		{
			List<ScaleEntry> entries = new();
			foreach (GameObject prop in data.ScaleProps)
			{
				if (prop != null)
					entries.Add(new ScaleEntry { Name = prop.name, Prefab = prop });
			}
			return entries;
		}

		// 한 구역: 제목, 눈금자, 기준 높이선, 키 순 줄 (작은 것부터). 칸 수가 넘으면 다음 줄
		private void LayoutScaleRow(Vector3 origin, string title, List<ScaleEntry> entries)
		{
			if (entries.Count == 0)
				return;
			foreach (ScaleEntry entry in entries)
				entry.Height = MeasurePrefabHeight(entry);
			entries.Sort((left, right) =>
			{
				int byHeight = left.Height.CompareTo(right.Height);
				return byHeight != 0 ? byHeight : string.CompareOrdinal(left.Name, right.Name);
			});

			AddLabel(CellPosition(origin, data.Origin.x, cursorForward), title, data.SectionLabelScale, data.SectionLabelColor, data.SectionLabelOffset);
			cursorForward += data.SectionTitleGap;

			int rows = (entries.Count + data.ScaleColumns - 1) / data.ScaleColumns;
			for (int row = 0; row < rows; row++)
			{
				float forward = cursorForward + row * data.ScaleRowSpacing;
				int columns = Mathf.Min(data.ScaleColumns, entries.Count - row * data.ScaleColumns);
				float width = (columns - 1) * data.ScaleSpacing;
				AddRuler(CellPosition(origin, data.Origin.x - data.ScaleSpacing, forward));
				AddReferenceLine(CellPosition(origin, data.Origin.x - data.ScaleSpacing * 0.5f, forward), width + data.ScaleSpacing);
				for (int column = 0; column < columns; column++)
				{
					ScaleEntry entry = entries[row * data.ScaleColumns + column];
					Vector3 position = CellPosition(origin, data.Origin.x + column * data.ScaleSpacing, forward);
					PlaceScaleEntry(entry, position);
				}
			}
			cursorForward += rows * data.ScaleRowSpacing + data.SectionGap;
		}

		private void PlaceScaleEntry(ScaleEntry entry, Vector3 position)
		{
			if (entry.Monster != null)
				monsterCells.Add(new MonsterCell { Monster = entry.Monster, Home = position });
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

		// 프리팹을 켜지 않은 부모 밑에 세워 높이만 재고 지움 (깨우기 함수가 돌지 않음)
		private float MeasurePrefabHeight(ScaleEntry entry)
		{
			GameObject scratch = new GameObject("ScaleMeasureScratch");
			scratch.SetActive(false);
			try
			{
				GameObject instance = Object.Instantiate(entry.Prefab, scratch.transform);
				instance.transform.position = Vector3.zero;
				instance.transform.rotation = Quaternion.identity;
				instance.transform.localScale = instance.transform.localScale * entry.PrefabScale;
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
