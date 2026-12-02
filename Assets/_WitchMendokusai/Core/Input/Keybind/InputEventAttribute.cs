using System;

namespace WitchMendokusai
{
	/// <summary>
	/// InputEventType 항목에 메타데이터(카테고리·표시명·기본키)를 단일 출처로 부착한다.
	/// KeybindRegistry 가 enum 을 스캔해 자동 수집 → KeybindView 안내·검증·향후 리바인드의 기반.
	///
	/// path 는 Unity Input System 바인딩 경로 형식 — `&lt;Keyboard&gt;/j`, `&lt;Mouse&gt;/leftButton` 등.
	/// `WMInput.inputactions` JSON 의 path 와 일치해야 하며 KeybindRegistry 가 부팅 시 검증한다.
	/// </summary>
	[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
	public class InputEventAttribute : Attribute
	{
		public string Category { get; }
		public string DisplayName { get; }
		public string DefaultPath { get; }

		// 개발 키가 속한 개발 기능. 지정하면 릴리스에서 입력을 버리고 (InputManager.Dispatch) 안내에도 안 보이다가, 그 기능이 켜졌을 때만 받음 (DevContent.IsEnabled). 데모에 없는 기능 키에 붙임
		private DevFeature? devFeature;
		public DevFeature DevFeature
		{
			get => devFeature.Value;
			set => devFeature = value;
		}

		public bool HasDevFeature => devFeature.HasValue;

		// 릴리스 빌드 (데모) 에서 받는 입력인지. 개발 기능에 묶이지 않은 키만 true
		public bool EnabledInRelease => HasDevFeature == false;

		// 설정창 키 탭에서 바꿀 수 있는 키인지. 안내 창 키처럼 고정할 것만 false. 기본 경로가 키보드가 아니면 (마우스) 이 값과 무관하게 고정
		public bool Rebindable { get; set; } = true;

		public InputEventAttribute(string category, string displayName, string defaultPath)
		{
			Category = category;
			DisplayName = displayName;
			DefaultPath = defaultPath;
		}
	}
}
