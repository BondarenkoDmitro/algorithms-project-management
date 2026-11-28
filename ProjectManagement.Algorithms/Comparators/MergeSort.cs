using System.Diagnostics;
using ProjectManagement.Algorithms.Common;
using ProjectManagement.Core.Models;

namespace ProjectManagement.Algorithms.Comparators;

// Сортування злиттям (MergeSort): рекурсивно ділить масив навпіл і зливає
// вже відсортовані половини. Складність завжди O(n log n), сортування стабільне.
// Потребує допоміжного буфера на весь масив (O(n) додаткової пам'яті).
public class MergeSort : ISortingAlgorithm<TaskItem>
{
    public string Name => "MergeSort";

    public SortStatistics Sort(TaskItem[] array)
    {
        ArgumentNullException.ThrowIfNull(array);

        var stats = new SortStatistics
        {
            AlgorithmName = Name,
            ElementsCount = array.Length
        };

        var stopwatch = Stopwatch.StartNew();

        if (array.Length > 1)
        {
            var buffer = new TaskItem[array.Length];
            SortRange(array, buffer, 0, array.Length, stats);
        }

        stopwatch.Stop();
        stats.ElapsedTime = stopwatch.Elapsed;
        return stats;
    }

    // Половинки задаються як [lo, hi): права межа не входить у ділянку.
    private static void SortRange(TaskItem[] array, TaskItem[] buffer, int lo, int hi, SortStatistics stats)
    {
        if (hi - lo <= 1)
            return;

        var mid = lo + (hi - lo) / 2;

        SortRange(array, buffer, lo, mid, stats);
        SortRange(array, buffer, mid, hi, stats);
        Merge(array, buffer, lo, mid, hi, stats);
    }

    // Злиття двох сусідніх відсортованих ділянок [lo, mid) та [mid, hi).
    // У буфер копіюється лише ліва половина, права вже лежить у масиві на місці.
    private static void Merge(TaskItem[] array, TaskItem[] buffer, int lo, int mid, int hi, SortStatistics stats)
    {
        Array.Copy(array, lo, buffer, lo, mid - lo);

        var left = lo;
        var right = mid;
        var target = lo;

        while (left < mid && right < hi)
        {
            // "<=" замість "<" зберігає стабільність: при рівних ключах
            // першим іде елемент із лівої (раніше прочитаної) половини.
            if (Compare(buffer[left], array[right], stats) <= 0)
            {
                array[target++] = buffer[left++];
                stats.Swaps++;   // копіювання елемента зараховуємо як перестановку
            }
            else
            {
                array[target++] = array[right++];
                stats.Swaps++;
            }
        }

        while (left < mid)
        {
            array[target++] = buffer[left++];
            stats.Swaps++;
        }

        // Залишок правої половини вже стоїть на своїх місцях — копіювати не треба.
    }

    private static int Compare(TaskItem a, TaskItem b, SortStatistics stats)
    {
        stats.Comparisons++;
        return a.CompareTo(b);
    }
}
