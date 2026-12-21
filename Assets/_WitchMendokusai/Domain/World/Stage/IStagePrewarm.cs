using System.Collections;

namespace WitchMendokusai
{
	// 스테이지가 켜지기 전에 무거운 준비를 여러 프레임에 나눠 해 두는 부품
	// 비활성 상태에서 불림. 미리 안 불렸으면 Awake 가 한 번에 준비하므로 결과는 같음
	public interface IStagePrewarm
	{
		IEnumerator Prewarm(FrameBudget budget);
	}
}
