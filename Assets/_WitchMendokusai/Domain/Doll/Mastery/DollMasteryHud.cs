using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 숙련 막대 HUD. 체력 묶음 (PlayerVitalsHud) 의 맨 아래 줄이라 체력 막대와 폭이 같음. 숙련 있는 인물 판에만 붙음
	// 첫 막대는 왼쪽 끝에서, 둘째 막대는 오른쪽 끝에서 가운데로 참. 글자 없음 (찬 순간은 머리 위 글자, DollMasteryRun.Pickup)
	// 여기는 무슨 일이 언제 일어나는지만 정함. 칸과 아이콘의 움직임은 DollMasteryHudSide, 나는 조각과 파편은 DollMasteryHudFx, 수치는 DollMasteryHudMotion
	// 판이 멈춰도 (카드 고르기, 찬 순간의 정지) 끝까지 움직이게 실제 시간을 씀
	public class DollMasteryHud : VisualElement
	{
		public const string USS_ROOT = "wm-mastery";
		public const string USS_HIDDEN = USS_ROOT + "--hidden";
		public const string USS_SIDE = USS_ROOT + "__side";
		public const string USS_SIDE_MIRRORED = USS_SIDE + "--mirrored";
		public const string USS_SIDE_READY = USS_SIDE + "--ready";
		public const string USS_SIDE_DIM = USS_SIDE + "--dim";
		public const string USS_SHADE = USS_ROOT + "__shade";
		public const string USS_GLOW = USS_ROOT + "__glow";
		public const string USS_ICON = USS_ROOT + "__icon";
		public const string USS_ICON_SHADE = USS_ROOT + "__icon-shade";
		public const string USS_CELL = USS_ROOT + "__cell";
		public const string USS_CELL_FILLED = USS_CELL + "--filled";
		public const string USS_CELL_NEXT = USS_CELL + "--next";
		public const string USS_FILL = USS_ROOT + "__fill";
		public const string USS_FLASH = USS_ROOT + "__flash";

		// 처음부터 차 있던 칸은 움직임이 끝난 옛일로
		private const float LONG_AGO = 100f;
		private const long FRAME_MILLISECONDS = 16;

		private readonly List<DollMasteryHudSide> sides = new();
		// 고리와 빛은 칸 뒤, 조각과 파편은 칸 앞
		private readonly DollMasteryHudFx backFx = new();
		private readonly DollMasteryHudFx frontFx = new();
		private DollMasteryData shownData;
		private DollMasteryHudMotion motion;
		private int shownVersion = -1;
		private int shownConfirmed = DollMastery.NO_TRACK;

		public DollMasteryHud()
		{
			name = "DollMasteryHud";
			pickingMode = PickingMode.Ignore;
			AddToClassList(USS_ROOT);
			schedule.Execute(() => Advance(Time.unscaledTime)).Every(FRAME_MILLISECONDS);
		}

		public void SetVisible(bool isVisible) => EnableInClassList(USS_HIDDEN, isVisible == false);

		// 판 상태 버전이 바뀔 때만. pickupOrigin 은 조각이 날아 나올 자리 (패널 좌표), now 는 실제 시간
		public void Refresh(DollMasteryData data, DollMastery mastery, int version, Vector2 pickupOrigin, float now)
		{
			if (version == shownVersion && data == shownData)
				return;
			bool isNewData = data != shownData;
			shownVersion = version;
			EnsureLayout(data, mastery);
			for (int track = 0; track < sides.Count; track++)
			{
				// 다른 쪽을 고르면 찬 표시가 꺼짐
				bool isOtherConfirmed = mastery.ConfirmedTrack != DollMastery.NO_TRACK && mastery.ConfirmedTrack != track;
				UpdateCells(sides[track], mastery.Progress(track), mastery.IsReady(track) && isOtherConfirmed == false, pickupOrigin, isNewData, now);
			}
			if (mastery.ConfirmedTrack != shownConfirmed)
				UpdateConfirmed(mastery.ConfirmedTrack, isNewData, now);
			Advance(now);
		}

		public void ResetShown()
		{
			shownVersion = -1;
			shownData = null;
			ClearParts();
		}

		private void ClearParts()
		{
			shownConfirmed = DollMastery.NO_TRACK;
			Clear();
			sides.Clear();
			backFx.ClearEffects();
			frontFx.ClearEffects();
		}

		public void Advance(float now)
		{
			foreach (DollMasteryHudSide side in sides)
				side.Apply(now);
			backFx.Advance(now);
			frontFx.Advance(now);
		}

		private void UpdateCells(DollMasteryHudSide side, int progress, bool isReady, Vector2 pickupOrigin, bool isInstant, float now)
		{
			int flights = 0;
			float lastHit = now - LONG_AGO;
			for (int i = 0; i < side.CellCount; i++)
			{
				if (i >= progress)
				{
					side.ClearCell(i);
					continue;
				}
				if (side.IsCellFilled(i))
					continue;
				if (isInstant)
				{
					side.FillCell(i, lastHit);
					continue;
				}
				float start = now + motion.FlightGapSeconds * flights;
				lastHit = start + motion.FlightSeconds;
				flights++;
				side.FillCell(i, lastHit);
				AddPickupFx(side, i, pickupOrigin, start, lastHit);
			}
			if (isReady == false)
				side.ClearReady();
			else if (side.IsReady == false)
			{
				float readyTime = flights > 0 || isInstant ? lastHit : now;
				side.SetReady(readyTime);
				if (isInstant == false)
					AddReadyFx(side, readyTime + motion.GatherSeconds);
			}
		}

		private void UpdateConfirmed(int confirmedTrack, bool isInstant, float now)
		{
			shownConfirmed = confirmedTrack;
			for (int track = 0; track < sides.Count; track++)
				sides[track].Root.EnableInClassList(USS_SIDE_DIM, confirmedTrack != DollMastery.NO_TRACK && track != confirmedTrack);
			if (confirmedTrack == DollMastery.NO_TRACK || isInstant)
				return;
			DollMasteryHudSide winner = sides[confirmedTrack];
			Vector2 target = LocalBounds(winner.Icon.worldBound).center;
			float winTime = now;
			for (int track = 0; track < sides.Count; track++)
			{
				if (track == confirmedTrack)
					continue;
				// 안쪽 칸부터 힘이 떠남
				int order = 0;
				for (int i = sides[track].CellCount - 1; i >= 0; i--)
				{
					if (sides[track].IsCellFilled(i) == false)
						continue;
					float start = now + motion.DrainGapSeconds * order;
					Rect cell = LocalBounds(sides[track].CellBounds(i));
					// 패널은 아래가 +y. 살짝 위로 휘어 체력 줄 아래로 지나감
					Vector2 control = Vector2.Lerp(cell.center, target, 0.4f) - new Vector2(0f, cell.height * 0.9f);
					frontFx.AddShard(start, motion.DrainSeconds, cell.center, control, target, motion.ShardSize, sides[track].Color, winner.Color);
					winTime = Mathf.Max(winTime, start + motion.DrainSeconds);
					order++;
				}
			}
			winner.Win(winTime);
			AddIconRing(winner, winTime);
		}

		private void AddPickupFx(DollMasteryHudSide side, int index, Vector2 pickupOrigin, float start, float hitTime)
		{
			Rect cell = LocalBounds(side.CellBounds(index));
			Vector2 from = frontFx.WorldToLocal(pickupOrigin);
			Vector2 to = cell.center;
			// 바깥쪽으로 돌아 위에서 꽂힘
			float outward = Mathf.Sign(LocalBounds(side.Icon.worldBound).center.x - to.x);
			Vector2 control = new(Mathf.Lerp(from.x, to.x, 0.55f) + outward * 67f, Mathf.Lerp(from.y, to.y, 0.23f));
			frontFx.AddShard(start, motion.FlightSeconds, from, control, to, motion.ShardSize, side.Color, side.Color);
			frontFx.AddSparks(hitTime, 0.4f, to, motion.HitSparks, motion.HitSparkDistance, side.Color, side.HotColor, index + 1);
			backFx.AddGlow(hitTime, 0.4f, to, cell.height * 2.6f, side.Color);
		}

		private void AddReadyFx(DollMasteryHudSide side, float time)
		{
			Rect whole = LocalBounds(side.Root.worldBound);
			backFx.AddBeam(time, 0.7f, whole.center, whole.width * 1.6f, 7f, side.HotColor);
			for (int i = 0; i < side.CellCount; i++)
			{
				Rect cell = LocalBounds(side.CellBounds(i));
				float cellTime = time + motion.BurstCellGapSeconds * (side.CellCount - 1 - i);
				backFx.AddColumn(cellTime, 0.45f, cell, cell.height * 1.5f, side.HotColor);
				frontFx.AddSparks(cellTime, 0.7f, cell.center, motion.BurstSparks, motion.BurstSparkDistance, side.Color, side.HotColor, 100 + i);
			}
			AddIconRing(side, time);
		}

		private void AddIconRing(DollMasteryHudSide side, float time)
		{
			Rect icon = LocalBounds(side.Icon.worldBound);
			backFx.AddRing(time, 0.5f, icon.center, icon.width * 0.5f, motion.RingRadius, side.Color);
			backFx.AddGlow(time, 0.6f, icon.center, icon.width * 2.4f, side.Color);
			frontFx.AddSparks(time, 0.8f, icon.center, motion.BurstSparks * 2, motion.BurstSparkDistance, side.Color, side.HotColor, 200);
		}

		private Rect LocalBounds(Rect worldBounds) => frontFx.WorldToLocal(worldBounds);

		private void EnsureLayout(DollMasteryData data, DollMastery mastery)
		{
			if (data == shownData)
				return;
			ClearParts();
			shownData = data;
			motion = data.HudMotion;
			Add(backFx);
			for (int track = 0; track < data.Tracks.Count; track++)
			{
				DollMasteryHudSide side = new(data.Tracks[track], mastery.Threshold(track), isMirrored: track > 0, motion);
				sides.Add(side);
				Add(side.Root);
			}
			Add(frontFx);
		}
	}
}
