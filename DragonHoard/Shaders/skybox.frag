#version 330 core

in vec2 fUv;

uniform sampler2D uSkybox;

out vec4 FragColor;

void main()
{
    // nincs megvilagitas: az egbolt a sajat szinevel latszik
    FragColor = vec4(texture(uSkybox, fUv).rgb, 1.0);
}
