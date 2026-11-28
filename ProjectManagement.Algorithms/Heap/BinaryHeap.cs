using ProjectManagement.Core.Models;

namespace ProjectManagement.Algorithms.Heap;

// Двійкова купа (min-heap за TaskItem.CompareTo): у корені завжди найважливіша задача.
// Зберігається в масиві, без вузлів і посилань:
//   лівий дитина = 2*i + 1, права = 2*i + 2, батько = (i - 1) / 2
public class BinaryHeap
{
    private TaskItem[] _items;
    private int _count;

    public BinaryHeap(int capacity = 16)
    {
        _items = new TaskItem[capacity];
    }

    // Скільки елементів зараз у купі.
    public int Count => _count;

    // Чи купа порожня.
    public bool IsEmpty => _count == 0;

    // Додати задачу в купу.
    public void Insert(TaskItem item)
    {
        if (_count == _items.Length)
            Array.Resize(ref _items, _items.Length * 2);

        _items[_count] = item;
        SiftUp(_count);
        _count++;
    }

    // Забрати найважливішу задачу (корінь) і відновити купу.
    public TaskItem ExtractRoot()
    {
        if (IsEmpty)
            throw new InvalidOperationException("Купа порожня.");

        var root = _items[0];
        _count--;
        _items[0] = _items[_count];
        _items[_count] = null!;

        if (_count > 0)
            SiftDown(0);

        return root;
    }

    // Подивитися корінь, не забираючи його.
    public TaskItem Peek()
    {
        if (IsEmpty)
            throw new InvalidOperationException("Купа порожня.");

        return _items[0];
    }

    // Підняти елемент вгору, поки він важливіший за свого батька.
    private void SiftUp(int index)
    {
        while (index > 0)
        {
            var parent = (index - 1) / 2;
            if (_items[index].CompareTo(_items[parent]) >= 0)
                return;

            (_items[index], _items[parent]) = (_items[parent], _items[index]);
            index = parent;
        }
    }

    // Опустити елемент вниз до важливішого з двох дітей.
    private void SiftDown(int index)
    {
        while (true)
        {
            var left = 2 * index + 1;
            var right = 2 * index + 2;

            if (left >= _count)
                return;

            var best = left;
            if (right < _count && _items[right].CompareTo(_items[left]) < 0)
                best = right;

            if (_items[index].CompareTo(_items[best]) <= 0)
                return;

            (_items[index], _items[best]) = (_items[best], _items[index]);
            index = best;
        }
    }
}
