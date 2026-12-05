using ProjectManagement.Algorithms.Common;
using ProjectManagement.Core.Generators;
using ProjectManagement.Core.Models;

namespace ProjectManagement.ConsoleApp.Benchmark;

// Один рядок результатів: який алгоритм, на якому наборі й розмірі,
// скільки операцій виконав і скільки часу витратив.
public sealed record BenchmarkRow(
    string Algorithm,
    string DataSet,
    int Size,
    long Comparisons,
    long Swaps,
    double Milliseconds,
    bool SortedCorrectly);

// Автоматизований бенчмарк (етап 4): усі алгоритми по черзі сортують
// однакові набори даних однакових розмірів, тому результати порівнювані.
public static class BenchmarkRunner
{
    // Розміри з плану проєкту: N = 100, 1 000, 10 000, 50 000, 100 000.
    public static readonly int[] StandardSizes = { 100, 1_000, 10_000, 50_000, 100_000 };

    // Розміри, що не перевищують заданий максимум (для швидкого пробного прогону).
    public static int[] SizesUpTo(int maxSize)
    {
        var sizes = StandardSizes.Where(size => size <= maxSize).ToArray();
        return sizes.Length > 0 ? sizes : new[] { StandardSizes[0] };
    }

    // На малих N час вимірюється в межах шуму, тому беремо медіану кількох прогонів.
    // На великих N один прогін триває довго, і повторів не робимо.
    public static int RepeatsFor(int size) => size <= 1_000 ? 5 : size <= 10_000 ? 3 : 1;

    // Прогін бенчмарку. Кожен готовий рядок одразу віддається в onRow,
    // щоб виклик міг писати його в CSV і показувати прогрес у консолі.
    public static void Run(
        int[] sizes,
        IReadOnlyList<ISortingAlgorithm<TaskItem>> algorithms,
        Action<BenchmarkRow> onRow,
        Action<string>? onMessage = null)
    {
        var generator = new TaskDataGenerator();

        foreach (var (label, produce) in DataSets(generator))
        {
            foreach (var size in sizes)
            {
                onMessage?.Invoke($"Набір {label}, n = {size:N0}");

                // Один екземпляр набору на всі алгоритми: вони отримують його копії,
                // тому порівняння йде на ідентичних даних.
                var sample = produce(size);

                foreach (var algorithm in algorithms)
                {
                    var repeats = RepeatsFor(size);
                    var times = new double[repeats];
                    long comparisons = 0;
                    long swaps = 0;
                    var sortedCorrectly = true;

                    for (var run = 0; run < repeats; run++)
                    {
                        var copy = (TaskItem[])sample.Clone();
                        var stats = algorithm.Sort(copy);

                        times[run] = stats.ElapsedMilliseconds;
                        comparisons = stats.Comparisons;
                        swaps = stats.Swaps;
                        sortedCorrectly &= IsSorted(copy);
                    }

                    Array.Sort(times);
                    var median = times[times.Length / 2];

                    onRow(new BenchmarkRow(algorithm.Name, label, size, comparisons, swaps, median, sortedCorrectly));
                }
            }
        }
    }

    // П'ять типів наборів із генератора предметної області.
    private static (string Label, Func<int, TaskItem[]> Produce)[] DataSets(TaskDataGenerator generator) => new[]
    {
        ("Random", (Func<int, TaskItem[]>)generator.GenerateRandom),
        ("Sorted", generator.GenerateSorted),
        ("Reverse", generator.GenerateReverse),
        ("Duplicates", generator.GenerateDuplicates),
        ("NearlySorted", generator.GenerateNearlySorted)
    };

    // Контроль коректності під час бенчмарку: масив справді впорядкований.
    private static bool IsSorted(TaskItem[] array)
    {
        for (var i = 1; i < array.Length; i++)
            if (array[i - 1].CompareTo(array[i]) > 0)
                return false;

        return true;
    }
}
