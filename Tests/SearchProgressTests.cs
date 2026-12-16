using System.Collections.Generic;
using System.Linq;
using Wasteland2AccessibilityMod.Core;
using Xunit;

namespace Wasteland2AccessibilityMod.Tests
{
    public class SearchProgressTests
    {
        // A corridor of places 0 to 9, with a side room 20, 21 off place 2.
        private static IEnumerable<int> Corridor(int place)
        {
            if (place == 20) return new[] { 2, 21 };
            if (place == 21) return new[] { 20 };
            var next = new List<int> { place - 1, place + 1 }.Where(p => p >= 0 && p <= 9).ToList();
            if (place == 2) next.Add(20);
            return next;
        }

        private static List<int> Walk(SearchProgress<int> progress, System.Predicate<int> canReach)
        {
            var route = new List<int>();
            int at = 0;
            progress.Mark(at);
            while (progress.TryNext(at, Corridor, canReach, out int next))
            {
                route.Add(next);
                progress.Mark(next);
                at = next;
            }
            return route;
        }

        [Fact]
        public void GoesEverywhereOnceNearestFirst()
        {
            List<int> route = Walk(new SearchProgress<int>(), _ => true);
            Assert.Equal(11, route.Distinct().Count());
            Assert.Equal(11, route.Count);
            Assert.Equal(new[] { 1, 2 }, route.Take(2));
        }

        [Fact]
        public void AShutDoorIsTriedOnceAndNotWhatLiesBehindIt()
        {
            var progress = new SearchProgress<int>();
            var tried = new List<int>();
            List<int> route = Walk(progress, place =>
            {
                tried.Add(place);
                return place < 5 || place > 9;
            });
            Assert.Equal(new[] { 1, 2, 3, 4, 20, 21 }, route.OrderBy(p => p));
            Assert.Equal(new[] { 5 }, progress.Closed);
            Assert.Single(tried, 5);
            Assert.DoesNotContain(6, tried);
        }

        [Fact]
        public void AnOpenedDoorIsFoundAfterRetry()
        {
            var progress = new SearchProgress<int>();
            Walk(progress, place => place != 5);
            Assert.False(progress.TryNext(0, Corridor, _ => true, out _));
            progress.Retry();
            Assert.True(progress.TryNext(0, Corridor, _ => true, out int next));
            Assert.Equal(5, next);
        }

        [Fact]
        public void ForgettingStartsOver()
        {
            var progress = new SearchProgress<int>();
            Walk(progress, _ => true);
            progress.Forget();
            Assert.False(progress.IsSearched(1));
        }
    }
}
