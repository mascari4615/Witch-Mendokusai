using System;
using System.Collections.Generic;
using System.Text;

namespace WitchMendokusai
{
	public readonly struct LoadoutPresetSlot
	{
		public readonly string Name;
		public readonly int DollId;
		public readonly int ThreatLevel;
		public readonly int[] EquipmentIds;
		public readonly int[] ConstraintIds;

		public LoadoutPresetSlot(string name, int dollId, int threatLevel, int[] equipmentIds, int[] constraintIds)
		{
			Name = string.IsNullOrWhiteSpace(name) ? "프리셋" : name.Trim();
			DollId = dollId;
			ThreatLevel = Math.Max(0, threatLevel);
			EquipmentIds = equipmentIds != null ? (int[])equipmentIds.Clone() : Array.Empty<int>();
			ConstraintIds = constraintIds != null ? (int[])constraintIds.Clone() : Array.Empty<int>();
		}
	}

	// 3슬롯 던전 로드아웃 프리셋 저장, 전환 및 텍스트 직렬화 관리
	public sealed class RunLoadoutPresetBook
	{
		public const int SLOT_COUNT = 3;

		private readonly LoadoutPresetSlot?[] slots = new LoadoutPresetSlot?[SLOT_COUNT];

		public bool IsValidSlot(int slotIndex) => slotIndex >= 0 && slotIndex < SLOT_COUNT;

		public bool SaveSlot(int slotIndex, LoadoutPresetSlot slot)
		{
			if (IsValidSlot(slotIndex) == false)
				return false;
			slots[slotIndex] = slot;
			return true;
		}

		public bool TryLoadSlot(int slotIndex, out LoadoutPresetSlot slot)
		{
			if (IsValidSlot(slotIndex) == false || slots[slotIndex].HasValue == false)
			{
				slot = default;
				return false;
			}
			slot = slots[slotIndex].Value;
			return true;
		}

		public bool ClearSlot(int slotIndex)
		{
			if (IsValidSlot(slotIndex) == false)
				return false;
			slots[slotIndex] = null;
			return true;
		}

		public string SerializeToText()
		{
			StringBuilder sb = new(192);
			for (int i = 0; i < SLOT_COUNT; i++)
			{
				if (slots[i].HasValue == false)
					continue;
				LoadoutPresetSlot s = slots[i].Value;
				string safeName = s.Name.Replace("|", " ").Replace("\n", " ").Replace("\r", " ");
				sb.Append(i);
				sb.Append('|');
				sb.Append(safeName);
				sb.Append('|');
				sb.Append(s.DollId);
				sb.Append('|');
				sb.Append(s.ThreatLevel);
				sb.Append('|');
				sb.Append(JoinInts(s.EquipmentIds));
				sb.Append('|');
				sb.Append(JoinInts(s.ConstraintIds));
				sb.Append('\n');
			}
			return sb.ToString();
		}

		public static RunLoadoutPresetBook DeserializeFromText(string raw)
		{
			RunLoadoutPresetBook book = new();
			if (string.IsNullOrWhiteSpace(raw))
				return book;

			string[] lines = raw.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < lines.Length; i++)
			{
				string[] parts = lines[i].Split('|');
				if (parts.Length < 6)
					continue;
				if (int.TryParse(parts[0], out int slotIndex) == false || book.IsValidSlot(slotIndex) == false)
					continue;
				if (int.TryParse(parts[2], out int dollId) == false)
					continue;
				if (int.TryParse(parts[3], out int threatLevel) == false)
					continue;

				int[] equipmentIds = ParseInts(parts[4]);
				int[] constraintIds = ParseInts(parts[5]);
				book.SaveSlot(slotIndex, new LoadoutPresetSlot(parts[1], dollId, threatLevel, equipmentIds, constraintIds));
			}
			return book;
		}

		private static string JoinInts(int[] values)
		{
			if (values == null || values.Length == 0)
				return string.Empty;
			return string.Join(",", values);
		}

		private static int[] ParseInts(string csv)
		{
			if (string.IsNullOrWhiteSpace(csv))
				return Array.Empty<int>();
			string[] tokens = csv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
			List<int> parsed = new(tokens.Length);
			for (int i = 0; i < tokens.Length; i++)
			{
				if (int.TryParse(tokens[i], out int value))
					parsed.Add(value);
			}
			return parsed.ToArray();
		}
	}
}
