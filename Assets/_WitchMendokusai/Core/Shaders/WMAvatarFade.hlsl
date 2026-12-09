// 인물 근접 페이드. 카메라가 인물에 가까우면 점무늬로 비움 (AvatarCameraFade 가 렌더러마다 _WM_AvatarFade 를 넣음)
// 몸, 얼굴 부품, 눈물이 같은 값과 같은 점무늬를 쓰므로 같이 사라짐. 변수는 각 셰이더가 선언 (SRP 배처 때문에 CBUFFER 안)
#ifndef WM_AVATAR_FADE_INCLUDED
#define WM_AVATAR_FADE_INCLUDED

// 4x4 bayer 문턱값 (0~1)
float WMAvatarBayer4(float2 pixel)
{
    static const float BAYER[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    uint2 cell = uint2(pixel) % 4u;
    return (BAYER[cell.y * 4u + cell.x] + 0.5) / 16.0;
}

// fade 0 이면 그대로, 1 이면 다 비움. pixel 은 프래그먼트의 SV_POSITION.xy
void WMAvatarFadeClip(float fade, float2 pixel)
{
    clip(WMAvatarBayer4(pixel) - fade);
}

#endif
