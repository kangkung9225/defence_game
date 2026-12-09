using System.Collections.Generic;
using DefenceGame.Audio;
using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.Audio
{
    public class CueResolverTests
    {
        private sealed class FakeCatalog : ICueCatalog
        {
            private readonly HashSet<string> _ids;

            public FakeCatalog(params string[] ids)
            {
                _ids = new HashSet<string>(ids);
            }

            public int Lookups { get; private set; }

            public void Add(string cueId)
            {
                _ids.Add(cueId);
            }

            public bool Contains(string cueId)
            {
                Lookups++;
                return _ids.Contains(cueId);
            }
        }

        private List<string> _warnings;

        [SetUp]
        public void SetUp()
        {
            _warnings = new List<string>();
        }

        private CueResolver Create(FakeCatalog catalog)
        {
            return new CueResolver(catalog, _warnings.Add);
        }

        [Test]
        public void ExactId_ResolvesToItself()
        {
            var resolver = Create(new FakeCatalog(SoundCues.UiClick));

            Assert.That(resolver.TryResolve(SoundCues.UiClick, out string resolved), Is.True);
            Assert.That(resolved, Is.EqualTo(SoundCues.UiClick));
        }

        [Test]
        public void SpecificUnitCue_PreferredOverGeneral()
        {
            string archerAttack = SoundCues.Unit("archer", "attack");
            var resolver = Create(new FakeCatalog(archerAttack, SoundCues.UnitAttack));

            resolver.TryResolve(archerAttack, out string resolved);

            Assert.That(resolved, Is.EqualTo(archerAttack));
        }

        [Test]
        public void MissingUnitCue_FallsBackToGeneralName()
        {
            var resolver = Create(new FakeCatalog(SoundCues.UnitAttack));

            Assert.That(resolver.TryResolve(SoundCues.Unit("archer", "attack"), out string resolved), Is.True);
            Assert.That(resolved, Is.EqualTo(SoundCues.UnitAttack));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void ExplicitFallback_UsedWhenNamingRuleCannotGeneralize()
        {
            var resolver = Create(new FakeCatalog(SoundCues.AbilityUse));

            Assert.That(resolver.TryResolve(SoundCues.Ability("fireball"), SoundCues.AbilityUse, out string resolved), Is.True);
            Assert.That(resolved, Is.EqualTo(SoundCues.AbilityUse));
        }

        [Test]
        public void SpecificCue_PreferredOverExplicitFallback()
        {
            string fireball = SoundCues.Ability("fireball");
            var resolver = Create(new FakeCatalog(fireball, SoundCues.AbilityUse));

            resolver.TryResolve(fireball, SoundCues.AbilityUse, out string resolved);

            Assert.That(resolved, Is.EqualTo(fireball));
        }

        [Test]
        public void MissingCue_ReturnsFalseAndWarnsOnce()
        {
            var resolver = Create(new FakeCatalog());
            string archerAttack = SoundCues.Unit("archer", "attack");

            Assert.That(resolver.TryResolve(archerAttack, out string resolved), Is.False);
            Assert.That(resolved, Is.Null);
            resolver.TryResolve(archerAttack, out _);
            resolver.TryResolve(archerAttack, SoundCues.UnitAttack, out _);

            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.Contain(archerAttack));
        }

        [Test]
        public void NullOrEmptyCue_ReturnsFalseWithoutThrowing()
        {
            var resolver = Create(new FakeCatalog(SoundCues.UiClick));

            Assert.That(resolver.TryResolve(null, out _), Is.False);
            Assert.That(resolver.TryResolve(string.Empty, out _), Is.False);
            Assert.That(_warnings, Has.Count.EqualTo(1));
        }

        [Test]
        public void NoWarnCallback_StaysSilent()
        {
            var resolver = new CueResolver(new FakeCatalog());

            Assert.DoesNotThrow(() => resolver.TryResolve(SoundCues.UiClick, out _));
        }

        [Test]
        public void RepeatedRequest_UsesCacheWithoutNewLookups()
        {
            var catalog = new FakeCatalog(SoundCues.UnitAttack);
            var resolver = Create(catalog);
            string archerAttack = SoundCues.Unit("archer", "attack");

            resolver.TryResolve(archerAttack, out _);
            int lookupsAfterFirst = catalog.Lookups;
            resolver.TryResolve(archerAttack, out _);

            Assert.That(catalog.Lookups, Is.EqualTo(lookupsAfterFirst));
        }

        [Test]
        public void ClearCache_PicksUpNewlyAddedCue()
        {
            var catalog = new FakeCatalog(SoundCues.UnitAttack);
            var resolver = Create(catalog);
            string archerAttack = SoundCues.Unit("archer", "attack");
            resolver.TryResolve(archerAttack, out _);

            catalog.Add(archerAttack);
            resolver.ClearCache();
            resolver.TryResolve(archerAttack, out string resolved);

            Assert.That(resolved, Is.EqualTo(archerAttack));
        }

        [TestCase("unit.archer.attack", "unit.attack")]
        [TestCase("a.b.c.d", "a.c.d")]
        [TestCase("a.c.d", "a.d")]
        [TestCase("ui.click", null)]
        [TestCase("bgm", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void Generalize_RemovesOneTargetSegment(string cueId, string expected)
        {
            Assert.That(CueResolver.Generalize(cueId), Is.EqualTo(expected));
        }

        [Test]
        public void LongCue_StepsDownOneSegmentAtATime()
        {
            var resolver = Create(new FakeCatalog("a.d"));

            resolver.TryResolve("a.b.c.d", out string resolved);

            Assert.That(resolved, Is.EqualTo("a.d"));
        }
    }
}
