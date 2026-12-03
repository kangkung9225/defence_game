using System.Collections.Generic;
using DefenceGame.Audio;
using DefenceGame.Core;
using DefenceGame.Core.Economy;
using NUnit.Framework;

namespace DefenceGame.Tests.Audio
{
    public class BattleAudioBinderTests
    {
        /// <summary>요청을 문자열로 기록하는 가짜 재생기.</summary>
        private sealed class FakeAudioOut : IAudioOut
        {
            public List<string> Calls { get; } = new List<string>();

            public void Play(string cueId) => Calls.Add("play " + cueId);
            public void PlayAt(string cueId, float worldX) => Calls.Add("playAt " + cueId);
            public void Play(string cueId, string fallbackCueId) => Calls.Add($"play {cueId} | {fallbackCueId}");
            public void PlayMusic(string cueId, string fallbackCueId = null) =>
                Calls.Add(fallbackCueId == null ? "music " + cueId : $"music {cueId} | {fallbackCueId}");
            public void StopMusic() => Calls.Add("stop music");
            public void SetPaused(bool paused) => Calls.Add("paused " + paused);
        }

        // 테스트 전용 값.
        private const int BaseHp = 100;
        private const int Hit = 10;
        private const float DangerRatio = 0.3f;

        private FakeAudioOut _audio;
        private BattleState _state;

        [SetUp]
        public void SetUp()
        {
            _audio = new FakeAudioOut();
            _state = new BattleState(BaseHp, BaseHp);
        }

        [Test]
        public void Start_PlaysBattleMusic()
        {
            using (new BattleAudioBinder(_audio, _state))
            {
                Assert.That(_audio.Calls, Is.EqualTo(new[] { "music bgm.battle" }));
            }
        }

        [Test]
        public void Start_WithStage_TriesStageMusicThenGeneral()
        {
            using (new BattleAudioBinder(_audio, _state, stageId: "1"))
            {
                Assert.That(_audio.Calls, Is.EqualTo(new[] { "music bgm.battle.1 | bgm.battle" }));
            }
        }

        [Test]
        public void Victory_StopsMusicThenPlaysJingle()
        {
            using (new BattleAudioBinder(_audio, _state))
            {
                _audio.Calls.Clear();
                _state.ApplyBaseDamage(BattleSide.Enemy, BaseHp);

                Assert.That(_audio.Calls, Is.EqualTo(new[]
                {
                    "play base.enemy.hit", "stop music", "play jingle.victory",
                }));
            }
        }

        [Test]
        public void Defeat_PlaysDefeatJingle()
        {
            using (new BattleAudioBinder(_audio, _state))
            {
                _audio.Calls.Clear();
                _state.ApplyBaseDamage(BattleSide.Ally, BaseHp);

                Assert.That(_audio.Calls, Does.Contain("play jingle.defeat"));
                Assert.That(_audio.Calls, Does.Not.Contain("play jingle.victory"));
            }
        }

        [Test]
        public void Abandon_StopsMusicWithoutJingle()
        {
            using (new BattleAudioBinder(_audio, _state))
            {
                _audio.Calls.Clear();
                _state.Abandon();

                Assert.That(_audio.Calls, Is.EqualTo(new[] { "stop music" }));
            }
        }

        [Test]
        public void AllyHit_PlaysHitButHealIsSilent()
        {
            using (new BattleAudioBinder(_audio, _state))
            {
                _audio.Calls.Clear();
                _state.ApplyBaseDamage(BattleSide.Ally, Hit);
                _state.HealBase(BattleSide.Ally, Hit);

                Assert.That(_audio.Calls, Is.EqualTo(new[] { "play base.ally.hit" }));
            }
        }

        [Test]
        public void Danger_PlaysOnceWhenCrossingThreshold()
        {
            using (new BattleAudioBinder(_audio, _state, allyDangerHpRatio: DangerRatio))
            {
                _audio.Calls.Clear();
                _state.ApplyBaseDamage(BattleSide.Ally, Hit * 6); // 40% 남음
                Assert.That(_audio.Calls, Does.Not.Contain("play base.ally.danger"));

                _state.ApplyBaseDamage(BattleSide.Ally, Hit);     // 30% 남음
                _state.ApplyBaseDamage(BattleSide.Ally, Hit);     // 20% 남음

                Assert.That(_audio.Calls.FindAll(c => c == "play base.ally.danger"), Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void Danger_DisabledWhenRatioIsZero()
        {
            using (new BattleAudioBinder(_audio, _state))
            {
                _state.ApplyBaseDamage(BattleSide.Ally, BaseHp - 1);

                Assert.That(_audio.Calls, Does.Not.Contain("play base.ally.danger"));
            }
        }

        [Test]
        public void Pause_ForwardsToAudio()
        {
            var clock = new BattleClock();
            using (new BattleAudioBinder(_audio, _state, clock))
            {
                _audio.Calls.Clear();
                clock.Pause();
                clock.Resume();

                Assert.That(_audio.Calls, Is.EqualTo(new[] { "paused True", "paused False" }));
            }
        }

        [Test]
        public void Flow_LeavingBattleStopsMusic_RetryRestartsIt()
        {
            var flow = new SceneFlow();
            flow.Resume(SceneFlowStep.Battle);
            using (new BattleAudioBinder(_audio, _state, flow: flow))
            {
                _audio.Calls.Clear();
                flow.TryGoTo(SceneFlowStep.Result);
                flow.TryGoTo(SceneFlowStep.Battle);

                Assert.That(_audio.Calls, Is.EqualTo(new[] { "stop music", "music bgm.battle" }));
            }
        }

        [Test]
        public void EconomyRejection_PlaysReject()
        {
            var economy = new StageEconomy(new EconomyConfig { InitialMaterial = 0f });
            using (new BattleAudioBinder(_audio, _state, economy: economy))
            {
                _audio.Calls.Clear();
                economy.TryStartEmitterCraft();

                Assert.That(_audio.Calls, Is.EqualTo(new[] { "play ui.reject" }));
            }
        }

        [Test]
        public void AbilityUse_PlaysSpecificWithGeneralFallback()
        {
            var mana = new ManaPool();
            var abilities = new AbilitySet(mana, new[] { new AbilitySpec("fireball", 0, 0f) });
            using (new BattleAudioBinder(_audio, _state, abilities: abilities))
            {
                _audio.Calls.Clear();
                abilities.Abilities[0].TryUse(mana);

                Assert.That(_audio.Calls, Is.EqualTo(new[] { "play ability.fireball | ability.use" }));
            }
        }

        [TestCase(EscortState.Ready, "escort.ready")]
        [TestCase(EscortState.Escorting, "escort.depart")]
        [TestCase(EscortState.Rescued, "escort.rescued")]
        [TestCase(EscortState.Lost, "escort.lost")]
        [TestCase(EscortState.Waiting, null)]
        public void EscortCue_MapsEachState(EscortState state, string expected)
        {
            Assert.That(BattleAudioBinder.EscortCue(state), Is.EqualTo(expected));
        }

        [Test]
        public void Dispose_StopsListening()
        {
            var clock = new BattleClock();
            var binder = new BattleAudioBinder(_audio, _state, clock);
            binder.Dispose();
            binder.Dispose();
            _audio.Calls.Clear();

            _state.ApplyBaseDamage(BattleSide.Ally, Hit);
            clock.Pause();
            _state.Abandon();

            Assert.That(_audio.Calls, Is.Empty);
        }
    }
}
