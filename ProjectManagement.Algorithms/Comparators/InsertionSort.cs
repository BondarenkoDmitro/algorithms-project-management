using System.Diagnostics;
using ProjectManagement.Algorithms.Common;
using ProjectManagement.Core.Models;

namespace ProjectManagement.Algorithms.Comparators;

// Сортування вставками (InsertionSort): кожен наступний елемент "просідає"
// вліво, поки не опиниться на своєму місці серед уже впорядкованої частини.
// Складність O(n) на майже відсортованих даних і O(n^2) на реверсі.
public class InsertionSort : ISortingAlgorithm<TaskItem>
{
    public string Name => "InsertionSort";

    public SortStatistics Sort(TaskItem[] array)
    {
        ArgumentNullException.ThrowIfNull(array);

        var stats = new SortStatistics
        {
            AlgorithmName = Name,
            ElementsCount = array.Length
        };

        var stopwatch = Stopwatch.StartNew();

        for (var i = 1; i < array.Length; i++)
        {
            var current = array[i];
            var j = i - 1;

            // Зсуваємо вправо всі елементи, більші за current.
            while (j >= 0 && Compare(array[j], current, stats) > 0)
            {
                array[j + 1] = array[j];
                stats.Swaps++;   // кожен зсув — одна перестановка (копіювання)
                j--;
            }

            // Ставимо current на звільнене місце (якщо хоч один зсув був).
            if (j + 1 != i)
            {
                array[j + 1] = current;
                stats.Swaps++;
            }
        }

        stopwatch.Stop();
        stats.ElapsedTime = stopwatch.Elapsed;
        return stats;
    }

    private static int Compare(TaskItem a, TaskItem b, SortStatistics stats)
    {
        stats.Comparisons++;
        return a.CompareTo(b);
    }
}
