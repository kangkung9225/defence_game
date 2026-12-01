using System;
using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class DraftServiceTests
    {
        private sealed class FixedRandom : IRandom
        {
            public int Range(int minInclusive, int maxExclusive)
            {
                return minInclusive;
            }

            public float Value01()
            {
                return 0f;
            }
        }

        private static DraftOption Option(string id, float hpMultiplier = 1f)
        {
            return new DraftOption(id, new StatModifiers(hpMultiplier, 1f, 1f, 1f));
        }

        private static DraftService CreateService(int poolSize = 4)
        {
            var pool = new DraftOption[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                pool[i] = Option("mod" + i, 1.1f + i * 0.1f);
            }

            return new DraftService(pool, new FixedRandom());
        }

        [Test]
        public void TryOpenDraft_OffersDistinctChoices()
        {
            DraftService service = CreateService();

            Assert.That(service.TryOpenDraft(), Is.True);

            Assert.That(service.IsPending, Is.True);
            Assert.That(service.CurrentChoices.Count, Is.EqualTo(3));
            Assert.That(service.CurrentChoices[0].Id, Is.Not.EqualTo(service.CurrentChoices[1].Id));
            Assert.That(service.CurrentChoices[1].Id, Is.Not.EqualTo(service.CurrentChoices[2].Id));
        }

        [Test]
        public void TryChoose_AppliesModifiersAndClosesDraft()
        {
            DraftService service = CreateService();
            service.TryOpenDraft();
            string pickedId = service.CurrentChoices[0].Id;

            Assert.That(service.TryChoose(pickedId), Is.True);

            Assert.That(service.IsPending, Is.False);
            Assert.That(service.ChosenIds, Is.EquivalentTo(new[] { pickedId }));
            Assert.That(service.Modifiers.UnitModifiers.HpMultiplier, Is.GreaterThan(1f));
        }

        [Test]
        public void TryChoose_UnknownId_KeepsDraftOpen()
        {
            DraftService service = CreateService();
            service.TryOpenDraft();

            Assert.That(service.TryChoose("nope"), Is.False);
            Assert.That(service.IsPending, Is.True);
        }

        [Test]
        public void TryOpenDraft_WhilePending_ReturnsFalse()
        {
            DraftService service = CreateService();
            service.TryOpenDraft();

            Assert.That(service.TryOpenDraft(), Is.False);
        }

        [Test]
        public void TryOpenDraft_SmallPool_ReturnsFalse()
        {
            DraftService service = CreateService(poolSize: 2);

            Assert.That(service.TryOpenDraft(), Is.False);
            Assert.That(service.IsPending, Is.False);
        }

        [Test]
        public void Ctor_DuplicateIds_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                new DraftService(new[] { Option("same"), Option("same") }, new FixedRandom()));
        }

        [Test]
        public void MultipleDrafts_StackModifiers()
        {
            DraftService service = CreateService();

            service.TryOpenDraft();
            service.TryChoose(service.CurrentChoices[0].Id);
            float afterFirst = service.Modifiers.UnitModifiers.HpMultiplier;

            service.TryOpenDraft();
            service.TryChoose(service.CurrentChoices[0].Id);

            Assert.That(service.Modifiers.UnitModifiers.HpMultiplier, Is.GreaterThan(afterFirst));
            Assert.That(service.ChosenIds.Count, Is.EqualTo(2));
        }

        [Test]
        public void TryOpenDraft_RaisesOpenedOnce()
        {
            DraftService service = CreateService();
            int opened = 0;
            service.Opened += () => opened++;

            service.TryOpenDraft();

            Assert.That(opened, Is.EqualTo(1));
        }

        [Test]
        public void TryOpenDraft_Failure_DoesNotRaiseOpened()
        {
            DraftService service = CreateService(poolSize: 2);
            int opened = 0;
            service.Opened += () => opened++;

            Assert.That(service.TryOpenDraft(), Is.False);
            Assert.That(opened, Is.EqualTo(0));
        }

        [Test]
        public void TryChoose_RaisesChosenWithId()
        {
            DraftService service = CreateService();
            service.TryOpenDraft();
            string pickedId = service.CurrentChoices[1].Id;
            string reported = null;
            service.Chosen += id => reported = id;

            Assert.That(service.TryChoose(pickedId), Is.True);

            Assert.That(reported, Is.EqualTo(pickedId));
        }

        [Test]
        public void TryChoose_UnknownId_DoesNotRaiseChosen()
        {
            DraftService service = CreateService();
            service.TryOpenDraft();
            int chosen = 0;
            service.Chosen += _ => chosen++;

            Assert.That(service.TryChoose("nope"), Is.False);
            Assert.That(chosen, Is.EqualTo(0));
        }

        [Test]
        public void OpenedHandler_CanReadCurrentChoices()
        {
            DraftService service = CreateService();
            int visible = -1;
            service.Opened += () => visible = service.CurrentChoices.Count;

            service.TryOpenDraft();

            Assert.That(visible, Is.EqualTo(DraftService.DefaultChoicesPerDraft));
        }
    }
}
