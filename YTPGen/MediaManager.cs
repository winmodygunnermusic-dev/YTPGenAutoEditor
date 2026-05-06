using System;
using System.Collections.Generic;
using System.IO;
using Sony.Vegas;

namespace YTPGen
{
    public sealed class MediaCatalog
    {
        public readonly List<MediaItem> Videos = new List<MediaItem>();
        public readonly List<MediaItem> Audio = new List<MediaItem>();
        public readonly List<MediaItem> Images = new List<MediaItem>();

        public bool HasAnyMedia
        {
            get { return Videos.Count > 0 || Audio.Count > 0 || Images.Count > 0; }
        }
    }

    public sealed class MediaItem
    {
        public MediaItem(string path, Media media, MediaStream videoStream, MediaStream audioStream, bool isImage)
        {
            Path = path;
            Media = media;
            VideoStream = videoStream;
            AudioStream = audioStream;
            IsImage = isImage;
        }

        public string Path { get; private set; }
        public Media Media { get; private set; }
        public MediaStream VideoStream { get; private set; }
        public MediaStream AudioStream { get; private set; }
        public bool IsImage { get; private set; }

        public Timecode SafeLength(Timecode fallback)
        {
            try
            {
                if (Media != null && Media.Length.ToMilliseconds() > 50.0)
                    return Media.Length;
            }
            catch
            {
            }
            return fallback;
        }
    }

    public sealed class MediaManager
    {
        private static readonly string[] VideoExtensions = { ".avi", ".mp4", ".m4v", ".mov", ".mpg", ".mpeg", ".wmv", ".m2ts", ".mts", ".mxf" };
        private static readonly string[] AudioExtensions = { ".wav", ".mp3", ".wma", ".aif", ".aiff", ".ogg", ".flac", ".m4a" };
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };

        private readonly Vegas _vegas;
        private readonly YtpGenSettings _settings;
        private readonly Random _random;

        public MediaManager(Vegas vegas, YtpGenSettings settings, Random random)
        {
            _vegas = vegas;
            _settings = settings;
            _random = random;
        }

        public MediaCatalog LoadMedia()
        {
            MediaCatalog catalog = new MediaCatalog();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string folder in _settings.MediaFolders)
            {
                if (String.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                    continue;

                SearchOption option = _settings.IncludeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                foreach (string path in SafeEnumerateFiles(folder, option))
                {
                    if (seen.Contains(path))
                        continue;
                    seen.Add(path);
                    TryImport(path, catalog);
                }
            }

            Shuffle(catalog.Videos);
            Shuffle(catalog.Audio);
            Shuffle(catalog.Images);
            return catalog;
        }

        private void TryImport(string path, MediaCatalog catalog)
        {
            string extension = System.IO.Path.GetExtension(path);
            bool isVideo = HasExtension(extension, VideoExtensions);
            bool isAudio = HasExtension(extension, AudioExtensions);
            bool isImage = HasExtension(extension, ImageExtensions);

            if (!isVideo && !isAudio && !isImage)
                return;

            try
            {
                Media media = new Media(path);
                MediaStream videoStream = FindStream(media, MediaType.Video);
                MediaStream audioStream = FindStream(media, MediaType.Audio);
                MediaItem item = new MediaItem(path, media, videoStream, audioStream, isImage);

                if (isImage && videoStream != null)
                    catalog.Images.Add(item);
                else if (isVideo && videoStream != null)
                    catalog.Videos.Add(item);
                else if ((isAudio || audioStream != null) && audioStream != null)
                    catalog.Audio.Add(item);
            }
            catch
            {
                // Bad or unsupported media is skipped so one broken file does not stop a batch.
            }
        }

        private static MediaStream FindStream(Media media, MediaType type)
        {
            try
            {
                return media.Streams.GetItemByMediaType(type, 0);
            }
            catch
            {
                return null;
            }
        }

        private static bool HasExtension(string extension, string[] known)
        {
            for (int i = 0; i < known.Length; i++)
            {
                if (String.Equals(extension, known[i], StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static IEnumerable<string> SafeEnumerateFiles(string folder, SearchOption option)
        {
            Queue<string> pending = new Queue<string>();
            pending.Enqueue(folder);

            while (pending.Count > 0)
            {
                string current = pending.Dequeue();
                string[] files = new string[0];
                try { files = Directory.GetFiles(current); } catch { }
                for (int i = 0; i < files.Length; i++)
                    yield return files[i];

                if (option == SearchOption.AllDirectories)
                {
                    string[] dirs = new string[0];
                    try { dirs = Directory.GetDirectories(current); } catch { }
                    for (int i = 0; i < dirs.Length; i++)
                        pending.Enqueue(dirs[i]);
                }
            }
        }

        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
