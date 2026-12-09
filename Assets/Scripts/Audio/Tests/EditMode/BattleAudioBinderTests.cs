using System;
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
            public void PlayAt(string cueId, float worldX) => Calls.Add($"playAt {cueId} @{worldX}");
            public void Play(string cueId, string fallbackCueId) => Calls.Add($"play {cueId} | {fallbackCueId}");
            public void PlayMusic(string cueId, string fallbackCueId = null) =>
                Calls.Add(fallbackCueId == null ? "music " + cueId : $"music {cueId} | {fallbackCueId}");
            public void StopMusic() => Calls.Add("stop music");
            public void SetPaused(bool paused) => Calls.Add("paused " + paused);
        }

        /// <summary>CompositionRoot 대신 사망 알림을 보내는 가짜. 구독자 수로 해제 여부를 확인한다.</summary>
        private sealed class FakeBattleEvents : IBattleEvents
        {
            public event Action<BattleSide, int> BaseHpChanged;
            public event Action<string, BattleSide, float> UnitDied;
            public event Action<BattleResult> BattleEnded;

            public int UnitDiedListeners => UnitDied?.GetInvocationList().Length ?? 0;
            public int OtherListeners =>
                (BaseHpChanged?.GetInvocationList().Length ?? 0) + (BattleEnded?.GetInvocationList().Length ?? 0);

            public void Die(string unitId, BattleSide side, float worldX) => UnitDied?.Invoke(unitId, side, worldX);
        }

        // 테스트 전용 값.
        private const int BaseHp = 100;
        private const int Hit = 10;
        private const float DangerRatio = 0.3f;
        private const float DeathX = 12.5f;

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
        public void UnitDied_PlaysUnitSpecificDeathAtPosition()
        {
            var events = new FakeBattleEvents();
            using (new BattleAudioBinder(_audio, _state, battleEvents: events))
            {
                _audio.Calls.Clear();
                events.Die("archer", BattleSide.Ally, DeathX);

                Assert.That(_audio.Calls, Is.EqualTo(new[] { $"playAt unit.archer.die @{DeathX}" }));
            }
        }

        [Test]
        public void UnitDied_EnemySide_UsesSameRule()
        {
            var events = new FakeBattleEvents();
            using (new BattleAudioBinder(_audio, _state, battleEvents: events))
            {
                _audio.Calls.Clear();
                events.Die("goblin", BattleSide.Enemy, DeathX);

                Assert.That(_audio.Calls, Is.EqualTo(new[] { $"playAt unit.goblin.die @{DeathX}" }));
            }
        }

        [TestCase(null)]
        [TestCase("")]
        public void UnitDied_WithoutId_PlaysGeneralDeath(string unitId)
        {
            var events = new FakeBattleEvents();
            using (new BattleAudioBinder(_audio, _state, battleEvents: events))
            {
                _audio.Calls.Clear();
                events.Die(unitId, BattleSide.Ally, DeathX);

                Assert.That(_audio.Calls, Is.EqualTo(new[] { $"playAt unit.die @{DeathX}" }));
            }
        }

        [Test]
        public void BattleEvents_OnlyUnitDiedIsSubscribed()
        {
            // 기지 HP·승패는 BattleState에서 받는다. IBattleEvents 쪽까지 들으면 소리가 두 번 난다.
            var events = new FakeBattleEvents();
            using (new BattleAudioBinder(_audio, _state, battleEvents: events))
            {
                Assert.That(events.UnitDiedListeners, Is.EqualTo(1));
                Assert.That(events.OtherListeners, Is.EqualTo(0));
            }
        }

        [Test]
        public void BattleEvents_Null_IsSafe()
        {
            using (new BattleAudioBinder(_audio, _state, battleEvents: null))
            {
                Assert.That(_audio.Calls, Is.EqualTo(new[] { "music bgm.battle" }));
            }
        }

        [Test]
        public void Dispose_UnsubscribesUnitDied()
        {
            var events = new FakeBattleEvents();
            var binder = new BattleAudioBinder(_audio, _state, battleEvents: events);
            binder.Dispose();
            _audio.Calls.Clear();

            events.Die("archer", BattleSide.Ally, DeathX);

            Assert.That(events.UnitDiedListeners, Is.EqualTo(0));
            Assert.That(_audio.Calls, Is.Empty);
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
