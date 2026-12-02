using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 환경설정 탭의 개발자 묶음. 개발 모드 (DevContent) 를 켜고 끔. 저장만 하고 이번 실행은 그대로, 다음 실행부터 적용
	// 명령줄이나 환경변수로 이미 켜진 실행은 토글을 잠가 둠 (DevContent.IsForcedByFlag)
	public partial class SettingView
	{
		private const string NOTE_CLASS = "wm-setting-note";
		private const string DEVELOPER_FORCED_TEXT = "실행 옵션으로 켜짐";

		private Label developerPendingNote;

		private void BuildDeveloperSettings(VisualElement parent)
		{
			Label header = new Label("개발자");
			header.AddToClassList("wm-setting-header");
			parent.Add(header);

			bool isForced = DevContent.IsForcedByFlag;
			Toggle toggle = null;
			toggle = CreateToggle("개발자 모드", isForced || DevContent.StoredChoice, isOn => isForced ? DEVELOPER_FORCED_TEXT : DescribeOnOff(isOn),
				isOn => OnDeveloperModeChanged(toggle, isOn), parent);
			if (isForced)
			{
				toggle.SetEnabled(false);
				toggle.parent.AddToClassList(ROW_DISABLED_CLASS);
			}

			parent.Add(CreateNote("개발 중인 기능 (멀티 버튼, 연출 보관함, 개발 창 등) 이 보입니다. 바꾼 뒤 게임을 다시 실행하면 적용됩니다."));
			if (isForced)
				parent.Add(CreateNote($"실행 옵션 ({DevContent.COMMAND_LINE_FLAG} 또는 {DevContent.ENVIRONMENT_VARIABLE}) 으로 켜져 있어 여기서 끌 수 없습니다."));
			developerPendingNote = CreateNote(string.Empty);
			parent.Add(developerPendingNote);
			RefreshDeveloperPendingNote();
		}

		private static Label CreateNote(string text)
		{
			Label note = new Label(text);
			note.AddToClassList(NOTE_CLASS);
			return note;
		}

		// 켤 때만 확인을 받음. 토글은 확인을 받을 때까지 꺼진 채로 되돌려 둠 (CreateToggle 이 콜백 뒤에 글자를 쓰므로 한 틱 미룸)
		private void OnDeveloperModeChanged(Toggle toggle, bool isOn)
		{
			if (isOn == false)
			{
				DevContent.StoredChoice = false;
				RefreshDeveloperPendingNote();
				return;
			}
			toggle.schedule.Execute(() => SyncToggle(toggle, false, DescribeOnOff));
			AskConfirm("개발자 모드를 켤까요?", "개발 중인 기능이 보이고, 세이브에 개발용 아이템이 남을 수 있습니다. 다음 실행부터 적용됩니다.", "켜기", () =>
			{
				DevContent.StoredChoice = true;
				SyncToggle(toggle, true, DescribeOnOff);
				RefreshDeveloperPendingNote();
			});
		}

		// 저장값과 이번 실행의 값이 다를 때만 다음 실행에 바뀐다고 알림
		private void RefreshDeveloperPendingNote()
		{
			bool isPending = DevContent.IsForcedByFlag == false && DevContent.StoredChoice != DevContent.IsShown;
			developerPendingNote.text = isPending ? $"다음 실행부터 {(DevContent.StoredChoice ? "켜집니다" : "꺼집니다")}." : string.Empty;
			developerPendingNote.style.display = isPending ? DisplayStyle.Flex : DisplayStyle.None;
		}
	}
}
