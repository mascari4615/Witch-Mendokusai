using System;

namespace WitchMendokusai.Numerics
{
	/// <summary>
	/// UnityEngine.Vector2Int 의 엔진 무관 대응물 (TASK-WM-214).
	/// 격자 좌표는 DomainSDK 판정의 뼈대라 엔진 밖에서도 같은 값·같은 해시로 동작해야 한다.
	/// 이름·필드명(x, y)을 Unity 와 똑같이 두어 호출부는 using 한 줄만 바뀐다.
	/// Unity 안에서는 아래 암시적 변환으로 UnityEngine 타입과 그대로 섞인다.
	/// </summary>
	[Serializable]
	public struct Vector2Int : IEquatable<Vector2Int>
	{
		public int x;
		public int y;

		public Vector2Int(int x, int y)
		{
			this.x = x;
			this.y = y;
		}

		public static Vector2Int zero => new Vector2Int(0, 0);
		public static Vector2Int one => new Vector2Int(1, 1);
		public static Vector2Int up => new Vector2Int(0, 1);
		public static Vector2Int down => new Vector2Int(0, -1);
		public static Vector2Int left => new Vector2Int(-1, 0);
		public static Vector2Int right => new Vector2Int(1, 0);

		public float magnitude => Mathf.Sqrt((x * x) + (y * y));
		public int sqrMagnitude => (x * x) + (y * y);

		public int this[int index]
		{
			get
			{
				if (index == 0)
				{
					return x;
				}

				if (index == 1)
				{
					return y;
				}

				throw new IndexOutOfRangeException($"Invalid Vector2Int index addressed: {index}!");
			}
			set
			{
				if (index == 0)
				{
					x = value;
					return;
				}

				if (index == 1)
				{
					y = value;
					return;
				}

				throw new IndexOutOfRangeException($"Invalid Vector2Int index addressed: {index}!");
			}
		}

		public void Set(int x, int y)
		{
			this.x = x;
			this.y = y;
		}

		public static float Distance(Vector2Int a, Vector2Int b)
		{
			float deltaX = a.x - b.x;
			float deltaY = a.y - b.y;
			return Mathf.Sqrt((deltaX * deltaX) + (deltaY * deltaY));
		}

		public static Vector2Int Min(Vector2Int lhs, Vector2Int rhs)
		{
			return new Vector2Int(Mathf.Min(lhs.x, rhs.x), Mathf.Min(lhs.y, rhs.y));
		}

		public static Vector2Int Max(Vector2Int lhs, Vector2Int rhs)
		{
			return new Vector2Int(Mathf.Max(lhs.x, rhs.x), Mathf.Max(lhs.y, rhs.y));
		}

		public static Vector2Int Scale(Vector2Int a, Vector2Int b) => new Vector2Int(a.x * b.x, a.y * b.y);

		/// <summary>실수 좌표를 아래로 내려 격자 칸으로 (Unity 와 같은 규칙).</summary>
		public static Vector2Int FloorToInt(Vector2 value) => new Vector2Int(Mathf.FloorToInt(value.x), Mathf.FloorToInt(value.y));

		public static Vector2Int CeilToInt(Vector2 value) => new Vector2Int(Mathf.CeilToInt(value.x), Mathf.CeilToInt(value.y));

		public static Vector2Int RoundToInt(Vector2 value) => new Vector2Int(Mathf.RoundToInt(value.x), Mathf.RoundToInt(value.y));

		public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y);
		public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new Vector2Int(a.x - b.x, a.y - b.y);
		public static Vector2Int operator -(Vector2Int a) => new Vector2Int(-a.x, -a.y);
		public static Vector2Int operator *(Vector2Int a, int b) => new Vector2Int(a.x * b, a.y * b);
		public static Vector2Int operator *(int a, Vector2Int b) => new Vector2Int(a * b.x, a * b.y);
		public static Vector2Int operator *(Vector2Int a, Vector2Int b) => new Vector2Int(a.x * b.x, a.y * b.y);
		public static Vector2Int operator /(Vector2Int a, int b) => new Vector2Int(a.x / b, a.y / b);

		public static bool operator ==(Vector2Int lhs, Vector2Int rhs) => lhs.x == rhs.x && lhs.y == rhs.y;
		public static bool operator !=(Vector2Int lhs, Vector2Int rhs) => (lhs == rhs) == false;

		public bool Equals(Vector2Int other) => x == other.x && y == other.y;

		public override bool Equals(object other)
		{
			if (other is Vector2Int == false)
			{
				return false;
			}

			return Equals((Vector2Int)other);
		}

		/// <summary>Unity 와 같은 조합식 — 같은 격자 키가 같은 버킷에 떨어진다.</summary>
		/// <summary>2D 격자 좌표 공간 해시. 작은 좌표 범위의 버킷 충돌을 막기 위해 소수 곱으로 분산</summary>
		public override int GetHashCode()
		{
			unchecked
			{
				uint hash = ((uint)x * 73856093u) ^ ((uint)y * 83492791u);
				hash ^= hash >> 16;
				return (int)hash;
			}
		}

		public override string ToString() => $"({x}, {y})";

	}
}
