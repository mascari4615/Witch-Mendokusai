using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VContainer;

namespace WitchMendokusai
{
	/// <summary>NPC 에게 말을 걸면 도는 흐름. 대사, 그다음 선택지. 화면은 UIChat 의 대화 화면을 쓰고, 여는 동안의 카메라를 맡음</summary>
	public class UINPCMenu : UIPanel, IUIPanelInputOwner
	{
		private const string TALK_LABEL = "대화";
		private const string QUEST_LABEL = "퀘스트";
		private const string BACK_LABEL = "뒤로";
		private const string QUEST_ACTIVE_NOTE = "진행 중";
		private const float NOTICE_HEIGHT = 1.6f;

		[SerializeField, Tooltip("릴리스 빌드에서 메뉴에 안 띄우는 개발 중 패널")]
		private NPCPanelType[] devBuildOnlyPanels = { NPCPanelType.CauldronMap, NPCPanelType.Hub, NPCPanelType.AspectPuzzle };

		private NPCObject curNPC = null;
		private NPCModel3D npcModel;
		private ITalkFigure playerFigure;
		private ITalkFigure focusedSpeaker;
		private bool isTalkOpen;
		private bool isQuestListOpen;

		private UIManager uiManager;
		private CameraManager cameraManager;
		private ChatManager chatManager;
		private QuestManager questManager;
		private PlayerProvider playerProvider;

		public override bool IsFullscreen => true;

		[Inject]
		public void Construct(UIManager uiManager, CameraManager cameraManager, ChatManager chatManager, QuestManager questManager, PlayerProvider playerProvider)
		{
			this.uiManager = uiManager;
			this.cameraManager = cameraManager;
			this.chatManager = chatManager;
			this.questManager = questManager;
			this.playerProvider = playerProvider;
		}

		protected override void OnInit()
		{
		}

		public override void UpdateUI()
		{
		}

		public override void SetNPC(NPCObject npc)
		{
			curNPC = npc;
		}

		protected override void OnOpen()
		{
			isTalkOpen = true;
			isQuestListOpen = false;
			PrepareCamera();

			if (CanTalk)
			{
				Talk();
			}
			else
			{
				Debug.LogWarning($"ChatData not found: {curNPC.UnitData.ID}");
				ShowMenu();
			}
		}

		// 취소 키, 다른 패널 열기, 묶음 닫기가 모두 여기를 지남
		protected override void OnClose() => EndTalk();

		private void OnDestroy() => EndTalk();

		private void EndTalk()
		{
			if (isTalkOpen == false)
				return;
			isTalkOpen = false;
			// 씬이 내려가는 중에는 먼저 없어졌을 수 있음
			if (uiManager != null && uiManager.Chat != null)
				uiManager.Chat.StopChat();
			if (cameraManager == null)
				return;
			focusedSpeaker = null;
			cameraManager.ReleaseTalkFocus();
			cameraManager.SetUICameraMode(UICameraMode.NPC, false);
		}

		// 얼굴 샷은 둘 다 3D 모델일 때만. 2D 표현이거나 벽에 막히면 기존 NPC 카메라
		private void PrepareCamera()
		{
			cameraManager.SetUICameraMode(UICameraMode.NPC, true);
			cameraManager.SetNPC(curNPC.transform);
			focusedSpeaker = null;
			playerFigure = null;
			if (PlayerAvatarSettings.Use3D == false || playerProvider.HasObject == false || curNPC.TryGetComponent(out npcModel) == false)
				return;
			PlayerObject player = playerProvider.CurrentObject;
			if (PlayerTalkFigure.TryCreate(player, cameraManager, out PlayerTalkFigure figure) == false)
				return;
			playerFigure = figure;
			player.GetComponent<PlayerRotation>().FaceDirection(curNPC.transform.position - player.transform.position);
		}

		// 말하는 사람을 비춤. 선택지를 고르는 동안은 NPC
		private void FocusSpeaker(bool isPlayer)
		{
			if (playerFigure == null)
				return;
			ITalkFigure speaker = isPlayer ? playerFigure : npcModel;
			if (speaker == focusedSpeaker)
				return;
			focusedSpeaker = speaker;
			cameraManager.FocusTalk(speaker, isPlayer ? npcModel : playerFigure, uiManager.Chat.Settings.CameraShot);
		}

		private bool CanTalk => chatManager.TryGetChatData(curNPC.UnitData.ID.ToString(), out _);

		private void Talk() => uiManager.Chat.StartChat(curNPC, ShowMenu, FocusSpeaker);

		/// <summary>선택지에 이 패널 칸이 나오는지. 게임 이름으로 나뉘어 나오는 허브도 포함</summary>
		public bool IsPanelOffered(NPC npc, NPCPanelType panelType)
		{
			bool isDevPanelHidden = DevContent.IsEnabled(DevFeature.DevStages) == false;
			return npc.GetPanelTypeList().Contains(panelType) && (isDevPanelHidden && devBuildOnlyPanels.Contains(panelType)) == false;
		}

		private void ShowMenu()
		{
			isQuestListOpen = false;
			FocusSpeaker(isPlayer: false);
			NPC npc = curNPC.Data;
			List<TalkOption> options = new();
			if (CanTalk)
				options.Add(new TalkOption(TALK_LABEL, Talk));
			if (VisibleQuests(npc).Count > 0)
				options.Add(new TalkOption(QUEST_LABEL, ShowQuests));

			// 게임마다 이름으로 한 줄. 허브 창 이름 한 줄만으로는 안에 무엇이 있는지 안 보임
			List<MinigameEntrySO> minigames = IsPanelOffered(npc, NPCPanelType.Hub) ? NPCUtil.GetMinigameEntries(npc) : new List<MinigameEntrySO>();
			for (int i = 0; i < (int)NPCPanelType.Count; i++)
			{
				NPCPanelType panelType = (NPCPanelType)i;
				if (IsPanelOffered(npc, panelType) == false || (panelType == NPCPanelType.Hub && minigames.Count > 0))
					continue;
				options.Add(new TalkOption(uiManager.NPC.Panels[panelType].Name, () => OpenPanel(panelType)));
			}
			foreach (MinigameEntrySO entry in minigames)
				options.Add(new TalkOption(entry.Name, () => OpenMinigame(entry)));

			if (options.Count == 0)
			{
				uiManager.NPC.ClosePanel();
				return;
			}
			uiManager.Chat.ShowOptions(npc.Name, options);
		}

		private void OpenPanel(NPCPanelType panelType) => uiManager.NPC.SetPanel(panelType, curNPC);

		private void OpenMinigame(MinigameEntrySO entry)
		{
			OpenPanel(NPCPanelType.Hub);
			((UIMinigameHubToolkit)uiManager.NPC.Panels[NPCPanelType.Hub]).ShowEntry(entry);
		}

		private List<QuestSO> VisibleQuests(NPC npc)
			=> npc.QuestData.Where(quest => questManager.GetQuestState(quest.ID) != QuestState.Completed).ToList();

		private void ShowQuests()
		{
			isQuestListOpen = true;
			List<TalkOption> options = new();
			foreach (QuestSO quest in VisibleQuests(curNPC.Data))
			{
				string note = questManager.GetQuestState(quest.ID) == QuestState.Unlocked ? QUEST_ACTIVE_NOTE : string.Empty;
				options.Add(new TalkOption(quest.Name, () => SelectQuest(quest), note));
			}
			options.Add(new TalkOption(BACK_LABEL, ShowMenu));
			uiManager.Chat.ShowOptions(curNPC.Data.Name, options);
		}

		/// <summary>취소 키. 퀘스트 목록이면 앞 선택지로, 아니면 대화를 끝냄 (묶음이 닫음)</summary>
		public bool HandleCancelInput()
		{
			if (isQuestListOpen == false)
				return false;
			ShowMenu();
			return true;
		}

		private void SelectQuest(QuestSO questData)
		{
			QuestState state = questManager.GetQuestState(questData.ID);
			switch (state)
			{
				case QuestState.Locked:
					questManager.UnlockQuest(questData);
					questManager.AddQuest(RuntimeQuestFactory.FromQuestSO(questData, questManager.CreateCriteriaContext()));
					break;
				case QuestState.Unlocked:
					RuntimeQuest activeQuest = questManager.GetQuest(questData);
					string progressText = activeQuest != null ? questManager.ProgressTextOf(activeQuest) : string.Empty;
					string notice = string.IsNullOrEmpty(progressText)
						? $"{questData.Name} 진행 중"
						: $"{questData.Name} 진행 중 ({progressText})";
					uiManager.PopText(notice, TextType.Normal, curNPC.transform.position + (Vector3.up * NOTICE_HEIGHT));
					break;
				case QuestState.Completed:
				default:
					Debug.LogError($"Invalid Quest State : {state}");
					break;
			}
			// 받은 퀘스트의 상태 글 갱신
			ShowQuests();
		}
	}
}
