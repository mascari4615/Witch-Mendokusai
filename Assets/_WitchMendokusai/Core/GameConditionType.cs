namespace WitchMendokusai
{
	public enum GameConditionType
	{
		IsPaused = 1 << 0,
		// 텍스트 입력 중 (chat OR dev console 등) — 게임 입력 차단용 단일 게이트
		IsTyping = 1 << 1,

		IsMouseOnUI = 1 << 2,

		IsPlayerCasting = 1 << 3,
		IsDied = 1 << 4,

		IsBuilding = 1 << 5,
		IsInTransition = 1 << 6,
		IsViewingUI = 1 << 7, // 전체화면 UI를 보는 중

		// TASK-WM-165 item9 — 투기장 관전 중 (GameMode.Arena). 플레이어 이동/전투 입력 게이트.
		IsSpectating = 1 << 8,

		// TASK-WM-193 — 마을 경영 자유 위치 카메라 모드 (CityView/FreeFly). 플레이어 이동/점프/공격 게이트
		// (카메라 전용 축은 별개라 카메라 조작은 유지).
		IsFreeCameraMode = 1 << 9,

		// TASK-WM-194 — 특수시공 개척(TD) 모드 중 (GameMode.TowerDefense). IsSpectating 과 동형 —
		// 플레이어가 이 모드엔 존재하지 않으므로 이동/시점 축 게이트(플레이싱은 별도 전략이 처리).
		IsTowerDefenseMode = 1 << 10,
		IsInDungeon = 1 << 11,

		// Tab 을 누르는 동안 (자유 커서). 마우스가 UI 를 가리키는 데 쓰이므로 월드 클릭은 공격이나 스킬이 아님
		IsFreeCursorHeld = 1 << 12,

		// 포인터로 조작하는 UI 가 열려 있음 (UIManager.IsPointerUIOpen). 커서 잠금과 시선 입력을 푸는 단일 조건
		IsPointerUIOpen = 1 << 13,

		// 증강 타워 디펜스 중. 걸어 다니는 인물이 없어 이동과 시점 축을 막음 (IsTowerDefenseMode 와 같은 꼴)
		IsAugmentDefenseMode = 1 << 14,

		// 방 놀이 중 (월세 내는 날, 오늘도 출근 안 함). 걸어 다니는 인물이 없어 이동과 시점 축을 막음
		IsRoomGameMode = 1 << 15,
	}
}
