using System;
using System.Collections.Generic;
using NUnit.Framework;
using RecompNite.Library;

namespace RecompNite.Tests.Library
{
    [TestFixture]
    public class OriginBrandingTests
    {
        [TestCase("switch2", "nintendo_switch2", "Nintendo Switch 2")]
        [TestCase("switch", "nintendo_switch", "Nintendo Switch")]
        [TestCase("PS2", "sony_playstation2", "Sony PlayStation 2")]
        [TestCase("n64", "nintendo_64", "Nintendo 64")]
        [TestCase("xseries", "xbox_series", "Microsoft Xbox Series")]
        [TestCase("x360", "xbox360", "Microsoft Xbox 360")]
        public void Resolve_KnownOrigin_UsesPlayniteSpecAndName(string origin, string spec, string name)
        {
            var p = OriginBranding.Resolve(origin);

            Assert.That(p.SpecId, Is.EqualTo(spec));
            Assert.That(p.Name, Is.EqualTo(name));
            Assert.That(p.SourceName, Is.EqualTo("Recomp " + name));
        }

        [Test]
        public void Resolve_UnknownOrigin_FallsBackToItsShortName()
        {
            var p = OriginBranding.Resolve("arcade");

            Assert.That(p.SpecId, Is.Null);
            Assert.That(p.SourceName, Is.EqualTo("Recomp Arcade"));
            Assert.That(OriginBranding.Resolve("neogeo").Name, Is.EqualTo("NEOGEO"));
        }

        [TestCase(null)]
        [TestCase(" ")]
        public void Resolve_NoOrigin_IsNull(string origin)
        {
            Assert.That(OriginBranding.Resolve(origin), Is.Null);
        }

        private static readonly Guid Source = Guid.NewGuid(), Origin = Guid.NewGuid(), Pc = Guid.NewGuid(), Tag = Guid.NewGuid(), Other = Guid.NewGuid();

        [Test]
        public void Plan_NewGame_SetsSourcePlatformsInOrderAndAddsTag()
        {
            var plan = OriginBranding.Plan(Guid.NewGuid(), new List<Guid> { Origin }, new List<Guid> { Other }, Source, Origin, Pc, Tag);

            Assert.That(plan.Changed, Is.True);
            Assert.That(plan.SourceId, Is.EqualTo(Source));
            Assert.That(plan.PlatformIds, Is.EqualTo(new[] { Origin, Pc }));
            Assert.That(plan.TagIds, Is.EqualTo(new[] { Other, Tag }));
        }

        [Test]
        public void Plan_NullLists_AreFilled()
        {
            var plan = OriginBranding.Plan(Guid.Empty, null, null, Source, Origin, Pc, Tag);

            Assert.That(plan.Changed, Is.True);
            Assert.That(plan.TagIds, Is.EqualTo(new[] { Tag }));
        }

        [Test]
        public void Plan_AppliedTwice_SecondChangesNothing()
        {
            var first = OriginBranding.Plan(Guid.Empty, null, new List<Guid> { Other }, Source, Origin, Pc, Tag);
            var second = OriginBranding.Plan(first.SourceId, first.PlatformIds, first.TagIds, Source, Origin, Pc, Tag);

            Assert.That(second.Changed, Is.False);
            Assert.That(second.TagIds, Is.EqualTo(new[] { Other, Tag }));
        }

        [Test]
        public void Plan_WrongOrder_IsFixed()
        {
            var plan = OriginBranding.Plan(Source, new List<Guid> { Pc, Origin }, new List<Guid> { Tag }, Source, Origin, Pc, Tag);

            Assert.That(plan.Changed, Is.True);
            Assert.That(plan.PlatformIds, Is.EqualTo(new[] { Origin, Pc }));
        }

        [Test]
        public void FileName_DropsCharactersWindowsRefuses()
        {
            Assert.That(OriginBranding.FileName("Recomp PC (Windows)"), Is.EqualTo("Recomp PC (Windows).png"));
            Assert.That(OriginBranding.FileName("Recomp A/B"), Is.EqualTo("Recomp AB.png"));
        }

        [Test]
        public void Badge_IsRightAligned_70PercentHigh_SameOnEveryBanner()
        {
            var badge = BannerComposer.BadgeBox(600, 100);

            Assert.That(badge.Height, Is.EqualTo(70));
            Assert.That(badge.Right, Is.EqualTo(590));
            Assert.That(badge.Top, Is.EqualTo(15));
            var logo = BannerComposer.LogoBox(badge, 512, 512);
            Assert.That(badge.Contains(logo), Is.True);
            Assert.That(logo.Width, Is.EqualTo(logo.Height));
        }

        [Test]
        public void Plate_IsLightOnDarkOrSaturatedRed_DarkOnLight()
        {
            Assert.That(BannerComposer.LightPlate(BannerComposer.Luminance(System.Drawing.Color.FromArgb(230, 0, 18))), Is.True);
            Assert.That(BannerComposer.LightPlate(BannerComposer.Luminance(System.Drawing.Color.Black)), Is.True);
            Assert.That(BannerComposer.LightPlate(BannerComposer.Luminance(System.Drawing.Color.White)), Is.False);
            Assert.That(BannerComposer.LightPlate(BannerComposer.Luminance(System.Drawing.Color.FromArgb(16, 124, 16))), Is.False);
        }

        [Test]
        public void Glyph_FillsThreeQuartersOfTheBadge_Centred()
        {
            var badge = BannerComposer.BadgeBox(600, 100);
            using (var r = BannerComposer.GlyphPath(badge))
            {
                var ink = r.GetBounds();
                Assert.That(ink.Height, Is.EqualTo(badge.Height * 0.75).Within(1.0));
                Assert.That(ink.Left, Is.GreaterThan(badge.Left));
                Assert.That(ink.Right, Is.LessThan(badge.Right));
                Assert.That((ink.Top + ink.Bottom) / 2, Is.EqualTo(badge.Top + badge.Height / 2.0).Within(1.0));
            }
        }
    }
}
