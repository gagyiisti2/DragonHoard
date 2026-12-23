#version 330 core

layout (location = 0) in vec3 vPos;
layout (location = 2) in vec2 vUv;

uniform mat4 uView;        // eltolas nelkul: a kamera mindig a kocka kozepeben van
uniform mat4 uProjection;

out vec2 fUv;

void main()
{
    fUv = vUv;

    vec4 clipPos = uProjection * uView * vec4(vPos, 1.0);

    // z = w -> a perspektiv osztas utan a melyseg pontosan 1: az egbolt minden mas mogott van
    gl_Position = clipPos.xyww;
}
