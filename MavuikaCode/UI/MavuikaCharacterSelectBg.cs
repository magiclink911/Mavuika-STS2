using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 玛薇卡选人界面背景挂载补丁：
/// 保留 PlaceholderCharacterModel 原生资源路径以防 PreloadManager 预加载报错，
/// 在界面实际实例化角色背景后，将玛薇卡的占位背景无缝替换为纯 C# 动态驰轮车大立绘。
/// </summary>
[HarmonyPatch]
internal static class MavuikaCharacterSelectBgPatch
{
    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
    [HarmonyPostfix]
    private static void OnSelectCharacter(NCharacterSelectScreen __instance, CharacterModel characterModel)
    {
        TryReplaceBackground(__instance, characterModel);
    }

    [HarmonyPatch(typeof(NCharacterSelectScreen), "OnLocalCharacterChangedForRandom")]
    [HarmonyPostfix]
    private static void OnRandomCharacterChanged(NCharacterSelectScreen __instance, CharacterModel characterModel)
    {
        TryReplaceBackground(__instance, characterModel);
    }

    private static void TryReplaceBackground(NCharacterSelectScreen screen, CharacterModel characterModel)
    {
        if (characterModel is not Character.Mavuika)
        {
            return;
        }

        try
        {
            var bgContainer = screen.GetNodeOrNull<Control>("AnimatedBg");
            if (bgContainer is null || bgContainer.GetChildCount() == 0)
            {
                return;
            }

            foreach (var child in bgContainer.GetChildren())
            {
                bgContainer.RemoveChild(child);
                child.QueueFree();
            }

            var customBg = new MavuikaCharacterSelectBg
            {
                Name = $"{characterModel.Id.Entry}_bg",
            };
            bgContainer.AddChild(customBg);
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] failed to attach custom character select background: {e}");
        }
    }
}

/// <summary>
/// 玛薇卡选人界面的全屏动态背景：
/// 严格按实际屏幕视口尺寸定位（避免 AnimatedBg 父容器过大导致裁头切呆毛），
/// 1920x1080 镜像驰轮车海面落日大立绘 + 柔和呼吸微缩放 + 左侧暗霞过渡 + 顺风飘散彩焰火星。
/// </summary>
public partial class MavuikaCharacterSelectBg : Control
{
    private const string BgPath = "res://Mavuika/images/charui/char_select_bg_mavuika.png";

    private TextureRect? _artwork;
    private MavuikaSelectOverlayNode? _overlay;
    private float _time;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = false;

        var tex = GD.Load<Texture2D>(BgPath);
        if (tex is null)
        {
            MainFile.Logger.Info($"[Mavuika] select bg texture missing: {BgPath}");
            return;
        }

        _artwork = new TextureRect
        {
            Name = "MavuikaSelectArtwork",
            Texture = tex,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _artwork.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        AddChild(_artwork);

        _overlay = new MavuikaSelectOverlayNode
        {
            Name = "MavuikaSelectOverlay",
        };
        _overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        AddChild(_overlay);

        SyncToViewport(0f);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        SyncToViewport(_time);
    }

    private void SyncToViewport(float time)
    {
        var vp = GetViewportRect().Size;
        if (vp.X <= 1f || vp.Y <= 1f)
        {
            vp = new Vector2(1920f, 1080f);
        }

        // 原版 AnimatedBg 自带 1.1x 放大，先在自身节点抵消父节点缩放，再按 1:1 真实视口定位完整露出腿部与全貌。
        var parentScale = (GetParent() as Control)?.Scale ?? Vector2.One;
        var invX = 1f / MathF.Max(0.1f, MathF.Abs(parentScale.X));
        var invY = 1f / MathF.Max(0.1f, MathF.Abs(parentScale.Y));
        Scale = new Vector2(invX, invY);
        Size = vp;
        GlobalPosition = Vector2.Zero;

        if (_artwork is not null && GodotObject.IsInstanceValid(_artwork))
        {
            var targetSize = vp * 1.008f;
            _artwork.Size = targetSize;
            _artwork.Position = (vp - targetSize) * 0.5f;
            _artwork.PivotOffset = targetSize * 0.5f;
            var scale = 1.003f + 0.003f * Mathf.Sin(time * 0.42f);
            _artwork.Scale = new Vector2(scale, scale);
        }

        if (_overlay is not null && GodotObject.IsInstanceValid(_overlay))
        {
            _overlay.Position = Vector2.Zero;
            _overlay.Size = vp;
        }
    }
}

/// <summary>
/// 选人界面前景氛围层：左侧轻柔暗霞过渡衬托说明文字，并顺着海风向左上方飘散橙金与薄荷青彩焰火星。
/// </summary>
public partial class MavuikaSelectOverlayNode : Control
{
    private sealed class WindSpark
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Age;
        public float Life;
        public float Size;
        public bool IsCyan;
    }

    private static readonly Color OrangeSpark = new("ff8b38");
    private static readonly Color GoldSpark = new("ffe26c");
    private static readonly Color CyanSpark = new("6cf7e3");

    private readonly List<WindSpark> _sparks = new(28);
    private readonly RandomNumberGenerator _rng = new();
    private float _time;
    private float _spawnAccum;
    private GradientTexture2D? _leftShadeTex;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _rng.Randomize();

        var grad = new Gradient();
        grad.SetColor(0, new Color(0.05f, 0.04f, 0.07f, 0.52f));
        grad.SetColor(1, new Color(0.05f, 0.04f, 0.07f, 0f));
        _leftShadeTex = new GradientTexture2D
        {
            Gradient = grad,
            Width = 128,
            Height = 4,
            FillFrom = Vector2.Zero,
            FillTo = new Vector2(1f, 0f),
        };

        for (var i = 0; i < 16; i++)
        {
            _sparks.Add(CreateSpark(initialRandomProgress: true));
        }
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        _time += dt;

        _spawnAccum += dt * 6.5f;
        while (_spawnAccum >= 1f && _sparks.Count < 24)
        {
            _spawnAccum -= 1f;
            _sparks.Add(CreateSpark(initialRandomProgress: false));
        }

        for (var i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.Age += dt;
            if (s.Age >= s.Life)
            {
                _sparks.RemoveAt(i);
                continue;
            }

            s.Pos += s.Vel * dt;
            s.Pos.Y += Mathf.Sin(_time * 2.8f + i * 0.9f) * 18f * dt;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = Size;
        if (size.X <= 1f || size.Y <= 1f)
        {
            return;
        }

        if (_leftShadeTex is not null)
        {
            DrawTextureRect(_leftShadeTex, new Rect2(0f, 0f, size.X * 0.38f, size.Y), false);
        }

        foreach (var s in _sparks)
        {
            var t = Mathf.Clamp(s.Age / s.Life, 0f, 1f);
            var fade = t < 0.18f ? t / 0.18f : 1f - (t - 0.18f) / 0.82f;
            var alpha = Mathf.Clamp(fade, 0f, 1f) * 0.82f;
            if (alpha <= 0.02f)
            {
                continue;
            }

            var baseCol = s.IsCyan ? CyanSpark : (s.Size > 6.2f ? GoldSpark : OrangeSpark);
            var r = s.Size * (1f - 0.35f * t);

            Vector2[] diamond =
            [
                s.Pos + new Vector2(0f, -r * 1.4f),
                s.Pos + new Vector2(r * 0.7f, 0f),
                s.Pos + new Vector2(0f, r * 1.4f),
                s.Pos + new Vector2(-r * 0.7f, 0f),
            ];
            DrawColoredPolygon(diamond, new Color(baseCol.R, baseCol.G, baseCol.B, alpha));
        }
    }

    private WindSpark CreateSpark(bool initialRandomProgress)
    {
        var w = Size.X > 10f ? Size.X : 1920f;
        var h = Size.Y > 10f ? Size.Y : 1080f;
        var life = _rng.RandfRange(2.4f, 4.2f);
        var spawnX = _rng.RandfRange(w * 0.35f, w * 0.96f);
        var spawnY = _rng.RandfRange(h * 0.25f, h * 0.95f);
        var vel = new Vector2(-_rng.RandfRange(85f, 165f), -_rng.RandfRange(35f, 85f));
        var age = initialRandomProgress ? _rng.RandfRange(0f, life * 0.8f) : 0f;

        return new WindSpark
        {
            Pos = new Vector2(spawnX, spawnY) + vel * age,
            Vel = vel,
            Age = age,
            Life = life,
            Size = _rng.RandfRange(3.8f, 7.6f),
            IsCyan = _rng.Randf() < 0.30f,
        };
    }
}
