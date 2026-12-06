using DefenceGame.Core;
using DefenceGame.UI;
using NUnit.Framework;
using UnityEngine;

namespace DefenceGame.Tests.UI
{
    public class BossBannerViewTests
    {
        private sealed class FakeBossUnit : IBattleUnit
        {
            public BattleSide Side => BattleSide.Enemy;
            public int Hp { get; private set; }
            public int MaxHp { get; }
            public float DamageReduction => 0f;
            public bool IsAlive => Hp > 0;
            public float X => 10f;

            public FakeBossUnit(int maxHp)
            {
                MaxHp = maxHp;
                Hp = maxHp;
            }

            public void ApplyDamage(int amount)
            {
                Hp = Mathf.Max(0, Hp - amount);
            }
        }

        private GameObject _canvasObject;

        [SetUp]
        public void SetUp()
        {
            _canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvasObject);
        }

        [Test]
        public void CreatedView_StartsHidden()
        {
            BossBannerView view = CreateView();

            Assert.That(view.IsShown, Is.False);
        }

        [Test]
        public void ShowBoss_DisplaysTitleHpAndFullBar_AndRaisesBossAppeared()
        {
            BossBannerView view = CreateView();
            var boss = new FakeBossUnit(1000);
            int appeared = 0;
            view.BossAppeared += () => appeared++;

            view.ShowBoss(boss, "브루노 9호");

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.TitleDisplay, Is.EqualTo("브루노 9호"));
            Assert.That(view.HpDisplay, Is.EqualTo("HP 1000 / 1000"));
            Assert.That(view.HpRatio, Is.EqualTo(1f).Within(0.001f));
            Assert.That(appeared, Is.EqualTo(1));
        }

        [Test]
        public void Refresh_UpdatesHpTextAndFillRatioAfterDamage()
        {
            BossBannerView view = CreateView();
            var boss = new FakeBossUnit(1000);
            view.ShowBoss(boss, "베라");

            boss.ApplyDamage(400);
            view.Refresh();

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.HpDisplay, Is.EqualTo("HP 600 / 1000"));
            Assert.That(view.HpRatio, Is.EqualTo(0.6f).Within(0.001f));
        }

        [Test]
        public void Refresh_WhenBossDies_HidesBannerAndRaisesBossDefeatedOnce()
        {
            BossBannerView view = CreateView();
            var boss = new FakeBossUnit(500);
            int defeated = 0;
            view.BossDefeated += () => defeated++;
            view.ShowBoss(boss, "브루노 9호");

            boss.ApplyDamage(500);
            view.Refresh();
            view.Refresh();

            Assert.That(view.IsShown, Is.False);
            Assert.That(defeated, Is.EqualTo(1));
        }

        [Test]
        public void ShowBoss_WithDeadOrNullBoss_KeepsBannerHidden()
        {
            BossBannerView view = CreateView();
            var deadBoss = new FakeBossUnit(500);
            deadBoss.ApplyDamage(500);
            int appeared = 0;
            view.BossAppeared += () => appeared++;

            view.ShowBoss(null);
            view.ShowBoss(deadBoss, "유령 보스");

            Assert.That(view.IsShown, Is.False);
            Assert.That(appeared, Is.EqualTo(0));
        }

        private BossBannerView CreateView()
        {
            var obj = new GameObject("BossBanner", typeof(RectTransform));
            obj.transform.SetParent(_canvasObject.transform, false);
            return obj.AddComponent<BossBannerView>();
        }
    }
}
