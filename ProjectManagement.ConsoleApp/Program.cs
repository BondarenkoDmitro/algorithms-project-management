using System.Diagnostics;
using ProjectManagement.Algorithms.Common;
using ProjectManagement.Algorithms.Comparators;
using ProjectManagement.Algorithms.Heap;
using ProjectManagement.Core.Generators;
using ProjectManagement.ConsoleApp.Benchmark;
using ProjectManagement.Core.Models;

// Ширина інтерфейсу підлаштовується під вікно консолі: 70..74 символи.
// Якщо вікно вужче — рядки переносяться і рамка «ламається», тому спершу пробуємо його розширити.
TryWidenConsole();

var consoleWidth = 80;
try
{
    consoleWidth = Console.WindowWidth;
}
catch (IOException)
{
    // вивід перенаправлено (файл, пайп) — вважаємо, що місця достатньо
}

var uiWidth = Math.Clamp(consoleWidth - 2, 70, 74);

// Генератор тестових наборів задач: 5 видів, однаковий розмір, фіксований seed.
var generator = new TaskDataGenerator();

// Усі алгоритми за одним інтерфейсом — меню працює з ними однаково.
ISortingAlgorithm<TaskItem>[] algorithms =
{
    new HeapSort(),
    new QuickSort(),
    new MergeSort(),
    new InsertionSort()
};

// Поточний набір даних: null означає "ще не створений".
TaskItem[]? current = null;
string currentLabel = "";

// Скільки разів міряємо кожен алгоритм. Час на малих наборах — шум,
// тому беремо найкращий прогін після прогріву (JIT).
const int Runs = 5;

// Кеш вимірювань: один і той самий набір + алгоритм міряємо лише раз,
// щоб у меню й у порівнянні показувались однакові цифри.
var measurements = new Dictionary<(TaskItem[] Set, string Algorithm), (SortStatistics Stats, TaskItem[] Sorted)>();

// ================= РІВЕНЬ 1: вхідний екран =================
while (true)
{
    Header("КУРСОВА РОБОТА · СОРТУВАННЯ З ПІРАМІДАЛЬНИМ ЯК БАЗОВИМ");
    Console.WriteLine("  1 - Умови завдання (що робить програма)");
    Console.WriteLine("  2 - Перейти до завдання");
    Console.WriteLine("  0 - Вихід");
    Line();
    Console.Write("Ваш вибір: ");

    var choice = Console.ReadLine();

    if (choice is null or "0")
        break;

    switch (choice)
    {
        case "1":
            ShowTaskInfo();
            break;
        case "2":
            WorkMenu();
            break;
        default:
            Console.WriteLine("  Невідомий пункт меню.");
            break;
    }
}

// ================= ЕКРАН: умови завдання =================
void ShowTaskInfo()
{
    Header("УМОВИ ЗАВДАННЯ");
    Console.WriteLine("  Тема: структури даних та алгоритми під час керування проєктами.");
    Console.WriteLine("  Мета: порівняти алгоритми сортування з пірамідальним (HeapSort)");
    Console.WriteLine("  як базовим — на однакових наборах задач.");
    Console.WriteLine();
    Console.WriteLine("  Що робить програма:");
    Console.WriteLine("   1) генерує набори задач 5 типів: випадкові, відсортовані,");
    Console.WriteLine("      зворотний порядок, з дублікатами, майже відсортовані;");
    Console.WriteLine("   2) сортує їх чотирма алгоритмами та міряє час, кількість");
    Console.WriteLine("      порівнянь і перестановок;");
    Console.WriteLine("   3) показує, який алгоритм найшвидший на поточному наборі;");
    Console.WriteLine("   4) демонструє двійкову купу як чергу задач за пріоритетом.");
    Console.WriteLine();
    Console.WriteLine("  Задача (TaskItem): пріоритет, дедлайн, оцінка часу, назва.");
    Console.WriteLine("  Порядок задає CompareTo: пріоритет -> дедлайн -> Id.");
    Line();
    Console.Write("  Натисніть Enter, щоб повернутися... ");
    Console.ReadLine();
}

// ================= РІВЕНЬ 2: робоче меню =================
void WorkMenu()
{
    while (true)
    {
        Header("ГОЛОВНЕ МЕНЮ");
        Console.WriteLine(current is null
            ? "  Поточні дані: ще не створені"
            : $"  Поточні дані: {currentLabel}, {current.Length} задач");
        Line();
        Console.WriteLine("  1 - Створити дані (5 типів наборів)");
        Console.WriteLine("  2 - Перевірити алгоритми (сортування + найшвидший)");
        Console.WriteLine("  3 - Черга задач за пріоритетами (BinaryHeap)");
        Console.WriteLine("  4 - Перевірка коректності всіх алгоритмів");
        Console.WriteLine("  5 - Бенчмарк усіх алгоритмів + CSV (N до 100 000)");
        Console.WriteLine("  0 - Назад");
        Line();
        Console.Write("Ваш вибір: ");

        var choice = Console.ReadLine();

        if (choice is null or "0")
            return;

        switch (choice)
        {
            case "1":
                if (CreateDataSet())
                    AlgorithmMenu();      // одразу перекидаємо до перевірки алгоритмів
                break;

            case "2":
                if (current is null && !CreateDataSet())
                    break;
                AlgorithmMenu();
                break;

            case "3":
                if (current is null && !CreateDataSet())
                    break;
                ShowPriorityQueue(current!, currentLabel);
                Pause();
                break;

            case "4":
                RunVerification();
                Pause();
                break;

            case "5":
                RunBenchmark();
                Pause();
                break;

            default:
                Console.WriteLine("  Невідомий пункт меню.");
                break;
        }
    }
}

// ================= СТВОРЕННЯ НАБОРУ ДАНИХ =================
bool CreateDataSet()
{
    Header("СТВОРЕННЯ ДАНИХ");
    Console.WriteLine("  Який набір створити?");
    Console.WriteLine("  1 - випадкові            (Random)");
    Console.WriteLine("  2 - відсортовані         (Sorted)");
    Console.WriteLine("  3 - зворотний порядок    (Reverse)");
    Console.WriteLine("  4 - з дублікатами        (Duplicates)");
    Console.WriteLine("  5 - майже відсортовані   (NearlySorted)");
    Console.WriteLine("  0 - скасувати");
    Line();
    Console.Write("Ваш вибір: ");

    var kind = Console.ReadLine();

    if (kind is null or "0")
        return false;

    Console.Write("  Скільки задач? ");
    if (!int.TryParse(Console.ReadLine(), out var count) || count <= 0)
    {
        Console.WriteLine("  Потрібне додатне ціле число.");
        return false;
    }

    switch (kind)
    {
        case "1":
            current = generator.GenerateRandom(count);
            currentLabel = "випадкові";
            break;
        case "2":
            current = generator.GenerateSorted(count);
            currentLabel = "відсортовані";
            break;
        case "3":
            current = generator.GenerateReverse(count);
            currentLabel = "зворотний порядок";
            break;
        case "4":
            current = generator.GenerateDuplicates(count);
            currentLabel = "з дублікатами";
            break;
        case "5":
            current = generator.GenerateNearlySorted(count);
            currentLabel = "майже відсортовані";
            break;
        default:
            Console.WriteLine("  Невідомий пункт меню.");
            return false;
    }

    Console.WriteLine();
    Console.WriteLine($"  МАСИВ ДАНИХ СТВОРЕНО: {currentLabel}, {current.Length} задач");
    PrintTable(current);
    Pause();
    return true;
}

// ================= РІВЕНЬ 3: перевірка алгоритмів =================
void AlgorithmMenu()
{
    while (true)
    {
        Header("ПЕРЕВІРКА АЛГОРИТМІВ");
        Console.WriteLine($"  Набір: {currentLabel}, {current!.Length} задач");
        Line();

        for (var i = 0; i < algorithms.Length; i++)
        {
            var note = algorithms[i].Name == "HeapSort" ? "   (базовий алгоритм дослідження)" : "";
            Console.WriteLine($"  {i + 1} - {algorithms[i].Name}{note}");
        }

        Console.WriteLine("  5 - Порівняти всі та знайти найшвидший");
        Console.WriteLine("  6 - Змінити набір даних");
        Console.WriteLine("  0 - Назад");
        Line();
        Console.Write("Ваш вибір: ");

        var choice = Console.ReadLine();

        if (choice is null or "0")
            return;

        if (choice == "5")
        {
            CompareSet(current!, currentLabel);
            Pause();
            continue;
        }

        if (choice == "6")
        {
            CreateDataSet();
            continue;
        }

        if (int.TryParse(choice, out var index) && index >= 1 && index <= algorithms.Length)
        {
            SortSet(current!, currentLabel, algorithms[index - 1]);
            Pause();
            continue;
        }

        Console.WriteLine("  Невідомий пункт меню.");
    }
}

// Єдиний спосіб міряти: прогрів (JIT) + Runs прогонів на свіжих копіях,
// беремо найшвидший. Результат кешується на (набір, алгоритм).
(SortStatistics Stats, TaskItem[] Sorted) Measure(ISortingAlgorithm<TaskItem> algorithm, TaskItem[] tasks)
{
    var key = (tasks, algorithm.Name);

    if (measurements.TryGetValue(key, out var cached))
        return cached;

    var warmUp = (TaskItem[])tasks.Clone();
    algorithm.Sort(warmUp);                     // прогрів, не враховується

    SortStatistics? bestStats = null;
    var bestSorted = Array.Empty<TaskItem>();

    for (var run = 0; run < Runs; run++)
    {
        var copy = (TaskItem[])tasks.Clone();
        var stats = algorithm.Sort(copy);

        if (bestStats is null || stats.ElapsedTime < bestStats.ElapsedTime)
        {
            bestStats = stats;
            bestSorted = copy;
        }
    }

    var result = (bestStats!, bestSorted);
    measurements[key] = result;
    return result;
}

// Сортування одним алгоритмом: міряємо через Measure, показуємо відсортовану копію.
void SortSet(TaskItem[] tasks, string label, ISortingAlgorithm<TaskItem> algorithm)
{
    var (stats, sorted) = Measure(algorithm, tasks);

    Header($"{algorithm.Name} · {label} · {sorted.Length} задач");
    PrintTable(sorted);
    Console.WriteLine();
    Console.WriteLine(
        $"  Час: {stats.ElapsedMilliseconds,7:F3} мс | Порівнянь: {stats.Comparisons,9:N0} | " +
        $"Перестановок: {stats.Swaps,9:N0}");
    Console.WriteLine($"  Час — найкращий з {Runs} прогонів після прогріву.");
}

// Порівняння всіх алгоритмів на одному наборі + пошук найшвидшого.
void CompareSet(TaskItem[] tasks, string label)
{
    var expected = (TaskItem[])tasks.Clone();
    Array.Sort(expected);

    Header($"ПОРІВНЯННЯ АЛГОРИТМІВ · {label} · {tasks.Length} задач");

    var head = $"  {"Алгоритм",-19} {"Порівнянь",12} {"Перестановок",14} {"Час, мс",10}   {"Порядок",-7}";
    Console.WriteLine(head);
    Console.WriteLine(new string('-', head.Length));

    var fastest = double.MaxValue;
    var fastestName = "";
    long fewest = long.MaxValue;
    var fewestName = "";

    foreach (var algorithm in algorithms)
    {
        var (stats, sorted) = Measure(algorithm, tasks);
        var ok = sorted.SequenceEqual(expected);

        Console.WriteLine(
            $"  {algorithm.Name,-19} {stats.Comparisons,12:N0} {stats.Swaps,14:N0} " +
            $"{stats.ElapsedMilliseconds,10:F3}   {(ok ? "OK" : "ПОМИЛКА"),-7}");

        if (stats.ElapsedMilliseconds < fastest)
        {
            fastest = stats.ElapsedMilliseconds;
            fastestName = algorithm.Name;
        }

        if (stats.Comparisons < fewest)
        {
            fewest = stats.Comparisons;
            fewestName = algorithm.Name;
        }
    }

    Console.WriteLine();
    Line();
    Console.WriteLine($"  НАЙШВИДШИЙ АЛГОРИТМ: {fastestName} — {fastest:F3} мс");
    Console.WriteLine($"  НАЙМЕНШЕ ПОРІВНЯНЬ:  {fewestName} — {fewest:N0}");
    Line();
    Console.WriteLine($"  Час — найкращий з {Runs} прогонів після прогріву, тому цифри");
    Console.WriteLine("  збігаються з одиночним запуском того самого алгоритму.");
}

// Демонстрація черги задач за пріоритетами на двійковій купі.
// Кожен ExtractRoot повертає найважливішу з тих, що ще залишились.
void ShowPriorityQueue(TaskItem[] tasks, string label)
{
    var heap = new BinaryHeap(tasks.Length);
    foreach (var task in tasks)
        heap.Insert(task);

    Header($"ЧЕРГА ЗА ПРІОРИТЕТАМИ · {label} · {tasks.Length} задач");
    var titleWidth = uiWidth - 42;

    Console.WriteLine("  Наступна в роботу (корінь купи):");
    Console.WriteLine("  " + Row(heap.Peek(), titleWidth));
    Console.WriteLine();

    var head = $"{"Крок",4}  {"№",4}  {"Назва".PadRight(titleWidth)}  {"Пріоритет".PadRight(9)}  " +
               $"{"Дедлайн".PadRight(10)}  {"Год",5}";
    Console.WriteLine(head);
    Console.WriteLine(new string('-', head.Length));

    var step = 0;
    while (!heap.IsEmpty && step < 20)
    {
        step++;
        Console.WriteLine($"{step,4}  {Row(heap.ExtractRoot(), titleWidth)}");
    }

    Console.WriteLine();
    Console.WriteLine(heap.IsEmpty
        ? $"  Усі {step} задач витягнуто — це порядок, у якому їх брати в роботу."
        : $"  Показано перші {step}; у купі залишилось ще {heap.Count} задач.");
}

// Перевірка коректності: усі алгоритми отримують однакові набори
// різних типів і розмірів, результат кожного звіряється з еталоном Array.Sort.
void RunVerification()
{
    (string Label, Func<int, TaskItem[]> Generate)[] sets =
    {
        ("Random", generator.GenerateRandom),
        ("Sorted", generator.GenerateSorted),
        ("Reverse", generator.GenerateReverse),
        ("Dubl.", generator.GenerateDuplicates),
        ("Nearly", generator.GenerateNearlySorted)
    };

    int[] sizes = { 1, 2, 3, 17, 100, 1_000, 5_000 };

    Header("ПЕРЕВІРКА КОРЕКТНОСТІ · усі алгоритми проти Array.Sort");

    var head = $"  {"",-4} {"Набір",-8} {"N",6}  {"Алгоритм",-13} {"Порівн.",9} {"Перест.",9} {"Час",7}";
    Console.WriteLine(head);
    Console.WriteLine(new string('-', head.Length));

    var failures = 0;
    var checks = 0;

    foreach (var (label, generate) in sets)
    {
        foreach (var size in sizes)
        {
            var sample = generate(size);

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
                    $"  {(ok ? "OK" : "FAIL"),-4} {label,-8} {size,6}  {algorithm.Name,-13} " +
                    $"{stats.Comparisons,9:N0} {stats.Swaps,9:N0} {stats.ElapsedMilliseconds,7:F2}");
            }
        }
    }

    Console.WriteLine(new string('-', head.Length));
    Console.WriteLine(failures == 0
        ? $"  Успіх: {checks} перевірок, усі алгоритми дали правильний порядок."
        : $"  ПРОВАЛ: {failures} з {checks} перевірок дали неправильний порядок.");
}

// Таблиця задач: шапка + до 20 рядків. Ширини ті самі, що в TaskItem.ToString().
void PrintTable(TaskItem[] tasks)
{
    var titleWidth = uiWidth - 38;
    var head = $"  {"№",4}  {"Назва".PadRight(titleWidth)}  {"Пріоритет".PadRight(9)}  " +
               $"{"Дедлайн".PadRight(10)}  {"Год",5}";
    Console.WriteLine(head);
    Console.WriteLine(new string('-', head.Length));
    foreach (var task in tasks.Take(20))
        Console.WriteLine("  " + Row(task, titleWidth));
    if (tasks.Length > 20)
        Console.WriteLine($"  ... і ще {tasks.Length - 20} задач");
}

// Один рядок таблиці: назва обрізається під ширину вікна, щоб не ламати рамку.
string Row(TaskItem task, int titleWidth) =>
    $"{task.Id,4}  {Cut(task.Title, titleWidth).PadRight(titleWidth)}  " +
    $"{task.Priority.ToString().PadRight(9)}  {task.Deadline:dd.MM.yyyy}  " +
    $"{task.EstimatedHours.ToString("0.#").PadLeft(5)}";

// Обрізає довгий текст із трикрапкою.
string Cut(string text, int width) =>
    text.Length <= width ? text : text[..(width - 1)] + "…";

// Бенчмарк (етап 4, Олександр): усі алгоритми × 5 наборів × розміри плану.
// Кожен замір одразу пишеться в benchmark_results.csv у корені рішення.
void RunBenchmark()
{
    Header("БЕНЧМАРК · усі алгоритми на всіх наборах");

    Console.WriteLine($"  Розміри з плану: {string.Join(", ", BenchmarkRunner.StandardSizes.Select(size => size.ToString("N0")))}");
    Console.Write("  Максимальний N [Enter = 100 000]: ");

    var input = Console.ReadLine();
    if (input is null)
        return;

    var maxSize = BenchmarkRunner.StandardSizes[^1];
    if (!string.IsNullOrWhiteSpace(input) &&
        (!int.TryParse(input, out maxSize) || maxSize < BenchmarkRunner.StandardSizes[0]))
    {
        Console.WriteLine($"  Потрібне ціле число не менше {BenchmarkRunner.StandardSizes[0]}.");
        return;
    }

    var sizes = BenchmarkRunner.SizesUpTo(maxSize);
    var path = BenchmarkCsvWriter.ResolveOutputPath();
    var rows = new List<BenchmarkRow>();
    var stopwatch = Stopwatch.StartNew();

    Console.WriteLine($"  Замірів буде: {sizes.Length * algorithms.Length * 5}; файл: {path}");
    Console.WriteLine("  Увага: InsertionSort на 50 000–100 000 — десятки секунд, це O(n²).");
    Console.WriteLine();

    var head = $"  {"Алгоритм",-12} {"Набір",-12} {"N",7} {"Порівн.",9} {"Перест.",9} {"Час",7}";
    Console.WriteLine(head);
    Console.WriteLine(new string('-', head.Length));

    using (var writer = BenchmarkCsvWriter.CreateWriter(path))
    {
        writer.WriteLine(BenchmarkCsvWriter.Header);

        BenchmarkRunner.Run(sizes, algorithms,
            row =>
            {
                writer.WriteLine(BenchmarkCsvWriter.FormatRow(row));
                writer.Flush();                 // довгий прогін не втратиться, якщо вікно закриють
                rows.Add(row);

                Console.WriteLine(
                    $"  {row.Algorithm,-12} {row.DataSet,-12} {row.Size,7:N0} {row.Comparisons,9:N0} " +
                    $"{row.Swaps,9:N0} {row.Milliseconds,7:F2}{(row.SortedCorrectly ? "" : "  ПОМИЛКА")}");
            },
            message => Console.WriteLine($"\n  {message}"));
    }

    stopwatch.Stop();

    Console.WriteLine();
    Console.WriteLine($"  Готово: {rows.Count} замірів за {stopwatch.Elapsed.TotalSeconds:F1} с");
    if (rows.Any(row => !row.SortedCorrectly))
        Console.WriteLine("  УВАГА: частина прогонів дала неправильний порядок!");

    PrintBenchmarkSummary(rows);

    Line();
    Console.WriteLine($"  CSV збережено: {path}");
    Console.WriteLine("  Для звіту запускайте в Release: dotnet run -c Release");
}

// Зведена таблиця часу (медіана) на найбільшому N — те, що йде в розділ 4.
void PrintBenchmarkSummary(List<BenchmarkRow> rows)
{
    if (rows.Count == 0)
        return;

    var biggest = rows.Max(row => row.Size);
    var names = rows.Where(row => row.Size == biggest).Select(row => row.Algorithm).Distinct().ToList();

    Console.WriteLine();
    Console.WriteLine($"  Час (медіана, мс) при N = {biggest:N0}:");
    Console.Write($"  {"Набір",-13}");
    foreach (var name in names)
        Console.Write($"{name,14}");
    Console.WriteLine();

    foreach (var group in rows.Where(row => row.Size == biggest).GroupBy(row => row.DataSet))
    {
        Console.Write($"  {group.Key,-13}");
        foreach (var name in names)
        {
            var row = group.FirstOrDefault(item => item.Algorithm == name);
            Console.Write(row is null ? $"{'-',14}" : $"{row.Milliseconds,14:F3}");
        }
        Console.WriteLine();
    }
}

// Рамка із заголовком.
void Header(string title)
{
    Console.WriteLine();
    Console.WriteLine(new string('=', uiWidth));
    Console.WriteLine("  " + title);
    Console.WriteLine(new string('=', uiWidth));
}

// Горизонтальна лінія.
void Line() => Console.WriteLine(new string('-', uiWidth));

// Пауза перед поверненням у меню.
void Pause()
{
    Console.WriteLine();
    Console.Write("  Натисніть Enter, щоб продовжити... ");
    Console.ReadLine();
}

// Пробуємо розширити вікно консолі, щоб 74-символьні рядки не переносились.
// Windows Terminal і перенаправлений вивід розмір змінити не дають — це не помилка.
void TryWidenConsole()
{
    if (!OperatingSystem.IsWindows())
        return;

    try
    {
        if (Console.WindowWidth < 78)
            Console.SetWindowSize(80, Console.WindowHeight);
    }
    catch
    {
        // ignore: консоль не дозволяє змінювати розмір
    }
}
