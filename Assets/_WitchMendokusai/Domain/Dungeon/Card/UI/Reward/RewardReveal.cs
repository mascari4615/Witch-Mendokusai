using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 장비 고르기와 상자 보상의 공개 감독. 색, 소리, 카메라, 건너뛰기 값은 테마의 공개 스킨 (CardRevealSkin)
	public sealed class RewardReveal
	{
		private const string BACK_CLASS = "wm-reward__back";
		private const float FLY_START_SCALE = 0.4f;
		private const float FLY_TILT = 16f;
		private const float FLY_ARC = 60f;
		private const float FLY_OVERSHOOT = 1.2f;
		private const float SHAKE_SECONDS = 0.3f;
		private const float SHAKE_SPEED = 74f;
		private const float HELD_SWELL = 0.07f;
		private const float HELD_TREMBLE = 3f;
		private const float PUNCH_SECONDS = 0.2f;
		private const float PUNCH_COMMON = 0.04f;
		private const float PUNCH_RARE = 0.09f;
		private const float PUNCH_EPIC = 0.14f;
		// 카드 한 장이 드러날 때의 불꽃. 터질 때 불꽃 수 대비
		private const float CARD_SPARK_RATIO = 0.4f;
		// 배치가 이 시간 안에 안 잡히면 연출을 버리고 카드를 보임. 상자 자동 닫기가 공개 끝을 기다리므로 끝나지 않으면 안 됨
		private const float LAYOUT_TIMEOUT_SECONDS = 1f;

		private readonly struct Cue
		{
			public readonly float At;
			public readonly Action Run;

			public Cue(float at, Action run)
			{
				At = at;
				Run = run;
			}
		}

		private readonly VisualElement shaken;
		private readonly RewardRevealStage stage;
		private readonly RewardInputGate gate = new();
		private readonly IVisualElementScheduledItem ticker;
		private readonly List<VisualElement> slots = new();
		private readonly List<CardRevealTier> tiers = new();
		private readonly List<VisualElement> backs = new();
		private readonly List<Vector2> offsets = new();
		private readonly List<Vector2> centers = new();
		private readonly List<Cue> cues = new();

		private CardRevealSkin skin;
		private RewardRevealTiming timing;
		private RewardRevealBeats beats;
		private Action releaseCamera;
		private float elapsed;
		private int nextCue;
		private bool isPlaced;
		private float startedAt;
		private int startedFrame;

		public bool IsRevealing => gate.IsRevealing;
		// 공개가 끝난 순간. 자연 종료와 건너뛰기 모두
		public event Action Finished = delegate { };

		public RewardReveal(VisualElement root, VisualElement shaken)
		{
			this.shaken = shaken;
			stage = new RewardRevealStage();
			root.Add(stage);
			ticker = root.schedule.Execute(Tick).Every(0);
			ticker.Pause();
		}

		// 연출을 시작했으면 true. 효과 끔이나 빈 목록, 스킨 없음이면 false 이고 카드는 바로 보임
		// fullTiming 은 스킨이 처음 몇 번만 쓰는 긴 연출일 때 (CardRevealSkin.FullPlays)
		public bool Play(CardRevealSkin requested, RewardRevealTiming fullTiming, RewardRevealTiming shortTiming,
			IReadOnlyList<VisualElement> cardSlots, IReadOnlyList<CardRevealTier> cardTiers, Sprite sourceSprite)
		{
			Cancel();
			if (UIEffects.Enabled == false || cardSlots.Count == 0)
				return false;
			skin = UICardRevealDirector.Resolve(requested);
			if (skin == null)
			{
				// 판을 멈추는 예외 대신 오류 로그와 바로 보이기
				Debug.LogError("보상 공개 스킨이 비어 바로 보임. SurvivalUITheme.Reveal 슬롯 확인");
				return false;
			}

			timing = skin == requested && skin.RepeatSkin != null ? fullTiming : shortTiming;
			slots.AddRange(cardSlots);
			tiers.AddRange(cardTiers);
			beats = new RewardRevealBeats(timing, tiers, AddBacks());
			foreach (VisualElement slot in slots)
				slot.style.opacity = 0f;
			stage.Prepare(skin.TierColor(beats.Best), sourceSprite);
			BuildCues();

			elapsed = 0f;
			nextCue = 0;
			isPlaced = false;
			startedAt = Time.unscaledTime;
			startedFrame = Time.frameCount;
			gate.StartReveal(skin.SkipGuard, skin.Skippable, skin.SkipChoiceLock);
			if (CameraManager.TryGetExistingInstance(out CameraManager cameraManager))
				releaseCamera = cameraManager.PunchZoom(skin.CameraDistance, skin.CameraFieldOfView, skin.CameraIn, float.PositiveInfinity, skin.CameraOut, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));
			ticker.Resume();
			return true;
		}

		// 공개 없이 열렸을 때 입력을 잠깐 버림
		public void LockInput(float seconds)
		{
			gate.Lock(Time.unscaledTime + seconds);
			startedFrame = Time.frameCount;
			ticker.Resume();
		}

		// 고르기 입력 관문. 막힌 입력은 소비하고 true
		public bool ConsumeBlockedChoice()
		{
			if (gate.Blocks(Time.unscaledTime, Time.frameCount) == false)
				return false;
			Press();
			return true;
		}

		public void Cancel()
		{
			ResetCards();
			slots.Clear();
			tiers.Clear();
			cues.Clear();
			gate.Reset();
			ReleaseCamera();
			stage.Hide();
			stage.Sparks.RemoveAll();
			ticker.Pause();
		}

		private bool AddBacks()
		{
			bool hasBack = false;
			for (int i = 0; i < slots.Count; i++)
			{
				Sprite sprite = skin.BackSprite(tiers[i]);
				VisualElement back = new() { pickingMode = PickingMode.Ignore };
				back.AddToClassList(BACK_CLASS);
				back.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.None);
				back.style.display = sprite != null ? DisplayStyle.Flex : DisplayStyle.None;
				slots[i].Add(back);
				backs.Add(back);
				hasBack |= sprite != null;
			}
			return hasBack;
		}

		private void BuildCues()
		{
			AddCue(0f, () => UiSfx.Play(skin.WhooshSfx));
			// 멈춤 앞까지 간격이 좁아지는 소리. 멈춤은 조용함
			for (int i = 0; i < timing.Ticks; i++)
				AddCue(beats.HoldAt * Mathf.Sqrt((i + 1f) / (timing.Ticks + 1f)), () => UiSfx.Play(skin.TickSfx));
			AddCue(beats.BurstAt, () =>
			{
				UiSfx.Play(skin.BurstSfx);
				stage.Sparks.Burst(Origin(), SparkCount(beats.Best), skin.TierColor(beats.Best));
			});
			for (int i = 0; i < slots.Count; i++)
			{
				int index = i;
				CardRevealTier tier = tiers[i];
				AddCue(beats.LandAt(i), () => UiSfx.Play(skin.LandSfx));
				AddCue(beats.RevealAt(i), () =>
				{
					UiSfx.Play(skin.TierSfx(tier));
					stage.Sparks.Burst(centers[index], Mathf.RoundToInt(SparkCount(tier) * CARD_SPARK_RATIO), skin.TierColor(tier));
				});
			}
			if (beats.HeldIndex >= 0)
			{
				AddCue(beats.HeldAt, () => UiSfx.Play(skin.WhooshSfx));
				float revealAt = beats.RevealAt(beats.HeldIndex);
				AddCue(revealAt, () => UiSfx.Play(skin.BurstSfx));
				for (int i = 0; i < timing.CoinSounds; i++)
					AddCue(revealAt + (i + 1) * timing.CoinSoundGap, () => UiSfx.Play(skin.CoinSfx));
			}
			cues.Sort((left, right) => left.At.CompareTo(right.At));
		}

		private void AddCue(float at, Action run) => cues.Add(new Cue(at, run));

		private int SparkCount(CardRevealTier tier) => Mathf.RoundToInt(RewardRevealTiming.ByTier(timing.Sparks, tier));

		private Vector2 Origin()
		{
			Vector2 sum = Vector2.zero;
			foreach (Vector2 center in centers)
				sum += center;
			return sum / centers.Count;
		}

		private void Tick()
		{
			bool hasInput = InputManager.TryGetExistingInstance(out InputManager inputManager);
			float delta = RevealClock.Delta;
			stage.Sparks.Advance(delta);
			// 연 입력과 같은 프레임은 제외. 판정은 이번 프레임이 지나기 전의 시각으로
			if (hasInput && inputManager.IsAnyKeyPressedThisFrame && Time.frameCount > startedFrame && gate.Blocks(Time.unscaledTime, Time.frameCount))
				Press();
			if (IsRevealing)
				AdvanceReveal(delta);
			gate.Track(hasInput && inputManager.IsPointerPressed, Time.frameCount);
			if (gate.Blocks(Time.unscaledTime, Time.frameCount) == false && stage.Sparks.IsEmpty)
				ticker.Pause();
		}

		private void Press()
		{
			bool isPointerPressed = InputManager.TryGetExistingInstance(out InputManager inputManager) && inputManager.IsPointerPressed;
			if (gate.Press(Time.unscaledTime, elapsed, isPointerPressed) == false)
				return;
			UiSfx.Play(skin.TierSfx(beats.Best));
			Finish();
		}

		private void AdvanceReveal(float delta)
		{
			if (isPlaced == false)
			{
				if (TryPlace())
					Pose();
				else if (Time.unscaledTime - startedAt > LAYOUT_TIMEOUT_SECONDS)
				{
					Debug.LogError("보상 카드 배치가 잡히지 않아 공개 연출을 건너뜀");
					Finish();
				}
				return;
			}

			elapsed += delta;
			while (nextCue < cues.Count && cues[nextCue].At <= elapsed)
				cues[nextCue++].Run();
			if (elapsed >= beats.End)
				Finish();
			else
				Pose();
		}

		private bool TryPlace()
		{
			foreach (VisualElement slot in slots)
				if (slot.worldBound.width > 0f == false)
					return false;
			centers.Clear();
			offsets.Clear();
			foreach (VisualElement slot in slots)
				centers.Add(stage.WorldToLocal(slot.worldBound.center));
			Vector2 origin = Origin();
			foreach (Vector2 center in centers)
				offsets.Add(origin - center);
			stage.PlaceAt(origin);
			isPlaced = true;
			return true;
		}

		private void Pose()
		{
			stage.Pose(elapsed, beats, timing.Enter, skin.LidOpenAngle);
			float shake = ShakeAt(beats.BurstAt, RewardRevealTiming.ByTier(timing.Shake, beats.Best));
			if (beats.HeldIndex >= 0)
				shake += ShakeAt(beats.RevealAt(beats.HeldIndex), RewardRevealTiming.ByTier(timing.Shake, CardRevealTier.Epic));
			shaken.style.translate = new Translate(Mathf.Sin(elapsed * SHAKE_SPEED) * shake, Mathf.Cos(elapsed * SHAKE_SPEED * 1.2f) * shake);
			for (int i = 0; i < slots.Count; i++)
				PoseCard(i);
		}

		private float ShakeAt(float start, float strength)
		{
			float progress = (elapsed - start) / SHAKE_SECONDS;
			return progress < 0f || progress > 1f ? 0f : strength * (1f - progress) * (1f - progress);
		}

		private void PoseCard(int index)
		{
			VisualElement slot = slots[index];
			float fly = Mathf.Clamp01((elapsed - beats.FlyAt(index)) / timing.Fly);
			float remain = 1f - UIFxTween.OutCubic(fly);
			Vector2 move = offsets[index] * remain;
			move.y -= Mathf.Sin(fly * Mathf.PI) * FLY_ARC;
			float scale = Mathf.LerpUnclamped(FLY_START_SCALE, 1f, UIFxTween.OutBack(fly, FLY_OVERSHOOT));

			if (index == beats.HeldIndex && elapsed >= beats.HeldAt && elapsed < beats.FlipAt(index))
			{
				float held = Mathf.InverseLerp(beats.HeldAt, beats.FlipAt(index), elapsed);
				scale *= 1f + HELD_SWELL * held;
				move.x += Mathf.Sin(elapsed * SHAKE_SPEED) * HELD_TREMBLE * held;
			}

			float sinceReveal = elapsed - beats.RevealAt(index);
			if (sinceReveal >= 0f)
				scale *= 1f + PunchOf(tiers[index]) * (1f - UIFxTween.OutCubic(Mathf.Clamp01(sinceReveal / PUNCH_SECONDS)));

			// 옆으로 접혔다 펴짐. 가장 얇은 순간에 앞면으로 바뀜
			float width = 1f;
			if (backs[index].style.display == DisplayStyle.Flex)
			{
				float flip = Mathf.Clamp01((elapsed - beats.FlipAt(index)) / timing.Flip);
				width = Mathf.Abs(Mathf.Cos(flip * Mathf.PI));
				backs[index].style.visibility = flip < 0.5f ? Visibility.Visible : Visibility.Hidden;
			}

			slot.style.opacity = elapsed >= beats.FlyAt(index) ? 1f : 0f;
			slot.style.translate = new Translate(move.x, move.y);
			slot.style.rotate = UIFxTween.Degrees(Mathf.Clamp(-offsets[index].x, -1f, 1f) * FLY_TILT * remain);
			slot.style.scale = new Scale(new Vector3(scale * width, scale, 1f));
		}

		private static float PunchOf(CardRevealTier tier) => tier switch
		{
			CardRevealTier.Common => PUNCH_COMMON,
			CardRevealTier.Rare => PUNCH_RARE,
			_ => PUNCH_EPIC,
		};

		private void Finish()
		{
			gate.Finish();
			ResetCards();
			stage.Hide();
			ReleaseCamera();
			Finished.Invoke();
		}

		private void ResetCards()
		{
			foreach (VisualElement back in backs)
				back.RemoveFromHierarchy();
			backs.Clear();
			foreach (VisualElement slot in slots)
			{
				slot.style.opacity = StyleKeyword.Null;
				slot.style.translate = StyleKeyword.Null;
				slot.style.rotate = StyleKeyword.Null;
				slot.style.scale = StyleKeyword.Null;
			}
			shaken.style.translate = StyleKeyword.Null;
		}

		private void ReleaseCamera()
		{
			releaseCamera?.Invoke();
			releaseCamera = null;
		}
	}
}
