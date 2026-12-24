using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	public sealed class RoomIconIndex
	{
		public int Cell { get; set; }
		public int Columns { get; set; }
		public int Rows { get; set; }
		public List<string> Names { get; set; } = new();
	}

	/// <summary>한 장에 모인 작은 그림. 이름으로 한 칸을 꺼냄</summary>
	public sealed class RoomIcons : IDisposable
	{
		private readonly Texture2D sheet;
		private readonly RoomIconIndex index;
		private readonly Dictionary<string, Sprite> sprites = new();

		public RoomIcons(Texture2D sheet, TextAsset indexAsset)
		{
			this.sheet = sheet;
			index = RoomGameJson.Read<RoomIconIndex>(indexAsset.text);
		}

		public Sprite Get(string name)
		{
			if (sprites.TryGetValue(name, out Sprite sprite))
				return sprite;
			int order = index.Names.IndexOf(name);
			if (order < 0)
				throw new KeyNotFoundException($"방 놀이 그림에 없는 이름, {name}");
			int column = order % index.Columns;
			int row = order / index.Columns;
			Rect area = new(column * index.Cell, sheet.height - ((row + 1) * index.Cell), index.Cell, index.Cell);
			sprite = Sprite.Create(sheet, area, new Vector2(0.5f, 0.5f), index.Cell, 0, SpriteMeshType.FullRect);
			sprite.name = name;
			sprite.hideFlags = HideFlags.DontSave;
			sprites.Add(name, sprite);
			return sprite;
		}

		public void Dispose()
		{
			foreach (Sprite sprite in sprites.Values)
				UnityEngine.Object.Destroy(sprite);
			sprites.Clear();
		}
	}
}
