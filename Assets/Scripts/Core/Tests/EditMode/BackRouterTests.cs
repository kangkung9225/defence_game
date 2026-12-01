using System;
using DefenceGame.Core;
using NUnit.Framework;

namespace DefenceGame.Tests.EditMode
{
    public class BackRouterTests
    {
        [Test]
        public void HandleBack_CallsTopmostHandlerOnly()
        {
            var router = new BackRouter();
            int bottom = 0;
            int top = 0;
            router.Push(() => { bottom++; return true; });
            router.Push(() => { top++; return true; });

            Assert.That(router.HandleBack(), Is.True);
            Assert.That(top, Is.EqualTo(1));
            Assert.That(bottom, Is.EqualTo(0), "가장 위 계층이 먼저 처리해야 합니다.");
        }

        [Test]
        public void HandleBack_TopDeclines_FallsThroughToNext()
        {
            var router = new BackRouter();
            int bottom = 0;
            router.Push(() => { bottom++; return true; });
            router.Push(() => false);

            Assert.That(router.HandleBack(), Is.True);
            Assert.That(bottom, Is.EqualTo(1), "위 계층이 넘기면 아래 계층이 처리합니다.");
        }

        [Test]
        public void HandleBack_NoHandlers_IsFalse()
        {
            var router = new BackRouter();

            Assert.That(router.HandleBack(), Is.False);
        }

        [Test]
        public void HandleBack_AllDecline_IsFalse()
        {
            var router = new BackRouter();
            router.Push(() => false);

            Assert.That(router.HandleBack(), Is.False);
        }

        [Test]
        public void Remove_UnregistersHandler()
        {
            var router = new BackRouter();
            Func<bool> handler = () => true;
            router.Push(handler);

            Assert.That(router.Depth, Is.EqualTo(1));
            Assert.That(router.Remove(handler), Is.True);
            Assert.That(router.Depth, Is.EqualTo(0));
            Assert.That(router.HandleBack(), Is.False);
        }

        [Test]
        public void Push_SameHandlerTwice_IsIgnored()
        {
            var router = new BackRouter();
            Func<bool> handler = () => true;

            router.Push(handler);
            router.Push(handler);

            Assert.That(router.Depth, Is.EqualTo(1));
        }

        [Test]
        public void Push_Null_Throws()
        {
            var router = new BackRouter();

            Assert.Throws<ArgumentNullException>(() => router.Push(null));
        }

        [Test]
        public void Clear_RemovesAllHandlers()
        {
            var router = new BackRouter();
            router.Push(() => true);
            router.Push(() => true);

            router.Clear();

            Assert.That(router.Depth, Is.EqualTo(0));
            Assert.That(router.HandleBack(), Is.False);
        }
    }
}
