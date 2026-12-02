using System;
using System.Collections.Generic;

namespace WitchMendokusai.EditorTools
{
	// PlayVerify 도구의 시작 가드. 도구가 쓰는 개발 기능이 꺼져 있으면 어느 기능을 켜라고 알림 (개발자 모드 전체가 아니라 필요한 기능만 봄)
	public static class DevFeatureGuard
	{
		public static void Require(string toolName, params DevFeature[] features)
		{
			List<string> missing = new();
			foreach (DevFeature feature in features)
			{
				if (DevContent.IsEnabled(feature) == false)
					missing.Add(feature.ToString());
			}
			if (missing.Count == 0)
				return;
			throw new InvalidOperationException($"{toolName} 에 필요한 개발 기능이 꺼져 있음: {string.Join(", ", missing)}. 에디터 메뉴 WM/Dev/Features/<이름> 으로 켜고 (WM/Dev/Dev Mode - Toggle 로 개발자 모드도 켜져 있어야 함) Play 를 다시 시작");
		}
	}
}
