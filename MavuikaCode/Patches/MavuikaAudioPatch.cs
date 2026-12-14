using System;
using System.Collections.Generic;
using System.Diagnostics;
using BaseLib.Audio;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.TestSupport;

namespace Mavuika.MavuikaCode.Patches;

/// <summary>
/// 玛薇卡专属 Ogg Vorbis 音效直读补丁：
/// StS2PckPacker 将 .ogg 按原始文件打进 .pck（不含 Godot .import 映射），
/// 直接通过 FileAccess 读取字节流并用 AudioStreamOggVorbis.LoadFromBuffer 解码缓存，
/// 再交由 BaseLib.Audio.ModAudio 走官方 SFX 音频总线与全局音量同步播放。
/// </summary>
[HarmonyPatch(typeof(NAudioManager), nameof(NAudioManager.PlayOneShot), [typeof(string), typeof(Dictionary<string, float>), typeof(float)])]
internal static class MavuikaAudioPatch
{
    private const string AudioPrefix = "res://Mavuika/audio/";
    private const double MinReplayGapMs = 75.0;
    private static readonly Dictionary<string, MavuikaOggSound> SoundCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, long> LastPlayedTicks = new(StringComparer.OrdinalIgnoreCase);

    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(string path, Dictionary<string, float> parameters, float volume)
    {
        if (TestMode.IsOn || string.IsNullOrEmpty(path))
        {
            return true;
        }

        if (!path.StartsWith(AudioPrefix, StringComparison.OrdinalIgnoreCase)
            || !path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        try
        {
            var now = Stopwatch.GetTimestamp();
            if (LastPlayedTicks.TryGetValue(path, out var prev)
                && (now - prev) * 1000.0 / Stopwatch.Frequency < MinReplayGapMs)
            {
                return false;
            }

            LastPlayedTicks[path] = now;

            if (!SoundCache.TryGetValue(path, out var sound))
            {
                sound = new MavuikaOggSound(path);
                SoundCache[path] = sound;
            }

            ModAudio.PlaySoundGlobal(sound, volumeAdd: 0f, volumeMult: volume);
            return false;
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] failed to play custom ogg '{path}': {e}");
            return false;
        }
    }

    private sealed record MavuikaOggSound : ModSound
    {
        private AudioStream? _cached;

        public MavuikaOggSound(string file) : base(file, ModAudio.SoundType.Sfx)
        {
        }

        public override AudioStream? GetOrLoadStream()
        {
            if (_cached is not null && GodotObject.IsInstanceValid(_cached))
            {
                return _cached;
            }

            if (ResourceLoader.Exists(File))
            {
                var loaded = GD.Load<AudioStream>(File);
                if (loaded is not null)
                {
                    _cached = loaded;
                    return _cached;
                }
            }

            if (!Godot.FileAccess.FileExists(File))
            {
                MainFile.Logger.Info($"[Mavuika] custom audio missing in pck: {File}");
                return null;
            }

            var bytes = Godot.FileAccess.GetFileAsBytes(File);
            if (bytes is null || bytes.Length == 0)
            {
                MainFile.Logger.Info($"[Mavuika] custom audio empty: {File}");
                return null;
            }

            _cached = AudioStreamOggVorbis.LoadFromBuffer(bytes);
            return _cached;
        }
    }
}
