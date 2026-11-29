using UnityEngine;

namespace WitchMendokusai
{
	// 맞을 때마다 맞은 자리에서 전투 연출 하나 (베인 자국 SlashMarkFx 등). 같은 탄의 판정 부품 (DamagingObject) 이 부름. 판정 없음
	// 벤 방향은 쓴 유닛에서 맞은 유닛 쪽. 스킬 재료 겹 HitFx. 값은 굽는 도구가 레시피에서 채움
	public class SkillMaterialHitFx : SkillComponent, IHitEffect
	{
		[SerializeField] private CombatFx fx;
		[SerializeField, Min(0.05f)] private float radius = 0.5f;
		[SerializeField, Min(0.05f)] private float seconds = 0.25f;

		private SkillContext context;

		public override void InitContext(SkillObject skillObject) => context = skillObject.Context;

		public void OnHit(DamagingObject source, UnitObject victim)
		{
			Vector3 origin = context != null && context.User != null ? context.User.transform.position : source.transform.position;
			Vector3 direction = victim.transform.position - origin;
			direction.y = 0f;
			fx.Play(new CombatFxContext { Position = victim.transform.position, Origin = origin, Direction = direction, Radius = radius, Seconds = seconds });
		}
	}
}
