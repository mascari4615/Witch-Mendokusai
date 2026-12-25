using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	// 숙련 막대 하나 (칸 묶음과 아이콘). 칸이 찬 시각, 다 찬 시각, 확정 시각만 기억하고 모습은 매번 그 시각에서 계산
	public sealed class DollMasteryHudSide
	{
		// 이보다 오래된 일은 움직임이 끝난 것으로 봄
		private const float SETTLED_SECONDS = 5f;
		private const float NEVER = float.PositiveInfinity;
		private const float HOT_WHITE = 0.78f;
		private const float NEIGHBOR_DELAY = 0.028f;
		private const float GATHERED_HEIGHT = 0.45f;
		private const float FIRST_GLINT_SECONDS = 0.8f;
		private const float GLINT_SPEED = 14.5f;
		private const float READY_ICON_SCALE = 1.35f;
		private const float ICON_SHADE_SCALE = 1.12f;

		public readonly VisualElement Root = MakePart(DollMasteryHud.USS_SIDE);
		public readonly VisualElement Icon = MakePart(DollMasteryHud.USS_ICON);
		public readonly Color Color;
		public readonly Color HotColor;

		private readonly VisualElement glow = MakePart(DollMasteryHud.USS_GLOW);
		private readonly VisualElement iconShade = MakePart(DollMasteryHud.USS_ICON_SHADE);
		private readonly List<VisualElement> cells = new();
		private readonly List<VisualElement> fills = new();
		private readonly List<VisualElement> flashes = new();
		private readonly float[] fillTimes;
		private readonly DollMasteryHudMotion motion;
		private float readyTime = NEVER;
		private float winTime = NEVER;

		public DollMasteryHudSide(DollMasteryTrackData track, int threshold, bool isMirrored, DollMasteryHudMotion motion)
		{
			this.motion = motion;
			Color = track.HudColor;
			HotColor = Color.Lerp(track.HudColor, Color.white, HOT_WHITE);
			fillTimes = new float[threshold];
			Root.EnableInClassList(DollMasteryHud.USS_SIDE_MIRRORED, isMirrored);
			// 막대 색과 그림은 자료, 나머지는 USS
			glow.style.backgroundColor = Color;
			Icon.style.backgroundImage = new StyleBackground(track.Icon);
			Icon.style.unityBackgroundImageTintColor = Color;
			iconShade.style.backgroundImage = new StyleBackground(track.Icon);
			Root.Add(MakePart(DollMasteryHud.USS_SHADE));
			Root.Add(glow);
			Root.Add(iconShade);
			Root.Add(Icon);
			for (int i = 0; i < threshold; i++)
			{
				fillTimes[i] = NEVER;
				VisualElement cell = MakePart(DollMasteryHud.USS_CELL);
				VisualElement fill = MakePart(DollMasteryHud.USS_FILL);
				VisualElement flash = MakePart(DollMasteryHud.USS_FLASH);
				fill.style.backgroundColor = Color;
				flash.style.backgroundColor = HotColor;
				cell.Add(fill);
				cell.Add(flash);
				cells.Add(cell);
				fills.Add(fill);
				flashes.Add(flash);
				Root.Add(cell);
			}
		}

		public int CellCount => cells.Count;
		public bool IsReady => float.IsPositiveInfinity(readyTime) == false;

		public Rect CellBounds(int index) => cells[index].worldBound;

		public bool IsCellFilled(int index) => float.IsPositiveInfinity(fillTimes[index]) == false;

		public void FillCell(int index, float time) => fillTimes[index] = time;

		public void ClearCell(int index) => fillTimes[index] = NEVER;

		public void SetReady(float time) => readyTime = time;

		public void ClearReady()
		{
			readyTime = NEVER;
			winTime = NEVER;
		}

		public void Win(float time) => winTime = time;

		public void Apply(float now)
		{
			int filled = 0;
			while (filled < fillTimes.Length && now >= fillTimes[filled])
				filled++;
			float readyAge = now - readyTime;
			float burstAge = readyAge - motion.GatherSeconds;
			float winAge = now - winTime;
			bool isReady = readyAge >= 0f;
			float gather = isReady && burstAge < 0f ? readyAge / motion.GatherSeconds : 0f;

			for (int i = 0; i < cells.Count; i++)
			{
				bool isFilled = i < filled;
				cells[i].EnableInClassList(DollMasteryHud.USS_CELL_FILLED, isFilled);
				bool isLastEmpty = i == cells.Count - 1 && filled == i && i > 0;
				cells[i].EnableInClassList(DollMasteryHud.USS_CELL_NEXT, isLastEmpty);
				if (isLastEmpty)
					SetBorderColor(cells[i], Color * new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Sin((now - fillTimes[i - 1]) * 7f)));
				if (isFilled == false)
				{
					flashes[i].style.opacity = 0f;
					continue;
				}
				(float height, float heat) = CellLook(i, filled, now);
				if (gather > 0f)
				{
					height = Mathf.Lerp(height, GATHERED_HEIGHT, gather);
					heat = Mathf.Lerp(heat, 1f, gather);
				}
				else if (isReady)
				{
					float cellAge = burstAge - motion.BurstCellGapSeconds * (cells.Count - 1 - i);
					height = cellAge >= 0f ? 1f + Spring(cellAge, motion.BurstStretch, 15f, 7f) : GATHERED_HEIGHT;
					heat = Mathf.Max(cellAge >= 0f ? Decay(cellAge, 3.2f) : 1f, Glint(i, readyAge));
				}
				height += Spring(winAge, motion.WinStretch, 15f, 8f);
				heat = Mathf.Max(heat, Decay(winAge, 4f));
				Vector3 scale = new(1f, Mathf.Max(0.3f, height), 1f);
				fills[i].style.scale = new Scale(scale);
				flashes[i].style.scale = new Scale(scale);
				flashes[i].style.opacity = heat;
			}

			Root.EnableInClassList(DollMasteryHud.USS_SIDE_READY, isReady);
			glow.style.opacity = isReady ? Mathf.Clamp01(motion.ReadyGlow + 0.5f * Decay(burstAge, 4f) + 0.4f * Decay(winAge, 4f)) : 0f;
			ApplyIcon(filled, now, readyAge, burstAge, winAge);
		}

		// 자기가 꽂힌 순간과, 뒤 칸이 꽂힐 때의 출렁임
		private (float Height, float Heat) CellLook(int index, int filled, float now)
		{
			float age = now - fillTimes[index];
			float height = 1f + Spring(age, motion.HitStretch, 17f, 9f);
			float heat = Decay(age, 7f);
			for (int i = index + 1; i < filled; i++)
			{
				float waveAge = now - fillTimes[i] - NEIGHBOR_DELAY * (i - index);
				float strength = Mathf.Exp(-(i - index) * 0.35f);
				height += Spring(waveAge, motion.NeighborStretch * strength, 17f, 10f);
				heat = Mathf.Max(heat, 0.45f * strength * Decay(waveAge, 9f));
			}
			return (height, heat);
		}

		// 찬 뒤 안쪽으로 한 번씩 훑는 반짝임
		private float Glint(int index, float readyAge)
		{
			if (readyAge < FIRST_GLINT_SECONDS)
				return 0f;
			float position = Mathf.Repeat(readyAge - FIRST_GLINT_SECONDS, motion.GlintGapSeconds) * GLINT_SPEED - 1f;
			return 0.85f * Mathf.Exp(-(position - index) * (position - index) * 0.9f);
		}

		private void ApplyIcon(int filled, float now, float readyAge, float burstAge, float winAge)
		{
			float scale = 1f;
			float degrees = 0f;
			if (filled > 0)
			{
				float hitAge = now - fillTimes[filled - 1];
				scale += Spring(hitAge, 0.22f, 16f, 8f);
				degrees = 20f * Decay(hitAge, 5f) * Mathf.Sin(Mathf.Min(hitAge, SETTLED_SECONDS) * 16f);
			}
			if (readyAge >= 0f)
			{
				float burst = Mathf.Clamp01(burstAge / 0.7f);
				scale = Mathf.Lerp(1f, READY_ICON_SCALE, Mathf.Clamp01(readyAge / 0.2f)) + Spring(burstAge, 0.65f, 12f, 6f);
				degrees = 45f * (1f - Mathf.Pow(1f - burst, 3f)) + readyAge * motion.ReadyIconSpin;
			}
			scale += Spring(winAge, 0.45f, 13f, 7f);
			Icon.style.scale = new Scale(new Vector3(scale, scale, 1f));
			iconShade.style.scale = new Scale(new Vector3(scale * ICON_SHADE_SCALE, scale * ICON_SHADE_SCALE, 1f));
			Icon.style.rotate = UIFxTween.Degrees(degrees);
			iconShade.style.rotate = UIFxTween.Degrees(degrees);
		}

		// 0 이전과 다 끝난 뒤는 0
		private static float Spring(float age, float amplitude, float frequency, float damping)
			=> age < 0f || age > SETTLED_SECONDS ? 0f : amplitude * Mathf.Exp(-age * damping) * Mathf.Cos(age * frequency);

		private static float Decay(float age, float speed) => age < 0f || age > SETTLED_SECONDS ? 0f : Mathf.Exp(-age * speed);

		private static void SetBorderColor(VisualElement element, Color color)
		{
			element.style.borderLeftColor = color;
			element.style.borderRightColor = color;
			element.style.borderTopColor = color;
			element.style.borderBottomColor = color;
		}

		private static VisualElement MakePart(string className)
		{
			VisualElement part = new() { pickingMode = PickingMode.Ignore };
			part.AddToClassList(className);
			return part;
		}
	}
}
