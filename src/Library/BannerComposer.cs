using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace RecompNite.Library
{
    // "<source>.png": the original console's 600x100 theme banner with the Recomp R at its right end
    public static class BannerComposer
    {
        private static readonly string[] Extensions = { ".png", ".jpg", ".jpeg" };

        // the theme's banner for the console: by specification id first, then by platform name; null for none
        public static string FindBase(IEnumerable<string> themeDirs, OriginPlatform platform) => FindBase(null, themeDirs, platform);

        // overrides: ThemeExtras' Banners folders (ByPlatformSpecId, ByPlatformName), a banner the player supplied; they win
        public static string FindBase(IEnumerable<string> overrides, IEnumerable<string> themeDirs, OriginPlatform platform)
        {
            foreach (var dir in (overrides ?? Enumerable.Empty<string>()).Where(d => d != null && Directory.Exists(d)))
            {
                var candidates = new List<string>();
                if (platform.SpecId != null) candidates.AddRange(Extensions.Select(x => Path.Combine(dir, "ByPlatformSpecId", platform.SpecId + x)));
                candidates.AddRange(Extensions.Select(x => Path.Combine(dir, "ByPlatformName", platform.Name + x)));
                var found = candidates.FirstOrDefault(File.Exists);
                if (found != null) return found;
            }
            foreach (var dir in themeDirs.Where(d => d != null && Directory.Exists(d)))
            {
                var banners = Path.Combine(dir, "Images", "Banners");
                var candidates = new List<string>();
                if (platform.SpecId != null) candidates.AddRange(Extensions.Select(x => Path.Combine(banners, "PlatformSpecId", platform.SpecId + x)));
                candidates.AddRange(Extensions.Select(x => Path.Combine(banners, "PlatformName", platform.Name + x)));
                var found = candidates.FirstOrDefault(File.Exists);
                if (found != null) return found;
            }
            return null;
        }

        public static string FindLogo(IEnumerable<string> themeDirs, string fallback)
        {
            foreach (var dir in themeDirs.Where(d => d != null && Directory.Exists(d)))
            {
                var logo = Path.Combine(dir, "Images", "Banners", "SourceName", "RecompLauncher.png");
                if (File.Exists(logo)) return logo;
            }
            return fallback != null && File.Exists(fallback) ? fallback : null;
        }

        // the logo's box: right-aligned with padding, at most 80% of the banner's height, aspect kept
        public static Rectangle LogoBox(int width, int height, int logoWidth, int logoHeight)
        {
            var pad = Math.Max(2, height / 10);
            var maxH = (int)(height * 0.8);
            var maxW = width / 3;
            var scale = Math.Min((double)maxH / logoHeight, (double)maxW / logoWidth);
            var w = Math.Max(1, (int)Math.Round(logoWidth * scale));
            var h = Math.Max(1, (int)Math.Round(logoHeight * scale));
            return new Rectangle(width - pad - w, (height - h) / 2, w, h);
        }

        public static void Compose(string basePath, string logoPath, string outPath)
        {
            using (var src = LoadUnlocked(basePath))
            using (var logo = LoadUnlocked(logoPath))
            using (var canvas = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(canvas))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(src, 0, 0, src.Width, src.Height);
                    g.DrawImage(logo, LogoBox(src.Width, src.Height, logo.Width, logo.Height));
                }
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                var tmp = outPath + ".tmp";
                canvas.Save(tmp, ImageFormat.Png);
                if (File.Exists(outPath)) File.Delete(outPath);
                File.Move(tmp, outPath);
            }
        }

        // read into memory so the theme's file is not held open
        private static Bitmap LoadUnlocked(string path)
        {
            using (var ms = new MemoryStream(File.ReadAllBytes(path)))
            using (var img = Image.FromStream(ms))
                return new Bitmap(img);
        }
    }
}
