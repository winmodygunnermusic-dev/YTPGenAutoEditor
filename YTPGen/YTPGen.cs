using System;
using System.IO;
using System.Windows.Forms;
using Sony.Vegas;

namespace YTPGen
{
    public class EntryPoint
    {
        public void FromVegas(Vegas vegas)
        {
            if (vegas == null)
                throw new ArgumentNullException("vegas");

            try
            {
                using (YtpGenForm form = new YtpGenForm())
                {
                    DialogResult result = form.ShowDialog();
                    if (result != DialogResult.OK)
                        return;

                    YtpGenSettings settings = form.Settings;
                    if (settings == null || settings.MediaFolders.Count == 0)
                    {
                        MessageBox.Show("Choose at least one media folder.", "YTPGen Auto Editor",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    Random random = new Random(settings.RandomSeed);
                    MediaManager mediaManager = new MediaManager(vegas, settings, random);
                    MediaCatalog catalog = mediaManager.LoadMedia();

                    if (!catalog.HasAnyMedia)
                    {
                        MessageBox.Show("No supported media files were found.", "YTPGen Auto Editor",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    EffectsEngine effects = new EffectsEngine(vegas, settings, random);
                    AudioProcessor audio = new AudioProcessor(vegas, settings, random, effects);
                    TimelineBuilder builder = new TimelineBuilder(vegas, settings, random, effects, audio);

                    builder.Build(catalog);

                    MessageBox.Show("YTP generation complete.", "YTPGen Auto Editor",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + Environment.NewLine + ex,
                    "YTPGen Auto Editor Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static string ScriptDirectory
        {
            get
            {
                string path = typeof(EntryPoint).Assembly.Location;
                if (String.IsNullOrEmpty(path))
                    return Directory.GetCurrentDirectory();
                return Path.GetDirectoryName(path);
            }
        }
    }
}
