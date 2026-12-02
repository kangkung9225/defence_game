using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class SoundContractTests
    {
        [Test]
        public void NullSoundOut_IgnoresEverySignal()
        {
            ISoundOut sound = NullSoundOut.Instance;

            Assert.DoesNotThrow(() => sound.Play(SoundCues.UiClick));
            Assert.DoesNotThrow(() => sound.PlayAt(SoundCues.UnitAttack, 12.5f));
            Assert.DoesNotThrow(() => sound.Play(null));
        }

        [Test]
        public void NullSoundOut_IsSharedStatelessInstance()
        {
            Assert.That(NullSoundOut.Instance, Is.SameAs(NullSoundOut.Instance));
        }

        [Test]
        public void CueConstants_UseAreaTargetActionNaming()
        {
            Assert.That(SoundCues.BgmBattle, Is.EqualTo("bgm.battle"));
            Assert.That(SoundCues.UiClick, Is.EqualTo("ui.click"));
            Assert.That(SoundCues.EconomyEmitterDone, Is.EqualTo("economy.emitter.done"));
            Assert.That(SoundCues.EscortRescued, Is.EqualTo("escort.rescued"));
        }

        [Test]
        public void Unit_ComposesPerUnitCue()
        {
            Assert.That(SoundCues.Unit("archer", "attack"), Is.EqualTo("unit.archer.attack"));
            Assert.That(SoundCues.Unit("warrior", "die"), Is.EqualTo("unit.warrior.die"));
        }

        [Test]
        public void Ability_And_Voice_ComposeCues()
        {
            Assert.That(SoundCues.Ability("lantern"), Is.EqualTo("ability.lantern"));
            Assert.That(SoundCues.Voice("stage01_intro", 2), Is.EqualTo("voice.stage01_intro.2"));
        }

        [Test]
        public void NullSoundSettings_HasAudibleDefaults_AndIgnoresChanges()
        {
            ISoundSettings settings = NullSoundSettings.Instance;
            bool changed = false;
            settings.Changed += () => changed = true;

            Assert.That(settings.Muted, Is.False);
            Assert.That(settings.MasterVolume, Is.EqualTo(1f));

            settings.SetMuted(true);
            settings.SetMasterVolume(0f);
            settings.ToggleMute();

            Assert.That(settings.Muted, Is.False);
            Assert.That(settings.MasterVolume, Is.EqualTo(1f));
            Assert.That(changed, Is.False);
        }
    }
}
