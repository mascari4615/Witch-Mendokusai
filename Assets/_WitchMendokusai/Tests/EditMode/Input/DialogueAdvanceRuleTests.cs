using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WitchMendokusai.Tests
{
	// 대화 본문 넘기기 입력 판정과, 선택지가 뜰 때 카메라를 옮기지 않는다는 약속
	public class DialogueAdvanceRuleTests
	{
		private static readonly DialogueAdvancePolicy ALL_ON = new(anyKey: true, click: true);
		private static readonly DialogueAdvancePolicy ALL_OFF = new(anyKey: false, click: false);

		private static DialogueAdvanceReading Reading(bool confirmKey = false, bool submit = false, bool otherKey = false, bool pointer = false) =>
			new(confirmKey, submit, otherKey, pointer);

		[Test]
		public void Space_or_Enter_advances_even_when_options_are_off()
		{
			Assert.That(DialogueAdvanceRule.ShouldAdvance(Reading(confirmKey: true), ALL_OFF, isChoosing: false), Is.True);
		}

		[Test]
		public void Submit_key_F_and_pad_confirm_still_advance()
		{
			Assert.That(DialogueAdvanceRule.ShouldAdvance(Reading(submit: true), ALL_OFF, isChoosing: false), Is.True);
		}

		[Test]
		public void Any_other_key_advances_only_when_enabled()
		{
			Assert.That(DialogueAdvanceRule.ShouldAdvance(Reading(otherKey: true), ALL_ON, isChoosing: false), Is.True);
			Assert.That(DialogueAdvanceRule.ShouldAdvance(Reading(otherKey: true), ALL_OFF, isChoosing: false), Is.False);
		}

		[Test]
		public void Click_advances_only_when_enabled()
		{
			Assert.That(DialogueAdvanceRule.ShouldAdvance(Reading(pointer: true), ALL_ON, isChoosing: false), Is.True);
			Assert.That(DialogueAdvanceRule.ShouldAdvance(Reading(pointer: true), ALL_OFF, isChoosing: false), Is.False);
		}

		[Test]
		public void Nothing_pressed_does_not_advance()
		{
			Assert.That(DialogueAdvanceRule.ShouldAdvance(Reading(), ALL_ON, isChoosing: false), Is.False);
		}

		[Test]
		public void While_choosing_no_input_advances_so_mashing_cannot_skip_the_choices()
		{
			Assert.That(DialogueAdvanceRule.ShouldAdvance(Reading(true, true, true, true), ALL_ON, isChoosing: true), Is.False);
		}

		[TestCase(Key.W)]
		[TestCase(Key.A)]
		[TestCase(Key.S)]
		[TestCase(Key.D)]
		[TestCase(Key.UpArrow)]
		[TestCase(Key.Q)]
		[TestCase(Key.E)]
		[TestCase(Key.Escape)]
		[TestCase(Key.X)]
		[TestCase(Key.P)]
		[TestCase(Key.O)]
		[TestCase(Key.L)]
		[TestCase(Key.LeftShift)]
		[TestCase(Key.LeftCtrl)]
		[TestCase(Key.Tab)]
		[TestCase(Key.F5)]
		public void Movement_camera_cancel_tool_and_modifier_keys_are_excluded_from_any_key(Key key)
		{
			Assert.That(DialogueAdvanceRule.IsAnyKeyExcluded(key), Is.True);
		}

		[TestCase(Key.Z)]
		[TestCase(Key.C)]
		[TestCase(Key.Digit1)]
		[TestCase(Key.Period)]
		public void Ordinary_keys_count_as_any_key(Key key)
		{
			Assert.That(DialogueAdvanceRule.IsAnyKeyExcluded(key), Is.False);
		}

		[Test]
		public void Choices_do_not_move_the_camera_the_selecting_offset_is_gone()
		{
			Assert.That(typeof(CameraManager).GetMethod("SetSelecting", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), Is.Null);

			string menuSource = File.ReadAllText(Path.Combine(Application.dataPath, "_WitchMendokusai/Domain/NPC/UI/UINPCMenu.cs"));
			Assert.That(menuSource, Does.Not.Contain("SetSelecting"));
		}

		[Test]
		public void Choice_flush_in_stage_plan_has_no_shot_change_without_a_shot_cue()
		{
			DialogueStagePlan plan = new();
			plan.FlushForLine("링");
			DialogueStageDelta choice = plan.Flush();

			Assert.That(choice.ShotChanged, Is.False);
			Assert.That(choice.ShotTarget, Is.Null);
		}
	}
}
