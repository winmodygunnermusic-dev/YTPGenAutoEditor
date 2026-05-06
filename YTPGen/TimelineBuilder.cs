using System;
using System.Collections.Generic;
using Sony.Vegas;

namespace YTPGen
{
    public sealed class TimelineBuilder
    {
        private readonly Vegas _vegas;
        private readonly YtpGenSettings _settings;
        private readonly Random _random;
        private readonly EffectsEngine _effects;
        private readonly AudioProcessor _audio;
        private VideoTrack _mainVideo;
        private VideoTrack _imageVideo;
        private AudioTrack _dialogAudio;
        private AudioTrack _musicAudio;

        public TimelineBuilder(Vegas vegas, YtpGenSettings settings, Random random, EffectsEngine effects, AudioProcessor audio)
        {
            _vegas = vegas;
            _settings = settings;
            _random = random;
            _effects = effects;
            _audio = audio;
        }

        public void Build(MediaCatalog catalog)
        {
            EnsureTracks();

            double cursor = 0.0;
            double target = Math.Max(10.0, _settings.TimelineLengthSeconds);
            int guard = 0;

            while (cursor < target && guard++ < 10000)
            {
                MediaItem item = PickVisual(catalog);
                if (item == null)
                    break;

                double length = RandomSegmentLength(item, item.IsImage);
                double offset = item.IsImage ? 0.0 : RandomOffset(item, length);
                TrackEvent ev = AddVisualEvent(item, cursor, length, offset);

                if (ev != null)
                {
                    ApplyRandomEdits(ev, item, length);
                    if (!item.IsImage && item.AudioStream != null)
                        _audio.BuildDialogueFragments(_dialogAudio, item, cursor, length, offset);
                }

                cursor += RandomAdvance(length);

                if (_settings.EnableImages && catalog.Images.Count > 0 && Chance(0.18 + ChaosFactor() * 0.24))
                    InsertImageBurst(catalog.Images, cursor);
            }

            if (_settings.EnableMusic && catalog.Audio.Count > 0)
                _audio.AddBackgroundMusic(_musicAudio, catalog.Audio, target);
        }

        private void EnsureTracks()
        {
            _mainVideo = new VideoTrack();
            _imageVideo = new VideoTrack();
            _dialogAudio = new AudioTrack();
            _musicAudio = new AudioTrack();

            _vegas.Project.Tracks.Add(_imageVideo);
            _vegas.Project.Tracks.Add(_mainVideo);
            _vegas.Project.Tracks.Add(_dialogAudio);
            _vegas.Project.Tracks.Add(_musicAudio);

            SafeName(_imageVideo, "YTPGen Images");
            SafeName(_mainVideo, "YTPGen Video");
            SafeName(_dialogAudio, "YTPGen Dialogue");
            SafeName(_musicAudio, "YTPGen Music");
        }

        private MediaItem PickVisual(MediaCatalog catalog)
        {
            if (catalog.Videos.Count == 0)
            {
                if (catalog.Images.Count == 0)
                    return null;
                return catalog.Images[_random.Next(catalog.Images.Count)];
            }

            if (_settings.EnableImages && catalog.Images.Count > 0 && Chance(0.12))
                return catalog.Images[_random.Next(catalog.Images.Count)];

            return catalog.Videos[_random.Next(catalog.Videos.Count)];
        }

        private TrackEvent AddVisualEvent(MediaItem item, double startSeconds, double lengthSeconds, double offsetSeconds)
        {
            try
            {
                Timecode start = Timecode.FromSeconds(Math.Max(0.0, startSeconds));
                Timecode length = Timecode.FromSeconds(Math.Max(0.05, lengthSeconds));
                VideoEvent ev = new VideoEvent(start, length);
                (item.IsImage ? _imageVideo : _mainVideo).Events.Add(ev);
                Take take = new Take(item.VideoStream);
                ev.Takes.Add(take);
                TrySetTakeOffset(take, offsetSeconds);
                return ev;
            }
            catch
            {
                return null;
            }
        }

        private void ApplyRandomEdits(TrackEvent ev, MediaItem item, double length)
        {
            if (_settings.EnableSpeed && Chance(0.25 + ChaosFactor() * 0.45))
                _effects.ApplySpeed(ev);

            if (_settings.EnableReverse && !item.IsImage && Chance(0.08 + ChaosFactor() * 0.18))
                _effects.ApplyReversePattern(_mainVideo, ev, item);

            if (_settings.EnableStutter && !item.IsImage && Chance(0.12 + ChaosFactor() * 0.35))
                _effects.ApplyStutter(_mainVideo, ev, item);

            if (_settings.EnableFrameGlitch && !item.IsImage && Chance(0.10 + ChaosFactor() * 0.26))
                _effects.ApplyFrameGlitch(_mainVideo, ev, item);

            if (_settings.EnableVideoFx && Chance(0.22 + ChaosFactor() * 0.5))
                _effects.ApplyRandomVideoEffects(ev);

            if (_settings.EnablePanZoom && Chance(0.30 + ChaosFactor() * 0.45))
                _effects.ApplyPanZoom(ev);
        }

        private void InsertImageBurst(IList<MediaItem> images, double nearSeconds)
        {
            int count = _random.Next(1, 1 + Math.Max(1, _settings.ChaosLevel / 2));
            double cursor = nearSeconds;
            for (int i = 0; i < count; i++)
            {
                MediaItem image = images[_random.Next(images.Count)];
                double length = RandomRange(0.2, Math.Min(2.5, _settings.MaxClipLengthSeconds));
                TrackEvent ev = AddVisualEvent(image, cursor + RandomRange(-0.15, 0.25), length, 0.0);
                if (ev != null)
                {
                    _effects.ApplyPanZoom(ev);
                    if (_settings.EnableVideoFx && Chance(0.35))
                        _effects.ApplyRandomVideoEffects(ev);
                }
                cursor += RandomRange(0.05, 0.7);
            }
        }

        private double RandomSegmentLength(MediaItem item, bool image)
        {
            if (image)
                return RandomRange(0.25, Math.Min(3.0, _settings.MaxClipLengthSeconds));

            double max = Math.Max(0.1, Math.Min(5.0, _settings.MaxClipLengthSeconds));
            double min = _settings.ChaosLevel >= 8 ? 0.08 : 0.1;
            return RandomRange(min, max);
        }

        private double RandomOffset(MediaItem item, double length)
        {
            Timecode mediaLength = item.SafeLength(Timecode.FromSeconds(length));
            double seconds = Math.Max(0.0, mediaLength.ToMilliseconds() / 1000.0);
            if (seconds <= length + 0.05)
                return 0.0;
            return RandomRange(0.0, seconds - length);
        }

        private double RandomAdvance(double eventLength)
        {
            double chaos = ChaosFactor();
            double overlap = RandomRange(-eventLength * (0.15 + chaos * 0.75), eventLength * (0.2 + chaos * 0.45));
            double minimum = _settings.ChaosLevel >= 8 ? 0.02 : 0.06;
            return Math.Max(minimum, eventLength + overlap);
        }

        private bool Chance(double probability)
        {
            return _random.NextDouble() < Math.Max(0.0, Math.Min(1.0, probability));
        }

        private double ChaosFactor()
        {
            return Math.Max(0.0, Math.Min(1.0, _settings.ChaosLevel / 10.0));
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

        private static void SafeName(Track track, string name)
        {
            try { track.Name = name; } catch { }
        }

        private static void TrySetTakeOffset(Take take, double seconds)
        {
            try { take.Offset = Timecode.FromSeconds(Math.Max(0.0, seconds)); } catch { }
        }
    }
}
