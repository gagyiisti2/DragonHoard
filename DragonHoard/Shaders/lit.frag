#version 330 core

in vec3 fWorldPos;
in vec3 fNormal;
in vec2 fUv;

uniform vec4 uColor;        // az anyag szine (texturanal szinezo)
uniform int uHasTexture;    // 1: van textura, 0: nincs
uniform sampler2D uTexture;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform float uShininess;

out vec4 FragColor;

const float AmbientStrength = 0.25;
const float DiffuseStrength = 0.7;
const float SpecularStrength = 0.4;

void main()
{
    vec4 baseColor = uColor;
    if (uHasTexture == 1)
    {
        baseColor *= texture(uTexture, fUv);
    }

    vec3 norm = normalize(fNormal);
    if (!gl_FrontFacing)
        norm = -norm;
    vec3 lightDir = normalize(uLightPos - fWorldPos);
    vec3 viewDir = normalize(uViewPos - fWorldPos);

    vec3 ambient = AmbientStrength * uLightColor;

    float diff = max(dot(norm, lightDir), 0.0);
    vec3 diffuse = DiffuseStrength * diff * uLightColor;

    // csillanas csak a feny felol megvilagitott oldalon lehet
    float spec = 0.0;
    if (diff > 0.0)
    {
        vec3 reflectDir = reflect(-lightDir, norm);
        spec = pow(max(dot(viewDir, reflectDir), 0.0), uShininess);
    }
    vec3 specular = SpecularStrength * spec * uLightColor;

    // a csillanas a feny szinet kapja, nem az anyaget: igy latszik a fenyes folt
    vec3 result = (ambient + diffuse) * baseColor.rgb + specular;
    FragColor = vec4(result, baseColor.a);
}
