using System;
using System.Collections;
using UnityEngine;
using WitchMendokusai.DomainSDK.Alchemy;
using WitchMendokusai.DomainSDK.Building;
using WitchMendokusai.Net;

namespace WitchMendokusai
{
	/// <summary>
	/// 세계로 들어가는 문 하나 (TASK-WM-217).
	///
	/// 싱글과 멀티는 사람이 로비에서 고른다 (사용자 결정 2026-11-04). 싱글은 서버 접속 없이 내 안의 세계,
	/// 멀티는 멀리 있는 세계. 멀티 접속 실패 시 내 안의 세계로 입장, 경고 로그만.
	/// </summary>
	public sealed class WorldLinkProvider : MonoBehaviour, IWorldDoor
	{
		public static WorldLinkProvider Instance { get; private set; }

		/// <summary>
		/// 문은 <b>스스로 선다</b> (TASK-WM-217). 로비가 만들어 주는 구조면
		/// 「로비를 안 거치고 들어온 경우」에 문이 없어서 조용히 아무 일도 안 일어난다.
		/// </summary>
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void StandUp()
		{
			if (Instance != null)
				return;

			GameObject holder = new GameObject(nameof(WorldLinkProvider));
			DontDestroyOnLoad(holder);
			holder.AddComponent<WorldLinkProvider>();
		}

		[Header("멀리 있는 세계")]
		[SerializeField] private string remoteUrl = "wss://wm.mascari4615.com/ws";

		[Tooltip("이만큼 기다려도 안 붙으면 내 안의 세계로 들어간다 (초).")]
		[SerializeField] private float connectTimeoutSeconds = 5f;

		private WebWorldClient remote;
		private Coroutine connecting;
		private WorldLinkBuildChannel buildChannel;
		private WorldLinkBrewChannel brewChannel;
		private WorldLinkCraftChannel craftChannel;
		private WorldLinkChestChannel chestChannel;
		private WorldLinkNameChannel nameChannel;
		private WorldBagRelay bagRelay;

		/// <summary>지금 이어진 줄. 아직 안 들어갔으면 null.</summary>
		public IWorldLink Current { get; private set; }

		/// <summary>내 안의 세계에 들어와 있나 — 화면에 조용히 알려줄 때만 쓴다.</summary>
		public bool IsLocalWorld { get; private set; }

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}

			Instance = this;
			WorldDoor.Register(this);
			DevContent.Changed += SyncGatherableBinder;
		}

		private void OnDestroy() => DevContent.Changed -= SyncGatherableBinder;

		/// <summary>싱글 입장. 이미 내 안의 세계면 그대로.</summary>
		public void EnterSolo()
		{
			if (IsLocalWorld)
				return;

			Leave();
			EnterLocalWorld();
		}

		/// <summary>멀티 입장. 이미 접속했거나 접속 중이면 그대로.</summary>
		public void EnterShared()
		{
			if (remote != null)
				return;

			Leave();
			connecting = StartCoroutine(ConnectRoutine());
		}

		private IEnumerator ConnectRoutine()
		{
			remote = gameObject.AddComponent<WebWorldClient>();
			// 붙을 곳은 기본값(빌드) 위에 기기 저장값, 그 위에 환경변수가 탄다.
			// 공개 배포 뒤에도 씬을 다시 굽지 않고 서버 자리를 옮길 수 있어야 한다.
			string targetUrl = WorldKeyStore.LoadServerUrl(remoteUrl);
			remote.SetServerUrl(targetUrl);
			WorldKeyStore.SaveServerUrl(targetUrl);
			remote.Connect();

			float waited = 0f;
			while (waited < connectTimeoutSeconds && remote.IsLinked == false)
			{
				waited += Time.unscaledDeltaTime;
				yield return null;
			}

			connecting = null;

			if (remote.IsLinked)
			{
				Current = remote;
				IsLocalWorld = false;
				EnsureBinder();
				RegisterChannels();
				yield break;
			}

			Debug.LogWarning($"[{nameof(WorldLinkProvider)}] 멀티 접속 실패, 내 안의 세계로 입장 ({targetUrl})");
			remote.Disconnect();
			Destroy(remote);
			remote = null;
			EnterLocalWorld();
		}

		private void EnterLocalWorld()
		{
			// 지난번에 지은 것을 되살려 들어간다 — 혼자 놀아도 세계는 이어진다 (단계 5).
			// 달력 출처: WorldClockSO 정본 (시작 시각 단일 경로)
			WorldClockSO clockConfig = WorldClock.TryGetExistingInstance(out WorldClock clock) ? clock.Config : null;
			WorldSim world = new WorldSim(clockConfig != null ? clockConfig.CreateCalendar() : null);

			// ★ 목록을 <b>먼저</b> 꽂고 되살린다 (실측 2026-08-10).
			//   순서를 바꿨더니 「그 자리가 몇 칸짜리 상자인가」를 모른 채 되살려 <b>상자를 통째로 버렸고</b>,
			//   그 상태로 다시 저장되면서 넣어 둔 것이 조용히 사라졌다(파일엔 건물만 남아 무증상).
			world.Buildables = BuildingCatalog.Loaded;
			world.Gatherables = new WorldGatherables(WorldSeeds.Gatherables());
			world.Ingredients = new WorldIngredients(WorldSeeds.Ingredients());
			world.Load(LocalWorldStore.TryLoad(), ItemCatalog.Loaded);

			Current = new LocalWorldLink(world);
			IsLocalWorld = true;
			EnsureBinder();
			RegisterChannels();
		}

		/// <summary>
		/// 게임의 건설·가마솥이 이 줄을 타게 꽂는다 (TASK-WM-217 단계 4).
		/// 게임은 「공유 채널」이라는 구멍으로만 말하므로, 그 구멍을 줄이 채우면 통로만 갈린다.
		/// </summary>
		private void RegisterChannels()
		{
			buildChannel = new WorldLinkBuildChannel(Current);
			SharedBuildChannelBridge.Register(buildChannel);

			brewChannel = new WorldLinkBrewChannel(Current);
			SharedBrewChannelBridge.Register(brewChannel);

			// 제작도 세계가 판정한다 (TASK-WM-217) — 안 꽂으면 게임 창만 자기 주사위로 만든다.
			craftChannel = new WorldLinkCraftChannel(Current);
			WorldCraftBridge.Register(craftChannel);

			// 상자·이름도 게임 화면이 쓸 수 있어야 한다 (TASK-WM-217/218) — 웹 창에만 있으면
			// 「같이 노는 세계」의 알맹이(나눔·누가 누군지)가 한쪽 창에만 있는 셈이다.
			chestChannel = new WorldLinkChestChannel(Current);
			WorldChestBridge.Register(chestChannel);

			nameChannel = new WorldLinkNameChannel(Current);
			WorldNameBridge.Register(nameChannel);

			bagRelay = new WorldBagRelay(Current);
			WorldBagBridge.Register(bagRelay);

			// 화면 쪽(PlayerBagSync)은 Domain 이 스스로 꽂는다 — 통신 층에서는 그 타입이 안 보인다.
			// 들어오자마자 「내 가방 뭐 있냐」고 묻는다 — 안 물으면 화면이 빈 채로 남는다.
			if (Current is WebWorldClient web)
				web.AskBag();
		}

		/// <summary>내 안의 세계였다면 지금 모습을 적어 둔다 — 다음에 켜면 그대로 있다.</summary>
		/// <summary>
		/// 내 안의 세계도 <b>시간이 흐른다</b> (TASK-WM-217, 실측 2026-08-10).
		///
		/// ★ 왜 여기인가: 게임 시계는 「세계가 알려주는 시각」을 따라간다. 멀리 있는 세계는 서버가
		///   굴려 주지만, <b>내 안의 세계는 아무도 안 굴렸다</b> — 혼자 켜면 시간이 멈춰 있었고,
		///   그러면 들판이 영영 안 자라고(재생은 시각으로 잰다) 밤낮도 안 바뀐다.
		///   혼자와 같이가 같은 규칙으로 돌아야 하므로, 서버가 하는 일을 여기서 그대로 한다.
		///   흐르는 양은 <b>실제로 지난 시간</b>으로 잰다(틱 수로 세면 20% 느려진다 — 서버에서 밟았다).
		/// </summary>
		private void Update()
		{
			if (IsLocalWorld == false)
				return;

			// 흐름 속도 정본: WorldClockSO.MinutesPerRealSecond, 매 프레임 읽음 (개발 창 조절 즉시 반영)
			if (Current is LocalWorldLink local && WorldClock.TryGetExistingInstance(out WorldClock clock))
				local.World.AdvanceMinutes(clock.Config.MinutesPerRealSecond * Time.unscaledDeltaTime);
		}

		private void SaveLocalWorld()
		{
			if (Current is LocalWorldLink local)
				LocalWorldStore.TrySave(local.World.Save());
		}

		private void OnApplicationQuit() => SaveLocalWorld();

		private void OnApplicationPause(bool paused)
		{
			// 폰은 「끄기」 없이 그냥 사라진다 — 멈출 때 적어 두지 않으면 그날 지은 게 통째로 없어진다.
			if (paused)
				SaveLocalWorld();
		}

		/// <summary>
		/// 세계에 들어왔으면 <b>사람들이 보여야 한다</b> — 그리는 쪽을 문이 직접 붙인다 (TASK-WM-217 단계 3).
		/// 씬에 손으로 얹어야만 보이는 구조면 「씬에 안 얹혀서 조용히 아무도 안 보이는」 사고가 난다.
		/// </summary>
		private void EnsureBinder()
		{
			if (GetComponent<WorldDollBinder>() == null)
				gameObject.AddComponent<WorldDollBinder>();

			// 주울 것도 같이 — 안 보이면 게임 창에서는 아무것도 못 줍는다(웹 창만 노는 세계가 된다).
			SyncGatherableBinder();
		}

		// 그래픽 없는 임시 네모라 릴리스 빌드에서는 안 띄움 (2026-11-16 데모 플레이 피드백). 세계에 들어가 있는 동안 설정이 바뀌면 바로 붙이고 뗌
		private void SyncGatherableBinder()
		{
			if (Current == null)
				return;
			WorldGatherableBinder binder = GetComponent<WorldGatherableBinder>();
			bool shouldHave = DevContent.IsEnabled(DevFeature.Multiplayer);
			if (shouldHave && binder == null)
				gameObject.AddComponent<WorldGatherableBinder>();
			else if (shouldHave == false && binder != null)
				Destroy(binder);
		}

		/// <summary>들어가 있을 때 지우면 나갈 때 지금 세계를 다시 적으므로 못 지운다.</summary>
		public bool CanResetSolo => IsLocalWorld == false && remote == null && LocalWorldStore.IsOwned;

		/// <summary>내 안의 세계를 지운다.</summary>
		public void ResetSolo()
		{
			if (CanResetSolo == false)
				throw new InvalidOperationException($"{nameof(ResetSolo)}: 세계에 들어가 있거나 다른 프로세스가 이 세계를 쓰는 중");

			LocalWorldStore.Delete();
		}

		/// <summary>세계에서 나온다.</summary>
		public void Leave()
		{
			SaveLocalWorld();

			if (connecting != null)
			{
				StopCoroutine(connecting);
				connecting = null;
			}

			if (buildChannel != null)
			{
				SharedBuildChannelBridge.Clear(buildChannel);
				buildChannel = null;
			}

			if (chestChannel != null)
			{
				WorldChestBridge.Clear(chestChannel);
				chestChannel = null;
			}

			if (nameChannel != null)
			{
				WorldNameBridge.Clear(nameChannel);
				nameChannel = null;
			}

			if (craftChannel != null)
			{
				WorldCraftBridge.Clear(craftChannel);
				craftChannel = null;
			}

			if (brewChannel != null)
			{
				SharedBrewChannelBridge.Clear(brewChannel);
				brewChannel = null;
			}

			if (bagRelay != null)
			{
				WorldBagBridge.Clear(bagRelay);
				bagRelay = null;
			}

			if (remote != null)
			{
				remote.Disconnect();
				Destroy(remote);
				remote = null;
			}

			Current = null;
			IsLocalWorld = false;
		}
	}
}
