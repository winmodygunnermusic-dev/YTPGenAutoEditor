using System;
using System.Collections.Generic;
using Sony.Vegas;

namespace YTPGen
{
    public sealed class AudioProcessor
    {
        private readonly Vegas _vegas;
        private readonly YtpGenSettings _settings;
        private readonly Random _random;
        private readonly EffectsEngine _effects;

        public AudioProcessor(Vegas vegas, YtpGenSettings settings, Random random, EffectsEngine effects)
        {
            _vegas = vegas;
            _settings = settings;
            _random = random;
            _effects = effects;
        }

        public void BuildDialogueFragments(AudioTrack track, MediaItem item, double visualStart, double visualLength, double sourceOffset)
        {
            if (!_settings.EnableAudioSplicing || item.AudioStream == null)
                return;

            int slices = _random.Next(2, 3 + _settings.ChaosLevel * 2);
            double cursor = visualStart + RandomRange(-0.12, 0.12);

            for (int i = 0; i < slices; i++)
            {
                double length = RandomRange(0.045, Math.Min(0.42, visualLength));
                double source = sourceOffset + RandomRange(0.0, Math.Max(0.01, visualLength - length));
                AudioEvent ev = AddAudioEvent(track, item, cursor, length, source);
                if (ev != null)
                {
                    if (_settings.EnableSpeed && Chance(0.25))
                        _effects.ApplySpeed(ev);
                    if (_settings.EnableEarRapeSafe && Chance(0.22 + _settings.ChaosLevel * 0.035))
                        _effects.ApplySafeVolumeSpike(ev);
                }
                cursor += RandomRange(0.0, length * 1.3);
            }
        }

        public void AddBackgroundMusic(AudioTrack track, IList<MediaItem> music, double timelineLength)
        {
            int count = Math.Min(music.Count, Math.Max(1, _settings.ChaosLevel / 2 + 1));
            for (int i = 0; i < count; i++)
            {
                MediaItem item = music[_random.Next(music.Count)];
                double start = RandomRange(0.0, Math.Max(0.0, timelineLength - 4.0));
                double maxLen = Math.Min(RandomRange(5.0, 25.0), Math.Max(1.0, timelineLength - start));
                double source = RandomOffset(item, maxLen);
                AudioEvent ev = AddAudioEvent(track, item, start, maxLen, source);
                if (ev != null)
                {
                    _effects.SetAudioGain(ev, RandomRange(0.12, 0.35));
                    if (_settings.EnableSpeed && Chance(0.18))
                        _effects.ApplySpeed(ev);
                }
            }
        }

        private AudioEvent AddAudioEvent(AudioTrack track, MediaItem item, double startSeconds, double lengthSeconds, double offsetSeconds)
        {
            try
            {
                AudioEvent ev = new AudioEvent(Timecode.FromSeconds(Math.Max(0.0, startSeconds)),
                    Timecode.FromSeconds(Math.Max(0.025, lengthSeconds)));
                track.Events.Add(ev);
                Take take = new Take(item.AudioStream);
                ev.Takes.Add(take);
                try { take.Offset = Timecode.FromSeconds(Math.Max(0.0, offsetSeconds)); } catch { }
                return ev;
            }
            catch
            {
                return null;
            }
        }

        private double RandomOffset(MediaItem item, double length)
        {
            Timecode mediaLength = item.SafeLength(Timecode.FromSeconds(length));
            double seconds = Math.Max(0.0, mediaLength.ToMilliseconds() / 1000.0);
            if (seconds <= length + 0.05)
                return 0.0;
            return RandomRange(0.0, seconds - length);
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
    }
}
