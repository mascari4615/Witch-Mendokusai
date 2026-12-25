using System.Linq;
using UnityEditor;
using UnityEngine;
using WitchMendokusai;
// Scenario: change the played doll the way the doll window does. __ARG__ = doll ID (0, 4, 5, 6, 7, 8). Shows the field behind it.
// Side effect: changes the current doll of the loaded save. Use a throwaway save.
if (EditorApplication.isPlaying == false) return "not playing";
if (PlayerProvider.Instance == null || PlayerProvider.Instance.HasPlayer == false) return "WAIT no player";
int dollId = int.Parse("__ARG__");
PlayerObject player = PlayerProvider.Instance.CurrentObject;
if (player.UnitData.ID != dollId)
{
	DataManager.Instance.SetCurDoll(dollId);
	player.SetDoll(dollId);
	return "WAIT changed";
}
string[] bodies = player.GetComponentsInChildren<Animator>().Where(animator => animator.isActiveAndEnabled).Select(animator => animator.name).ToArray();
Doll doll = (Doll)player.UnitData;
return "SHOWN " + doll.Name + " wants=" + doll.AvatarModelId + " is3D=" + player.IsAvatar3D + " bodies=[" + string.Join(",", bodies) + "] tint=" + doll.BodyTint;
