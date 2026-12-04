# WitchMendokusai, AI 에이전트 작업 지침

> Claude Code 자동 로드용 호환 문서다. 세계관 `memo/CLAUDE.md`. 상세 워크플로 `memo/wm/`. 여기는 계약과 게이트 이름만 두고 절차는 정본 문서로 보낸다.

## 입력 처리

- New Input System (`UnityEngine.InputSystem`) 만 사용. 레거시 `Input.*` API 절대 금지
- 게임 컴포넌트에서 `Keyboard.current`, `Mouse.current` 직접 접근 금지 (InputManager 내부와 연속값 읽기 예외)
- 모든 입력 이벤트는 `InputManager.RegisterInputEvent` 로 등록과 해제
- 새 입력 이벤트 추가 절차 (키 중복 확인, 고칠 세 곳, 응답 종류, 씬 전환 때 Unregister) 는 `memo/wm/systems/input.md` 계약 절

## 코딩 스타일

- `var` 금지, 항상 명시적 타입
- 변수명 축약 금지. `t`, `r`, `e` 대신 전체 이름 (`inputEventType` 등). 루프 인덱스 `i`, `j` 예외
- 상수 `UPPER_SNAKE_CASE`
- 부정 조건 `== false`, `!` 금지
- Allman 스타일 (중괄호 항상 새 줄), 단일 표현식은 `=>` expression body
- 이벤트와 델리게이트 초기값 `delegate { }` (null 방지)
- 파일 줄 수 상한은 없다 (사용자 2026-12-04 "500줄 상한은 억지 제한"). 기준은 역할 분리, 모듈화, 추상화. 한 클래스가 관심사를 여럿 들면 줄 수와 상관없이 가른다. 근거는 `memo/wm/systems/code-architecture.md` 파일 길이 절

## DomainSDK / Mods SDK

절차 (격상 순서, Bridge 패턴, 참조 최소화 명령, 함정) 는 Skill `wm-domain-sdk`. 비전은 `memo/wm/design/vision/architecture.md`. 여기는 계약.

- DomainSDK 는 `WitchMendokusai/DomainSDK/` (루트, 로컬 UPM). 조각 전부 `noEngineReferences: true`, 루트 asmdef 없음. 소비자는 실제 쓰는 조각만 참조
- 엔진 다리는 Core 한 곳 (`NumericsUnityBridge`, `MessagePipeEventTransport`). SDK 안 `#if UNITY` 금지
- DomainSDK 에서 Core Singleton 직접 호출 금지. `IXxxBridge` + `XxxBridge.Register`
- Mods 의 references 는 DomainSDK 조각만
- 새 매니저나 시스템 전에 기존 패턴 (`Singleton<T>`, `OnXxxChanged`, `SOManager.DataSOs`) 먼저. 다른 모양이면 소유 Feature/System 또는 활성 Change에 이유

## 폴더 규약 (2026-09-05)

- 코드는 Feature 폴더 바로 아래. 주제 하위 폴더 (`Quest/Objective/`) 는 허용, `Scripts` 층은 금지. 게이트 `FOLDER` (wm-rule-gate) 가 push 를 막는다
- 자산과 코드를 가르는 건 폴더 이름이 아니라 확장자. Unity 가 뜻을 두는 폴더 이름 (`Resources`, `Editor`) 만 그 뜻으로 쓴다. `Domain/` 에 종류 이름 폴더 (`Data`, `Component`) 는 없다
- `Domain/` 모듈 목록, Core 꼴, Feature 고유 UI 자리는 `memo/wm/systems/code-architecture.md` 구조 절과 폴더 규약

## Editor 메뉴

- `MenuItem` top-level root 는 `WM/` 하나. `WitchMendokusai/...` 사용 X. grep 게이트: `MenuItem.*"WitchMendokusai/` 결과 0
- 메뉴 경로는 영문만. 한글 절대 금지 (사용자 2026-08-30 재지시. 정본 `memo/rules/unity.md § editor 메뉴`). 창 내용, 로그, 툴팁은 한국어 가능. 게이트 `MENU-ASCII` (wm-rule-gate) 가 push 를 막는다. 한글 표기는 언어 설정을 따르는 로컬라이즈 기능으로

## 수치 노출 / 런타임 tweak

모든 수치, 시간, 길이, 가중치, 확률 하드코딩 금지. SO, `[SerializeField]`, `Variable<T>` 로 노출하고, 매니저는 SO 값을 캐싱하지 않고 매 사용 시 읽는다. 같은 수치를 두 곳에 박지 않는다. 자동화로 컴포넌트 값을 직접 바꿔 SO 정본을 우회하는 것은 디버그 외 사용 X.

### 코드로 짓는 UIToolkit 은 USS 로 (TASK-WM-206)

코드로 짓는 순수 C# `VisualElement` (`TacticEditorView`, `EdgeRuntimeElement` 등) 의 색, 간격, 글자 크기는 USS 로 내린다.

- 스타일시트는 `[SerializeField] StyleSheet` 로 받아 `styleSheets.Add` (`UIRoot` 선례). `Resources.Load<StyleSheet>("문자열")` 신규 사용 X
- 패널 클래스는 스타일시트를 자기가 로드하지 않는다. 마운트하는 MonoBehaviour 가 붙여 주고, 클래스는 USS 클래스 이름만 안다
- 이름은 값이 아니라 의미 (`--wm-panel-bg`). 색을 `static readonly` 로 옮기는 절반짜리는 룰을 못 채운다. 근거와 나머지는 `memo/wm/systems/ui.md`

### 전체 화면 UI

전체 화면 창은 `UIRoot.CreateFullScreenFrame(layer, name)` 으로만 만든다. `Root` 는 화면 끝까지 (배경, 막, 배경 그림, 테마 USS), `Content` 는 안전 영역 (버튼, 목록, 글). `UIToolkitPanel` 은 `BuildUI(content)` 와 `AddBackdrop`. `ScreenLayer.Add` 직접 호출은 시험 `SafeAreaTest.Full_screen_windows_go_through_frame` 이 막는다. 정본 `memo/wm/systems/ui.md` 계약 절.

## 에러 처리: FastFail 유지

방어 코드 (TryGet, null 체크, 기본값 반환) 로 증상을 덮지 말고 등록 누락 등 근본 원인을 고친다. `[]` 직접 접근 등 FastFail 메서드는 그대로 유지.

## 객체 참조 획득 (init-order 안전 규약)

- 단일 안티패턴: `Awake` 와 `[Inject] Construct` 에서 아직 생성, 등록 안 된 대상을 일찍 Find 하거나 Inject 해서 null 이 영구히 굳는 것
- `Awake`, `Construct` 안 `FindAnyObjectByType<T>`, `FindObjectsByType<T>` 금지 (대체는 lazy resolve, 소유자 push, DI `[Inject]`). `container.Inject(component)` 금지, `container.InjectGameObject(go)` 로. 준비 안 된 값 스냅샷 캐싱 금지. `Singleton<T>` 의 dontDestroyOnLoad 는 prefab SerializeField 가 정본이라 코드에서 `DontDestroyOnLoad()` 를 강제 호출하지 않는다
- 게이트 `.github/scripts/wm-init-order-audit.ps1` 의 등급 ([BLOCK], [ORDER-RISK], [REVIEW]), 면제 마커 `// init-order-ok: <사유>` 의 범위, 게이트를 고친 뒤 `-SelfTest` 는 `memo/wm/systems/code-architecture.md` 객체 참조 획득 절

## 컴파일 검증과 Unity 통로

절차 (검사 순서, 명령, 켜기, 캡처, 녹화) 는 Skill `unity` 의 WM 절. 룰 계약은 `memo/rules/unity.md`. 여기는 WM 계약만.

- 컴파일 검증 1순위는 `wm-compile-check.ps1 -ProjectPath <검사할 checkout>` (5초, 에디터와 CLI 무관). 에디터 실컴파일이 최종. `dotnet build` 직접 호출 폐기, Editor.log 는 fallback only
- warning 0 은 기계가 강제 (TASK-WM-204). 자기 asmdef 폴더의 `csc.rsp` 에 `-warnaserror+`. 보존 의도만 `#pragma warning disable` + 사유 주석. `Assets/csc.rsp` 는 만들지 않는다 (서드파티가 섞임)
- `csc.rsp` 는 ASCII 플래그만
- `run_tests` 는 `--async_tests true` 필수. 전체 스위트는 살아있는 에디터에서 완주 못 한다
- 에디터 꺼져 있으면 자동 기동. 사용자에게 "켜주세요" 안 한다
- Play 안 화면을 열고 찍는 일은 `.claude/scripts/wm-ui-shot.ps1` 한 줄 (템플릿 `ui-shots/<화면>.cs`). 월드 진입, 창 열기, 렌더 대기, 캡처를 한 번에 함. 화면마다 손으로 eval 을 쓰지 않고, 새 화면은 템플릿을 더한다. 사용법은 `.claude/scripts/README.md`

## Git Workflow

정본은 `wm-git-workflow` skill (commit, push, worktree, release, audit 전부). trunk-based main 직접 push, force push 절대 금지, multi-세션 race 시 worktree 격리.
