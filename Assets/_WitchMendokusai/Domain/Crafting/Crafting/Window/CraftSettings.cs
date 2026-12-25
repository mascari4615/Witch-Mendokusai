using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai
{
	/// <summary>제작 시설마다의 이름, 메뉴 그림, 다루는 레시피 종류</summary>
	[CreateAssetMenu(fileName = nameof(CraftSettings), menuName = "WM/UI/CraftSettings")]
	public class CraftSettings : ScriptableObject
	{
		[Serializable]
		public class Work
		{
			[field: SerializeField] public RecipeType RecipeType { get; private set; }
			[field: SerializeField, Tooltip("분류 단추와 실행 버튼의 글")] public string Name { get; private set; }
			[field: SerializeField] public Texture2D Icon { get; private set; }
		}

		[Serializable]
		public class Station
		{
			[field: SerializeField] public NPCPanelType Panel { get; private set; }
			[field: SerializeField] public string Name { get; private set; }
			[field: SerializeField] public Sprite Icon { get; private set; }
			[field: SerializeField] public List<Work> Works { get; private set; } = new();
			[field: SerializeField, Tooltip("처음 열 때 고른 분류 (Works 순번)")] public int DefaultWork { get; private set; }
		}

		[field: SerializeField] public List<Station> Stations { get; private set; } = new();
		[field: SerializeField, Tooltip("성공, 실패 글이 보이고 다음 제작을 막는 시간")] public int ResultMilliseconds { get; private set; } = 1000;
	}
}
