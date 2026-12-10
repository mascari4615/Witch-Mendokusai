using System;
using System.Collections.Generic;
using System.Text;

namespace WitchMendokusai
{
	// 런 종료 결과와 무기 DPS, 카드 시너지를 공유 가능한 텍스트 스냅샷으로 변환
	public static class BuildSnapshotFormatter
	{
		public static string Format(
			string dungeonName,
			string dollName,
			DungeonRecord record,
			IReadOnlyList<CardData> selectedCards,
			Func<int, string> equipmentNameOf)
		{
			StringBuilder sb = new(256);
			string safeDungeon = string.IsNullOrEmpty(dungeonName) ? "던전" : dungeonName;
			string safeDoll = string.IsNullOrEmpty(dollName) ? "캐릭터" : dollName;
			string outcome = record.IsCleared ? "클리어" : "생존 종료";
			int minutes = (int)record.PlayTime.TotalMinutes;
			int seconds = record.PlayTime.Seconds;

			sb.AppendLine($"[{safeDungeon}] {safeDoll} / {outcome} ({minutes:00}:{seconds:00})");
			sb.AppendLine($"레벨 {record.Level} | 처치 {record.KillCount} (보스 {record.BossKillCount}) | 냥 {record.Nyang}");
			sb.AppendLine($"총 피해 {record.TotalDamage:N0} | 최대 일격 {record.MaxSingleHit:N0}");

			if (record.EquipmentDamages != null && record.EquipmentDamages.Length > 0)
			{
				sb.Append("주요 무기: ");
				int limit = Math.Min(3, record.EquipmentDamages.Length);
				for (int i = 0; i < limit; i++)
				{
					EquipmentDamageSummary item = record.EquipmentDamages[i];
					string eqName = equipmentNameOf != null ? equipmentNameOf(item.EquipmentId) : $"장비#{item.EquipmentId}";
					if (string.IsNullOrEmpty(eqName))
						eqName = $"장비#{item.EquipmentId}";
					int sharePct = (int)Math.Round(item.ShareRatio * 100f);
					if (i > 0)
						sb.Append(" / ");
					sb.Append($"{eqName} {item.TotalDamage:N0} ({sharePct}%, DPS {item.Dps:0})");
				}
				sb.AppendLine();
			}

			int cardCount = selectedCards != null ? selectedCards.Count : 0;
			CardSynergyBonuses synergy = CardSynergyRules.ComputeTotalBonuses(selectedCards);
			string synergyText = CardSynergyRules.FormatBonusSummary(synergy);
			if (string.IsNullOrEmpty(synergyText))
				sb.Append($"선택 카드 {cardCount}장");
			else
				sb.Append($"선택 카드 {cardCount}장 | 시너지: {synergyText}");

			return sb.ToString();
		}
	}
}
