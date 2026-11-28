using System.Diagnostics;
using ProjectManagement.Algorithms.Common;
using ProjectManagement.Core.Models;

namespace ProjectManagement.Algorithms.Comparators;

// Швидке сортування (QuickSort) зі схемою розбиття Ломуто.
// Опорний елемент — медіана з трьох (перший, середній, останній): це не дає
// відсортованому та зворотно відсортованому масивам перетворитися на
// найгірший випадок O(n^2), який виникає, коли опорою беруть перший елемент.
// Ділянки коротші за 16 елементів добиваються сортуванням вставками.
// Зауваження: схема Ломуто не групує рівні ключі, тому на масиві з повністю
// однакових ключів час квадратичний. Для TaskItem це неможливо: CompareTo
// розв'язує нічию за Id, тобто порядок строгий. Глибина рекурсії в будь-якому
// разі O(log n) завдяки рекурсії лише в меншу частину.
public class QuickSort : ISortingAlgorithm<TaskItem>
{
    public string Name => "QuickSort";

    // Ділянки коротші за цей поріг добиваються сортуванням вставками:
    // на малих масивах воно швидше за рекурсію з розбиттям.
    private const int InsertionThreshold = 16;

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
            SortRange(array, 0, array.Length - 1, stats);

        stopwatch.Stop();
        stats.ElapsedTime = stopwatch.Elapsed;
        return stats;
    }

    // Межі включні: [left, right].
    private static void SortRange(TaskItem[] array, int left, int right, SortStatistics stats)
    {
        while (left < right)
        {
            if (right - left < InsertionThreshold)
            {
                InsertionSortRange(array, left, right, stats);
                return;
            }

            var pivotIndex = Partition(array, left, right, stats);

            // Рекурсія йде в меншу з двох частин, більша обробляється в циклі.
            // Це обмежує глибину стека величиною O(log n) навіть на поганих розбиттях.
            if (pivotIndex - left < right - pivotIndex)
            {
                SortRange(array, left, pivotIndex - 1, stats);
                left = pivotIndex + 1;
            }
            else
            {
                SortRange(array, pivotIndex + 1, right, stats);
                right = pivotIndex - 1;
            }
        }
    }

    // Розбиття Ломуто: усе, що не більше за опору, збирається зліва від межі.
    // Повертає індекс, на якому опора стала остаточно.
    private static int Partition(TaskItem[] array, int left, int right, SortStatistics stats)
    {
        // Медіану з трьох ставимо в кінець ділянки — там її місце після розбиття.
        var medianIndex = MedianIndex(array, left, right, stats);
        Swap(array, medianIndex, right, stats);

        var pivot = array[right];
        var boundary = left;   // перший індекс, куди ще не покладено «менший» елемент

        for (var i = left; i < right; i++)
        {
            if (Compare(array[i], pivot, stats) <= 0)
            {
                Swap(array, boundary, i, stats);
                boundary++;
            }
        }

        Swap(array, boundary, right, stats);
        return boundary;
    }

    // Індекс медіани з трьох: перший, середній та останній елементи ділянки.
    // Виконує рівно три порівняння, незалежно від того, яка гілка обрана.
    private static int MedianIndex(TaskItem[] array, int left, int right, SortStatistics stats)
    {
        var middle = left + (right - left) / 2;

        var a = array[left];
        var b = array[middle];
        var c = array[right];

        var ab = Compare(a, b, stats);
        var bc = Compare(b, c, stats);
        var ac = Compare(a, c, stats);

        // a <= b: b <= c -> b, інакше a <= c -> c, інакше a
        if (ab < 0)
            return bc < 0 ? middle : (ac < 0 ? right : left);

        // b <= a: c <= b -> b, інакше a <= c -> a, інакше c
        return bc > 0 ? middle : (ac < 0 ? left : right);
    }

    // Доводить коротку ділянку [left, right] сортуванням вставками.
    private static void InsertionSortRange(TaskItem[] array, int left, int right, SortStatistics stats)
    {
        for (var i = left + 1; i <= right; i++)
        {
            var current = array[i];
            var j = i - 1;

            while (j >= left && Compare(array[j], current, stats) > 0)
            {
                array[j + 1] = array[j];
                stats.Swaps++;
                j--;
            }

            if (j + 1 != i)
            {
                array[j + 1] = current;
                stats.Swaps++;
            }
        }
    }

    // Одне порівняння двох елементів із зарахуванням до статистики.
    private static int Compare(TaskItem a, TaskItem b, SortStatistics stats)
    {
        stats.Comparisons++;
        return a.CompareTo(b);
    }

    private static void Swap(TaskItem[] array, int i, int j, SortStatistics stats)
    {
        if (i == j)
            return;

        (array[i], array[j]) = (array[j], array[i]);
        stats.Swaps++;
    }
}
