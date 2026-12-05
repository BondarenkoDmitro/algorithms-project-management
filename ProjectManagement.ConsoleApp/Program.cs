using System.Diagnostics;
using ProjectManagement.Algorithms.Common;
using ProjectManagement.Algorithms.Comparators;
using ProjectManagement.Algorithms.Heap;
using ProjectManagement.ConsoleApp.Benchmark;
using ProjectManagement.Core.Generators;
using ProjectManagement.Core.Models;

// Генератор тестових наборів задач: 5 видів, однаковий розмір, фіксований seed.
var generator = new TaskDataGenerator();

// Список алгоритмів сортування за уніфікованим інтерфейсом ISortingAlgorithm<TaskItem>.
// Усі чотири реалізації готові (етап 3), тому меню працює з ними однаково.
ISortingAlgorithm<TaskItem>[] algorithms =
{
    new HeapSort(),
    new QuickSort(),
    new MergeSort(),
    new InsertionSort()
};

// Головне меню: працює, поки користувач не введе 0 (або не закриє ввід).
while (true)
{
    // 1. Вибір типу набору даних.
    Console.WriteLine();
    Console.WriteLine("Що згенерувати?");
    Console.WriteLine("  1 - випадкові задачі");
    Console.WriteLine("  2 - відсортовані");
    Console.WriteLine("  3 - зворотний порядок");
    Console.WriteLine("  4 - з дублікатами");
    Console.WriteLine("  5 - майже відсортовані");
    Console.WriteLine("  6 - перевірити всі алгоритми на однакових наборах");
    Console.WriteLine("  7 - бенчмарк усіх алгоритмів з експортом у CSV");
    Console.WriteLine("  8 - демонстрація черги задач за пріоритетом");
    Console.WriteLine("  0 - вихід");
    Console.Write("Ваш вибір: ");

    var choice = Console.ReadLine();

    // null означає, що ввід закінчився (Ctrl+Z або кінець файлу) — виходимо, а не циклимось.
    if (choice is null or "0")
        break;

    // 1а. Самоперевірка коректності: кожен алгоритм сортує копію того самого
    // набору, результат звіряється з еталонним Array.Sort.
    if (choice == "6")
    {
        RunVerification();
        continue;
    }

    // 1б. Бенчмарк (етап 4): усі алгоритми × 5 наборів × N до 100 000, експорт у CSV.
    if (choice == "7")
    {
        RunBenchmark();
        continue;
    }

    // 1в. Демонстрація пріоритетної черги на двійковій купі.
    if (choice == "8")
    {
        DemoPriorityQueue();
        continue;
    }

    // 2. Розмір набору. int.TryParse не падає на "abc", а повертає false.
    Console.Write("Скільки задач? ");
    if (!int.TryParse(Console.ReadLine(), out var count) || count <= 0)
    {
        Console.WriteLine("Потрібне додатне ціле число.");
        continue;
    }

    // 3. Створення набору обраним генератором.
    TaskItem[] tasks;
    switch (choice)
    {
        case "1":
            tasks = generator.GenerateRandom(count);
            break;
        case "2":
            tasks = generator.GenerateSorted(count);
            break;
        case "3":
            tasks = generator.GenerateReverse(count);
            break;
        case "4":
            tasks = generator.GenerateDuplicates(count);
            break;
        case "5":
            tasks = generator.GenerateNearlySorted(count);
            break;
        default:
            Console.WriteLine("Невідомий пункт меню.");
            continue;
    }

    // 4. Показуємо, що створили (до сортування).
    Console.WriteLine($"Створено {tasks.Length} задач:");
    PrintTable(tasks);

    // 5. Вибір алгоритму сортування. 0 — залишити набір як є.
    Console.WriteLine();
    Console.WriteLine("Сортувати цей набір?");
    for (var i = 0; i < algorithms.Length; i++)
        Console.WriteLine($"  {i + 1} - {algorithms[i].Name}");
    Console.WriteLine("  0 - не сортувати");
    Console.Write("Ваш вибір: ");

    var sorterChoice = Console.ReadLine();

    if (sorterChoice == "0")
        continue;

    // 6. Сортування і статистика (час, порівняння, перестановки).
    if (!int.TryParse(sorterChoice, out var sorterIndex) || sorterIndex < 1 || sorterIndex > algorithms.Length)
    {
        Console.WriteLine("Невідомий пункт меню.");
        continue;
    }

    var algorithm = algorithms[sorterIndex - 1];
    var stats = algorithm.Sort(tasks);            // сортує масив на місці
    Console.WriteLine();
    Console.WriteLine($"Після {algorithm.Name}:");
    PrintTable(tasks);                            // той самий масив, вже впорядкований
    Console.WriteLine(stats);                     // SortStatistics.ToString()
}

// Друк таблиці задач: шапка з фіксованими колонками + до 20 рядків.
// Ширини колонок ті самі, що в TaskItem.ToString(): 4, 32, 9, 10, 5 (усього 68).
void PrintTable(TaskItem[] tasks)
{
    Console.WriteLine($"{ "№",4}  {"Назва",-32}  {"Пріоритет",-9}  {"Дедлайн",-10}  {"Год",5}");
    Console.WriteLine(new string('-', 68));
    foreach (var task in tasks.Take(20))
        Console.WriteLine(task);
    if (tasks.Length > 20)
        Console.WriteLine($"  ... і ще {tasks.Length - 20} задач");
}

// Перевірка коректності (етап 3): усі алгоритми отримують однакові набори
// різних типів і розмірів, результат кожного звіряється з еталоном Array.Sort.
void RunVerification()
{
    // Кожен тип набору — з тим самим генератором, що і в меню.
    (string Label, Func<int, TaskItem[]> Generate)[] sets =
    {
        ("Random", generator.GenerateRandom),
        ("Sorted", generator.GenerateSorted),
        ("Reverse", generator.GenerateReverse),
        ("Duplicates", generator.GenerateDuplicates),
        ("NearlySorted", generator.GenerateNearlySorted)
    };

    // Розміри: крайні випадки (1, 2, 3) і типові робочі обсяги.
    int[] sizes = { 1, 2, 3, 17, 100, 1_000, 5_000 };

    Console.WriteLine();
    Console.WriteLine("Перевірка: чи всі алгоритми сортують однаково з Array.Sort");
    Console.WriteLine(new string('-', 110));

    var failures = 0;
    var checks = 0;

    foreach (var (label, generate) in sets)
    {
        foreach (var size in sizes)
        {
            var sample = generate(size);

            // Еталон: та сама копія, відсортована стандартним Array.Sort.
            var expected = (TaskItem[])sample.Clone();
            Array.Sort(expected);

            foreach (var algorithm in algorithms)
            {
                var copy = (TaskItem[])sample.Clone();
                var stats = algorithm.Sort(copy);

                var ok = copy.SequenceEqual(expected);
                checks++;
                if (!ok)
                    failures++;

                Console.WriteLine(
                    $"  {(ok ? "OK  " : "FAIL")}  {label,-12} n={size,6}  {algorithm.Name,-13} " +
                    $"порівнянь: {stats.Comparisons,12:N0}  перестановок: {stats.Swaps,12:N0}  час: {stats.ElapsedMilliseconds,8:F3} мс");
            }
        }
    }

    Console.WriteLine(new string('-', 110));
    Console.WriteLine(failures == 0
        ? $"Успіх: {checks} перевірок, усі алгоритми дали правильний порядок."
        : $"ПРОВАЛ: {failures} з {checks} перевірок дали неправильний порядок.");
}

// Бенчмарк (етап 4): послідовно проганяє всі алгоритми на всіх наборах
// усіх розмірів плану, пише кожен замір у CSV і показує прогрес.
void RunBenchmark()
{
    Console.Write($"Максимальний N ({string.Join(", ", BenchmarkRunner.StandardSizes)}) [Enter = 100000]: ");
    var input = Console.ReadLine();

    // null — ввід закінчився, повертаємось у меню, а не падаємо.
    if (input is null)
        return;

    var maxSize = BenchmarkRunner.StandardSizes[^1];
    if (!string.IsNullOrWhiteSpace(input) && (!int.TryParse(input, out maxSize) || maxSize < BenchmarkRunner.StandardSizes[0]))
    {
        Console.WriteLine($"Потрібне ціле число не менше {BenchmarkRunner.StandardSizes[0]}.");
        return;
    }

    var sizes = BenchmarkRunner.SizesUpTo(maxSize);
    var path = BenchmarkCsvWriter.ResolveOutputPath();
    var rows = new List<BenchmarkRow>();
    var started = Stopwatch.StartNew();

    Console.WriteLine($"Розміри: {string.Join(", ", sizes.Select(size => size.ToString("N0")))}; алгоритмів: {algorithms.Length}; наборів: 5");
    Console.WriteLine($"CSV: {path}");
    Console.WriteLine("Увага: InsertionSort на 50 000–100 000 працює десятки секунд — це очікувано для O(n^2).");

    using (var writer = BenchmarkCsvWriter.CreateWriter(path))
    {
        writer.WriteLine(BenchmarkCsvWriter.Header);

        BenchmarkRunner.Run(sizes, algorithms,
            row =>
            {
                // Пишемо і скидаємо на диск одразу: довгий прогін не втратиться,
                // навіть якщо вікно закриють посередині.
                writer.WriteLine(BenchmarkCsvWriter.FormatRow(row));
                writer.Flush();
                rows.Add(row);

                Console.WriteLine(
                    $"  {row.Algorithm,-13} {row.DataSet,-13} n={row.Size,7:N0}  " +
                    $"порівнянь: {row.Comparisons,14:N0}  перестановок: {row.Swaps,14:N0}  " +
                    $"час: {row.Milliseconds,9:F3} мс{(row.SortedCorrectly ? "" : "  <-- ПОМИЛКА ПОРЯДКУ")}");
            },
            message => Console.WriteLine($"\n{message}"));
    }

    started.Stop();

    Console.WriteLine();
    Console.WriteLine($"Готово: {rows.Count} замірів за {started.Elapsed.TotalSeconds:F1} с");
    if (rows.Any(row => !row.SortedCorrectly))
        Console.WriteLine("УВАГА: частина прогонів дала неправильний порядок — перевірте алгоритм!");

    PrintBenchmarkSummary(rows);
    Console.WriteLine($"CSV збережено: {path}");
    Console.WriteLine("Для звіту запускайте у Release: dotnet run -c Release --project ProjectManagement.ConsoleApp");
}

// Зведена таблиця часу на найбільшому N — те, що йде в розділ 4 звіту.
void PrintBenchmarkSummary(List<BenchmarkRow> rows)
{
    if (rows.Count == 0)
        return;

    var biggest = rows.Max(row => row.Size);
    var names = rows.Where(row => row.Size == biggest).Select(row => row.Algorithm).Distinct().ToList();

    Console.WriteLine();
    Console.WriteLine($"Час (медіана, мс) при N = {biggest:N0}:");
    Console.Write($"{"Набір",-14}");
    foreach (var name in names)
        Console.Write($"{name,14}");
    Console.WriteLine();

    foreach (var group in rows.Where(row => row.Size == biggest).GroupBy(row => row.DataSet))
    {
        Console.Write($"{group.Key,-14}");
        foreach (var name in names)
        {
            var row = group.FirstOrDefault(item => item.Algorithm == name);
            Console.Write(row is null ? $"{'-',14}" : $"{row.Milliseconds,14:F3}");
        }
        Console.WriteLine();
    }
}

// Демонстрація черги задач за пріоритетом (двійкова купа, етап 4).
// Купа порівнює TaskItem через CompareTo, тому в корені завжди найважливіша задача:
// спочатку вищий пріоритет, потім найближчий дедлайн, потім менший Id.
void DemoPriorityQueue()
{
    Console.WriteLine();
    Console.WriteLine("Черга задач за пріоритетом (двійкова купа):");

    var heap = new BinaryHeap();
    var demo = new[]
    {
        new TaskItem(1, "Оновити документацію", DateTime.Today.AddDays(10), TaskPriority.Low, 4),
        new TaskItem(2, "Код-рев'ю модуля оплат", DateTime.Today.AddDays(3), TaskPriority.High, 2),
        new TaskItem(3, "Зустріч із замовником", DateTime.Today.AddDays(1), TaskPriority.Critical, 1.5),
        new TaskItem(4, "Виправити дефект у звіті", DateTime.Today.AddDays(2), TaskPriority.Critical, 3),
        new TaskItem(5, "Написати тести", DateTime.Today.AddDays(7), TaskPriority.Medium, 6),
        new TaskItem(6, "Підготувати демо", DateTime.Today.AddDays(14), TaskPriority.Medium, 5)
    };

    foreach (var task in demo)
    {
        heap.Insert(task);
        Console.WriteLine($"  додано: {task}");
    }

    Console.WriteLine($"\nУ купі {heap.Count} задач. Витягуємо по одній — найважливіша першою:");
    var position = 1;
    while (!heap.IsEmpty)
        Console.WriteLine($"  {position++}. {heap.ExtractRoot()}");
}
