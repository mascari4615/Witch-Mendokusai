// 스테이지 하늘과 구름바다 공용 값 잡음, 해 후광
// - 정수 해시. frac(p * k) 해시는 원점 둘레에서 방사형 줄무늬, 큰 좌표에서 격자 무늬 (Roost 구름바다 결함)
// - 격자 주기 STAGE_NOISE_PERIOD 칸. 흐름 이동량을 같은 주기로 감아 시간이 길어도 좌표가 작음
#ifndef WM_STAGE_NOISE_INCLUDED
#define WM_STAGE_NOISE_INCLUDED

#define STAGE_NOISE_PERIOD 256.0

float StageHash(float2 cell)
{
	uint2 wrapped = (uint2)(int2)cell & 255u;
	uint hash = wrapped.x * 1597334677u ^ wrapped.y * 3812015801u;
	hash *= 1597334677u;
	hash ^= hash >> 16;
	hash *= 2246822519u;
	hash ^= hash >> 13;
	return hash * (1.0 / 4294967295.0);
}

float StageValueNoise(float2 position)
{
	float2 cell = floor(position);
	float2 fraction = position - cell;
	fraction = fraction * fraction * (3.0 - 2.0 * fraction);
	float a = StageHash(cell);
	float b = StageHash(cell + float2(1, 0));
	float c = StageHash(cell + float2(0, 1));
	float d = StageHash(cell + float2(1, 1));
	return lerp(lerp(a, b, fraction.x), lerp(c, d, fraction.x), fraction.y);
}

// 정수 배 옥타브와 어긋남 값. 주기 유지
float StageFbm(float2 position)
{
	float noise = StageValueNoise(position) * 0.5;
	noise += StageValueNoise(position * 2.0 + float2(17.3, 41.7)) * 0.25;
	noise += StageValueNoise(position * 4.0 + float2(63.1, 9.4)) * 0.125;
	noise += StageValueNoise(position * 8.0 + float2(29.9, 77.2)) * 0.0625;
	return noise / 0.9375;
}

// 흐름 이동량 감기. 잡음 주기의 배수라 이음매 없음
float2 StageWrapOffset(float2 offset)
{
	return offset - floor(offset / STAGE_NOISE_PERIOD) * STAGE_NOISE_PERIOD;
}

// 해 둘레 넓은 후광 세기. 원반과 별개
float StageSunHalo(float3 direction, float3 sunDirection, float exponent, float strength)
{
	return pow(saturate(dot(direction, sunDirection)), exponent) * strength;
}

#endif
