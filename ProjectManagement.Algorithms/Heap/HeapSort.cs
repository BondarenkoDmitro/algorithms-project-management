using System.Diagnostics;
using ProjectManagement.Algorithms.Common;
using ProjectManagement.Core.Models;

namespace ProjectManagement.Algorithms.Heap;

// Пірамідальне сортування (базовий алгоритм дослідження).
// Працює на місці (in-place), без додаткового масиву.
public class HeapSort : ISortingAlgorithm<TaskItem>
{
    public string Name => "HeapSort";

    // Сортує масив за зростанням TaskItem.CompareTo і повертає статистику.
    public SortStatistics Sort(TaskItem[] array)
    {
        ArgumentNullException.ThrowIfNull(array);

        var stats = new SortStatistics
        {
            AlgorithmName = Name,
            ElementsCount = array.Length
        };

        var stopwatch = Stopwatch.StartNew();

        BuildHeap(array, stats);

        // Друга фаза: корінь (найбільший елемент) міняємо з останнім і "відрізаємо" його,
        // потім відновлюємо купу в залишку. Тому масив заповнюється з кінця.
        for (var end = array.Length - 1; end > 0; end--)
        {
            Swap(array, 0, end, stats);
            SiftDown(array, 0, end, stats);
        }

        stopwatch.Stop();
        stats.ElapsedTime = stopwatch.Elapsed;
        return stats;
    }

    // Перетворює масив у купу, де батько не менший за дітей.
    // Починаємо з середини: елементи після n/2 - це вже готові листки.
    private static void BuildHeap(TaskItem[] array, SortStatistics stats)
    {
        for (var i = array.Length / 2 - 1; i >= 0; i--)
            SiftDown(array, i, array.Length, stats);
    }

    // Опускає елемент вниз до більшого з двох дітей (у межах size).
    private static void SiftDown(TaskItem[] array, int index, int size, SortStatistics stats)
    {
        while (true)
        {
            var left = 2 * index + 1;
            var right = 2 * index + 2;
            var largest = index;

            if (left < size)
            {
                stats.Comparisons++;
                if (array[left].CompareTo(array[largest]) > 0)
                    largest = left;
            }

            if (right < size)
            {
                stats.Comparisons++;
                if (array[right].CompareTo(array[largest]) > 0)
                    largest = right;
            }

            if (largest == index)
                return;

            Swap(array, index, largest, stats);
            index = largest;
        }
    }

    // Обмін двох елементів масиву.
    private static void Swap(TaskItem[] array, int i, int j, SortStatistics stats)
    {
        if (i == j)
            return;

        (array[i], array[j]) = (array[j], array[i]);
        stats.Swaps++;
    }
}
