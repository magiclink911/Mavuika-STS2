using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 战斗全屏夜魂边缘彩焰特效：
/// 1. 夜魂加持中（>0）：屏幕四边持续流动的暖金/珊瑚橙 + 薄荷青双色彩焰边框光晕与游离火星；
/// 2. 进入夜魂加持瞬间（0 -> >0）：四边猛然泛起明亮双色彩焰冲击波扫向画面边缘并爆出一圈火星；
/// 3. 退出夜魂加持瞬间（>0 -> 0）：四边闪起一道深赤橙/暗青余烬收缩光环并飘落熄灭微粒，提醒加持结束。
/// </summary>
public partial class NightsoulScreenVfx : Control
{
    private sealed class EdgeSpark
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Age;
        public float Life;
        public float Size;
        public int Kind; // 0=橙金, 1=亮金, 2=薄荷青, 3=熄灭暗橙
    }

    private const string EdgeShaderCode = """
shader_type canvas_item;

uniform float time_sec = 0.0;
uniform float active_strength = 0.0;
uniform float enter_pulse = 0.0;
uniform float exit_pulse = 0.0;

void fragment() {
    vec2 uv = UV;
    // 到最近屏幕四边的归一化距离（中心 0.5，四边 0.0）
    float edge_x = min(uv.x, 1.0 - uv.x);
    float edge_y = min(uv.y, 1.0 - uv.y);
    float dist = min(edge_x * 1.45, edge_y);

    // 环绕周长相位，驱动彩焰波纹沿四边流动
    float angle = atan(uv.y - 0.5, uv.x - 0.5);
    float wave1 = 0.5 + 0.5 * sin(angle * 5.0 - time_sec * 2.2 + dist * 16.0);
    float wave2 = 0.5 + 0.5 * cos(angle * 3.0 + time_sec * 1.7 - dist * 10.0);

    vec3 coral  = vec3(1.00, 0.40, 0.16);
    vec3 gold   = vec3(1.00, 0.84, 0.34);
    vec3 cyan   = vec3(0.42, 0.97, 0.89);
    vec3 ember  = vec3(0.88, 0.24, 0.12);

    // 常驻加持边缘宽度随强度变化（只在最外 12%~16% 区域发光，中间绝不挡牌）
    float active_reach = mix(0.08, 0.17, active_strength);
    float glow_band = smoothstep(active_reach, 0.0, dist);
    float rim_hot = smoothstep(0.055, 0.0, dist);
    float active_alpha = active_strength * (glow_band * (0.20 + 0.18 * wave1) + rim_hot * (0.24 + 0.18 * wave2));

    vec3 active_col = mix(coral, gold, wave1 * 0.72);
    active_col = mix(active_col, cyan, smoothstep(0.58, 0.96, wave2) * (0.48 + 0.35 * rim_hot));

    // 进入夜魂加持冲击波：一道高亮环从贴边向内侧 0.24 处急速扫过并渐隐
    float enter_prog = 1.0 - enter_pulse;
    float enter_front = mix(0.0, 0.24, enter_prog);
    float enter_ring = exp(-pow((dist - enter_front) / 0.055, 2.0)) * enter_pulse;
    float enter_edge = smoothstep(0.14, 0.0, dist) * enter_pulse;
    float enter_alpha = enter_edge * 0.45 + enter_ring * 0.58;
    vec3 enter_col = mix(gold, cyan, 0.42 + 0.45 * wave1);

    // 退出夜魂加持收束波：深赤橙与暗青余烬光环向最外缘收缩退散
    float exit_prog = 1.0 - exit_pulse;
    float exit_front = mix(0.19, -0.02, exit_prog);
    float exit_ring = exp(-pow((dist - exit_front) / 0.05, 2.0)) * exit_pulse;
    float exit_edge = smoothstep(0.12, 0.0, dist) * exit_pulse;
    float exit_alpha = exit_edge * 0.38 + exit_ring * 0.46;
    vec3 exit_col = mix(ember, cyan * 0.75, 0.25 * wave2);

    float total_alpha = clamp(active_alpha + enter_alpha + exit_alpha, 0.0, 0.86);
    float weight_sum = max(active_alpha + enter_alpha + exit_alpha, 0.0001);
    vec3 final_col = (active_col * active_alpha + enter_col * enter_alpha + exit_col * exit_alpha) / weight_sum;

    COLOR = vec4(final_col, total_alpha);
}
""";

    private static readonly Color OrangeCol = new("ff7d30");
    private static readonly Color GoldCol = new("ffe26c");
    private static readonly Color CyanCol = new("6cf7e3");
    private static readonly Color DimEmberCol = new("c83a1e");

    private Player? _player;
    private ColorRect? _edgeRect;
    private ShaderMaterial? _edgeMat;
    private int _prevNightsoul = -1;
    private float _time;
    private float _activeStrength;
    private float _enterPulse;
    private float _exitPulse;
    private float _spawnAccum;
    private readonly List<EdgeSpark> _sparks = new(64);
    private readonly RandomNumberGenerator _rng = new();

    public NightsoulScreenVfx Setup(Player player)
    {
        _player = player;
        _rng.Randomize();
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 40;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var shader = new Shader { Code = EdgeShaderCode };
        _edgeMat = new ShaderMaterial { Shader = shader };
        _edgeRect = new ColorRect
        {
            Name = "NightsoulEdgeGlow",
            Material = _edgeMat,
            Color = Colors.White,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _edgeRect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_edgeRect);

        var cur = IsInLiveCombat() ? Nightsoul.Get(player) : 0;
        _prevNightsoul = cur;
        if (cur > 0)
        {
            _activeStrength = ComputeTargetStrength(cur, Nightsoul.GetMax(player));
            _enterPulse = 0.85f;
            SpawnBurstSparks(isEnter: true, count: 24);
        }
        else
        {
            _edgeRect.Visible = false;
        }

        return this;
    }

    public override void _Process(double delta)
    {
        if (_player is null)
        {
            return;
        }

        var dt = (float)delta;
        _time += dt;

        // 保证始终贴合全屏幕可视区域，避免因父容器位置偏移导致边缘光错位。
        var vp = GetViewportRect().Size;
        if (vp.X > 1f && vp.Y > 1f)
        {
            GlobalPosition = Vector2.Zero;
            Size = vp;
            if (_edgeRect is not null && GodotObject.IsInstanceValid(_edgeRect))
            {
                _edgeRect.Position = Vector2.Zero;
                _edgeRect.Size = vp;
            }
        }

        if (!IsInLiveCombat())
        {
            _prevNightsoul = 0;
            _enterPulse = 0f;
            _exitPulse = 0f;
            _sparks.Clear();
            _activeStrength = Mathf.MoveToward(_activeStrength, 0f, dt * 8f);
            if (_edgeMat is not null)
            {
                _edgeMat.SetShaderParameter("time_sec", _time);
                _edgeMat.SetShaderParameter("active_strength", _activeStrength);
                _edgeMat.SetShaderParameter("enter_pulse", 0f);
                _edgeMat.SetShaderParameter("exit_pulse", 0f);
            }

            if (_edgeRect is not null && GodotObject.IsInstanceValid(_edgeRect))
            {
                _edgeRect.Visible = _activeStrength > 0.005f;
            }

            QueueRedraw();
            return;
        }

        var current = Nightsoul.Get(_player);
        var max = Nightsoul.GetMax(_player);

        if (_prevNightsoul <= 0 && current > 0)
        {
            // 进入夜魂加持：触发强烈边缘光环与爆发火星
            _enterPulse = 1.0f;
            _exitPulse = 0.0f;
            SpawnBurstSparks(isEnter: true, count: 32);
        }
        else if (_prevNightsoul > 0 && current <= 0)
        {
            // 退出夜魂加持：触发向边缘熄灭收束环与余烬飘落
            _exitPulse = 1.0f;
            _enterPulse = 0.0f;
            SpawnBurstSparks(isEnter: false, count: 24);
        }
        _prevNightsoul = current;

        _enterPulse = Mathf.Max(0f, _enterPulse - dt / 0.78f);
        _exitPulse = Mathf.Max(0f, _exitPulse - dt / 0.75f);

        var targetStrength = ComputeTargetStrength(current, max);
        _activeStrength = Mathf.Lerp(_activeStrength, targetStrength, Mathf.Clamp(dt * 7.5f, 0f, 1f));

        if (_edgeMat is not null)
        {
            _edgeMat.SetShaderParameter("time_sec", _time);
            _edgeMat.SetShaderParameter("active_strength", _activeStrength);
            _edgeMat.SetShaderParameter("enter_pulse", _enterPulse);
            _edgeMat.SetShaderParameter("exit_pulse", _exitPulse);
        }

        if (_edgeRect is not null && GodotObject.IsInstanceValid(_edgeRect))
        {
            _edgeRect.Visible = _activeStrength > 0.005f
                || _enterPulse > 0.005f
                || _exitPulse > 0.005f
                || current > 0;
        }

        if (current > 0)
        {
            var rate = Mathf.Lerp(6f, 16f, _activeStrength);
            _spawnAccum += dt * rate;
            while (_spawnAccum >= 1f && _sparks.Count < 48)
            {
                _spawnAccum -= 1f;
                SpawnEdgeAmbientSpark(vp);
            }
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
            if (s.Kind == 3)
            {
                s.Vel.Y += 65f * dt; // 退出余烬微微下坠
            }
            else
            {
                s.Vel *= (1f - 1.4f * dt); // 进入爆发火星缓缓减速悬浮
            }
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var s in _sparks)
        {
            var t = Mathf.Clamp(s.Age / s.Life, 0f, 1f);
            var fade = t < 0.15f ? t / 0.15f : 1f - (t - 0.15f) / 0.85f;
            var alpha = Mathf.Clamp(fade, 0f, 1f);
            if (alpha <= 0.02f)
            {
                continue;
            }

            var col = s.Kind switch
            {
                1 => GoldCol,
                2 => CyanCol,
                3 => DimEmberCol,
                _ => OrangeCol,
            };
            var r = s.Size * (1f - 0.35f * t);

            // 外晕 + 亮芯菱星
            DrawCircle(s.Pos, r * 1.15f, new Color(col.R, col.G, col.B, alpha * 0.24f));
            Vector2[] diamond =
            [
                s.Pos + new Vector2(0f, -r * 1.5f),
                s.Pos + new Vector2(r * 0.72f, 0f),
                s.Pos + new Vector2(0f, r * 1.5f),
                s.Pos + new Vector2(-r * 0.72f, 0f),
            ];
            DrawColoredPolygon(diamond, new Color(col.R, col.G, col.B, alpha * 0.88f));
        }
    }

    private static float ComputeTargetStrength(int current, int max)
    {
        if (current <= 0)
        {
            return 0f;
        }

        var safeMax = MathF.Max(max, 20f);
        var ratio = Mathf.Clamp(current / safeMax, 0f, 1f);
        return Mathf.Lerp(0.45f, 1.0f, Mathf.Sqrt(ratio));
    }

    private void SpawnBurstSparks(bool isEnter, int count)
    {
        var vp = GetViewportRect().Size;
        if (vp.X <= 1f || vp.Y <= 1f)
        {
            vp = new Vector2(1920f, 1080f);
        }

        for (var i = 0; i < count; i++)
        {
            if (_sparks.Count >= 72)
            {
                break;
            }

            var edge = i % 4;
            Vector2 pos;
            Vector2 dir;
            switch (edge)
            {
                case 0: // 顶部边
                    pos = new Vector2(_rng.RandfRange(0f, vp.X), _rng.RandfRange(4f, 28f));
                    dir = new Vector2(_rng.RandfRange(-40f, 40f), 1f);
                    break;
                case 1: // 底部边
                    pos = new Vector2(_rng.RandfRange(0f, vp.X), vp.Y - _rng.RandfRange(4f, 28f));
                    dir = new Vector2(_rng.RandfRange(-40f, 40f), -1f);
                    break;
                case 2: // 左边
                    pos = new Vector2(_rng.RandfRange(4f, 28f), _rng.RandfRange(0f, vp.Y));
                    dir = new Vector2(1f, _rng.RandfRange(-35f, 35f));
                    break;
                default: // 右边
                    pos = new Vector2(vp.X - _rng.RandfRange(4f, 28f), _rng.RandfRange(0f, vp.Y));
                    dir = new Vector2(-1f, _rng.RandfRange(-35f, 35f));
                    break;
            }

            var speed = isEnter ? _rng.RandfRange(180f, 340f) : _rng.RandfRange(45f, 110f);
            var vel = dir.Normalized() * (isEnter ? speed : -speed * 0.4f);

            _sparks.Add(new EdgeSpark
            {
                Pos = pos,
                Vel = vel,
                Age = 0f,
                Life = isEnter ? _rng.RandfRange(0.55f, 0.95f) : _rng.RandfRange(0.65f, 1.05f),
                Size = isEnter ? _rng.RandfRange(6.5f, 11.5f) : _rng.RandfRange(5.0f, 8.5f),
                Kind = isEnter ? (_rng.Randf() < 0.38f ? 2 : (_rng.Randf() < 0.5f ? 1 : 0)) : (_rng.Randf() < 0.25f ? 2 : 3),
            });
        }
    }

    private void SpawnEdgeAmbientSpark(Vector2 vp)
    {
        if (vp.X <= 1f || vp.Y <= 1f)
        {
            vp = new Vector2(1920f, 1080f);
        }

        var edge = _rng.RandiRange(0, 3);
        Vector2 pos;
        Vector2 vel;
        switch (edge)
        {
            case 0:
                pos = new Vector2(_rng.RandfRange(0f, vp.X), vp.Y - _rng.RandfRange(4f, 46f));
                vel = new Vector2(_rng.RandfRange(-25f, 25f), -_rng.RandfRange(60f, 120f));
                break;
            case 1:
                pos = new Vector2(_rng.RandfRange(0f, vp.X), _rng.RandfRange(4f, 40f));
                vel = new Vector2(_rng.RandfRange(-25f, 25f), _rng.RandfRange(40f, 85f));
                break;
            case 2:
                pos = new Vector2(_rng.RandfRange(4f, 44f), _rng.RandfRange(vp.Y * 0.1f, vp.Y * 0.95f));
                vel = new Vector2(_rng.RandfRange(25f, 65f), -_rng.RandfRange(45f, 95f));
                break;
            default:
                pos = new Vector2(vp.X - _rng.RandfRange(4f, 44f), _rng.RandfRange(vp.Y * 0.1f, vp.Y * 0.95f));
                vel = new Vector2(-_rng.RandfRange(25f, 65f), -_rng.RandfRange(45f, 95f));
                break;
        }

        _sparks.Add(new EdgeSpark
        {
            Pos = pos,
            Vel = vel,
            Age = 0f,
            Life = _rng.RandfRange(0.9f, 1.55f),
            Size = _rng.RandfRange(4.8f, 8.2f),
            Kind = _rng.Randf() < 0.34f ? 2 : (_rng.Randf() < 0.55f ? 1 : 0),
        });
    }

    private bool IsInLiveCombat() =>
        _player is not null
        && CombatManager.Instance is { IsInProgress: true, IsOverOrEnding: false }
        && NCombatRoom.Instance is not null
        && _player.Creature.CombatState is not null;
}
