using UnityEngine;
using UnityEngine.UIElements;

namespace WitchMendokusai
{
	/// <summary>방 놀이들의 겉모습. 규칙 수치와 글은 여기 없고 각 놀이의 Content 글 파일에</summary>
	[CreateAssetMenu(menuName = "WM/RoomGames/Settings")]
	public sealed class RoomGameSettings : ScriptableObject
	{
		[field: Header("Data")]
		[field: SerializeField] public TextAsset RentDayContent { get; private set; }
		[field: SerializeField] public TextAsset NoWorkContent { get; private set; }

		[field: Header("Art")]
		[field: SerializeField] public TextAsset Models { get; private set; }
		[field: SerializeField] public Texture2D IconSheet { get; private set; }
		[field: SerializeField] public TextAsset IconIndex { get; private set; }
		[field: SerializeField, Tooltip("모형의 불투명한 면")] public Material Solid { get; private set; }
		[field: SerializeField, Tooltip("모형의 비치는 면")] public Material Glass { get; private set; }
		[field: SerializeField, Tooltip("질감 없는 불투명한 조각")] public Material Plain { get; private set; }
		[field: SerializeField, Tooltip("바닥 표시와 빛줄기. 질감 없이 비침")] public Material Overlay { get; private set; }
		[field: SerializeField, Tooltip("가려도 보이는 막대")] public Material Bar { get; private set; }

		[field: Header("Style")]
		[field: SerializeField] public StyleSheet CommonStyle { get; private set; }
		[field: SerializeField] public StyleSheet RentDayStyle { get; private set; }
		[field: SerializeField] public StyleSheet NoWorkStyle { get; private set; }

		[field: Header("Rent Day")]
		[field: SerializeField] public RentDayLook RentDayLook { get; private set; } = new();

		[field: Header("Camera")]
		[field: SerializeField, Tooltip("내려다보는 각도")] public float Pitch { get; private set; } = 28.57f;
		[field: SerializeField, Tooltip("바탕이 무대 뒤로 떨어진 거리 (m)")] public float BackdropDistance { get; private set; } = 60f;
		[field: SerializeField] public RoomFraming RentDayFraming { get; private set; } = new();
		[field: SerializeField] public RoomFraming NoWorkFraming { get; private set; } = new();
	}
}
