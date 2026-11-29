using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 玛薇卡「彩焰」双色卡框材质：
/// 保留原版卡框的 3D 立体浮雕明暗与深灰文本底框，
/// 将彩色卡框由上而下映射为「明亮珊瑚橙红 -> 太阳暖金 -> 纳塔薄荷青」。
/// 同时兼容单张纹理与 AtlasTexture 大合图（通过传入 region_pos / region_size 计算局部 UV）。
/// </summary>
public static class CaiflameCardFrame
{
    private const string ShaderCode = """
shader_type canvas_item;

uniform vec2 region_pos = vec2(0.0, 0.0);
uniform vec2 region_size = vec2(1.0, 1.0);

varying vec4 v_modulate;

void vertex() {
    v_modulate = COLOR;
}

void fragment() {
    vec4 tex = texture(TEXTURE, UV);
    if (tex.a <= 0.001) {
        COLOR = vec4(0.0);
    } else {
        vec2 safe_size = max(region_size, vec2(0.0001));
        vec2 local_uv = clamp((UV - region_pos) / safe_size, 0.0, 1.0);

        float maxc = max(tex.r, max(tex.g, tex.b));
        float minc = min(tex.r, min(tex.g, tex.b));
        float sat = maxc > 0.001 ? (maxc - minc) / maxc : 0.0;

        // 只染色高饱和度的彩色卡框，保持深灰文字底框与黑色描边清晰可读。
        float frame_mask = smoothstep(0.18, 0.42, sat) * smoothstep(0.08, 0.20, maxc);

        // 明亮版 A1 彩焰双色走势：上方明亮珊瑚橙红，中下段太阳暖金，底部与底角掠过薄荷青。
        float wave = 0.035 * sin(local_uv.x * 8.0 + local_uv.y * 5.0);
        float edge_mint = smoothstep(0.55, 0.98, local_uv.y) * (0.20 + 0.80 * abs(local_uv.x - 0.5) * 2.0);
        float t = clamp(local_uv.y * 0.84 + edge_mint * 0.22 + wave, 0.0, 1.0);

        vec3 coral_orange = vec3(1.00, 0.42, 0.24);
        vec3 sun_gold     = vec3(1.00, 0.80, 0.34);
        vec3 lime_glow    = vec3(0.78, 0.96, 0.56);
        vec3 mint_cyan    = vec3(0.42, 0.97, 0.89);

        vec3 grad_col;
        if (t < 0.46) {
            grad_col = mix(coral_orange, sun_gold, smoothstep(0.06, 0.46, t));
        } else if (t < 0.78) {
            grad_col = mix(sun_gold, lime_glow, smoothstep(0.46, 0.78, t));
        } else {
            grad_col = mix(lime_glow, mint_cyan, smoothstep(0.78, 0.98, t));
        }

        // 抬升阴影下限，彻底去掉黑闷感，同时保留原框凹凸立体明暗。
        float shade = clamp(0.84 + (maxc - 0.58) * 0.70, 0.80, 1.18);
        vec3 mapped_rgb = clamp(grad_col * shade, vec3(0.0), vec3(1.0));
        vec3 final_rgb = mix(tex.rgb, mapped_rgb, frame_mask);

        COLOR = vec4(final_rgb, tex.a) * v_modulate;
    }
}
""";

    private static Shader? _shader;
    private static readonly Dictionary<(CardType Type, Vector2 RegionPos, Vector2 RegionSize), ShaderMaterial> Cache = new();

    public static Material? GetMaterialFor(CardModel card)
    {
        if (card.Rarity == CardRarity.Ancient)
        {
            return null;
        }

        try
        {
            var regionPos = Vector2.Zero;
            var regionSize = Vector2.One;

            if (card.Frame is AtlasTexture atlas && atlas.Atlas is { } atlasTex)
            {
                var texSize = atlasTex.GetSize();
                if (texSize.X > 0f && texSize.Y > 0f)
                {
                    regionPos = atlas.Region.Position / texSize;
                    regionSize = atlas.Region.Size / texSize;
                }
            }

            var key = (card.Type, regionPos, regionSize);
            if (Cache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            _shader ??= new Shader { Code = ShaderCode };
            var material = new ShaderMaterial { Shader = _shader };
            material.SetShaderParameter("region_pos", regionPos);
            material.SetShaderParameter("region_size", regionSize);
            Cache[key] = material;
            return material;
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] failed to build caiflame card frame material: {e}");
            return null;
        }
    }
}
