#version 330 core

in vec2 fUv;

uniform sampler2D uTexture;
uniform vec4 uColor;        // szinezes es atlatszosag (az alfa a keveresnel szamit)

out vec4 FragColor;

void main()
{
    FragColor = texture(uTexture, fUv) * uColor;
}
