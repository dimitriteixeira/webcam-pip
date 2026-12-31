// Filtro de cor da webcam, aplicado pela placa de vídeo. Compilado pelo build.ps1.
sampler2D quadro : register(s0);
float4 linhaR : register(c0);   // xyz: quanto de R, G e B entra em cada canal; w: soma fixa
float4 linhaG : register(c1);
float4 linhaB : register(c2);
float4 curva  : register(c3);   // x: contraste em S, de 0 a 1

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float4 p = tex2D(quadro, uv);
    float4 c = float4(p.rgb / max(p.a, 0.001), 1);          // o WPF entrega a cor já multiplicada pela transparência
    float3 o = saturate(float3(dot(c, linhaR), dot(c, linhaG), dot(c, linhaB)));
    o = lerp(o, o * o * (3 - 2 * o), curva.x);
    return float4(o * p.a, p.a);
}
