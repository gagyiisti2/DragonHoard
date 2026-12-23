#version 330 core

// a Mesh attributumai
layout (location = 0) in vec3 vPos;
layout (location = 1) in vec3 vNormal;
layout (location = 2) in vec2 vUv;

uniform mat4 uModel;
uniform mat3 uNormal;
uniform mat4 uView;
uniform mat4 uProjection;

out vec3 fWorldPos;
out vec3 fNormal;
out vec2 fUv;

void main()
{
    vec4 worldPos = uModel * vec4(vPos, 1.0);

    fWorldPos = worldPos.xyz;
    fNormal = uNormal * vNormal;
    fUv = vUv;

    gl_Position = uProjection * uView * worldPos;
}
