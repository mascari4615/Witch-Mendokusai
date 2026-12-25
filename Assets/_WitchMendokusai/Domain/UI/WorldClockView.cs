using System;
using R3;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VContainer;

namespace WitchMendokusai
{
    public class WorldClockView : MonoBehaviour
    {
        private const string USS_CONTAINER = "wm-world-clock";
        private const string USS_TIME = "wm-world-clock__time";
        private const string USS_DATE = "wm-world-clock__date";
        // 시작 화면에서는 세계 시계를 숨김 (로고 화면 위 개발용 글자로 보임)
        private const string LOBBY_SCENE = "Lobby";

        private VisualElement container;
        private SoftShadowLabel timeLabel;
        private SoftShadowLabel dateLabel;

        private WorldClockViewModel viewModel;
        private IDisposable timeSub;
        private IDisposable dateSub;
        private bool isInDungeon;

        [Inject]
        public void Construct(WorldClockViewModel viewModel)
        {
            this.viewModel = viewModel;
        }

        private void Start()
        {
            UIRoot uiRoot = GetComponent<UIRoot>();

            container = new VisualElement();
            container.AddToClassList(USS_CONTAINER);

            timeLabel = new SoftShadowLabel();
            timeLabel.AddToClassList(USS_TIME);
            container.Add(timeLabel);

            dateLabel = new SoftShadowLabel();
            dateLabel.AddToClassList(USS_DATE);
            container.Add(dateLabel);

            uiRoot.HudLayer.Add(container);
            uiRoot.MarkPersistent(container);

            timeSub = viewModel.TimeText.Subscribe(text => timeLabel.Text = text);
            dateSub = viewModel.DateText.Subscribe(text => dateLabel.Text = text);

            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            isInDungeon = DungeonManagerBridge.IsDungeon;
            ApplySceneVisibility(SceneManager.GetActiveScene());
        }

        // 던전 판 동안 숨김. 판 시간은 던전 HUD 가 보이고 세계 시각은 ESC 메뉴에 있음
        private void Update()
        {
            if (container == null || isInDungeon == DungeonManagerBridge.IsDungeon)
                return;
            isInDungeon = DungeonManagerBridge.IsDungeon;
            ApplySceneVisibility(SceneManager.GetActiveScene());
        }

        private void OnActiveSceneChanged(Scene previous, Scene next) => ApplySceneVisibility(next);

        private void ApplySceneVisibility(Scene scene)
        {
            container.style.display = scene.name == LOBBY_SCENE || isInDungeon ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            timeSub?.Dispose();
            dateSub?.Dispose();
            container?.RemoveFromHierarchy();
        }
    }
}
