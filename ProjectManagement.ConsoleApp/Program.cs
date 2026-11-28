using ProjectManagement.Algorithms.Common;
using ProjectManagement.Algorithms.Comparators;
using ProjectManagement.Algorithms.Heap;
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
