using UnityEngine;

namespace WitchMendokusai.Idle
{
	/// <summary>런타임 머티리얼과 작은 메시만. 적 도형은 <see cref="Geometry"/> 소관</summary>
	internal static class BattleVisualFactory
	{
		/// <summary>런타임 조각 치우기. 에디트 모드 미리보기는 즉시 파괴만 됨</summary>
		public static void Kill(GameObject piece)
		{
			if (Application.isPlaying)
			{
				Object.Destroy(piece);
			}
			else
			{
				Object.DestroyImmediate(piece);
			}
		}

		public static Material Paint(GameObject piece, Color color)
		{
			Material made = MakeMaterial(color);
			piece.GetComponent<MeshRenderer>().sharedMaterial = made;
			return made;
		}

		/// <summary>발광하는 머티리얼. 보스만 쓴다 (visual.md 6)</summary>
		public static Material MakeGlowing(Color color, float strength)
		{
			Material made = MakeMaterial(color);
			made.EnableKeyword("_EMISSION");
			made.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;

			if (made.HasProperty("_EmissionColor"))
			{
				made.SetColor("_EmissionColor", color * strength);
			}

			return made;
		}

		public static Material MakeMaterial(Color color)
		{
			Shader shader = Shader.Find("Universal Render Pipeline/Lit");
			if (shader == null)
			{
				shader = Shader.Find("Standard");
			}

			Material made = new Material(shader);
			made.hideFlags = HideFlags.DontSave;
			made.color = color;
			if (made.HasProperty("_BaseColor"))
			{
				made.SetColor("_BaseColor", color);
			}

			return made;
		}

		public static void DestroyMaterial(ref Material material)
		{
			if (material != null)
			{
				if (Application.isPlaying)
					Object.Destroy(material);
				else
					Object.DestroyImmediate(material);
				material = null;
			}
		}

		/// <summary>충격 알갱이 하나. 작은 정팔면체</summary>
		public static Mesh BuildImpactMesh()
		{
			return Geometry.Build(Geometry.Shape.Octahedron, 0.5f);
		}
	}
}
