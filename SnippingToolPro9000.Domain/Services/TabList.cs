using System.Collections.ObjectModel;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// The ordered tabs of one window and which is active, with familiar tabbed-editor rules: closing the
    /// active tab activates its right-hand neighbor (or the left one when it was last), and switching wraps around.
    /// </summary>
    /// <typeparam name="T">The tab item type.</typeparam>
    public sealed class TabList<T>
        where T : class
    {
        private readonly ObservableCollection<T> _items = new();

        public TabList()
        {
            Items = new ReadOnlyObservableCollection<T>(_items);
        }

        /// <summary>Raised after <see cref="Active"/> changes.</summary>
        public event EventHandler? ActiveChanged;

        public ReadOnlyObservableCollection<T> Items { get; }

        public int Count => _items.Count;

        public T? Active { get; private set; }

        public int ActiveIndex => Active == null ? -1 : _items.IndexOf(Active);

        /// <summary>
        /// Maps Ctrl+Alt+1..9 to a tab index the way browsers and Notepad do: 1-8 pick that position, 9 is always the
        /// last tab. Returns -1 when there is no such tab.
        /// </summary>
        public static int ShortcutIndex(int digit, int count)
        {
            if (count <= 0 || digit < 1 || digit > 9)
            {
                return -1;
            }

            if (digit == 9)
            {
                return count - 1;
            }

            return digit <= count ? digit - 1 : -1;
        }

        public int IndexOf(T item) => _items.IndexOf(item);

        public bool Contains(T item) => _items.Contains(item);

        /// <summary>Inserts a tab (at the end when <paramref name="index"/> is null) and optionally activates it.</summary>
        public void Insert(T item, int? index = null, bool activate = true)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (_items.Contains(item))
            {
                throw new InvalidOperationException("The tab is already in this list.");
            }

            var at = Math.Clamp(index ?? _items.Count, 0, _items.Count);
            _items.Insert(at, item);
            if (activate || Active == null)
            {
                Activate(item);
            }
        }

        /// <summary>Removes a tab. When it was active, its neighbor becomes active.</summary>
        public bool Remove(T item)
        {
            var index = _items.IndexOf(item);
            if (index < 0)
            {
                return false;
            }

            var wasActive = ReferenceEquals(item, Active);
            _items.RemoveAt(index);
            if (wasActive)
            {
                SetActive(_items.Count == 0 ? null : _items[Math.Min(index, _items.Count - 1)]);
            }

            return true;
        }

        public void Activate(T item)
        {
            if (!_items.Contains(item))
            {
                throw new ArgumentException("The tab is not in this list.", nameof(item));
            }

            SetActive(item);
        }

        public void ActivateAt(int index)
        {
            if (index >= 0 && index < _items.Count)
            {
                SetActive(_items[index]);
            }
        }

        public void ActivateNext() => ActivateOffset(1);

        public void ActivatePrevious() => ActivateOffset(-1);

        /// <summary>Moves a tab to a new position; the active tab stays active.</summary>
        public void Move(int from, int to)
        {
            if (from < 0 || from >= _items.Count)
            {
                return;
            }

            to = Math.Clamp(to, 0, _items.Count - 1);
            if (from != to)
            {
                _items.Move(from, to);
            }
        }

        /// <summary>Every tab except <paramref name="item"/>, in order (for "Close other tabs").</summary>
        public IReadOnlyList<T> OthersThan(T item) => _items.Where(t => !ReferenceEquals(t, item)).ToList();

        /// <summary>The tabs after <paramref name="item"/>, in order (for "Close tabs to the right").</summary>
        public IReadOnlyList<T> RightOf(T item)
        {
            var index = _items.IndexOf(item);
            return index < 0 ? Array.Empty<T>() : _items.Skip(index + 1).ToList();
        }

        private void ActivateOffset(int offset)
        {
            if (_items.Count == 0)
            {
                return;
            }

            var index = Math.Max(0, ActiveIndex);
            SetActive(_items[(index + offset + _items.Count) % _items.Count]);
        }

        private void SetActive(T? item)
        {
            if (ReferenceEquals(item, Active))
            {
                return;
            }

            Active = item;
            ActiveChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
