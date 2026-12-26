using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WitchMendokusai.EditorTools
{
	/// <summary>
	/// 새 3D 얼굴 (벡터 얼굴 부품 + 구운 눈물) 을 붙일 캐릭터 한 명의 자리. 파일 이름은 규칙이라 폴더와 이름 (Id) 만 받음
	/// - 리그 프리팹 &lt;Folder&gt;&lt;Name&gt;ChibiRig.prefab, 얼굴 &lt;Folder&gt;Face/&lt;Name&gt;Face.fbx, 눈물 &lt;Folder&gt;Tear/&lt;id&gt;_tear.json 와 &lt;Name&gt;TearPatch.fbx
	/// - 파일은 memo 쪽 내보내기 (facearch head_face_export.py, tear_unity_bake.py) 가 이 이름으로 냄. 없으면 설치는 아무것도 안 만들고 이유를 대며 멈춤
	/// </summary>
	public sealed class AvatarFaceCharacter
	{
		private const string RIG_PREFAB_SUFFIX = "ChibiRig.prefab";

		/// <summary> 소문자 이름 (ring). 파일 이름의 앞 (Ring) 은 첫 글자만 대문자 </summary>
		public string Id { get; }
		/// <summary> 리그가 있는 폴더. 슬래시로 끝남 </summary>
		public string Folder { get; }
		/// <summary> 몸 피부 메시를 가리키는 GameObject 이름. 머리뼈에 걸린 렌더러가 여럿인 리그 (알리사: 귀, 머리카락, 안경이 다 머리뼈) 에서 얼굴이 놓일 몸을 고름. 렌더러가 하나뿐이면 null </summary>
		public string BodyMeshName { get; }

		public AvatarFaceCharacter(string id, string folder, string bodyMeshName = null)
		{
			Id = id;
			Folder = folder;
			BodyMeshName = bodyMeshName;
		}

		public string RigPrefabPath => Folder + char.ToUpper(Id[0]) + Id.Substring(1) + RIG_PREFAB_SUFFIX;
		public string FaceFbxPath => AvatarShapeFaceSetup.ModelPath(Folder, Id);
		public string TearJsonPath => AvatarTearSetup.JsonPath(Folder, Id);
		public string TearPatchPath => AvatarTearSetup.PatchPath(Folder, Id);

		/// <summary> 설치가 멈춰야 하는 이유. 비어 있으면 설치할 수 있음. 눈물은 없어도 됨 (얼굴만 붙음) </summary>
		public List<string> Blockers()
		{
			List<string> reasons = new();
			if (File.Exists(FaceFbxPath) == false)
				reasons.Add("얼굴 부품 FBX 가 없음: " + FaceFbxPath + " (memo 쪽 head_face_export.py 가 내보냄)");
			if (File.Exists(RigPrefabPath) == false)
			{
				reasons.Add("리그 프리팹이 없음: " + RigPrefabPath);
				return reasons;
			}
			GameObject rig = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
			if (rig == null)
			{
				reasons.Add("리그 프리팹을 못 읽음 (임포트 전이거나 깨짐): " + RigPrefabPath);
				return reasons;
			}
			// 옛 얼굴 구동자가 남은 리그에 얹으면 얼굴이 둘이 됨. 구운 얼굴 (AvatarFaceStatic) 만 새 구동자로 갈아 끼움
			if (rig.GetComponent<AvatarFaceVectorDriver>() != null || rig.GetComponent<AvatarFacePartDriver>() != null || rig.GetComponent<AvatarFaceDriver>() != null)
				reasons.Add("리그 프리팹에 옛 얼굴 구동자 (AvatarFaceVectorDriver, AvatarFacePartDriver, AvatarFaceDriver) 가 있음. 새 몸 FBX (머리만 바꾼 것) 로 리그를 먼저 다시 만들어야 함: " + RigPrefabPath);
			return reasons;
		}
	}

	/// <summary> 새 얼굴을 쓰는, 또는 쓸 캐릭터 표. 새 캐릭터는 한 줄 + AvatarShapeFaceSetup 의 메뉴 한 줄 </summary>
	public static class AvatarFaceCharacters
	{
		private const string ROOT = "Assets/_WitchMendokusai/Domain/Doll/_Common/Avatars3D/";
		private const string IMPL = "Assets/_WitchMendokusai/Domain/Doll/Impl/";

		public static readonly AvatarFaceCharacter Ring = new("ring", ROOT + "Ring/");
		public static readonly AvatarFaceCharacter RingTall = new("ringtall", ROOT + "RingTall/");
		public static readonly AvatarFaceCharacter Yon = new("yon", ROOT + "Yon/");
		public static readonly AvatarFaceCharacter Alisa = new("alisa", ROOT + "Alisa/", "Fitted head on common mannequin Render");
		public static readonly AvatarFaceCharacter Timeto = new("timeto", ROOT + "Timeto/");
		public static readonly AvatarFaceCharacter Rabbit = new("rabbit", ROOT + "Rabbit/");
		public static readonly AvatarFaceCharacter Island = new("island", ROOT + "Island/");
		public static readonly AvatarFaceCharacter Fourth = new("fourth", ROOT + "Fourth/");
		public static readonly AvatarFaceCharacter Jeogori = new("jeogori", ROOT + "Jeogori/");

		public static readonly IReadOnlyList<AvatarFaceCharacter> All = new[] { Ring, RingTall, Yon, Alisa, Timeto, Rabbit, Island, Fourth, Jeogori };

		/// <summary> 이 리그 프리팹 경로의 캐릭터가 정한 몸 메시 이름. 표에 없거나 정하지 않았으면 null </summary>
		public static string BodyMeshNameForPrefab(string prefabPath) => All.FirstOrDefault(character => character.RigPrefabPath == prefabPath)?.BodyMeshName;
	}
}
