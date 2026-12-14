using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 玛薇卡出牌彩焰拖尾特效（1:1 复刻定版 card_trail_mavuika.tscn 配色与渐变）：
/// 在保留原生 card_trail_ironclad.tscn 节点结构、宽度曲线与笔触贴图的前提下，
/// 为玛薇卡打出的卡牌实时注入「绯红尾 → 烈橙中段 → 清透夜魂青金尖端」克制彩焰丝带与双色火星。
/// （纯 C# 注入，无需在 Mavuika/ 内放置 .tscn，完美兼容 StS2PckPacker 一键打包。）
/// </summary>
[HarmonyPatch(typeof(NCardTrailVfx), nameof(NCardTrailVfx.Create))]
internal static class MavuikaCardTrailPatch
{
    private static Gradient? _outerGrad;
    private static Gradient? _innerGrad;
    private static Gradient? _bigSparksGrad;
    private static Gradient? _littleSparksGrad;

    [HarmonyPostfix]
    private static void Postfix(Control card, NCardTrailVfx? __result)
    {
        if (__result is null || card is not NCard nCard)
        {
            return;
        }

        if (nCard.Model?.Owner?.Character is not Character.Mavuika && nCard.Model is not Cards.MavuikaCard)
        {
            return;
        }

        EnsureGradients();

        if (__result.GetNodeOrNull<Line2D>("Trails/OuterTrail") is { } outer)
        {
            outer.Modulate = new Color(1f, 1f, 1f, 0.752941f);
            outer.DefaultColor = new Color(1f, 1f, 1f, 0.752941f);
            outer.Gradient = _outerGrad;
        }

        if (__result.GetNodeOrNull<Line2D>("Trails/InnerTrail") is { } inner)
        {
            inner.Modulate = new Color(0.42f, 0.96f, 0.86f, 0.501961f);
            inner.Gradient = _innerGrad;
        }

        if (__result.GetNodeOrNull<CpuParticles2D>("Sprites/BigSparks") is { } bigSparks)
        {
            bigSparks.ColorRamp = _bigSparksGrad;
        }

        if (__result.GetNodeOrNull<CpuParticles2D>("Sprites/LittleSparks") is { } littleSparks)
        {
            littleSparks.ColorRamp = _littleSparksGrad;
        }

        if (__result.GetNodeOrNull<Sprite2D>("Sprites/Sprite2D2") is { } s2)
        {
            s2.Modulate = new Color(1f, 0.32f, 0.14f, 0.752941f);
        }

        if (__result.GetNodeOrNull<Sprite2D>("Sprites/Sprite2D3") is { } s3)
        {
            s3.Modulate = new Color(0.45f, 0.96f, 0.86f, 0.501961f);
        }
    }

    private static void EnsureGradients()
    {
        if (_outerGrad is not null)
        {
            return;
        }

        _outerGrad = new Gradient
        {
            Offsets = [0f, 0.141431f, 0.522463f, 0.86f, 1f],
            Colors =
            [
                new Color(0f, 0f, 0f, 0f),
                new Color(0.25f, 0.06f, 0.18f, 0.305882f),
                new Color(1f, 0.32f, 0.08f, 1f),
                new Color(1f, 0.68f, 0.14f, 1f),
                new Color(0.85f, 0.95f, 0.82f, 1f),
            ],
        };

        _innerGrad = new Gradient
        {
            Offsets = [0.261231f, 0.647255f, 0.821549f],
            Colors =
            [
                new Color(0f, 0f, 0f, 0f),
                new Color(0.25f, 0.25f, 0.25f, 0.305882f),
                new Color(1f, 1f, 1f, 1f),
            ],
        };

        _bigSparksGrad = new Gradient
        {
            Offsets = [0f, 0.554377f, 0.806366f, 1f],
            Colors =
            [
                new Color(1f, 0.42f, 0.15f, 1f),
                new Color(0.86f, 0.18f, 0.32f, 0.447059f),
                new Color(0.55f, 0.06f, 0.26f, 0.482353f),
                new Color(0.45f, 0.02f, 0.18f, 0f),
            ],
        };

        _littleSparksGrad = new Gradient
        {
            Offsets = [0f, 1f],
            Colors =
            [
                new Color(0.78f, 1f, 0.94f, 1f),
                new Color(1f, 0.84f, 0.32f, 0f),
            ],
        };
    }
}
