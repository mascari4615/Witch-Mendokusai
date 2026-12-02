namespace WitchMendokusai
{
	// 개발자 모드 안의 개별 기능. 각 기능은 기본 꺼짐이고 하나씩 켬 (DevContent.IsEnabled)
	// 이름은 저장 키 (WM.Dev.Feature.이름) 와 실행 옵션 (-wmDevFeatures, WM_DEV_FEATURES) 에 그대로 쓰이므로 바꾸면 저장값과 옵션이 끊김
	// 키 기능은 [InputEvent] 의 DevFeature 에서 가리킴. 표시 이름과 설명은 DevFeatureInfo
	public enum DevFeature
	{
		// 개발자 창 (/ 키, 개발 배지, 개발 명령) 과 시험 설치기
		DevWindow,
		// 로비 멀티 버튼과 세계에서 줍는 임시 물건
		Multiplayer,
		// 로비 연출 보관함 버튼
		SequenceLibrary,
		// 개발 전용 스테이지, 포털, NPC, 던전 입구의 개발 던전, NPC 개발 패널
		DevStages,
		// 도감의 개발 분류와 개발 던전 서식지
		DiscoveryDev,
		// 마도서의 마법 쓰기 판
		MagicBookSpells,
		// 정예와 보스 처치에서 두루마리 떨굼
		ScrollDrop,
		// 설정창의 3D 모델 고르기
		PlayerModels,
		// 핫바 1~9 키
		HotbarKeys,
		// 건축 모드 G 와 건설 키 Z, Delete, U
		BuildKeys,
		// 솥 지도 N, 큰 지도 T, 카메라 F5, F6
		ViewKeys,
		// 앉기 C, 조준 모드 전환 Y
		CrouchAimKeys,
	}
}
