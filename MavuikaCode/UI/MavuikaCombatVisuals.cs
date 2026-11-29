using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 玛薇卡战斗立绘视觉节点与程序动效工厂：
/// 以透明静态立绘为基础，提供柔和待机呼吸、Attack/Cast/Hit/Dead/Revive 程序动画，
/// 以及夜魂 > 0 时脚底与背后的立体彩焰光环、气浪和三层发光上升火星。
/// </summary>
public static class MavuikaCombatVisuals
{
    private const string CombatSpritePath = "res://Mavuika/images/charui/mavuika_combat.png";
    private const string BlessedCombatSpritePath = "res://Mavuika/images/charui/mavuika_combat_blessed.png";
    private const float DisplayHeight = 350f;

    public static NCreatureVisuals? Create()
    {
        try
        {
            var tex = GD.Load<Texture2D>(CombatSpritePath);
            if (tex is null)
            {
                MainFile.Logger.Info($"[Mavuika] combat sprite not found at {CombatSpritePath}");
                return null;
            }

            var texSize = tex.GetSize();
            var safeHeight = MathF.Max(texSize.Y, 1f);
            var spriteScale = DisplayHeight / safeHeight;
            var displayWidth = texSize.X * spriteScale;

            var visualsRoot = new NCreatureVisuals { Name = "MavuikaVisuals" };

            // 1. %FormVfx（置于 index 0，保持与原版及 BaseLib NCreatureVisualsFactory 一致）
            var formVfx = new Control
            {
                Position = Vector2.Zero,
                Size = Vector2.Zero,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            AddUnique(visualsRoot, formVfx, "FormVfx");

            // 2. %Bounds（点击、描边与意图锚点参考框，底边中点在 (0, 0)）
            var boundsW = MathF.Max(displayWidth * 0.9f, 220f);
            var boundsH = DisplayHeight * 1.02f;
            var bounds = new Control
            {
                Size = new Vector2(boundsW, boundsH),
                Position = new Vector2(-boundsW * 0.5f, -boundsH),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            AddUnique(visualsRoot, bounds, "Bounds");

            // 3. %Visuals -> AnimPivot（AnimationPlayer 驱动）-> BackAura + BreathPivot（柔和呼吸）-> Sprite + 前景立体火星
            var visualsNode = new Node2D { Position = Vector2.Zero };
            AddUnique(visualsRoot, visualsNode, "Visuals");

            var animPivot = new Node2D { Name = "AnimPivot", Position = Vector2.Zero };
            visualsNode.AddChild(animPivot);
            animPivot.Owner = visualsRoot;

            var backAura = new MavuikaCombatBackAura
            {
                Name = "CombatBackAura",
                ZIndex = -1,
            };
            animPivot.AddChild(backAura);
            backAura.Owner = visualsRoot;

            var breathPivot = new Node2D { Name = "BreathPivot", Position = Vector2.Zero };
            animPivot.AddChild(breathPivot);
            breathPivot.Owner = visualsRoot;

            var sprite = new Sprite2D
            {
                Name = "Sprite",
                Texture = tex,
                Centered = true,
                Offset = new Vector2(0f, -texSize.Y * 0.5f),
                Position = Vector2.Zero,
                Scale = Vector2.One * spriteScale,
            };
            breathPivot.AddChild(sprite);
            sprite.Owner = visualsRoot;

            Sprite2D? blessedSprite = null;
            if (ResourceLoader.Exists(BlessedCombatSpritePath))
            {
                var blessedTex = GD.Load<Texture2D>(BlessedCombatSpritePath);
                if (blessedTex is not null)
                {
                    var blessedSize = blessedTex.GetSize();
                    blessedSprite = new Sprite2D
                    {
                        Name = "BlessedSprite",
                        Texture = blessedTex,
                        Centered = true,
                        Offset = new Vector2(0f, -blessedSize.Y * 0.5f),
                        Position = Vector2.Zero,
                        Scale = Vector2.One * spriteScale,
                        Visible = false,
                        Modulate = new Color(1f, 1f, 1f, 0f),
                    };
                    breathPivot.AddChild(blessedSprite);
                    blessedSprite.Owner = visualsRoot;
                }
            }

            // 4. 关键 Marker2D 锚点
            var centerPos = new Marker2D { Position = new Vector2(0f, -DisplayHeight * 0.52f) };
            AddUnique(visualsRoot, centerPos, "CenterPos");

            var intentPos = new Marker2D { Position = new Vector2(0f, -DisplayHeight - 55f) };
            AddUnique(visualsRoot, intentPos, "IntentPos");

            var orbPos = new Marker2D { Position = new Vector2(0f, -DisplayHeight * 0.72f) };
            AddUnique(visualsRoot, orbPos, "OrbPos");

            var talkPos = new Marker2D { Position = new Vector2(displayWidth * 0.30f, -DisplayHeight * 0.85f) };
            AddUnique(visualsRoot, talkPos, "TalkPos");

            // 5. AnimationPlayer（供 BaseLib CustomAnimationPatch 自动转发 Attack / Cast / Hit / Dead / Revive）
            var animPlayer = BuildAnimationPlayer();
            visualsRoot.AddChild(animPlayer);
            animPlayer.Owner = visualsRoot;

            backAura.Bind(visualsRoot, animPlayer, displayWidth, DisplayHeight);

            // 6. 柔和呼吸待机 + 双发色平滑切换 + 无拖尾微粒彩焰星火控制节点
            var fxNode = new MavuikaCombatEffectNode
            {
                Name = "CombatFx",
                ZIndex = 2,
            };
            fxNode.Bind(visualsRoot, breathPivot, sprite, blessedSprite, animPlayer, displayWidth, DisplayHeight);
            animPivot.AddChild(fxNode);
            fxNode.Owner = visualsRoot;

            return visualsRoot;
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] failed to create MavuikaCombatVisuals: {e}");
            return null;
        }
    }

    private static void AddUnique(Node ownerRoot, Node child, string name)
    {
        child.Name = name;
        ownerRoot.AddChild(child);
        child.Owner = ownerRoot;
        child.UniqueNameInOwner = true;
    }

    private static AnimationPlayer BuildAnimationPlayer()
    {
        var player = new AnimationPlayer
        {
            Name = "AnimationPlayer",
            RootNode = new NodePath(".."),
        };

        var library = new AnimationLibrary();
        const string pathPos = "Visuals/AnimPivot:position";
        const string pathRot = "Visuals/AnimPivot:rotation";
        const string pathMod = "Visuals/AnimPivot:modulate";

        var attack = CreateAnim(0.36f);
        AddTrack(attack, pathPos,
            (0.00f, new Vector2(0f, 0f)),
            (0.06f, new Vector2(-12f, 2f)),
            (0.14f, new Vector2(54f, -6f)),
            (0.24f, new Vector2(20f, -2f)),
            (0.36f, new Vector2(0f, 0f)));
        AddTrack(attack, pathRot,
            (0.00f, 0f),
            (0.06f, -0.04f),
            (0.14f, 0.08f),
            (0.36f, 0f));
        AddTrack(attack, pathMod,
            (0.00f, Colors.White),
            (0.13f, new Color(1.24f, 1.08f, 0.90f, 1f)),
            (0.36f, Colors.White));
        library.AddAnimation("Attack", attack);

        var cast = CreateAnim(0.42f);
        AddTrack(cast, pathPos,
            (0.00f, new Vector2(0f, 0f)),
            (0.15f, new Vector2(4f, -15f)),
            (0.30f, new Vector2(2f, -6f)),
            (0.42f, new Vector2(0f, 0f)));
        AddTrack(cast, pathRot,
            (0.00f, 0f),
            (0.15f, -0.03f),
            (0.42f, 0f));
        AddTrack(cast, pathMod,
            (0.00f, Colors.White),
            (0.16f, new Color(1.12f, 1.32f, 1.26f, 1f)),
            (0.42f, Colors.White));
        library.AddAnimation("Cast", cast);

        var hit = CreateAnim(0.30f);
        AddTrack(hit, pathPos,
            (0.00f, new Vector2(0f, 0f)),
            (0.05f, new Vector2(-22f, 0f)),
            (0.11f, new Vector2(8f, 0f)),
            (0.17f, new Vector2(-9f, 0f)),
            (0.30f, new Vector2(0f, 0f)));
        AddTrack(hit, pathRot,
            (0.00f, 0f),
            (0.06f, -0.05f),
            (0.14f, 0.03f),
            (0.30f, 0f));
        AddTrack(hit, pathMod,
            (0.00f, Colors.White),
            (0.06f, new Color(1.48f, 0.62f, 0.62f, 1f)),
            (0.30f, Colors.White));
        library.AddAnimation("Hit", hit);
        library.AddAnimation("Hurt", (Animation)hit.Duplicate());

        var dead = CreateAnim(0.85f);
        AddTrack(dead, pathPos,
            (0.00f, new Vector2(0f, 0f)),
            (0.25f, new Vector2(-12f, 10f)),
            (0.85f, new Vector2(-20f, 36f)));
        AddTrack(dead, pathRot,
            (0.00f, 0f),
            (0.30f, -0.08f),
            (0.85f, -0.15f));
        AddTrack(dead, pathMod,
            (0.00f, Colors.White),
            (0.35f, new Color(0.82f, 0.68f, 0.65f, 0.72f)),
            (0.85f, new Color(0.45f, 0.40f, 0.40f, 0.12f)));
        library.AddAnimation("Dead", dead);
        library.AddAnimation("Die", (Animation)dead.Duplicate());

        var revive = CreateAnim(0.40f);
        AddTrack(revive, pathPos,
            (0.00f, new Vector2(-14f, 20f)),
            (0.40f, new Vector2(0f, 0f)));
        AddTrack(revive, pathRot,
            (0.00f, -0.10f),
            (0.40f, 0f));
        AddTrack(revive, pathMod,
            (0.00f, new Color(0.55f, 0.50f, 0.50f, 0.35f)),
            (0.40f, Colors.White));
        library.AddAnimation("Revive", revive);

        player.AddAnimationLibrary("", library);
        return player;
    }

    private static Animation CreateAnim(float length) => new()
    {
        Length = length,
        LoopMode = Animation.LoopModeEnum.None,
    };

    private static void AddTrack<[MustBeVariant] T>(Animation anim, string propertyPath, params (float Time, T Value)[] keys)
        where T : notnull
    {
        var trackIdx = anim.AddTrack(Animation.TrackType.Value);
        anim.TrackSetPath(trackIdx, propertyPath);
        anim.ValueTrackSetUpdateMode(trackIdx, Animation.UpdateMode.Continuous);
        foreach (var (time, value) in keys)
        {
            anim.TrackInsertKey(trackIdx, time, Variant.From(value));
        }
    }

    internal static Player? ResolveOwnerPlayer(Node? visualsRoot, ref Player? cached)
    {
        if (cached is not null)
        {
            return cached;
        }

        var cur = visualsRoot;
        while (cur is not null)
        {
            if (cur is NCreature creature && creature.Entity?.Player is { } player)
            {
                cached = player;
                return player;
            }
            cur = cur.GetParent();
        }

        return null;
    }
}

/// <summary>
/// 人物背后与脚底的立体夜魂光环：脚下双色椭圆光环、旋转薄荷青流光弧、5 股摇曳彩焰气浪与进/退加持冲击环。
/// </summary>
public partial class MavuikaCombatBackAura : Node2D
{
    private static readonly Color CoralFlame = new("ff6824");
    private static readonly Color GoldFlame = new("ffd854");
    private static readonly Color CyanFlame = new("6cf7e3");

    private Node? _visualsRoot;
    private AnimationPlayer? _animPlayer;
    private Player? _cachedPlayer;
    private float _width = 220f;
    private float _height = 350f;
    private float _time;
    private float _auraAlpha;
    private float _intensity;
    private float _enterShock;
    private float _exitFade;
    private int _prevNightsoul = -1;

    public void Bind(Node visualsRoot, AnimationPlayer animPlayer, float width, float height)
    {
        _visualsRoot = visualsRoot;
        _animPlayer = animPlayer;
        _width = MathF.Max(width, 180f);
        _height = height;
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        _time += dt;

        var isDead = _animPlayer is not null
            && GodotObject.IsInstanceValid(_animPlayer)
            && _animPlayer.IsPlaying()
            && (_animPlayer.CurrentAnimation == "Dead" || _animPlayer.CurrentAnimation == "Die");

        var player = MavuikaCombatVisuals.ResolveOwnerPlayer(_visualsRoot, ref _cachedPlayer);
        var current = player is null || isDead ? 0 : Nightsoul.Get(player);
        var max = player is null ? MainFile.NightsoulMax : Nightsoul.GetMax(player);

        if (_prevNightsoul <= 0 && current > 0)
        {
            _enterShock = 1.0f;
            _exitFade = 0f;
        }
        else if (_prevNightsoul > 0 && current <= 0)
        {
            _exitFade = 1.0f;
            _enterShock = 0f;
        }
        _prevNightsoul = current;

        _enterShock = Mathf.Max(0f, _enterShock - dt / 0.65f);
        _exitFade = Mathf.Max(0f, _exitFade - dt / 0.60f);

        var targetAlpha = current > 0 ? 1f : 0f;
        _auraAlpha = Mathf.Lerp(_auraAlpha, targetAlpha, Mathf.Clamp(dt * 8f, 0f, 1f));
        var targetInt = current > 0 ? Mathf.Lerp(0.48f, 1.0f, Mathf.Sqrt(Mathf.Clamp(current / MathF.Max(max, 20f), 0f, 1f))) : 0f;
        _intensity = Mathf.Lerp(_intensity, targetInt, Mathf.Clamp(dt * 6f, 0f, 1f));

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_auraAlpha <= 0.01f && _enterShock <= 0.01f && _exitFade <= 0.01f)
        {
            return;
        }

        var rx = _width * 0.56f;
        var ry = 26f;

        if (_auraAlpha > 0.01f)
        {
            var pulse = 1f + 0.04f * Mathf.Sin(_time * 4.2f);
            var str = _auraAlpha * _intensity;

            // 1) 背后 5 股摇曳半透明立体彩焰气浪
            for (var i = 0; i < 5; i++)
            {
                var xRatio = (i - 2) * 0.42f;
                var baseX = xRatio * _width * 0.36f;
                var w = _width * (0.14f - MathF.Abs(xRatio) * 0.03f);
                var h = _height * (0.62f + 0.24f * str - MathF.Abs(xRatio) * 0.14f)
                    * (0.92f + 0.08f * Mathf.Sin(_time * 5.2f + i * 1.4f));
                var sway = Mathf.Sin(_time * 4.4f + i * 1.7f) * 18f;
                var col = i == 1 || i == 3 ? CyanFlame : (i == 2 ? GoldFlame : CoralFlame);
                var a = str * (i == 2 ? 0.22f : 0.16f);

                Vector2[] plume =
                [
                    new Vector2(baseX - w, -4f),
                    new Vector2(baseX - w * 0.45f + sway * 0.5f, -h * 0.55f),
                    new Vector2(baseX + sway, -h),
                    new Vector2(baseX + w * 0.45f + sway * 0.5f, -h * 0.55f),
                    new Vector2(baseX + w, -4f),
                ];
                DrawColoredPolygon(plume, new Color(col.R, col.G, col.B, a));
            }

            // 2) 脚底双色椭圆光阵（透视压扁圆，立体站在阵眼上）
            DrawEllipseRing(Vector2.Zero, rx * pulse * 1.12f, ry * pulse * 1.12f,
                new Color(CoralFlame.R, CoralFlame.G, CoralFlame.B, 0.32f * str), 5f);
            DrawEllipseFill(Vector2.Zero, rx * pulse * 0.95f, ry * pulse * 0.95f,
                new Color(GoldFlame.R, GoldFlame.G, GoldFlame.B, 0.16f * str));
            DrawEllipseRing(Vector2.Zero, rx * pulse * 0.86f, ry * pulse * 0.86f,
                new Color(GoldFlame.R, GoldFlame.G, GoldFlame.B, 0.55f * str), 2.5f);

            // 3) 脚底绕圈旋转的两段薄荷青流光弧线
            DrawEllipseArc(Vector2.Zero, rx * pulse * 1.02f, ry * pulse * 1.02f,
                _time * 2.1f, _time * 2.1f + 1.45f,
                new Color(CyanFlame.R, CyanFlame.G, CyanFlame.B, 0.78f * str), 3.2f);
            DrawEllipseArc(Vector2.Zero, rx * pulse * 1.02f, ry * pulse * 1.02f,
                _time * 2.1f + Mathf.Pi, _time * 2.1f + Mathf.Pi + 1.45f,
                new Color(CyanFlame.R, CyanFlame.G, CyanFlame.B, 0.78f * str), 3.2f);
        }

        // 4) 进入加持：脚底向外扩散双色爆发光环
        if (_enterShock > 0.01f)
        {
            var prog = 1f - _enterShock;
            var s = 1f + prog * 1.35f;
            DrawEllipseRing(Vector2.Zero, rx * s, ry * s,
                new Color(CyanFlame.R, CyanFlame.G, CyanFlame.B, _enterShock * 0.85f), 5.5f * _enterShock + 1.5f);
            DrawEllipseRing(Vector2.Zero, rx * s * 0.82f, ry * s * 0.82f,
                new Color(GoldFlame.R, GoldFlame.G, GoldFlame.B, _enterShock * 0.80f), 4f * _enterShock + 1f);
        }

        // 5) 退出加持：脚底向内收缩熄灭暗环
        if (_exitFade > 0.01f)
        {
            var s = 0.35f + _exitFade * 0.85f;
            DrawEllipseRing(Vector2.Zero, rx * s, ry * s,
                new Color(CoralFlame.R, CoralFlame.G * 0.6f, CoralFlame.B * 0.5f, _exitFade * 0.72f), 4.0f);
        }
    }

    private void DrawEllipseFill(Vector2 center, float rx, float ry, Color col)
    {
        const int seg = 32;
        var pts = new Vector2[seg];
        for (var i = 0; i < seg; i++)
        {
            var a = i * Mathf.Tau / seg;
            pts[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }
        DrawColoredPolygon(pts, col);
    }

    private void DrawEllipseRing(Vector2 center, float rx, float ry, Color col, float width)
    {
        const int seg = 36;
        var pts = new Vector2[seg + 1];
        for (var i = 0; i <= seg; i++)
        {
            var a = i * Mathf.Tau / seg;
            pts[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }
        DrawPolyline(pts, col, width, true);
    }

    private void DrawEllipseArc(Vector2 center, float rx, float ry, float a0, float a1, Color col, float width)
    {
        const int seg = 16;
        var pts = new Vector2[seg + 1];
        for (var i = 0; i <= seg; i++)
        {
            var a = Mathf.Lerp(a0, a1, i / (float)seg);
            pts[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }
        DrawPolyline(pts, col, width, true);
    }
}

/// <summary>
/// 驱动玛薇卡温柔战斗待机呼吸，并在身周绘制无拖尾的小巧彩焰微粒星火。
/// </summary>
public partial class MavuikaCombatEffectNode : Node2D
{
    private sealed class Ember
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Age;
        public float Life;
        public float Size;
        public int Kind; // 0=橙, 1=金, 2=青, 3=余烬
    }

    private static readonly Color OrangeEmber = new("ff822e");
    private static readonly Color GoldEmber = new("ffe26c");
    private static readonly Color CyanEmber = new("6cf7e3");
    private static readonly Color CoreWhite = new("fff8dc");
    private static readonly Color DimEmber = new("b8381d");

    private Node? _visualsRoot;
    private Node2D? _breathPivot;
    private Sprite2D? _normalSprite;
    private Sprite2D? _blessedSprite;
    private AnimationPlayer? _animPlayer;
    private float _spreadWidth = 220f;
    private float _spriteHeight = 350f;
    private float _time;
    private float _spawnAccum;
    private float _blessedAlpha;
    private float _hairIgniteFlash;
    private bool _initializedHairState;
    private int _prevNightsoul = -1;
    private Player? _cachedPlayer;
    private readonly List<Ember> _embers = new(48);
    private readonly RandomNumberGenerator _rng = new();

    public void Bind(
        Node visualsRoot,
        Node2D breathPivot,
        Sprite2D normalSprite,
        Sprite2D? blessedSprite,
        AnimationPlayer animPlayer,
        float width,
        float height)
    {
        _visualsRoot = visualsRoot;
        _breathPivot = breathPivot;
        _normalSprite = normalSprite;
        _blessedSprite = blessedSprite;
        _animPlayer = animPlayer;
        _spreadWidth = MathF.Max(width, 180f);
        _spriteHeight = height;
        _rng.Randomize();
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        _time += dt;

        var isDeadAnim = _animPlayer is not null
            && GodotObject.IsInstanceValid(_animPlayer)
            && _animPlayer.IsPlaying()
            && (_animPlayer.CurrentAnimation == "Dead" || _animPlayer.CurrentAnimation == "Die");

        if (_breathPivot is not null && GodotObject.IsInstanceValid(_breathPivot))
        {
            if (isDeadAnim)
            {
                _breathPivot.Scale = Vector2.One;
            }
            else
            {
                // 柔和细腻的呼吸幅度和缓节奏
                var breath = Mathf.Sin(_time * 1.85f);
                _breathPivot.Scale = new Vector2(1f - 0.0035f * breath, 1f + 0.0065f * breath);
            }
        }

        var player = MavuikaCombatVisuals.ResolveOwnerPlayer(_visualsRoot, ref _cachedPlayer);
        var nightsoul = player is null || isDeadAnim ? 0 : Nightsoul.Get(player);

        if (!_initializedHairState)
        {
            _initializedHairState = true;
            if (nightsoul > 0 && !isDeadAnim)
            {
                _hairIgniteFlash = 0.7f;
            }
        }
        else if (_prevNightsoul <= 0 && nightsoul > 0 && !isDeadAnim)
        {
            _hairIgniteFlash = 1.0f;
        }

        _hairIgniteFlash = Mathf.Max(0f, _hairIgniteFlash - dt / 0.32f);
        var isBlessed = !isDeadAnim && nightsoul > 0;
        var targetHairAlpha = isBlessed ? 1f : 0f;
        var hairRate = isBlessed ? 8.5f : 5.5f;
        _blessedAlpha = Mathf.Lerp(_blessedAlpha, targetHairAlpha, Mathf.Clamp(dt * hairRate, 0f, 1f));
        if (_blessedAlpha > 0.99f)
        {
            _blessedAlpha = 1f;
        }
        else if (_blessedAlpha < 0.01f)
        {
            _blessedAlpha = 0f;
        }

        if (_blessedSprite is not null && GodotObject.IsInstanceValid(_blessedSprite))
        {
            _blessedSprite.Visible = _blessedAlpha > 0.01f;
            _blessedSprite.Modulate = new Color(
                1f + 0.32f * _hairIgniteFlash,
                1f + 0.25f * _hairIgniteFlash,
                1f + 0.14f * _hairIgniteFlash,
                _blessedAlpha);
        }

        if (_normalSprite is not null && GodotObject.IsInstanceValid(_normalSprite))
        {
            var normalAlpha = _blessedAlpha >= 0.99f ? 0f : 1f;
            _normalSprite.Visible = normalAlpha > 0f;
            _normalSprite.Modulate = new Color(1f, 1f, 1f, normalAlpha);
        }

        if (_prevNightsoul <= 0 && nightsoul > 0 && !isDeadAnim)
        {
            // 进入夜魂加持瞬间爆发 22 颗立体亮火星
            for (var i = 0; i < 22 && _embers.Count < 48; i++)
            {
                SpawnEmber(burst: true);
            }
        }
        else if (_prevNightsoul > 0 && nightsoul <= 0)
        {
            // 退出夜魂加持：残留火星转为暗橙缓缓下坠余烬
            foreach (var e in _embers)
            {
                e.Kind = 3;
                e.Vel = new Vector2(e.Vel.X * 0.4f, _rng.RandfRange(12f, 40f));
            }
        }
        _prevNightsoul = nightsoul;

        if (!isDeadAnim && nightsoul > 0)
        {
            var rate = Mathf.Lerp(10f, 24f, MathF.Min(nightsoul / 60f, 1f));
            _spawnAccum += dt * rate;
            while (_spawnAccum >= 1f && _embers.Count < 44)
            {
                _spawnAccum -= 1f;
                SpawnEmber(burst: false);
            }
        }

        for (var i = _embers.Count - 1; i >= 0; i--)
        {
            var e = _embers[i];
            e.Age += dt;
            if (e.Age >= e.Life)
            {
                _embers.RemoveAt(i);
                continue;
            }

            e.Pos += e.Vel * dt;
            e.Pos.X += Mathf.Sin(_time * 5.6f + i * 1.3f) * 20f * dt;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var e in _embers)
        {
            var t = Mathf.Clamp(e.Age / e.Life, 0f, 1f);
            var fade = t < 0.16f ? t / 0.16f : 1f - (t - 0.16f) / 0.84f;
            var alpha = Mathf.Clamp(fade, 0f, 1f);
            if (alpha <= 0.02f)
            {
                continue;
            }

            var baseCol = e.Kind switch
            {
                1 => GoldEmber,
                2 => CyanEmber,
                3 => DimEmber,
                _ => OrangeEmber,
            };
            var s = e.Size * (1f - 0.30f * t);

            // 1) 外层紧凑柔光圆
            DrawCircle(e.Pos, s * 1.15f, new Color(baseCol.R, baseCol.G, baseCol.B, alpha * 0.24f));

            // 2) 小巧匀称的四角微星菱点（无拖尾）
            Vector2[] outer =
            [
                e.Pos + new Vector2(0f, -s * 1.05f),
                e.Pos + new Vector2(s * 0.85f, 0f),
                e.Pos + new Vector2(0f, s * 1.05f),
                e.Pos + new Vector2(-s * 0.85f, 0f),
            ];
            DrawColoredPolygon(outer, new Color(baseCol.R, baseCol.G, baseCol.B, alpha * 0.92f));

            if (e.Kind != 3)
            {
                // 3) 紧凑白金核心亮芯
                DrawCircle(e.Pos, s * 0.36f, new Color(CoreWhite.R, CoreWhite.G, CoreWhite.B, alpha * 0.95f));
            }
        }
    }

    private void SpawnEmber(bool burst)
    {
        var halfW = _spreadWidth * (burst ? 0.56f : 0.48f);
        var spawnY = burst
            ? _rng.RandfRange(-_spriteHeight * 0.55f, 0f)
            : _rng.RandfRange(-_spriteHeight * 0.30f, -4f);
        var pos = new Vector2(_rng.RandfRange(-halfW, halfW), spawnY);
        var speedY = burst ? -_rng.RandfRange(85f, 155f) : -_rng.RandfRange(48f, 95f);

        _embers.Add(new Ember
        {
            Pos = pos,
            Vel = new Vector2(_rng.RandfRange(-28f, 34f), speedY),
            Age = 0f,
            Life = burst ? _rng.RandfRange(0.75f, 1.30f) : _rng.RandfRange(0.95f, 1.65f),
            Size = burst ? _rng.RandfRange(2.3f, 3.8f) : _rng.RandfRange(1.8f, 3.2f),
            Kind = _rng.Randf() < 0.36f ? 2 : (_rng.Randf() < 0.52f ? 1 : 0),
        });
    }
}
