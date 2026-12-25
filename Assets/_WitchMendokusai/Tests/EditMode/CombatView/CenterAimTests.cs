using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WitchMendokusai.Tests
{
	// 중앙 조준의 순수 계산: 레이 시작점, 최소 거리 무시, 자기 몸 제외, 허공 대체, 탄 방향과 발사 위치, 조준 출처 선택
	public class CenterAimTests
	{
		private const float TOLERANCE = 0.0001f;

		private static CenterAimCandidate Hit(float distance, bool isIgnored = false)
			=> new(distance, new Vector3(0f, 0f, distance), isIgnored);

		[Test]
		public void Pivot_plane_origin_moves_the_camera_forward_to_the_pivot_depth()
		{
			Vector3 cameraPosition = new(0f, 2f, -3.5f);
			Vector3 cameraForward = Vector3.forward;
			Vector3 pivot = new(0f, 0.9f, 0f);

			Vector3 origin = CenterAim.PivotPlaneOrigin(cameraPosition, cameraForward, pivot);

			Assert.AreEqual(0f, origin.z, TOLERANCE);
			Assert.AreEqual(cameraPosition.y, origin.y, TOLERANCE);
		}

		[Test]
		public void Pivot_plane_origin_stays_on_the_camera_center_ray()
		{
			Vector3 cameraPosition = new(1f, 3f, -5f);
			Vector3 cameraForward = new Vector3(0.2f, -0.3f, 1f).normalized;
			Vector3 pivot = new(0.5f, 0.9f, 0.2f);

			Vector3 origin = CenterAim.PivotPlaneOrigin(cameraPosition, cameraForward, pivot);

			Vector3 offset = origin - cameraPosition;
			Assert.AreEqual(0f, Vector3.Cross(offset, cameraForward).magnitude, TOLERANCE);
			Assert.AreEqual(Vector3.Dot(pivot - cameraPosition, cameraForward), Vector3.Dot(offset, cameraForward), TOLERANCE);
		}

		[Test]
		public void The_nearest_hit_beyond_the_minimum_distance_is_picked()
		{
			float minHitDistance = 3f;
			float maxAimDistance = 1000f;
			List<CenterAimCandidate> hits = new() { Hit(30f), Hit(12f), Hit(50f) };

			CenterAimResult result = CenterAim.Resolve(Vector3.zero, Vector3.forward, hits, minHitDistance, maxAimDistance);

			Assert.IsTrue(result.HitSurface);
			Assert.AreEqual(12f, result.Point.z, TOLERANCE);
		}

		[Test]
		public void Hits_within_the_minimum_distance_are_skipped()
		{
			float minHitDistance = 3f;
			float maxAimDistance = 1000f;
			List<CenterAimCandidate> hits = new() { Hit(1f), Hit(2.9f), Hit(3f), Hit(20f) };

			CenterAimResult result = CenterAim.Resolve(Vector3.zero, Vector3.forward, hits, minHitDistance, maxAimDistance);

			Assert.IsTrue(result.HitSurface);
			Assert.AreEqual(20f, result.Point.z, TOLERANCE);
		}

		[Test]
		public void A_hit_just_past_the_minimum_distance_counts()
		{
			float minHitDistance = 3f;
			float maxAimDistance = 1000f;
			float justPast = minHitDistance + 0.01f;
			List<CenterAimCandidate> hits = new() { Hit(justPast) };

			CenterAimResult result = CenterAim.Resolve(Vector3.zero, Vector3.forward, hits, minHitDistance, maxAimDistance);

			Assert.IsTrue(result.HitSurface);
			Assert.AreEqual(justPast, result.Point.z, TOLERANCE);
		}

		[Test]
		public void Ignored_hits_such_as_the_players_own_body_are_skipped_even_when_nearest()
		{
			float minHitDistance = 3f;
			float maxAimDistance = 1000f;
			List<CenterAimCandidate> hits = new() { Hit(5f, true), Hit(18f) };

			CenterAimResult result = CenterAim.Resolve(Vector3.zero, Vector3.forward, hits, minHitDistance, maxAimDistance);

			Assert.IsTrue(result.HitSurface);
			Assert.AreEqual(18f, result.Point.z, TOLERANCE);
		}

		[Test]
		public void Empty_sky_falls_back_to_the_far_point_on_the_ray()
		{
			float minHitDistance = 3f;
			float maxAimDistance = 1000f;
			Vector3 origin = new(2f, 1f, 4f);
			Vector3 direction = new Vector3(0f, 0.5f, 1f).normalized;

			CenterAimResult result = CenterAim.Resolve(origin, direction, new List<CenterAimCandidate>(), minHitDistance, maxAimDistance);

			Assert.IsFalse(result.HitSurface);
			Assert.AreEqual(maxAimDistance, (result.Point - origin).magnitude, 0.01f);
			Assert.AreEqual(0f, Vector3.Cross(result.Point - origin, direction).magnitude, 0.01f);
		}

		[Test]
		public void Only_near_or_ignored_hits_also_fall_back_to_the_far_point()
		{
			float minHitDistance = 3f;
			float maxAimDistance = 1000f;
			List<CenterAimCandidate> hits = new() { Hit(1f), Hit(40f, true) };

			CenterAimResult result = CenterAim.Resolve(Vector3.zero, Vector3.forward, hits, minHitDistance, maxAimDistance);

			Assert.IsFalse(result.HitSurface);
			Assert.AreEqual(maxAimDistance, result.Point.z, TOLERANCE);
		}

		[Test]
		public void Rules_defaults_use_the_scaled_min_hit_distance_and_teardown_max()
		{
			CenterAimRules rules = new();

			Assert.AreEqual(1f, rules.MinHitDistance, TOLERANCE);
			Assert.AreEqual(1000f, rules.MaxAimDistance, TOLERANCE);
		}

		[Test]
		public void Shot_direction_aims_up_at_a_higher_point_from_the_muzzle()
		{
			Vector3 muzzle = new(0f, 0.9f, 0f);
			Vector3 aimPoint = new(0f, 10.9f, 10f);

			Vector3 direction = CenterAim.ShotDirection(muzzle, aimPoint, Vector3.forward);

			Assert.AreEqual(1f, direction.magnitude, TOLERANCE);
			Assert.Greater(direction.y, 0f);
			Assert.AreEqual(Mathf.Sqrt(0.5f), direction.y, TOLERANCE);
		}

		[Test]
		public void Shot_direction_aims_down_at_a_lower_point()
		{
			Vector3 muzzle = new(0f, 0.9f, 0f);
			Vector3 aimPoint = new(0f, -4.1f, 5f);

			Vector3 direction = CenterAim.ShotDirection(muzzle, aimPoint, Vector3.forward);

			Assert.Less(direction.y, 0f);
		}

		[Test]
		public void Shot_direction_uses_the_fallback_when_muzzle_and_point_coincide()
		{
			Vector3 muzzle = new(1f, 2f, 3f);
			Vector3 fallback = Vector3.right;

			Assert.AreEqual(fallback, CenterAim.ShotDirection(muzzle, muzzle, fallback));
		}

		[Test]
		public void Enemy_hits_carry_the_feet_of_the_enemy()
		{
			List<CenterAimCandidate> hits = new() { new(8f, new Vector3(0f, 3.7f, 8f), false, true, new Vector3(0.2f, 3f, 8.5f)) };
			CenterAimResult result = CenterAim.Resolve(Vector3.zero, Vector3.forward, hits, 1f, 100f);
			Assert.AreEqual(new Vector3(0f, 3.7f, 8f), result.Point);
			Assert.AreEqual(new Vector3(0.2f, 3f, 8.5f), result.Foot);
		}

		[Test]
		public void Fanned_shots_keep_the_aimed_pitch()
		{
			Vector3 aim = new Vector3(0f, 1f, 2f).normalized;
			Vector3 fanned = CenterAim.WithPitchOf(Quaternion.Euler(0f, 30f, 0f) * Vector3.forward, aim);
			Assert.AreEqual(1f, fanned.magnitude, 0.001f);
			Assert.AreEqual(aim.y, fanned.y, 0.001f);
			Assert.AreEqual(30f, Vector3.SignedAngle(Vector3.forward, new Vector3(fanned.x, 0f, fanned.z), Vector3.up), 0.01f);
		}

		[Test]
		public void Muzzle_sits_at_shoulder_height_and_a_step_toward_the_aim_point()
		{
			Vector3 origin = new(5f, 0f, 5f);
			Vector3 aimPoint = new(5f, 12f, 25f);
			float height = 0.9f;
			float forwardDistance = 0.4f;

			Vector3 muzzle = CenterAim.MuzzlePosition(origin, aimPoint, height, forwardDistance, Vector3.right);

			Assert.AreEqual(origin.x, muzzle.x, TOLERANCE);
			Assert.AreEqual(height, muzzle.y, TOLERANCE);
			Assert.AreEqual(origin.z + forwardDistance, muzzle.z, TOLERANCE);
		}

		[Test]
		public void Muzzle_forward_ignores_the_height_of_the_aim_point()
		{
			Vector3 origin = Vector3.zero;
			float height = 0.9f;
			float forwardDistance = 0.4f;
			Vector3 low = CenterAim.MuzzlePosition(origin, new Vector3(0f, -5f, 10f), height, forwardDistance, Vector3.right);
			Vector3 high = CenterAim.MuzzlePosition(origin, new Vector3(0f, 50f, 10f), height, forwardDistance, Vector3.right);

			Assert.AreEqual(low, high);
		}

		[Test]
		public void Muzzle_uses_the_fallback_forward_when_the_aim_point_is_straight_above()
		{
			Vector3 origin = Vector3.zero;
			float height = 0.9f;
			float forwardDistance = 0.4f;

			Vector3 muzzle = CenterAim.MuzzlePosition(origin, new Vector3(0f, 30f, 0f), height, forwardDistance, Vector3.right);

			Assert.AreEqual(forwardDistance, muzzle.x, TOLERANCE);
			Assert.AreEqual(0f, muzzle.z, TOLERANCE);
		}

		[Test]
		public void Center_aim_strategy_keeps_its_explicit_value_after_the_existing_ones()
		{
			Assert.AreEqual(7, (int)SpawnAimStrategy.DenseCluster);
			Assert.AreEqual(8, (int)SpawnAimStrategy.CenterAim);
		}

		[Test]
		public void Touch_mode_uses_the_nearest_target_else_the_look_direction()
		{
			Assert.AreEqual(AimSource.Target, PlayerAim.ChooseSource(true, false, true, true));
			Assert.AreEqual(AimSource.Look, PlayerAim.ChooseSource(true, false, false, true));
		}

		[Test]
		public void Auto_aim_target_wins_over_center_aim_and_pointer()
		{
			Assert.AreEqual(AimSource.Target, PlayerAim.ChooseSource(false, true, true, true));
			Assert.AreEqual(AimSource.Target, PlayerAim.ChooseSource(false, true, true, false));
		}

		[Test]
		public void Center_aim_is_used_while_active_and_otherwise_the_pointer()
		{
			Assert.AreEqual(AimSource.Center, PlayerAim.ChooseSource(false, false, true, true));
			Assert.AreEqual(AimSource.Center, PlayerAim.ChooseSource(false, true, false, true));
			Assert.AreEqual(AimSource.Pointer, PlayerAim.ChooseSource(false, false, true, false));
			Assert.AreEqual(AimSource.Pointer, PlayerAim.ChooseSource(false, true, false, false));
		}

		[Test]
		public void Aim_point_at_the_feet_is_pushed_out_along_the_camera_yaw()
		{
			Vector3 pushed = CenterAim.PushOutFromBody(new Vector3(10f, 0f, 10f), new Vector3(10.2f, 0f, 10.1f), Vector3.forward, 6f);
			Assert.AreEqual(10f, pushed.x, 0.001f);
			Assert.AreEqual(16f, pushed.z, 0.001f);
		}

		[Test]
		public void Aim_point_beyond_the_reach_is_left_alone()
		{
			Vector3 far = new Vector3(10f, 2f, 20f);
			Assert.AreEqual(far, CenterAim.PushOutFromBody(new Vector3(10f, 0f, 10f), far, Vector3.forward, 6f));
		}

		[Test]
		public void Resolve_reports_whether_the_nearest_hit_is_an_enemy()
		{
			CenterAimCandidate[] candidates =
			{
				new CenterAimCandidate(5f, Vector3.one, false, true),
				new CenterAimCandidate(8f, Vector3.zero, false, false),
			};
			Assert.IsTrue(CenterAim.Resolve(Vector3.zero, Vector3.forward, candidates, 1f, 100f).HitEnemy);
		}
	}
}
