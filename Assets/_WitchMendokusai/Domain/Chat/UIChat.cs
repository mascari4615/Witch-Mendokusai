using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using static WitchMendokusai.SOHelper;

namespace WitchMendokusai
{
	/// <summary>NPC 대화 진행. 대사 자료를 한 줄씩 넘기고 화면 (TalkView) 과 HUD 숨김을 맡음. 카메라는 부르는 쪽 (UINPCMenu)</summary>
	public class UIChat : MonoBehaviour
	{
		// 대화 자료 (ChatData.csv) 의 유닛 ID
		private const int PLAYER_UNIT_ID = 0;
		private const int NPC_UNIT_ID = -1;

		[SerializeField] private TalkSettings settings;

		private TalkView view;
		private Coroutine chatLoop;
		private DialogueStageSettings advanceSettings;

		private ChatManager chatManager;
		private DataManager dataManager;
		private InputManager inputManager;
		private UIRoot uiRoot;

		public TalkSettings Settings => settings;

		// 대사가 나오는 동안만. 선택지를 고르는 동안은 거짓 (취소 키가 들어야 해서)
		public static bool IsChatting { get; private set; } = false;

		[Inject]
		public void Construct(ChatManager chatManager, DataManager dataManager, InputManager inputManager, UIRoot uiRoot)
		{
			this.chatManager = chatManager;
			this.dataManager = dataManager;
			this.inputManager = inputManager;
			this.uiRoot = uiRoot;
		}

		// 대화 중 씬이 바뀌어도 입력 잠금과 HUD 숨김이 남지 않게
		private void OnDisable() => StopChat();

		private void OnDestroy() => view?.Dispose();

		// 대본 대화의 선택지. 전용 무대가 없을 때의 대비 경로. 프롬프트와 화자 이름이 없으면 해당 칸 비움
		public void PresentChoices(string speakerName, string prompt, IReadOnlyList<string> labels, Action<int> submit)
		{
			StopChat();
			IsChatting = true;
			OpenView();
			view.SetLine(speakerName, prompt ?? string.Empty);
			view.ShowWholeLine();
			List<TalkOption> options = new();
			for (int i = 0; i < labels.Count; i++)
			{
				int index = i;
				options.Add(new TalkOption(labels[i], () =>
				{
					StopChat();
					submit(index);
				}));
			}
			view.ShowOptions(options);
		}

		/// <summary>NPC 의 대사를 처음부터. 끝나면 onChatFinished 를 부르고, 그 안에서 선택지를 안 띄우면 화면을 닫음</summary>
		/// <param name="onLineStarted">줄마다 처음에. 인형 (플레이어) 이 말하면 참</param>
		public void StartChat(NPCObject npc, Action onChatFinished = null, Action<bool> onLineStarted = null)
		{
			if (chatManager.TryGetChatData(npc.UnitData.ID.ToString(), out List<LineData> lines) == false)
			{
				Debug.LogWarning($"ChatData not found: {npc.UnitData.ID}");
				onChatFinished?.Invoke();
				return;
			}

			List<string> speakerNames = new();
			foreach (LineData lineData in lines)
				speakerNames.Add(SpeakerNameOf(lineData, npc));

			StopLoop();
			IsChatting = true;
			OpenView();
			view.ClearOptions();
			chatLoop = StartCoroutine(ChatLoop(lines, speakerNames, onChatFinished, onLineStarted));
		}

		/// <summary>선택지를 띄움. 마지막 이름과 대사는 남기고, 대사가 없던 대화면 speakerName 만 보임</summary>
		public void ShowOptions(string speakerName, IReadOnlyList<TalkOption> options)
		{
			if (view == null || view.IsOpen == false)
			{
				OpenView();
				view.SetLine(speakerName, string.Empty);
			}
			view.ShowOptions(options);
		}

		/// <summary>대사와 선택지를 멈추고 화면을 닫음. 끝났을 때의 콜백은 안 부름. 여러 번 불러도 됨</summary>
		public void StopChat()
		{
			StopLoop();
			IsChatting = false;
			if (view == null || view.IsOpen == false)
				return;
			view.Close();
			SetHudHidden(false);
		}

		private void OpenView()
		{
			view ??= new TalkView(uiRoot, settings);
			view.Open();
			SetHudHidden(true);
		}

		private void SetHudHidden(bool isHidden)
		{
			UIHideWhileChatting.Request(this, isHidden);
			// 씬이 내려가는 중에는 UI 뿌리가 먼저 없어질 수 있음
			if (uiRoot != null && uiRoot.HudLayer != null)
				uiRoot.HudLayer.style.opacity = isHidden ? new StyleFloat(0f) : new StyleFloat(StyleKeyword.Null);
		}

		private void StopLoop()
		{
			if (chatLoop != null)
				StopCoroutine(chatLoop);
			chatLoop = null;
		}

		private string SpeakerNameOf(LineData lineData, NPCObject npc) => lineData.unitID switch
		{
			PLAYER_UNIT_ID => Get<Doll>(dataManager.CurDollID).Name,
			NPC_UNIT_ID => npc.Data.Name,
			_ => throw new InvalidOperationException($"대화 자료의 유닛 ID 는 0 (인형) 이나 -1 (NPC): {lineData.unitID}"),
		};

		private IEnumerator ChatLoop(List<LineData> lines, List<string> speakerNames, Action onChatFinished, Action<bool> onLineStarted)
		{
			for (int i = 0; i < lines.Count; i++)
			{
				string line = lines[i].line;
				view.SetLine(speakerNames[i], line);
				onLineStarted?.Invoke(lines[i].unitID == PLAYER_UNIT_ID);

				int shown = 0;
				float elapsed = settings.SecondsPerCharacter;
				do
				{
					bool hasSound = false;
					while (shown < line.Length && elapsed >= settings.SecondsPerCharacter)
					{
						elapsed -= settings.SecondsPerCharacter;
						hasSound |= line[shown] != ' ';
						shown++;
					}
					view.SetShownCharacters(shown);
					if (hasSound)
						CombatSfx.Play(CombatSfxEvent.DialogueTyping);
					yield return null;
					elapsed += Time.unscaledDeltaTime;
				}
				while (shown < line.Length && WasAdvancePressed() == false);

				view.ShowWholeLine();
				view.SetNextMark(true);

				do yield return null;
				while (WasAdvancePressed() == false);
			}

			view.SetNextMark(false);
			chatLoop = null;
			IsChatting = false;
			onChatFinished?.Invoke();
			if (view.HasOptions == false && IsChatting == false)
				StopChat();
		}

		private bool WasAdvancePressed()
		{
			if (inputManager.IsRebinding || UIToolkitFocus.IsAnyTextFieldFocused())
				return false;

			advanceSettings ??= DialogueStageSettings.Load();
			return DialogueAdvanceRule.ShouldAdvance(inputManager.ReadDialogueAdvance(includePointer: true), advanceSettings.AdvancePolicy, isChoosing: false);
		}
	}
}
