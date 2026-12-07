using System;

namespace WitchMendokusai
{
	// DevFeature 의 설정창 표시 이름과 한 줄 설명. 새 기능을 넣으면 두 switch 를 같이 채움 (시험이 빠진 항목을 잡음)
	public static class DevFeatureInfo
	{
		public static string GetDisplayName(DevFeature feature) => feature switch
		{
			DevFeature.DevWindow => "개발자 창",
			DevFeature.Multiplayer => "멀티 버튼",
			DevFeature.SequenceLibrary => "연출 보관함",
			DevFeature.DevStages => "개발 스테이지",
			DevFeature.DiscoveryDev => "도감 개발 칸",
			DevFeature.MagicBookSpells => "마도서 마법 쓰기",
			DevFeature.ScrollDrop => "두루마리 드롭",
			DevFeature.PlayerModels => "3D 모델 고르기",
			DevFeature.HotbarKeys => "핫바 키",
			DevFeature.BuildKeys => "건축 키",
			DevFeature.ViewKeys => "지도와 카메라 키",
			DevFeature.Language => "언어 전환 (1단계)",
			_ => throw new ArgumentOutOfRangeException(nameof(feature), feature, "표시 이름이 없는 개발 기능")
		};

		public static string GetDescription(DevFeature feature) => feature switch
		{
			DevFeature.DevWindow => "개발자 창 (/ 키), 개발 배지, 시험 설치기",
			DevFeature.Multiplayer => "로비의 멀티 버튼과 세계에서 줍는 임시 물건",
			DevFeature.SequenceLibrary => "로비의 연출 보관함 버튼",
			DevFeature.DevStages => "개발 전용 스테이지, 포털, NPC, 던전 입구의 개발 던전, NPC 개발 패널",
			DevFeature.DiscoveryDev => "도감의 식물, 아이템, 블록 분류와 개발 던전 서식지",
			DevFeature.MagicBookSpells => "마도서의 마법 쓰기 판",
			DevFeature.ScrollDrop => "정예와 보스 처치에서 봉인된 두루마리를 떨굼 (세이브에 남음)",
			DevFeature.PlayerModels => "환경설정 캐릭터 묶음의 3D 모델 고르기",
			DevFeature.HotbarKeys => "핫바 슬롯 1~9 키",
			DevFeature.BuildKeys => "건축 모드 G, 돌리기 Z, 거두기 Delete, 되돌리기 U",
			DevFeature.ViewKeys => "솥 지도 N, 큰 지도 T, 1인칭 3인칭 F5, 시점 순환 F6",
			DevFeature.Language => "환경설정 언어 묶음의 한국어, 영어 전환 (1단계 설정창 범위)",
			_ => throw new ArgumentOutOfRangeException(nameof(feature), feature, "설명이 없는 개발 기능")
		};
	}
}
