using UnityEngine;

namespace WitchMendokusai
{
	// 지형에 맞춘 몸의 기울기와 높이 어긋남
	public readonly struct GroundFit
	{
		public readonly Quaternion Tilt;
		public readonly float YOffset;

		public GroundFit(Quaternion tilt, float yOffset)
		{
			Tilt = tilt;
			YOffset = yOffset;
		}

		public static GroundFit Identity => new(Quaternion.identity, 0f);
	}

	// 발 자리 (몸 중심) 둘레 네 점의 지면 높이로 평면을 맞춰 몸을 눕힐 기울기와 높이를 구함
	// - 몸 중심이 아니라 발 바닥 (피벗) 이 기준. 경사에서 아래쪽 가장자리가 뜨는 것을 기울여서 메움
	// - 기울기는 maxTiltDegrees 까지, 높이는 maxDrop 아래와 maxRaise 위까지만
	public static class GroundFitMath
	{
		public static GroundFit Fit(float rootY, float heightPlusX, float heightMinusX, float heightPlusZ, float heightMinusZ,
			float radius, float maxTiltDegrees, float maxDrop, float maxRaise)
		{
			if (radius <= 0f)
				return GroundFit.Identity;
			float slopeX = (heightPlusX - heightMinusX) / (2f * radius);
			float slopeZ = (heightPlusZ - heightMinusZ) / (2f * radius);
			Vector3 normal = new Vector3(-slopeX, 1f, -slopeZ).normalized;
			Quaternion tilt = Quaternion.FromToRotation(Vector3.up, normal);
			if (Quaternion.Angle(Quaternion.identity, tilt) > maxTiltDegrees)
				tilt = Quaternion.RotateTowards(Quaternion.identity, tilt, maxTiltDegrees);
			float planeY = (heightPlusX + heightMinusX + heightPlusZ + heightMinusZ) * 0.25f;
			float yOffset = Mathf.Clamp(planeY - rootY, -maxDrop, maxRaise);
			return new GroundFit(tilt, yOffset);
		}
	}
}
