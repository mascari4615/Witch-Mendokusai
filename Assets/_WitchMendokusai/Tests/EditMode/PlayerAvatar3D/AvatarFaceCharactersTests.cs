using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WitchMendokusai.EditorTools;

namespace WitchMendokusai.Tests
{
	// 캐릭터별 얼굴 설치의 자리 표: 링은 하드코딩 때와 같은 경로, 규칙 이름, 파일이 모자라면 아무것도 만들지 않고 멈춤
	public class AvatarFaceCharactersTests
	{
		private const string RING_FOLDER = "Assets/_WitchMendokusai/Domain/Doll/_Common/Avatars3D/Ring/";
		private const string TEMP_FOLDER = "Assets/_WitchMendokusai/Tests/EditMode/PlayerAvatar3D/TempFaceCharacter/";

		[TearDown]
		public void TearDown() => AssetDatabase.DeleteAsset(TEMP_FOLDER.TrimEnd('/'));

		[Test]
		public void Ring_has_the_same_paths_the_setup_used_when_it_was_hard_coded()
		{
			AvatarFaceCharacter ring = AvatarFaceCharacters.Ring;
			Assert.That(ring.Id, Is.EqualTo("ring"));
			Assert.That(ring.RigPrefabPath, Is.EqualTo(RING_FOLDER + "RingChibiRig.prefab"));
			Assert.That(ring.FaceFbxPath, Is.EqualTo(RING_FOLDER + "Face/RingFace.fbx"));
			Assert.That(ring.TearJsonPath, Is.EqualTo(RING_FOLDER + "Tear/ring_tear.json"));
			Assert.That(ring.TearPatchPath, Is.EqualTo(RING_FOLDER + "Tear/RingTearPatch.fbx"));
			Assert.That(ring.Blockers(), Is.Empty, "링은 설치할 수 있음");
			Assert.That(File.Exists(ring.TearJsonPath) && File.Exists(ring.TearPatchPath), Is.True);
		}

		[Test]
		public void Every_character_follows_the_naming_rule_and_has_its_rig_prefab()
		{
			Assert.That(AvatarFaceCharacters.All.Select(character => character.Id), Is.Unique);
			Assert.That(AvatarFaceCharacters.All.Select(character => character.Id), Is.EquivalentTo(new[] { "ring", "ringtall", "yon", "alisa", "timeto", "rabbit", "island", "fourth", "jeogori" }));
			foreach (AvatarFaceCharacter character in AvatarFaceCharacters.All)
			{
				string pascal = char.ToUpper(character.Id[0]) + character.Id.Substring(1);
				Assert.That(character.Id, Is.EqualTo(character.Id.ToLowerInvariant()));
				Assert.That(character.Folder, Does.EndWith("/"));
				Assert.That(character.RigPrefabPath, Is.EqualTo(character.Folder + pascal + "ChibiRig.prefab"));
				Assert.That(character.FaceFbxPath, Is.EqualTo(character.Folder + "Face/" + pascal + "Face.fbx"));
				Assert.That(character.TearJsonPath, Is.EqualTo(character.Folder + "Tear/" + character.Id + "_tear.json"));
				Assert.That(File.Exists(character.RigPrefabPath), Is.True, "표의 리그 프리팹 경로 오타: " + character.RigPrefabPath);
			}
		}

		[Test]
		public void A_character_without_its_files_stops_with_the_reason_and_creates_nothing()
		{
			AvatarFaceCharacter ghost = new("ghost", TEMP_FOLDER);
			Assert.That(AssetDatabase.IsValidFolder(TEMP_FOLDER.TrimEnd('/')), Is.False);
			bool ran = AvatarShapeFaceSetup.TryRun(ghost, out string message);
			Assert.That(ran, Is.False);
			Assert.That(message, Does.Contain("중단").And.Contain(ghost.FaceFbxPath).And.Contain(ghost.RigPrefabPath));
			Assert.That(AssetDatabase.IsValidFolder(TEMP_FOLDER.TrimEnd('/')), Is.False, "폴더도 만들지 않음");
			Assert.That(Directory.Exists(TEMP_FOLDER), Is.False);
		}

		[Test]
		public void A_rig_that_still_has_an_old_face_driver_is_refused()
		{
			Directory.CreateDirectory(TEMP_FOLDER);
			AssetDatabase.Refresh();
			AvatarFaceCharacter old = new("oldface", TEMP_FOLDER);
			GameObject rig = new("OldfaceChibiRig");
			rig.AddComponent<AvatarFaceVectorDriver>();
			PrefabUtility.SaveAsPrefabAsset(rig, old.RigPrefabPath);
			Object.DestroyImmediate(rig);

			string[] reasons = old.Blockers().ToArray();
			Assert.That(reasons.Any(reason => reason.Contains("옛 얼굴 구동자")), Is.True);
			Assert.That(AvatarShapeFaceSetup.TryRun(old, out string message), Is.False);
			Assert.That(message, Does.Contain("AvatarFaceVectorDriver"));
			Assert.That(File.Exists(old.FaceFbxPath), Is.False);
		}

		[Test]
		public void A_rig_with_only_the_baked_face_is_not_refused_for_it()
		{
			Directory.CreateDirectory(TEMP_FOLDER);
			AssetDatabase.Refresh();
			AvatarFaceCharacter baked = new("bakedface", TEMP_FOLDER);
			GameObject rig = new("BakedfaceChibiRig");
			rig.AddComponent<AvatarFaceStatic>();
			PrefabUtility.SaveAsPrefabAsset(rig, baked.RigPrefabPath);
			Object.DestroyImmediate(rig);
			Assert.That(baked.Blockers().Any(reason => reason.Contains("옛 얼굴 구동자")), Is.False, "구운 얼굴은 새 구동자로 갈아 끼움");
		}
	}
}
