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

        // bump when the drawing changes: banners drawn by an older style are drawn again once
        public const int StyleVersion = 3;
        public const string StyleMarker = ".recompnite-banner-style";

        // the badge: right-aligned with padding, 70% of the banner's height, a fixed 1.15:1 plate so every console matches
        public static Rectangle BadgeBox(int width, int height)
        {
            var h = (int)Math.Round(height * 0.7);
            var w = (int)Math.Round(h * 1.15);
            var pad = Math.Max(2, height / 10);
            return new Rectangle(width - pad - w, (height - h) / 2, w, h);
        }

        // the logo inside the badge, centered, aspect kept
        public static Rectangle LogoBox(Rectangle badge, int logoWidth, int logoHeight)
        {
            var inner = (int)Math.Round(badge.Height * 0.78);
            var scale = Math.Min((double)inner / logoHeight, (double)(badge.Width - 2 * (badge.Height - inner) / 2) / logoWidth);
            var w = Math.Max(1, (int)Math.Round(logoWidth * scale));
            var h = Math.Max(1, (int)Math.Round(logoHeight * scale));
            return new Rectangle(badge.X + (badge.Width - w) / 2, badge.Y + (badge.Height - h) / 2, w, h);
        }

        // a bold "R" as a vector path, its ink scaled to GlyphShare of the badge's height and centred in it
        public const double GlyphShare = 0.75;

        public static GraphicsPath GlyphPath(Rectangle badge)
        {
            var family = new[] { "Segoe UI Black", "Arial Black", "Arial" }.Select(TryFamily).FirstOrDefault(f => f != null) ?? FontFamily.GenericSansSerif;
            var path = new GraphicsPath();
            using (var format = StringFormat.GenericTypographic)
                path.AddString("R", family, (int)FontStyle.Bold, 100f, PointF.Empty, format);
            var ink = path.GetBounds();
            var scale = (float)(badge.Height * GlyphShare / ink.Height);
            var w = ink.Width * scale;
            using (var m = new Matrix())
            {
                m.Translate(badge.X + (badge.Width - w) / 2f, badge.Y + (float)(badge.Height * (1 - GlyphShare) / 2));
                m.Scale(scale, scale);
                m.Translate(-ink.X, -ink.Y);
                path.Transform(m);
            }
            return path;
        }

        private static FontFamily TryFamily(string name)
        {
            try { return new FontFamily(name); } catch (ArgumentException) { return null; }
        }

        // relative luminance 0..1 of an sRGB colour (Rec. 709 weights)
        public static double Luminance(Color c) => (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;

        // true: a light plate (the area under it is dark); false: a dark plate
        public static bool LightPlate(double averageLuminance) => averageLuminance < 0.35;

        private static double AverageLuminance(Bitmap image, Rectangle area)
        {
            double sum = 0; var n = 0;
            for (var y = area.Top; y < area.Bottom; y += 2)
                for (var x = area.Left; x < area.Right; x += 2)
                {
                    if (x < 0 || y < 0 || x >= image.Width || y >= image.Height) continue;
                    sum += Luminance(image.GetPixel(x, y)); n++;
                }
            return n == 0 ? 0.5 : sum / n;
        }

        private static GraphicsPath Rounded(Rectangle r, int radius)
        {
            var d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Compose(string basePath, string outPath)
        {
            using (var src = LoadUnlocked(basePath))
            using (var canvas = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(canvas))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(src, 0, 0, src.Width, src.Height);
                    var badge = BadgeBox(src.Width, src.Height);
                    var light = LightPlate(AverageLuminance(canvas, badge));
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    using (var path = Rounded(badge, Math.Max(2, badge.Height / 5)))
                    using (var fill = new SolidBrush(light ? Color.FromArgb(255, 245, 245, 245) : Color.FromArgb(255, 18, 18, 22)))
                    using (var outline = new Pen(light ? Color.FromArgb(255, 30, 30, 30) : Color.FromArgb(255, 255, 255, 255), Math.Max(1f, src.Height / 50f)))
                    using (var glyph = new SolidBrush(light ? Color.FromArgb(255, 18, 18, 22) : Color.White))
                    using (var r = GlyphPath(badge))
                    {
                        g.FillPath(fill, path);
                        g.DrawPath(outline, path);
                        g.FillPath(glyph, r);
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                var tmp = outPath + ".tmp";
                canvas.Save(tmp, ImageFormat.Png);
                if (File.Exists(outPath)) File.Delete(outPath);
                File.Move(tmp, outPath);
            }
        }

        // the style the banners in folder were drawn with; 1 for none recorded
        public static int ReadStyle(string folder)
        {
            try { return int.TryParse(File.ReadAllText(Path.Combine(folder, StyleMarker)).Trim(), out var v) ? v : 1; }
            catch (IOException) { return 1; } catch (UnauthorizedAccessException) { return 1; }
        }

        public static void WriteStyle(string folder)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, StyleMarker), StyleVersion.ToString());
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
