using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class TabListTests
    {
        private static (TabList<string> List, string A, string B, string C) ThreeTabs()
        {
            var list = new TabList<string>();
            var (a, b, c) = ("a", "b", "c");
            list.Insert(a);
            list.Insert(b);
            list.Insert(c);
            return (list, a, b, c);
        }

        [Fact]
        public void Insert_AppendsAndActivatesByDefault()
        {
            var (list, _, _, c) = ThreeTabs();
            Assert.Equal(new[] { "a", "b", "c" }, list.Items);
            Assert.Same(c, list.Active);
            Assert.Equal(2, list.ActiveIndex);
        }

        [Fact]
        public void Insert_WithoutActivate_KeepsActiveTab()
        {
            var (list, a, _, _) = ThreeTabs();
            list.Activate(a);
            list.Insert("d", 1, activate: false);
            Assert.Equal(new[] { "a", "d", "b", "c" }, list.Items);
            Assert.Same(a, list.Active);
        }

        [Fact]
        public void Insert_FirstTab_IsAlwaysActivated()
        {
            var list = new TabList<string>();
            list.Insert("a", activate: false);
            Assert.Equal("a", list.Active);
        }

        [Fact]
        public void Insert_SameItemTwice_Throws()
        {
            var (list, a, _, _) = ThreeTabs();
            Assert.Throws<InvalidOperationException>(() => list.Insert(a));
        }

        [Fact]
        public void Remove_ActiveTab_ActivatesRightNeighbor()
        {
            var (list, _, b, c) = ThreeTabs();
            list.Activate(b);
            list.Remove(b);
            Assert.Same(c, list.Active);
        }

        [Fact]
        public void Remove_LastActiveTab_ActivatesLeftNeighbor()
        {
            var (list, _, b, c) = ThreeTabs();
            list.Remove(c);
            Assert.Same(b, list.Active);
        }

        [Fact]
        public void Remove_InactiveTab_KeepsActive()
        {
            var (list, a, _, c) = ThreeTabs();
            list.Remove(a);
            Assert.Same(c, list.Active);
        }

        [Fact]
        public void Remove_OnlyTab_LeavesNoActive()
        {
            var list = new TabList<string>();
            list.Insert("a");
            Assert.True(list.Remove("a"));
            Assert.Null(list.Active);
            Assert.False(list.Remove("a"));
        }

        [Fact]
        public void ActivateNextAndPrevious_WrapAround()
        {
            var (list, a, _, c) = ThreeTabs();
            list.ActivateNext();
            Assert.Same(a, list.Active);
            list.ActivatePrevious();
            Assert.Same(c, list.Active);
        }

        [Fact]
        public void ActiveChanged_FiresOnlyOnChange()
        {
            var (list, _, _, c) = ThreeTabs();
            var count = 0;
            list.ActiveChanged += (_, _) => count++;
            list.Activate(c);
            list.ActivateAt(0);
            list.ActivateAt(99);
            Assert.Equal(1, count);
        }

        [Fact]
        public void Move_ReordersAndKeepsActive()
        {
            var (list, a, _, c) = ThreeTabs();
            list.Move(2, 0);
            Assert.Equal(new[] { "c", "a", "b" }, list.Items);
            Assert.Same(c, list.Active);
            list.Move(0, 10);
            Assert.Equal(new[] { "a", "b", "c" }, list.Items);
            list.Move(-1, 0);
            Assert.Same(a, list.Items[0]);
        }

        [Fact]
        public void OthersThanAndRightOf_ReturnTabsInOrder()
        {
            var (list, a, b, c) = ThreeTabs();
            Assert.Equal(new[] { a, c }, list.OthersThan(b));
            Assert.Equal(new[] { b, c }, list.RightOf(a));
            Assert.Empty(list.RightOf(c));
            Assert.Empty(list.RightOf("missing"));
        }

        [Fact]
        public void Activate_UnknownItem_Throws()
        {
            var (list, _, _, _) = ThreeTabs();
            Assert.Throws<ArgumentException>(() => list.Activate("missing"));
        }

        [Theory]
        [InlineData(1, 3, 0)]
        [InlineData(3, 3, 2)]
        [InlineData(4, 3, -1)]
        [InlineData(9, 3, 2)]
        [InlineData(9, 12, 11)]
        [InlineData(8, 12, 7)]
        [InlineData(0, 3, -1)]
        [InlineData(1, 0, -1)]
        public void ShortcutIndex_MapsDigitsLikeBrowsers(int digit, int count, int expected)
        {
            Assert.Equal(expected, TabList<string>.ShortcutIndex(digit, count));
        }
    }
}
