using System;
using System.Collections.Generic;
using DefenceGame.Core;
using DefenceGame.Core.Economy;

namespace DefenceGame.Audio
{
    /// <summary>
    /// 전투 이벤트 → 소리. 이미 공개된 Core 이벤트를 구독만 하고, 다른 파트 코드는 고치지 않는다(설계 §3).
    /// CompositionRoot가 만들고 OnDestroy에서 <see cref="Dispose"/>한다. UnityEngine을 쓰지 않는다.
    /// <para>
    /// BattleState 외에는 모두 선택이다. 스테이지에 호위·드래프트가 없으면 null을 넘기면 된다.
    /// 유닛 사망음은 <see cref="IBattleEvents.UnitDied"/>에서 받는다(기지 HP·승패는 BattleState에서 받으므로 중복 구독하지 않는다).
    /// </para>
    /// </summary>
    public sealed class BattleAudioBinder : IDisposable
    {
        // SoundCues.Unit(id, action)의 동작 이름. unit.{id}.die → 없으면 unit.die(CueResolver).
        private const string DieAction = "die";

        private readonly IAudioOut _audio;
        private readonly BattleState _battleState;
        private readonly BattleClock _clock;
        private readonly SceneFlow _flow;
        private readonly StageEconomy _economy;
        private readonly DraftService _drafts;
        private readonly EscortSignal _escort;
        private readonly EscortLantern _lantern;
        private readonly IBattleEvents _battleEvents;
        private readonly List<AbilityRuntime> _abilities = new List<AbilityRuntime>();
        private readonly string _stageMusicCueId;
        private readonly string _heroId;
        private readonly float _allyDangerHpRatio;

        private int _lastAllyHp;
        private int _lastEnemyHp;
        private bool _dangerPlayed;
        private bool _disposed;

        /// <param name="audio">재생 창구(AudioPlayer).</param>
        /// <param name="battleState">필수. 승패·기지 HP.</param>
        /// <param name="stageId">있으면 <c>bgm.battle.{stageId}</c>를 먼저 찾고, 없으면 <c>bgm.battle</c>.</param>
        /// <param name="allyDangerHpRatio">아군 기지 위험 경고 비율(0~1). 0이면 끔.</param>
        /// <param name="battleEvents">
        /// 유닛 사망 알림(CompositionRoot). 기존 호출을 깨지 않도록 마지막 선택 인자로 둔다. null이면 사망음 없음.
        /// </param>
        public BattleAudioBinder(
            IAudioOut audio,
            BattleState battleState,
            BattleClock clock = null,
            SceneFlow flow = null,
            StageEconomy economy = null,
            DraftService drafts = null,
            EscortSignal escort = null,
            EscortLantern lantern = null,
            AbilitySet abilities = null,
            string stageId = null,
            float allyDangerHpRatio = 0f,
            IBattleEvents battleEvents = null,
            string heroId = null)
        {
            _audio = audio ?? throw new ArgumentNullException(nameof(audio));
            _battleState = battleState ?? throw new ArgumentNullException(nameof(battleState));
            _clock = clock;
            _flow = flow;
            _economy = economy;
            _drafts = drafts;
            _escort = escort;
            _lantern = lantern;
            _battleEvents = battleEvents;
            _stageMusicCueId = string.IsNullOrEmpty(stageId) ? null : $"{SoundCues.BgmBattle}.{stageId}";
            _heroId = heroId;
            _allyDangerHpRatio = allyDangerHpRatio;

            _lastAllyHp = battleState.AllyBaseHp;
            _lastEnemyHp = battleState.EnemyBaseHp;

            Subscribe(abilities);

            // Flow.Resume(Battle)은 Changed를 보내지 않으므로 전투 BGM은 여기서 직접 시작한다.
            StartBattleMusic();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _battleState.BaseHpChanged -= OnBaseHpChanged;
            _battleState.Finished -= OnFinished;
            _battleState.Abandoned -= OnAbandoned;

            if (_clock != null)
            {
                _clock.PauseChanged -= OnPauseChanged;
            }

            if (_flow != null)
            {
                _flow.Changed -= OnFlowChanged;
            }

            if (_economy != null)
            {
                _economy.ActionRejected -= OnActionRejected;
                _economy.EmitterCraftCompleted -= OnEmitterCraftCompleted;
                _economy.EmittersRecovered -= OnEmittersRecovered;
            }

            if (_drafts != null)
            {
                _drafts.Opened -= OnDraftOpened;
                _drafts.Chosen -= OnDraftChosen;
            }

            if (_escort != null)
            {
                _escort.StateChanged -= OnEscortStateChanged;
            }

            if (_lantern != null)
            {
                _lantern.Used -= OnLanternUsed;
            }

            if (_battleEvents != null)
            {
                _battleEvents.UnitDied -= OnUnitDied;
            }

            foreach (AbilityRuntime ability in _abilities)
            {
                ability.Used -= OnAbilityUsed;
            }

            _abilities.Clear();
        }

        /// <summary>호위 상태 → cue. 대기(Waiting)는 소리 없음(null).</summary>
        public static string EscortCue(EscortState state)
        {
            switch (state)
            {
                case EscortState.Ready: return SoundCues.EscortReady;
                case EscortState.Escorting: return SoundCues.EscortDepart;
                case EscortState.Rescued: return SoundCues.EscortRescued;
                case EscortState.Lost: return SoundCues.EscortLost;
                default: return null;
            }
        }

        private void Subscribe(AbilitySet abilities)
        {
            _battleState.BaseHpChanged += OnBaseHpChanged;
            _battleState.Finished += OnFinished;
            _battleState.Abandoned += OnAbandoned;

            if (_clock != null)
            {
                _clock.PauseChanged += OnPauseChanged;
            }

            if (_flow != null)
            {
                _flow.Changed += OnFlowChanged;
            }

            if (_economy != null)
            {
                _economy.ActionRejected += OnActionRejected;
                _economy.EmitterCraftCompleted += OnEmitterCraftCompleted;
                _economy.EmittersRecovered += OnEmittersRecovered;
            }

            if (_drafts != null)
            {
                _drafts.Opened += OnDraftOpened;
                _drafts.Chosen += OnDraftChosen;
            }

            if (_escort != null)
            {
                _escort.StateChanged += OnEscortStateChanged;
            }

            if (_lantern != null)
            {
                _lantern.Used += OnLanternUsed;
            }

            if (_battleEvents != null)
            {
                _battleEvents.UnitDied += OnUnitDied;
            }

            // 생성 시점에 등록된 스킬만 구독한다. 전투 중 추가되는 스킬은 아직 없다.
            if (abilities != null)
            {
                foreach (AbilityRuntime ability in abilities.Abilities)
                {
                    ability.Used += OnAbilityUsed;
                    _abilities.Add(ability);
                }
            }
        }

        private void StartBattleMusic()
        {
            if (_stageMusicCueId != null)
            {
                _audio.PlayMusic(_stageMusicCueId, SoundCues.BgmBattle);
            }
            else
            {
                _audio.PlayMusic(SoundCues.BgmBattle);
            }
        }

        private void OnBaseHpChanged(BattleSide side, int hp)
        {
            if (side == BattleSide.Ally)
            {
                bool damaged = hp < _lastAllyHp;
                _lastAllyHp = hp;
                if (!damaged)
                {
                    return;
                }

                _audio.Play(SoundCues.BaseAllyHit);
                if (!_dangerPlayed && _allyDangerHpRatio > 0f
                    && hp <= _battleState.MaxAllyBaseHp * _allyDangerHpRatio)
                {
                    _dangerPlayed = true;
                    _audio.Play(SoundCues.BaseAllyDanger);
                }

                return;
            }

            bool enemyDamaged = hp < _lastEnemyHp;
            _lastEnemyHp = hp;
            if (enemyDamaged)
            {
                _audio.Play(SoundCues.BaseEnemyHit);
            }
        }

        private void OnFinished(BattleResult result)
        {
            _audio.StopMusic();
            if (result.Outcome == BattleOutcome.Victory)
            {
                _audio.Play(SoundCues.JingleVictory);
            }
            else if (result.Outcome == BattleOutcome.Defeat)
            {
                _audio.Play(SoundCues.JingleDefeat);
            }
        }

        private void OnAbandoned(BattleResult result)
        {
            // 포기는 징글 없이 BGM만 내린다(Abandoned는 Finished를 보내지 않는다).
            _audio.StopMusic();
        }

        private void OnPauseChanged(bool paused)
        {
            _audio.SetPaused(paused);
        }

        private void OnFlowChanged(SceneFlowStep previous, SceneFlowStep next)
        {
            if (next == SceneFlowStep.Battle)
            {
                // 결과 모달의 재도전(Result → Battle).
                _lastAllyHp = _battleState.AllyBaseHp;
                _lastEnemyHp = _battleState.EnemyBaseHp;
                _dangerPlayed = false;
                StartBattleMusic();
                return;
            }

            if (previous == SceneFlowStep.Battle)
            {
                // Battle → Result / Lobby(포기). 타이틀·로비 BGM은 AppRoot 이후(설계 §2.5).
                _audio.StopMusic();
            }
        }

        private void OnActionRejected(string reason)
        {
            _audio.Play(SoundCues.UiReject);
        }

        private void OnEmitterCraftCompleted()
        {
            _audio.Play(SoundCues.EconomyEmitterDone);
        }

        private void OnEmittersRecovered(int count)
        {
            _audio.Play(SoundCues.EconomyEmitterRecovered);
        }

        private void OnDraftOpened()
        {
            _audio.Play(SoundCues.DraftOpen);
        }

        private void OnDraftChosen(string optionId)
        {
            _audio.Play(SoundCues.DraftChoose);
        }

        private void OnEscortStateChanged(EscortState state)
        {
            string cueId = EscortCue(state);
            if (cueId != null)
            {
                _audio.Play(cueId);
            }
        }

        private void OnLanternUsed()
        {
            _audio.Play(SoundCues.EscortLantern);
        }

        /// <summary>
        /// 유닛 사망 → <c>unit.{unitId}.die</c>(없으면 <c>unit.die</c>)를 그 위치에서 재생.
        /// 진영은 지금 소리를 가르지 않는다(병종 id로 구분). id가 없으면 일반 사망음.
        /// </summary>
        private void OnUnitDied(string unitId, BattleSide side, float worldX)
        {
            string cueId = string.IsNullOrEmpty(unitId) ? SoundCues.UnitDie : SoundCues.Unit(unitId, DieAction);
            _audio.PlayAt(cueId, worldX);
        }

        private void OnAbilityUsed(AbilityRuntime ability)
        {
            string cueId = (ability.Spec.Id == "manifest" && !string.IsNullOrEmpty(_heroId))
                ? SoundCues.Ability(_heroId)
                : SoundCues.Ability(ability.Spec.Id);
            _audio.Play(cueId, SoundCues.AbilityUse);
        }
    }
}
