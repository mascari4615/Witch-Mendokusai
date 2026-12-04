using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace WitchMendokusai.Tests
{
	// 피격 방향: 덮어쓴 방향이 우선하고 수평만 남으며, 출처가 없으면 방향 없음
	public sealed class DamageDirectionTests
	{
		[Test]
		public void The_override_direction_wins_and_is_flattened()
		{
			DamageInfo damageInfo = new DamageInfo { knockbackDirectionOverride = new Vector3(1f, 5f, 2f).ToSim() };

			Vector3 direction = DamageDirection.Resolve(damageInfo, Vector3.zero);

			Assert.That(direction, Is.EqualTo(new Vector3(1f, 0f, 2f)).Using(Vector3EqualityComparer.Instance));
		}

		[Test]
		public void Without_an_override_or_a_unit_source_there_is_no_direction()
		{
			Assert.That(DamageDirection.Resolve(new DamageInfo(), Vector3.zero), Is.EqualTo(Vector3.zero));
		}
	}
}
