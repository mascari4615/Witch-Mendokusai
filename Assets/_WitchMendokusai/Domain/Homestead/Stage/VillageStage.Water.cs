using System.Collections.Generic;
using UnityEngine;
using WitchMendokusai.DomainSDK.Homestead;

namespace WitchMendokusai
{
	// 못과 개울, 낚시. 낚시터를 지으면 못, 두 단이면 개울에서도
	public sealed partial class VillageStage
	{
		private const string POND = "pond";
		private const string STREAM = "stream";
		private const int STREAM_DOCK_LEVEL = 2;

		[Header("Water")]
		[SerializeField] private Vector3 streamFrom = new(24f, 0f, -5f);
		[SerializeField] private Vector3 streamTo = new(33f, 0f, 6f);
		[SerializeField] private float streamWidth = 3.6f;
		[SerializeField] private Vector3 streamSpot = new(24.4f, 0f, -1.4f);
		[SerializeField] private float dockHalfWidth = 0.72f;
		[SerializeField] private float dockLength = 5.5f;
		[Tooltip("나루 발판 충돌 두께. 윗면은 땅 높이")]
		[SerializeField] private float dockThickness = 0.3f;
		[SerializeField] private float resultSeconds = 1.6f;
		[Tooltip("찌가 떨어지는 자리. 못 가운데와 개울 자리에서")]
		[SerializeField] private Vector3 pondCast = new(0f, -0.16f, 0.6f);
		[SerializeField] private Vector3 streamCast = new(2f, -0.16f, 0.8f);

		private FishingDuel duel;
		private string fishingWater;
		private bool reelHeld;
		private float resultTimer;
		private VillageFishingRig rig;
		private GameObject streamSpotObject;
		private GameObject dockDeck;

		private void BuildWater()
		{
			ground.BuildWaterSurface(outdoor, Art.Water);
			foreach ((string key, float angle, float offset, float yaw) in shoreDressing)
			{
				Vector3 foot = ground.ShorePoint(pondCenter, angle * Mathf.Deg2Rad, offset);
				Models.Build(key, outdoor, foot, yaw);
			}
			BuildDockDeck();
			rig = VillageFishingRig.Create(outdoor);
			streamSpotObject = HomesteadSpot.Create(outdoor, streamSpot, "StreamSpot", () => "개울", () => "낚시", () => StartFishing(STREAM), () => "낚시").gameObject;
		}

		// 물 밑 바닥이 파여 있어 나루 위를 걸을 발판. 나루 모델에는 충돌체가 없음
		private void BuildDockDeck()
		{
			dockDeck = new GameObject("DockDeck");
			dockDeck.transform.SetParent(outdoor, false);
			BoxCollider deck = dockDeck.AddComponent<BoxCollider>();
			deck.size = new Vector3(dockHalfWidth * 2f, dockThickness, dockLength);
			deck.center = new Vector3(0f, dockThickness * -0.5f, dockLength * -0.5f);
		}

		// 물가 돌과 갈대는 몇 무더기로만. 둘레를 다 두르지 않음
		private static readonly (string Key, float Angle, float Offset, float Yaw)[] shoreDressing =
		{
			("BankStones", 62f, -0.2f, 20f), ("BankStones", 232f, -0.3f, 200f), ("BankStones", 318f, 0f, 120f),
			("Reeds", 84f, -0.5f, 0f), ("Reeds", 100f, -0.4f, 70f), ("Reeds", 250f, -0.5f, 30f), ("Reeds", 336f, -0.4f, 140f),
			("LilyPads", 300f, -2.6f, 0f), ("LilyPads", 72f, -2.4f, 80f),
		};

		private void MarkWater()
		{
			ground.AddWater(new Vector2(pondCenter.x, pondCenter.z), pondRadius + 0.8f);
			foreach ((Vector2 center, float radius) in StreamPools())
				ground.AddWater(center, radius);
		}

		private IEnumerable<(Vector2 Center, float Radius)> StreamPools()
		{
			Vector3 along = streamTo - streamFrom;
			int steps = Mathf.CeilToInt(along.magnitude / (streamWidth * 0.25f));
			for (int i = 0; i <= steps; i++)
			{
				float ratio = i / (float)steps;
				Vector3 side = new Vector3(-along.z, 0f, along.x).normalized * Mathf.Sin(ratio * 5f) * 0.8f;
				Vector3 point = streamFrom + along * ratio + side;
				yield return (new Vector2(point.x, point.z), streamWidth * 0.5f);
			}
		}

		private void RefreshWaterSpots()
		{
			streamSpotObject.SetActive(Sim.BuildingLevel("dock") >= STREAM_DOCK_LEVEL);
			PlacedPiece dock = Sim.PieceOf("dock");
			dockDeck.transform.SetLocalPositionAndRotation(CenterOf(dock), FacingOf(dock.Turn));
			dockDeck.SetActive(Sim.IsBuilt("dock"));
		}

		private void StartFishing(string water)
		{
			if (duel != null)
				return;
			fishingWater = water;
			duel = Sim.StartDuel(Sim.PickFish(water, manager.Hour, manager.Season));
			reelHeld = false;
			resultTimer = 0f;
			CombatSfx.Play(CombatSfxEvent.FishingCast, playerProvider.Current.transform.position);
			Vector3 target = water == POND ? pondCenter + pondCast : streamSpot + streamCast;
			rig.Cast(playerProvider.CurrentObject.transform, transform.TransformPoint(target));
			manager.Hud.ShowDuel(true);
			manager.Panels.Fishing.Bind(PressReel, ReleaseReel, EndFishing, StopFishing);
			manager.Panels.Show(HomesteadPanelType.Fishing);
		}

		private void PressReel()
		{
			if (duel == null)
				return;
			reelHeld = true;
			duel.Press();
		}

		private void ReleaseReel() => reelHeld = false;

		// 화면을 닫으면 EndFishing 이 뒤따름
		private void StopFishing()
		{
			if (duel == null)
				return;
			if (manager.Panels != null && manager.Panels.CurPanelType == HomesteadPanelType.Fishing)
				manager.Panels.ClosePanel();
			EndFishing();
		}

		private void EndFishing()
		{
			if (duel == null)
				return;
			duel = null;
			reelHeld = false;
			if (rig != null)
				rig.Stop();
			if (manager.Hud != null)
				manager.Hud.ShowDuel(false);
		}

		private void StepFishing()
		{
			if (duel == null)
				return;
			rig.Step(duel);
			if (duel.IsOver)
			{
				resultTimer -= Time.deltaTime;
				if (resultTimer <= 0f)
					StopFishing();
				return;
			}
			FishingPhase before = duel.Phase;
			duel.Step(Time.deltaTime, reelHeld);
			manager.Hud.SetDuel(duel);
			manager.Panels.Fishing.SetPhase(duel.Phase);
			if (duel.Phase == FishingPhase.Bite && before == FishingPhase.Waiting)
			{
				CombatSfx.Play(CombatSfxEvent.FishingBite, rig.FloatPosition);
				rig.Splash(rig.FloatPosition);
				uiManager.SpeechBubble.Show(playerProvider.Current.transform, "!", Catalog.Tuning.BiteWindow);
			}
			if (duel.IsOver)
				FinishFishing();
		}

		private void FinishFishing()
		{
			resultTimer = resultSeconds;
			switch (duel.Phase)
			{
				case FishingPhase.Caught:
					rig.Land(Art.IconOf(Catalog.Get<GoodsDef>(duel.Fish.Goods)));
					float size = Sim.Land(duel.Fish, duel.IsPerfect, out bool isRecord);
					UiSfx.Play(duel.IsPerfect ? UiSfxEvent.LevelUp : UiSfxEvent.Purchase);
					string text = $"{size}cm{(isRecord ? ", 가장 큰 것" : string.Empty)}{(duel.IsPerfect ? ", 완벽" : string.Empty)}";
					manager.Hud.Notice(duel.Fish.Name, text, Art.IconOf(Catalog.Get<GoodsDef>(duel.Fish.Goods)));
					break;
				case FishingPhase.Snapped:
					CombatSfx.Play(CombatSfxEvent.FishingMiss, rig.FloatPosition);
					rig.Lose();
					Say("실이 끊어졌습니다.");
					break;
				default:
					CombatSfx.Play(CombatSfxEvent.FishingMiss, rig.FloatPosition);
					rig.Lose();
					Say("놓쳤습니다.");
					break;
			}
			manager.Hud.ShowDuel(false);
		}
	}
}
