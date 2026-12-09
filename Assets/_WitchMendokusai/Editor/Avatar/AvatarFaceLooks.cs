using System;
using System.Collections.Generic;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 얼굴 FBX 가 가진 블렌드셰이프 키로 표정표 (표정 -> 키 이름) 를 정함. 구동자의 이름 규칙 (AvatarFaceShapeDriver.DefaultShapeName) 의 키와 그 보정 키 (blink@키) 가
	/// 한 쌍으로 있는 표정만 키를 쓰고, 나머지는 빈 이름 (기본 얼굴). 그래서 표정 수가 다른 캐릭터에도 같은 표가 나옴
	/// </summary>
	public static class AvatarFaceLooks
	{
		/// <summary> 표정마다 쓸 키 이름 (없으면 빈 문자열). 열거형 순서. missing 에는 이름은 있는데 키가 모자라 기본 얼굴이 된 표정 </summary>
		public static List<(AvatarExpression expression, string shapeName)> Resolve(ICollection<string> keyNames, string blinkShapeName, out List<AvatarExpression> missing)
		{
			List<(AvatarExpression expression, string shapeName)> looks = new();
			missing = new List<AvatarExpression>();
			foreach (AvatarExpression expression in (AvatarExpression[])Enum.GetValues(typeof(AvatarExpression)))
			{
				string shapeName = AvatarFaceShapeDriver.DefaultShapeName(expression);
				if (string.IsNullOrEmpty(shapeName) == false && (keyNames.Contains(shapeName) && keyNames.Contains(blinkShapeName + "@" + shapeName)) == false)
				{
					missing.Add(expression);
					shapeName = string.Empty;
				}
				looks.Add((expression, shapeName));
			}
			return looks;
		}

		/// <summary> 메시들이 가진 블렌드셰이프 이름 전부 </summary>
		public static HashSet<string> KeyNames(IEnumerable<Mesh> meshes)
		{
			HashSet<string> names = new();
			foreach (Mesh mesh in meshes)
			{
				for (int index = 0; index < mesh.blendShapeCount; index++)
					names.Add(mesh.GetBlendShapeName(index));
			}
			return names;
		}
	}
}
