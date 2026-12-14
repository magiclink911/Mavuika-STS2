using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 玛薇卡清透暖金彩焰卡框：
/// 采用 5 点局部平滑采样滤除原版贴图的粗糙做旧颗粒，呈现洁净丝滑的 3D 浮雕暖金质感；
/// 上方珊瑚橙红 -> 中段太阳暖金 -> 底部与底角纯 UV 柔和薄荷青收尾，杜绝中灰噪点发脏问题。
/// 同时兼容单张纹理与 AtlasTexture 大合图（通过传入 region_pos / region_size 计算局部 UV）。
/// </summary>
public static class CaiflameCardFrame
{
    private const string ShaderCode = """
shader_type canvas_item;

uniform vec2 region_pos = vec2(0.0, 0.0);
uniform vec2 region_size = vec2(1.0, 1.0);
uniform int card_kind = 1; // 0 攻击 / 1 技能 / 2 能力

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
        vec2 rmin = region_pos + TEXTURE_PIXEL_SIZE * 0.5;
        vec2 rmax = region_pos + safe_size - TEXTURE_PIXEL_SIZE * 0.5;
        vec2 luv = clamp((UV - region_pos) / safe_size, 0.0, 1.0);

        float maxc = max(tex.r, max(tex.g, tex.b));
        float minc = min(tex.r, min(tex.g, tex.b));
        float sat = maxc > 0.001 ? (maxc - minc) / maxc : 0.0;
        // 只染色高饱和彩色卡框，保持深灰文本框、卡名条与黑描边清晰利落
        float frame_mask = smoothstep(0.18, 0.40, sat) * smoothstep(0.08, 0.20, maxc);

        // 5 点微平滑采样：滤掉原铁甲贴图的做旧笔触粗颗粒，只保留顺滑大面 3D 浮雕明暗
        vec2 off = TEXTURE_PIXEL_SIZE * 1.6;
        vec4 t1 = texture(TEXTURE, clamp(UV + vec2( off.x,  off.y), rmin, rmax));
        vec4 t2 = texture(TEXTURE, clamp(UV + vec2(-off.x,  off.y), rmin, rmax));
        vec4 t3 = texture(TEXTURE, clamp(UV + vec2( off.x, -off.y), rmin, rmax));
        vec4 t4 = texture(TEXTURE, clamp(UV + vec2(-off.x, -off.y), rmin, rmax));
        float s_maxc = (
            maxc * 2.0
            + max(t1.r, max(t1.g, t1.b))
            + max(t2.r, max(t2.g, t2.b))
            + max(t3.r, max(t3.g, t3.b))
            + max(t4.r, max(t4.g, t4.b))
        ) / 6.0;

        // 珊瑚橙红 -> 炽橙 -> 太阳暖金 -> 浅暖金（攻击略偏珊瑚，技能略偏暖金）
        float kind_t = card_kind == 0 ? 0.05 : (card_kind == 1 ? -0.05 : 0.0);
        float wave = 0.025 * sin(luv.x * 6.0 + luv.y * 4.0);
        float t = clamp(luv.y * 0.94 + wave - kind_t, 0.0, 1.0);

        vec3 coral  = vec3(1.000, 0.420, 0.239); // #FF6B3D
        vec3 warm   = vec3(1.000, 0.600, 0.263); // #FF9943
        vec3 sun    = vec3(1.000, 0.804, 0.345); // #FFCD58
        vec3 sun_l  = vec3(1.000, 0.894, 0.545); // #FFE48B
        vec3 mint   = vec3(0.435, 0.945, 0.863); // #6FF1DC

        vec3 g = mix(coral, warm, smoothstep(0.02, 0.36, t));
        g = mix(g, sun, smoothstep(0.32, 0.70, t));
        g = mix(g, sun_l, smoothstep(0.68, 1.00, t));

        // 洁净柔和浮雕曲线（零暗沉发灰、零粗糙斑点），顶部微提亮衬出金属釉面感
        float sh = clamp(0.92 + (s_maxc - 0.62) * 0.36, 0.86, 1.12);
        float top_sheen = smoothstep(0.16, 0.0, luv.y) * 0.05;
        vec3 col = clamp(g * (sh + top_sheen), vec3(0.0), vec3(1.0));

        // 纯 UV 空间底部与底角清透薄荷青收尾（绝不按噪点明度抠色，彻底消灭灰绿脏斑）
        float bottom_band = smoothstep(0.84, 0.99, luv.y);
        float corner_boost = 0.45 + 0.55 * smoothstep(0.35, 0.95, abs(luv.x - 0.5) * 2.0);
        float mint_amt = clamp(bottom_band * corner_boost * 0.78, 0.0, 0.82);
        col = mix(col, mint * clamp(sh, 0.94, 1.08), mint_amt);

        vec3 final_rgb = mix(tex.rgb, clamp(col, vec3(0.0), vec3(1.0)), frame_mask);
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
            var kind = card.Type switch
            {
                CardType.Attack => 0,
                CardType.Power => 2,
                _ => 1,
            };
            material.SetShaderParameter("card_kind", kind);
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
