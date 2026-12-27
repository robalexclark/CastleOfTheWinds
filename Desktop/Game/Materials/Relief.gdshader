shader_type spatial;
uniform sampler2D grain : source_color, filter_linear_mipmap, repeat_enable;
uniform bool timber;
varying vec3 local;
varying vec3 axis;

void vertex() {
    local = VERTEX;
    axis = NORMAL;
}

void fragment() {
    vec3 w = axis * axis;
    vec3 p = local * (timber ? 0.51 : 0.85);
    float wear = dot(w, vec3(texture(grain, p.zy).g, texture(grain,p.xz).g, texture(grain,p.xy).g));
    float light = mix(0.55, 1.0, smoothstep(0.0, 0.7, local.y));
    ALBEDO = COLOR.rgb * clamp(wear * 0.94 + 0.57, 0.45, 1.35) * light;
    METALLIC = UV.x * 0.54;
    ROUGHNESS = mix(0.86, 0.28 + wear * 0.21, UV.x);
    RIM = timber ? 0.0 : 0.32;
    RIM_TINT = 0.54;
}
