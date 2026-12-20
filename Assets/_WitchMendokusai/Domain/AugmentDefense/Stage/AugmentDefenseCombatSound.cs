using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>
	/// 전투 소리. 규칙이 남긴 연출 목록에서 이번에 새로 생긴 것만 본편 전투음 (<see cref="CombatSfx"/>) 으로 바꿈.
	/// 간격과 동시 발음 상한은 본편 표가 맡아 3배속에서도 뭉치지 않음
	/// </summary>
	public sealed class AugmentDefenseCombatSound
	{
		private HashSet<AugmentDefenseEffect> heard = new();
		private HashSet<AugmentDefenseEffect> current = new();

		/// <summary>무대가 세계에서 멀리 있어, 거리에 묻히지 않게 듣는 자리 (카메라) 에서 냄</summary>
		public void Play(AugmentDefenseRun run, Vector3 listener)
		{
			current.Clear();
			foreach (AugmentDefenseEffect effect in run.Battle.Effects)
			{
				current.Add(effect);
				if (heard.Contains(effect) == false && SoundOf(effect.Kind) is CombatSfxEvent sound)
					CombatSfx.Play(sound, listener);
			}
			(heard, current) = (current, heard);
		}

		private static CombatSfxEvent? SoundOf(AugmentDefenseEffectKind kind) => kind switch
		{
			AugmentDefenseEffectKind.Bolt => CombatSfxEvent.WeaponThrow,
			AugmentDefenseEffectKind.Lightning => CombatSfxEvent.WeaponZap,
			AugmentDefenseEffectKind.Ring => CombatSfxEvent.WeaponSplash,
			AugmentDefenseEffectKind.Fan => CombatSfxEvent.WeaponSwing,
			AugmentDefenseEffectKind.Moon => CombatSfxEvent.Freeze,
			AugmentDefenseEffectKind.Pop => CombatSfxEvent.MonsterDie,
			AugmentDefenseEffectKind.Leak => CombatSfxEvent.PlayerHit,
			// 장판, 표식, 후광, 실은 다른 연출에 딸려 나와 소리를 겹치지 않음
			_ => null,
		};
	}
}
