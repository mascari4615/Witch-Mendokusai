namespace WitchMendokusai.Editor
{
	/// <summary>
	/// 언어 1단계 UI String Table 초기 항목 정본 (설정창 전체 문구).
	/// 한국어는 기존 화면 문구 그대로 보존, 영어는 1단계 번역 초안.
	/// </summary>
	public static class WMLocalizationUiEntries
	{
		public readonly struct SeedEntry
		{
			public readonly string Key;
			public readonly string Ko;
			public readonly string En;
			public readonly string Note;

			public SeedEntry(string key, string ko, string en, string note = "")
			{
				Key = key;
				Ko = ko;
				En = en;
				Note = note;
			}
		}

		public static readonly SeedEntry[] Entries =
		{
			// 창 틀과 공통
			new("setting.window.title", "// 설정", "// Settings", "설정창 상단 제목"),
			new("setting.window.close", "닫기", "Close", "설정창 닫기 버튼"),
			new("setting.window.footer_tabs", "Q E 탭 넘기기", "Q E Switch Tab", "하단 탭 전환 안내"),
			new("setting.confirm.cancel", "취소", "Cancel", "확인 팝업 취소 버튼"),
			new("setting.common.on", "켜짐", "On", "공통 토글 켜짐 표시"),
			new("setting.common.off", "꺼짐", "Off", "공통 토글 꺼짐 표시"),

			// 상단 탭 툴팁
			new("setting.tab.general", "환경설정", "General", "환경설정 탭"),
			new("setting.tab.display", "화면", "Display", "화면 탭"),
			new("setting.tab.keys", "키", "Keys", "키 재설정 탭"),
			new("setting.tab.effects", "효과", "Effects", "효과 탭"),
			new("setting.tab.shaderpacks", "쉐이더팩", "Shader Packs", "쉐이더팩 탭"),
			new("setting.tab.credits", "크레딧", "Credits", "크레딧 탭"),

			// 환경설정 탭
			new("setting.general.header_language", "언어", "Language", "언어 구획 머리글 (1단계 개발 빌드 노출)"),
			new("setting.general.language", "언어", "Language", "언어 선택 줄 이름"),
			new("setting.general.header_audio", "오디오", "Audio", "오디오 구획 머리글"),
			new("setting.general.master_volume", "마스터 볼륨", "Master Volume", "마스터 볼륨 슬라이더"),
			new("setting.general.bgm_volume", "배경음악 (BGM)", "Music (BGM)", "배경음악 슬라이더"),
			new("setting.general.sfx_volume", "효과음 (SFX)", "Sound Effects (SFX)", "효과음 슬라이더"),
			new("setting.general.header_movement", "이동 조작", "Movement", "이동 조작 구획 머리글"),
			new("setting.general.sprint_input", "달리기 입력", "Sprint Input", "달리기 조작 방식"),
			new("setting.general.sprint_toggle", "토글", "Toggle", "달리기 토글 방식"),
			new("setting.general.sprint_hold", "누르는 동안", "Hold", "달리기 누르기 유지 방식"),
			new("setting.general.header_touch", "터치 조작", "Touch Controls", "터치 조작 구획 머리글"),
			new("setting.general.stick_analog", "스틱 기울인 만큼 속도", "Analog Stick Speed", "가상 스틱 비례 속도"),
			new("setting.general.stick_proportional", "기울인 만큼", "Proportional", "스틱 기울기 비례"),
			new("setting.general.stick_max", "늘 최대", "Always Max", "스틱 항상 최대 속도"),
			new("setting.general.header_unstuck", "끼임 탈출", "Unstuck", "끼임 탈출 구획 머리글"),
			new("setting.general.unstuck", "들어온 자리로 돌아가기", "Return to Entry", "끼임 탈출 버튼"),
			new("setting.general.unstuck_blocked", "들어온 자리로 돌아가기 (게임 안에서만)", "Return to Entry (In Game Only)", "시작 화면에서 잠긴 끼임 탈출"),
			new("setting.general.unstuck_confirm_title", "들어온 자리로 돌아갈까요?", "Return to where you entered?", "끼임 탈출 확인 제목"),
			new("setting.general.unstuck_confirm_desc", "땅에 끼였거나 떨어졌을 때 지금 스테이지에 들어선 자리로 옮깁니다.", "Moves you to the entry point of this stage if you are stuck or fell.", "끼임 탈출 확인 설명"),
			new("setting.general.unstuck_confirm_accept", "돌아가기", "Return", "끼임 탈출 확인 수락"),
			new("setting.keys.open_guide", "단축키 안내 보기", "Show Key Guide", "단축키 안내 창 열기"),
			new("setting.general.header_data", "데이터", "Data", "데이터 구획 머리글"),
			new("setting.general.clear_data", "세이브 데이터 초기화", "Reset Save Data", "로비 세이브 초기화 버튼"),
			new("setting.general.clear_data_blocked", "세이브 데이터 초기화 (시작 화면에서만)", "Reset Save Data (Title Screen Only)", "월드 진입 중 비활성 문구"),
			new("setting.general.clear_confirm_title", "세이브 데이터를 초기화할까요?", "Reset save data?", "세이브 초기화 확인 제목"),
			new("setting.general.clear_confirm_desc", "되돌릴 수 없습니다.", "This action cannot be undone.", "세이브 초기화 확인 설명"),
			new("setting.general.clear_confirm_accept", "초기화", "Reset", "세이브 초기화 수락 버튼"),

			// 화면 탭
			new("setting.display.header_screen", "화면", "Screen", "화면 구획 머리글"),
			new("setting.display.fullscreen", "전체화면", "Fullscreen", "전체화면 토글"),
			new("setting.display.windowed", "꺼짐 (창 모드)", "Off (Windowed)", "창 모드 상태 표시"),
			new("setting.display.resolution", "해상도", "Resolution", "해상도 선택 줄"),
			new("setting.display.header_graphics", "그래픽", "Graphics", "그래픽 구획 머리글"),
			new("setting.display.quality", "품질", "Quality", "그래픽 품질 단계 줄"),
			new("setting.display.quality_low", "낮음", "Low", "품질 낮음"),
			new("setting.display.quality_mid", "중간", "Medium", "품질 중간"),
			new("setting.display.quality_high", "높음", "High", "품질 높음"),
			new("setting.display.header_frame", "프레임", "Frame Rate", "프레임 구획 머리글"),
			new("setting.display.vsync", "수직 동기", "VSync", "수직 동기 토글"),
			new("setting.display.fps_limit", "FPS 제한", "FPS Limit", "최대 프레임 제한 줄"),
			new("setting.display.fps_vsync_locked", "수직 동기 사용 중", "Controlled by VSync", "수직 동기 활성 시 잠금 표시"),
			new("setting.display.fps_monitor", "모니터 맞춤", "Match Monitor", "모니터 주사율 맞춤"),
			new("setting.display.fps_unlimited", "제한 없음", "Unlimited", "프레임 제한 없음"),
			new("setting.display.fps_show", "FPS 표시", "Show FPS", "화면 FPS 오버레이 토글"),

			// 키 탭
			new("setting.keys.hint", "키를 고르고 바꿀 키를 누르세요. ESC 로 취소", "Select an action and press a new key. ESC to cancel", "키 탭 상단 안내"),
			new("setting.keys.waiting", "키를 누르세요 (ESC 취소)", "Press a key (ESC to cancel)", "키 입력 대기 버튼 표시"),
			new("setting.keys.fixed", "고정", "Fixed", "변경 불가 키 표시"),
			new("setting.keys.reset", "기본값", "Default", "개별 키 기본값 복원 버튼"),
			new("setting.keys.reset_all", "모두 기본값", "Reset All", "전체 키 기본값 복원 버튼"),
			new("setting.keys.reserved_format", "{0} 키는 쓸 수 없습니다", "Key {0} cannot be bound", "예약 키 거절 안내 ({0}: 키 이름)"),
			new("setting.keys.swap_title_format", "'{0}' 와 키를 맞바꿀까요?", "Swap key with '{0}'?", "키 충돌 맞바꿈 제목 ({0}: 기존 동작명)"),
			new("setting.keys.swap_desc_format", "{0} 는 지금 '{1}' 키입니다. 맞바꾸면 '{2}' 는 {0}, '{1}' 는 {3} 가 됩니다.", "{0} is currently bound to '{1}'. Swapping binds '{2}' to {0} and '{1}' to {3}.", "키 맞바꿈 설명"),
			new("setting.keys.swap_accept", "맞바꾸기", "Swap", "키 맞바꿈 수락 버튼"),

			// 효과 탭
			new("setting.effects.header_combat", "전투 효과", "Combat Effects", "전투 효과 구획 머리글"),
			new("setting.effects.damage_numbers", "피해 숫자", "Damage Numbers", "피해 숫자 표시 토글"),
			new("setting.effects.hit_flash", "피격 번쩍임", "Hit Flash", "피격 플래시 토글"),
			new("setting.effects.screen_shake", "화면 흔들림", "Screen Shake", "카메라 흔들림 토글"),
			new("setting.effects.remains_linger", "싸움 흔적 유지", "Battlefield Remains", "전투 잔해 유지 시간 줄"),
			new("setting.effects.linger_forever", "판 내내", "Entire Run", "전투 잔해 무한 유지"),
			new("setting.effects.linger_off", "끔", "Off", "전투 잔해 끔"),
			new("setting.effects.linger_seconds_format", "{0}초", "{0}s", "전투 잔해 초 단위 표시"),
			new("setting.effects.header_ui", "화면 효과", "Screen Effects", "화면 효과 구획 머리글"),
			new("setting.effects.ui_motion", "UI 연출", "UI Animations", "UI 모션 토글"),

			// 쉐이더팩 탭
			new("setting.shaderpack.header", "쉐이더팩", "Shader Packs", "쉐이더팩 머리글"),
			new("setting.shaderpack.open_folder", "폴더 열기", "Open Folder", "쉐이더팩 폴더 열기 버튼"),
			new("setting.shaderpack.rescan", "재스캔", "Rescan", "쉐이더팩 목록 재스캔 버튼"),
			new("setting.shaderpack.empty", "(셰이더팩 없음, '폴더 열기' 로 셰이더팩 추가)", "(No shader packs found. Use 'Open Folder' to add packs)", "빈 쉐이더팩 안내"),
			new("setting.shaderpack.select_hint", "왼쪽에서 셰이더팩을 선택하세요", "Select a shader pack on the left", "쉐이더팩 미선택 안내"),
			new("setting.shaderpack.unload", "언로드", "Unload", "활성 쉐이더팩 해제 버튼"),
			new("setting.shaderpack.apply", "적용", "Apply", "쉐이더팩 적용 버튼"),

			// 크레딧 탭
			new("setting.credits.hint", "항목을 고르면 제작자, 원본 주소, 라이선스 원문 표시", "Select an entry to view author, source URL, and full license", "크레딧 탭 상단 안내"),
			new("setting.credits.author", "제작자", "Author", "크레딧 상세 제작자"),
			new("setting.credits.copyright", "저작권", "Copyright", "크레딧 상세 저작권"),
			new("setting.credits.source", "원본", "Source", "크레딧 상세 원본 주소"),
			new("setting.credits.license", "라이선스", "License", "크레딧 상세 라이선스 이름"),
			new("setting.credits.license_url", "라이선스 주소", "License URL", "크레딧 상세 라이선스 주소"),
			new("setting.credits.modified", "수정", "Modified", "크레딧 상세 수정 여부"),
			new("setting.credits.modified_yes_format", "있음, {0}", "Yes, {0}", "크레딧 수정 내역 포함 표시"),
			new("setting.credits.modified_no", "없음", "No", "크레딧 수정 없음 표시"),
			new("setting.credits.used_in", "쓰는 곳", "Used In", "크레딧 상세 사용처"),
			new("setting.credits.cat_font", "글꼴", "Fonts", "크레딧 분류: 글꼴"),
			new("setting.credits.cat_icon", "아이콘", "Icons", "크레딧 분류: 아이콘"),
			new("setting.credits.cat_sprite", "2D 그림", "2D Art", "크레딧 분류: 2D 그림"),
			new("setting.credits.cat_model3d", "3D 모델", "3D Models", "크레딧 분류: 3D 모델"),
			new("setting.credits.cat_animation", "애니메이션", "Animations", "크레딧 분류: 애니메이션"),
			new("setting.credits.cat_texture", "텍스처", "Textures", "크레딧 분류: 텍스처"),
			new("setting.credits.cat_effect", "연출", "Effects", "크레딧 분류: 연출"),
			new("setting.credits.cat_sfx", "효과음", "Sound Effects", "크레딧 분류: 효과음"),
			new("setting.credits.cat_music", "음악", "Music", "크레딧 분류: 음악"),
			new("setting.credits.cat_library", "라이브러리", "Libraries", "크레딧 분류: 라이브러리"),

			// 환경설정 추가 묶음: 시점, 전투 시야, 캐릭터, 개발자
			new("setting.camera.header", "시점", "Camera", "시점 구획 머리글"),
			new("setting.camera.mode", "시점 방식", "Camera Mode", "시점 조작 방식 줄"),
			new("setting.camera.free", "자유 시점", "Free Look", "마우스 자유 시점"),
			new("setting.camera.fixed", "고정 시점 (Q/E 회전)", "Fixed Angle (Q/E Rotate)", "Q/E 회전 고정 시점"),
			new("setting.camera.note_free", "마우스를 움직여 시점을 돌립니다. Tab 을 누르는 동안은 마우스가 풀려 메뉴를 누를 수 있습니다.", "Move the mouse to look around. Hold Tab to unlock the cursor for menus.", "자유 시점 설명"),
			new("setting.camera.note_fixed", "Q, E 로 시점을 돌립니다. 마우스는 늘 화면을 가리키는 데 쓰입니다.", "Rotate the camera with Q and E. The mouse cursor stays free on screen.", "고정 시점 설명"),

			new("setting.combat_view.header", "전투 시야", "Combat Camera", "전투 시야 구획 머리글"),
			new("setting.combat_view.style", "전투 시야 스타일", "Combat View Style", "전투 시야 스타일 줄"),
			new("setting.combat_view.shoulder", "어깨 너머", "Over-the-Shoulder", "어깨 너머 시점"),
			new("setting.combat_view.quarter", "쿼터뷰 (40도)", "Top-Down (40 deg)", "쿼터뷰 시점"),
			new("setting.combat_view.note_shoulder", "캐릭터 어깨 너머로 자유롭게 둘러보고 화면 중앙을 겨눕니다. 자유 시점일 때만 적용됩니다.", "Look over the character's shoulder and aim at screen center. Active in Free Look mode.", "어깨 시점 설명"),
			new("setting.combat_view.note_quarter", "원래 시점 (위에서 내려다봄) 그대로입니다.", "Keeps the overhead camera angle during combat.", "쿼터뷰 시점 설명"),
			new("setting.combat_view.engage", "어깨 시점을 쓰는 때", "Shoulder View Trigger", "어깨 시점 진입 시점 줄"),
			new("setting.combat_view.engage_combat", "전투 중", "In Combat", "전투 중 자동 전환"),
			new("setting.combat_view.engage_attack", "전투 중 좌클릭 누름", "Hold Attack in Combat", "전투 중 공격 유지 시 전환"),
			new("setting.combat_view.engage_always", "늘", "Always", "항상 어깨 시점 유지"),
			new("setting.combat_view.side", "어깨 방향", "Shoulder Side", "어깨 좌우 방향 줄"),
			new("setting.combat_view.side_center", "중앙", "Center", "중앙 뒤쪽"),
			new("setting.combat_view.side_right", "오른쪽", "Right", "오른쪽 어깨"),
			new("setting.combat_view.side_left", "왼쪽", "Left", "왼쪽 어깨"),
			new("setting.combat_view.offset", "어깨 오프셋", "Shoulder Offset", "어깨 거리 단계 줄"),
			new("setting.combat_view.offset_small", "작게", "Small", "작은 오프셋"),
			new("setting.combat_view.offset_medium", "보통", "Medium", "보통 오프셋"),
			new("setting.combat_view.offset_large", "크게", "Large", "큰 오프셋"),
			new("setting.combat_view.side_note", "카메라가 캐릭터의 어느 쪽 어깨 위에 놓일지 고릅니다. 중앙이면 캐릭터 바로 뒤입니다.", "Choose which shoulder the camera sits over. Center places the camera directly behind.", "어깨 방향 설명"),

			new("setting.avatar.header", "캐릭터", "Character", "캐릭터 구획 머리글"),
			new("setting.avatar.form", "캐릭터 표현", "Character Style", "3D/2D 캐릭터 표현 줄"),
			new("setting.avatar.form_3d", "3D 모델", "3D Model", "3D 모델 표현"),
			new("setting.avatar.form_2d", "2D 픽셀", "2D Pixel", "2D 픽셀 표현"),
			new("setting.avatar.model_dev", "3D 모델 (개발자)", "3D Model (Dev)", "개발자용 3D 모델 선택 줄"),
			new("setting.avatar.note", "바꾼 뒤 다음 플레이어가 만들어질 때부터 적용됩니다 (던전 입장, 로비 이동 등). 지금 플레이 중인 캐릭터는 그대로입니다.", "Takes effect the next time the player character spawns (entering a dungeon or returning to lobby).", "캐릭터 표현 설명"),

			new("setting.dev.header", "개발자", "Developer", "개발자 구획 머리글"),
			new("setting.dev.mode", "개발자 모드", "Developer Mode", "개발자 모드 마스터 토글"),
			new("setting.dev.forced", "실행 옵션으로 켜짐", "Enabled by Launch Flag", "명령줄/환경변수 강제 활성 표시"),
			new("setting.dev.note", "켜면 아래 기능 목록이 나타납니다. 개발 중인 기능은 목록에서 하나씩 켜야 보입니다. 바꾼 뒤 게임을 다시 실행하면 적용됩니다.", "Reveals individual developer feature toggles below. Changes take effect after restarting the game.", "개발자 모드 안내"),
			new("setting.dev.forced_master_format", "실행 옵션 ({0} 또는 {1}) 으로 켜져 있어 여기서 끌 수 없습니다.", "Enabled via launch option ({0} or {1}) and cannot be turned off here.", "마스터 강제 활성 안내"),
			new("setting.dev.forced_features_format", "실행 옵션 ({0}이름 또는 {1}) 으로 켜진 기능: {2}", "Features forced on via launch option ({0}Name or {1}): {2}", "개별 기능 강제 활성 안내"),
			new("setting.dev.confirm_title", "개발자 모드를 켤까요?", "Enable Developer Mode?", "개발자 모드 확인 제목"),
			new("setting.dev.confirm_desc", "개발 기능 목록이 나타나고, 켠 기능에 따라 세이브에 개발용 아이템이 남을 수 있습니다. 기능은 모두 꺼진 채로 시작하고, 다음 실행부터 적용됩니다.", "Shows experimental feature toggles. Enabled dev features may leave dev items in save data. All features start off and apply on next launch.", "개발자 모드 확인 설명"),
			new("setting.dev.confirm_accept", "켜기", "Enable", "개발자 모드 확인 수락"),
			new("setting.dev.pending_restart", "저장한 변경은 다음 실행부터 적용됩니다.", "Saved changes will take effect on next launch.", "재실행 적용 대기 안내"),
		};
	}
}
