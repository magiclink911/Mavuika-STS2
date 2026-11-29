using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 替换休息营火与商店界面中的玛薇卡占位骷髅立绘，并补偿各房间场景容器的原始缩放与坐姿/站姿锚点。
/// </summary>
[HarmonyPatch]
internal static class MavuikaRoomVisualsPatch
{
    private const string AltSpritePath = "res://Mavuika/images/charui/mavuika_alt_a3.png";
    private const string RestSpritePath = "res://Mavuika/images/charui/mavuika_rest.png";
    private const string RestSpriteName = "MavuikaRestSprite";
    private const string MerchantSpriteName = "MavuikaMerchantSprite";

    private const float MerchantTargetHeight = 530f;
    private const float RestSeatedLocalHeight = 760f;
    private const float RestFallbackLocalHeight = 780f;

    private static readonly FieldInfo? MerchantPlayersField =
        AccessTools.Field(typeof(NMerchantRoom), "_players");

    [HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready))]
    [HarmonyPostfix]
    private static void RestCharacterReadyPostfix(NRestSiteCharacter __instance)
    {
        if (__instance.Player?.Character is not Character.Mavuika)
        {
            return;
        }

        HideSpineChildren(__instance);

        var hasSeatedSprite = ResourceLoader.Exists(RestSpritePath);
        var path = hasSeatedSprite ? RestSpritePath : AltSpritePath;
        var targetHeight = hasSeatedSprite ? RestSeatedLocalHeight : RestFallbackLocalHeight;
        var position = hasSeatedSprite ? new Vector2(18f, -24f) : new Vector2(10f, 180f);

        EnsureSprite(
            __instance,
            RestSpriteName,
            path,
            targetHeight,
            centerOffset: hasSeatedSprite,
            position,
            new Color(1.06f, 0.96f, 0.86f));
    }

    [HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter.FlipX))]
    [HarmonyPostfix]
    private static void RestCharacterFlipXPostfix(NRestSiteCharacter __instance)
    {
        var sprite = __instance.GetNodeOrNull<Sprite2D>(RestSpriteName);
        if (sprite is not null)
        {
            sprite.Scale = new Vector2(-sprite.Scale.X, sprite.Scale.Y);
            sprite.Position = new Vector2(-sprite.Position.X, sprite.Position.Y);
        }
    }

    [HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter.HideFlameGlow))]
    [HarmonyPostfix]
    private static void RestCharacterHideFlameGlowPostfix(NRestSiteCharacter __instance)
    {
        var sprite = __instance.GetNodeOrNull<Sprite2D>(RestSpriteName);
        if (sprite is not null)
        {
            sprite.Modulate = Colors.White;
        }
    }

    [HarmonyPatch(typeof(NMerchantRoom), "AfterRoomIsLoaded")]
    [HarmonyPostfix]
    private static void MerchantRoomAfterLoadedPostfix(NMerchantRoom __instance)
    {
        if (MerchantPlayersField?.GetValue(__instance) is not IReadOnlyList<Player> players)
        {
            return;
        }

        var visuals = __instance.PlayerVisuals;
        var count = Math.Min(players.Count, visuals.Count);
        for (var i = 0; i < count; i++)
        {
            if (players[i].Character is not Character.Mavuika)
            {
                continue;
            }

            var visual = visuals[i];
            HideSpineChildren(visual);
            EnsureSprite(
                visual,
                MerchantSpriteName,
                AltSpritePath,
                MerchantTargetHeight,
                centerOffset: false,
                new Vector2(12f, 22f),
                Colors.White);
        }
    }

    private static void HideSpineChildren(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            if (child is CanvasItem item && child.GetClass() == "SpineSprite")
            {
                item.Visible = false;
            }
        }
    }

    private static void EnsureSprite(
        Node parent,
        string spriteName,
        string texturePath,
        float targetHeight,
        bool centerOffset,
        Vector2 position,
        Color modulate)
    {
        if (parent.GetNodeOrNull<Sprite2D>(spriteName) is not null)
        {
            return;
        }

        var texture = GD.Load<Texture2D>(texturePath);
        if (texture is null)
        {
            return;
        }

        var texSize = texture.GetSize();
        var scale = targetHeight / MathF.Max(1f, texSize.Y);
        var sprite = new Sprite2D
        {
            Name = spriteName,
            Texture = texture,
            Centered = true,
            Offset = centerOffset ? Vector2.Zero : new Vector2(0f, -texSize.Y * 0.5f),
            Position = position,
            Scale = new Vector2(scale, scale),
            Modulate = modulate,
        };
        parent.AddChild(sprite);
    }
}
