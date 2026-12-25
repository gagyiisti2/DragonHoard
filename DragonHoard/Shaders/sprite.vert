#version 330 core

// Billboard: egy egysegnegyzet (Primitives.Quad), amely mindig a kamera fele fordul.
// A negyzet sarkait a kamera jobb es fel iranyaval feszitjuk ki a sprite kozeppontja korul.

layout (location = 0) in vec3 vPos;
layout (location = 2) in vec2 vUv;

uniform vec3 uCenter;       // a sprite kozeppontja a vilagban
uniform float uSize;        // a sprite merete (vilagegysegben)
uniform mat4 uView;
uniform mat4 uProjection;
uniform int uFrame;         // melyik kepkocka a racsban (sorfolytonosan, bal felulrol)
uniform int uGrid;          // a racs merete (5 -> 5x5 kepkocka; 1 -> egyetlen kep)

out vec2 fUv;

void main()
{
    // a nezetmatrix forgato reszenek sorai a kamera tengelyei a vilagban
    // (GLSL-ben uView[oszlop][sor]): elso sor = jobbra, masodik sor = fel
    vec3 right = vec3(uView[0][0], uView[1][0], uView[2][0]);
    vec3 up = vec3(uView[0][1], uView[1][1], uView[2][1]);

    vec3 worldPos = uCenter + (right * vPos.x + up * vPos.y) * uSize;

    // a kepkocka cellaja a racsban; v = 0 a kep teteje (tukrozes nelkul toltott textura)
    int column = uFrame % uGrid;
    int row = uFrame / uGrid;
    fUv = (vec2(column, row) + vUv) / float(uGrid);

    gl_Position = uProjection * uView * vec4(worldPos, 1.0);
}
