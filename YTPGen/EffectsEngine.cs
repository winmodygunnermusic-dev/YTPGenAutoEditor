using System;
using System.Reflection;
using Sony.Vegas;

namespace YTPGen
{
    public sealed class EffectsEngine
    {
        private readonly Vegas _vegas;
        private readonly YtpGenSettings _settings;
        private readonly Random _random;

        public EffectsEngine(Vegas vegas, YtpGenSettings settings, Random random)
        {
            _vegas = vegas;
            _settings = settings;
            _random = random;
        }

        public void ApplySpeed(TrackEvent ev)
        {
            double min = 0.25;
            double max = 4.0;
            double rate = min + _random.NextDouble() * (max - min);
            SetPlaybackRate(ev, rate);
        }

        public void ApplyReversePattern(VideoTrack track, TrackEvent source, MediaItem item)
        {
            try
            {
                double sourceEnd = Seconds(source.Start) + Seconds(source.Length);
                VideoEvent reversed = CloneVideoEvent(track, source, item, sourceEnd);
                if (reversed != null)
                {
                    SetReversed(reversed, true);
                    if (_settings.EnableVideoFx && Chance(0.45))
                        ApplyRandomVideoEffects(reversed);
                }
            }
            catch
            {
            }
        }

        public void ApplyStutter(VideoTrack track, TrackEvent source, MediaItem item)
        {
            double unit = RandomRange(0.05, 0.3);
            int loops = _random.Next(3, 21);
            double start = Seconds(source.Start) + source.Length.ToMilliseconds() / 1000.0;

            for (int i = 0; i < loops; i++)
            {
                VideoEvent clone = CloneVideoEvent(track, source, item, start + i * unit);
                if (clone == null)
                    continue;
                clone.Length = Timecode.FromSeconds(unit);
                if (Chance(0.28))
                    SetReversed(clone, true);
                if (Chance(0.28))
                    SetPlaybackRate(clone, RandomRange(0.5, 3.5));
            }
        }

        public void ApplyFrameGlitch(VideoTrack track, TrackEvent source, MediaItem item)
        {
            double frame = 1.0 / 30.0;
            try
            {
                frame = 1.0 / Math.Max(1.0, _vegas.Project.Video.FrameRate);
            }
            catch
            {
            }

            int repeats = _random.Next(4, 4 + _settings.ChaosLevel * 2);
            double start = Seconds(source.Start) + RandomRange(0.0, Math.Max(0.01, Seconds(source.Length) - frame));
            for (int i = 0; i < repeats; i++)
            {
                VideoEvent clone = CloneVideoEvent(track, source, item, start + i * frame);
                if (clone == null)
                    continue;
                clone.Length = Timecode.FromSeconds(frame);
                SetPlaybackRate(clone, 1.0);
                if (_settings.EnableVideoFx && Chance(0.2))
                    ApplyRandomVideoEffects(clone);
            }
        }

        public void ApplyRandomVideoEffects(TrackEvent ev)
        {
            string[] names = {
                "Sony Brightness and Contrast",
                "Sony Color Corrector",
                "Sony Color Curves",
                "Sony Mirror",
                "Sony Spherize",
                "Sony Chroma Keyer",
                "Brightness and Contrast",
                "Color Corrector",
                "Mirror",
                "Spherize",
                "Chroma Keyer"
            };

            int tries = _random.Next(1, Math.Max(2, _settings.EffectIntensity / 2 + 1));
            for (int i = 0; i < tries; i++)
            {
                PlugInNode node = FindVideoFx(names[_random.Next(names.Length)]);
                if (node == null)
                    continue;

                try
                {
                    Effect effect = new Effect(node);
                    AddEffectToEvent(ev, effect);
                    RandomizePreset(effect);
                }
                catch
                {
                }
            }
        }

        public void ApplyPanZoom(TrackEvent ev)
        {
            // The VideoMotion API changed between early Vegas releases. Reflection keeps the script usable
            // even when keyframe properties are not available in a specific host version.
            try
            {
                PropertyInfo motionProperty = ev.GetType().GetProperty("VideoMotion");
                if (motionProperty == null)
                    return;

                object motion = motionProperty.GetValue(ev, null);
                if (motion == null)
                    return;

                PropertyInfo keyframesProperty = motion.GetType().GetProperty("Keyframes");
                object keyframes = keyframesProperty == null ? null : keyframesProperty.GetValue(motion, null);
                if (keyframes == null)
                    return;

                MethodInfo clear = keyframes.GetType().GetMethod("Clear");
                if (clear != null)
                    clear.Invoke(keyframes, null);

                int count = _random.Next(2, 6 + _settings.ChaosLevel / 2);
                for (int i = 0; i < count; i++)
                {
                    double pos = count == 1 ? 0.0 : (Seconds(ev.Length) * i) / (count - 1);
                    object keyframe = CreateMotionKeyframe(keyframes, Timecode.FromSeconds(pos));
                    if (keyframe == null)
                        continue;
                    RandomizeMotionKeyframe(keyframe);
                    AddKeyframe(keyframes, keyframe);
                }
            }
            catch
            {
            }
        }

        public void ApplySafeVolumeSpike(TrackEvent ev)
        {
            SetAudioGain(ev, RandomRange(0.55, 1.65));
            AddAudioEffect(ev, "Sony Distortion");
            AddAudioEffect(ev, "Distortion");
        }

        public void SetAudioGain(TrackEvent ev, double gain)
        {
            gain = Math.Max(0.0, Math.Min(1.8, gain));
            TrySetProperty(ev, "Gain", gain);
            TrySetProperty(ev, "Volume", gain);
        }

        private VideoEvent CloneVideoEvent(VideoTrack track, TrackEvent source, MediaItem item, double startSeconds)
        {
            try
            {
                VideoEvent ev = new VideoEvent(Timecode.FromSeconds(Math.Max(0.0, startSeconds)), source.Length);
                track.Events.Add(ev);
                Take take = new Take(item.VideoStream);
                ev.Takes.Add(take);
                if (source.ActiveTake != null)
                    take.Offset = source.ActiveTake.Offset;
                return ev;
            }
            catch
            {
                return null;
            }
        }

        private PlugInNode FindVideoFx(string name)
        {
            try { return _vegas.VideoFX.GetChildByName(name); } catch { return null; }
        }

        private PlugInNode FindAudioFx(string name)
        {
            try { return _vegas.AudioFX.GetChildByName(name); } catch { return null; }
        }

        private void AddAudioEffect(TrackEvent ev, string name)
        {
            PlugInNode node = FindAudioFx(name);
            if (node == null)
                return;
            try { AddEffectToEvent(ev, new Effect(node)); } catch { }
        }

        private static void AddEffectToEvent(TrackEvent ev, Effect effect)
        {
            try
            {
                PropertyInfo effectsProperty = ev.GetType().GetProperty("Effects");
                if (effectsProperty == null)
                    return;
                object effects = effectsProperty.GetValue(ev, null);
                if (effects == null)
                    return;
                MethodInfo add = effects.GetType().GetMethod("Add");
                if (add != null)
                    add.Invoke(effects, new object[] { effect });
            }
            catch
            {
            }
        }

        private void RandomizePreset(Effect effect)
        {
            try
            {
                if (effect.Presets.Count > 0)
                    effect.Preset = effect.Presets[_random.Next(effect.Presets.Count)].Name;
            }
            catch
            {
            }
        }

        private object CreateMotionKeyframe(object keyframes, Timecode position)
        {
            try
            {
                Type keyframeType = null;
                PropertyInfo item = keyframes.GetType().GetProperty("Item");
                if (item != null)
                    keyframeType = item.PropertyType;

                if (keyframeType == null)
                    keyframeType = Type.GetType("Sony.Vegas.VideoMotionKeyframe, Sony.Vegas");
                if (keyframeType == null)
                    return null;

                ConstructorInfo constructor = keyframeType.GetConstructor(new Type[] { typeof(Timecode) });
                if (constructor != null)
                    return constructor.Invoke(new object[] { position });

                object keyframe = Activator.CreateInstance(keyframeType);
                TrySetProperty(keyframe, "Position", position);
                return keyframe;
            }
            catch
            {
                return null;
            }
        }

        private void AddKeyframe(object keyframes, object keyframe)
        {
            try
            {
                MethodInfo add = keyframes.GetType().GetMethod("Add");
                if (add != null)
                    add.Invoke(keyframes, new object[] { keyframe });
            }
            catch
            {
            }
        }

        private void RandomizeMotionKeyframe(object keyframe)
        {
            double intensity = _settings.EffectIntensity / 10.0;
            TrySetProperty(keyframe, "Scale", RandomRange(0.35, 1.0 + intensity * 2.2));
            TrySetProperty(keyframe, "Rotation", RandomRange(-180.0 * intensity, 180.0 * intensity));
            TrySetProperty(keyframe, "Smoothness", 0.0);
        }

        private void SetPlaybackRate(TrackEvent ev, double rate)
        {
            rate = Math.Max(0.25, Math.Min(4.0, rate));
            if (ev.ActiveTake != null)
                TrySetProperty(ev.ActiveTake, "PlaybackRate", rate);
            TrySetProperty(ev, "PlaybackRate", rate);
        }

        private void SetReversed(TrackEvent ev, bool reversed)
        {
            if (ev.ActiveTake != null)
                TrySetProperty(ev.ActiveTake, "IsReversed", reversed);
            TrySetProperty(ev, "IsReversed", reversed);
            TrySetProperty(ev, "Reverse", reversed);
        }

        private static void TrySetProperty(object target, string propertyName, object value)
        {
            try
            {
                if (target == null)
                    return;
                PropertyInfo prop = target.GetType().GetProperty(propertyName);
                if (prop == null || !prop.CanWrite)
                    return;
                prop.SetValue(target, ConvertValue(value, prop.PropertyType), null);
            }
            catch
            {
            }
        }

        private static object ConvertValue(object value, Type targetType)
        {
            if (targetType.IsInstanceOfType(value))
                return value;
            if (targetType.IsEnum)
                return Enum.ToObject(targetType, value);
            return Convert.ChangeType(value, targetType);
        }

        private bool Chance(double probability)
        {
            return _random.NextDouble() < Math.Max(0.0, Math.Min(1.0, probability));
        }

        private double RandomRange(double min, double max)
        {
            if (max < min)
            {
                double tmp = min;
                min = max;
                max = tmp;
            }
            return min + _random.NextDouble() * (max - min);
        }

        private static double Seconds(Timecode timecode)
        {
            return Math.Max(0.0, timecode.ToMilliseconds() / 1000.0);
        }
    }
}
