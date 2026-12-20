using System.Collections.Generic;

namespace WitchMendokusai
{
	public enum AugmentDefenseCourtyardShape
	{
		Box = 0,
		/// <summary>좌우로 긴 맞배지붕. 자리의 높이는 처마</summary>
		Gable = 1,
	}

	public enum AugmentDefenseTone
	{
		Ivory = 0,
		Cap = 1,
		Stone = 2,
		Moss = 3,
		Roof = 4,
		RoofLight = 5,
		Recess = 6,
		Brass = 7,
	}

	/// <summary>안뜰을 이루는 덩어리 하나. AugmentDefenseCourtyard.json 의 한 줄</summary>
	public sealed class AugmentDefenseCourtyardBlock
	{
		public AugmentDefenseCourtyardShape Shape { get; set; }
		public AugmentDefenseTone Tone { get; set; }
		public List<float> Center { get; set; } = new();
		public List<float> Size { get; set; } = new();
		public bool Outline { get; set; }
	}
}
