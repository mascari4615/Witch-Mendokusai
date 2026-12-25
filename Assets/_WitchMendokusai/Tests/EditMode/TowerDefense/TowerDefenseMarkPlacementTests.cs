using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	/// <summary>가장자리 표식이 HUD 판 위에 얹히지 않는가. 판 자리는 1280x800 의 실제 배치</summary>
	public class TowerDefenseMarkPlacementTests
	{
		private const float GAP = 6f;
		private static readonly Rect Area = Rect.MinMaxRect(24f, 24f, 1256f, 776f);
		private static readonly List<Rect> Blocks = new()
		{
			new Rect(496f, 16f, 288f, 46f), // 자원
			new Rect(1020f, 18f, 236f, 96f), // 진행, 멈춤, 배속
			new Rect(1070f, 484f, 186f, 186f), // 작은 지도
			new Rect(300f, 766f, 680f, 30f), // 키 안내
			new Rect(307f, 660f, 666f, 100f), // 고르기 막대
			new Rect(1035f, 730f, 221f, 30f), // 구석 버튼
		};

		[Test]
		public void FreeMarkStays()
		{
			Rect mark = new(600f, 300f, 26f, 26f);
			Assert.AreEqual(mark, TowerDefenseMarkPlacement.Place(mark, Area, Blocks, GAP));
		}

		[Test]
		public void MarkOutsideTheScreenSticksToTheEdge()
		{
			Rect placed = TowerDefenseMarkPlacement.Place(new Rect(900f, -500f, 26f, 26f), Area, Blocks, GAP);
			Assert.AreEqual(900f, placed.x);
			Assert.AreEqual(Area.yMin, placed.y);
		}

		[Test]
		public void NoMarkLandsOnAPanelFromAnyDirection()
		{
			Vector2[] sizes = { new(26f, 26f), new(130f, 28f) };
			foreach (Vector2 size in sizes)
			{
				for (float x = -100f; x <= 1380f; x += 20f)
				{
					for (float y = -100f; y <= 900f; y += 20f)
					{
						Rect placed = TowerDefenseMarkPlacement.Place(new Rect(new Vector2(x, y), size), Area, Blocks, GAP);
						Assert.IsTrue(TowerDefenseMarkPlacement.IsFree(placed, Blocks), $"({x}, {y}) 표식이 판 위에 남음: {placed}");
						Assert.IsTrue(placed.xMin >= Area.xMin && placed.xMax <= Area.xMax && placed.yMin >= Area.yMin && placed.yMax <= Area.yMax, $"화면 밖: {placed}");
					}
				}
			}
		}
	}
}
