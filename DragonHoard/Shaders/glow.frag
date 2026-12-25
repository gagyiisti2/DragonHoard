#version 330 core

// Onvilagito felulet (lava, energiagomb): nincs fenyszamitas, a felulet maga adja a szinet.
// A lit.vert-tel parosul; az fNormal-t nem hasznalja.

in vec3 fWorldPos;
in vec2 fUv;

uniform vec4 uColor;        // alapszin (texturanal szinezo)
uniform int uHasTexture;    // 1: van textura, 0: nincs
uniform sampler2D uTexture;
uniform float uTime;        // masodperc a jatek indulasa ota
uniform vec2 uFlow;         // a textura folyasa (uv / masodperc)
uniform float uPulse;       // a pulzalas erossege (0: nincs)

out vec4 FragColor;

void main()
{
    vec4 baseColor = uColor;
    if (uHasTexture == 1)
    {
        // az uv idoben eltolodik: a lava "folyik"
        baseColor *= texture(uTexture, fUv + uFlow * uTime);
    }

    // lassu fenyesseg-hullamzas; a vilagbeli x miatt nem egyszerre villan minden
    float pulse = 1.0 + uPulse * sin(3.0 * uTime + 0.1 * fWorldPos.x);

    FragColor = vec4(baseColor.rgb * pulse, baseColor.a);
}
