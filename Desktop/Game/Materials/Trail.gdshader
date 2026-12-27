shader_type spatial;
render_mode cull_disabled;
uniform sampler2D soil : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D soil_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D heath : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D heath_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec2 ground;

void vertex() {
    ground = VERTEX.xz;
}

void fragment() {
    vec2 turf_uv = ground * 0.245;
    vec2 dirt_uv = ground * 0.33;
    vec3 moss = texture(heath, turf_uv).rgb;
    vec3 dirt = texture(soil, dirt_uv).rgb;
    float clumps = texture(heath, ground * 0.085).g;
    float path = smoothstep(0.28, 0.72, UV.x + (moss.g - 0.48) * 0.8 + (clumps - 0.45) * 0.45);
    vec3 green = mix(vec3(0.26,0.46,0.40), vec3(0.68,0.86,0.55), smoothstep(0.30, 0.66, clumps));
    vec3 grass = green * (moss.g * 0.54 + texture(heath, ground.yx * 0.41).g * 0.47 + 0.055);
    ALBEDO = mix(grass, dirt * vec3(1.03,0.92,0.82), path) * COLOR.rgb;
    vec3 detail = mix(texture(heath_normal,turf_uv).xyz, texture(soil_normal,dirt_uv).xyz, path);
    NORMAL = normalize(NORMAL + mat3(VIEW_MATRIX) * vec3(detail.x - 0.5, 0.0, 0.5 - detail.y) * 0.85);
    ROUGHNESS = 0.92;
}
