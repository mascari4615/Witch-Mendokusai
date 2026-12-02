using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// weapon &lt;itemRef|none&gt; , 든 무기를 전부 걷고 이 무기 하나만. none 이면 맨손.
	/// 장비 능력치 효과는 넣지 않음 (반복 장착에도 능력치가 쌓이지 않게). 판 안에서만.
	/// </summary>
	public class WeaponCommand : IDevCommand
	{
		private const string NONE_ARG = "none";
		private const string CODE_PREFIX = "I_";
		private const string TRIAL_PREFIX = "trial:";

		public string Name => "weapon";
		public string Usage => "weapon <itemRef|none|trial:이름>";

		public void Execute(DevCommandContext context, string[] args)
		{
			if (args.Length < 1)
			{
				context.LogError(Usage);
				return;
			}
			if (DevCommandArgs.RequireDungeon(context) == false)
				return;

			if (DevCommandArgs.Is(args[0], NONE_ARG))
			{
				DevCombatTools.EquipOnly(null);
				context.LogSuccess("맨손");
				return;
			}

			if (args[0].StartsWith(TRIAL_PREFIX, StringComparison.OrdinalIgnoreCase))
			{
				ExecuteTrial(context, args[0].Substring(TRIAL_PREFIX.Length));
				return;
			}

			List<EquipmentData> matches = DevCombatTools.AllWeapons().Where(weapon => Matches(weapon, args[0])).ToList();
			if (matches.Count != 1)
			{
				context.LogError(matches.Count == 0 ? $"맞는 무기 없음: '{args[0]}'" : $"후보 {matches.Count}개, 더 정확히: {string.Join(", ", matches.Select(weapon => CODE_PREFIX + weapon.ID))}");
				return;
			}

			DevCombatTools.EquipOnly(matches[0]);
			context.LogSuccess($"{matches[0].Name} 하나만 장착");
		}

		// 새 동작 부품 시험 무기 (에디터 전용, 플레이어 빌드 제외)
		// 이름 일치 우선, 없으면 부분 일치 단건만 허용
		private static void ExecuteTrial(DevCommandContext context, string name)
		{
#if UNITY_EDITOR
			GameObject[] trials = DevCombatTools.TrialWeapons();
			List<GameObject> matches = trials.Where(weapon => string.Equals(weapon.name, name, StringComparison.OrdinalIgnoreCase)).ToList();
			if (matches.Count == 0)
				matches = trials.Where(weapon => weapon.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
			if (matches.Count != 1)
			{
				context.LogError(matches.Count == 0 ? $"맞는 시험 무기 없음: '{name}'" : $"후보 {matches.Count}개, 더 정확히: {string.Join(", ", matches.Select(weapon => weapon.name))}");
				return;
			}

			DevCombatTools.EquipTrialOnly(matches[0]);
			context.LogSuccess($"{matches[0].name} 하나만 장착");
#else
			context.LogError($"시험 무기는 에디터 전용 ('{name}')");
#endif
		}

		private static bool Matches(EquipmentData weapon, string reference)
		{
			if (int.TryParse(reference, out int id))
				return weapon.ID == id;
			if (reference.StartsWith(CODE_PREFIX, StringComparison.OrdinalIgnoreCase) && int.TryParse(reference.Substring(CODE_PREFIX.Length), out int codeId))
				return weapon.ID == codeId;
			return weapon.Name != null && weapon.Name.IndexOf(reference, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		public IEnumerable<string> Suggest(string[] partial)
		{
			if (partial.Length != 1)
				return Enumerable.Empty<string>();
			return DevCommandArgs.StartsWith(DevCombatTools.AllWeapons().Select(weapon => CODE_PREFIX + weapon.ID).Concat(DevCombatTools.TrialWeapons().Select(weapon => TRIAL_PREFIX + weapon.name)).Append(NONE_ARG), partial[0]);
		}
	}
}
