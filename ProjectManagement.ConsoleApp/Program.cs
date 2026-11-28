using ProjectManagement.Algorithms.Heap;
using ProjectManagement.Core.Generators;
using ProjectManagement.Core.Models;

// Генератор тестових наборів задач: 5 видів, однаковий розмір, фіксований seed.
var generator = new TaskDataGenerator();

// Список алгоритмів сортування: назва і статус готовності.
// Коли Олександр допише QuickSort / MergeSort / InsertionSort, тут змінюється
// лише статус, а в switch нижче додається відповідна гілка.
var algorithms = new (string Name, string Status)[]
{
    ("HeapSort", "готово"),
    ("QuickSort", "ще не реалізований"),
    ("MergeSort", "ще не реалізований"),
    ("InsertionSort", "ще не реалізований")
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
    Console.WriteLine("  0 - вихід");
    Console.Write("Ваш вибір: ");

    var choice = Console.ReadLine();

    // null означає, що ввід закінчився (Ctrl+Z або кінець файлу) — виходимо, а не циклимось.
    if (choice is null or "0")
        break;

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
        Console.WriteLine($"  {i + 1} - {algorithms[i].Name,-14} ({algorithms[i].Status})");
    Console.WriteLine("  0 - не сортувати");
    Console.Write("Ваш вибір: ");

    var sorterChoice = Console.ReadLine();

    if (sorterChoice == "0")
        continue;

    // 6. Сортування і статистика (час, порівняння, перестановки).
    if (sorterChoice == "1")
    {
        var stats = new HeapSort().Sort(tasks);   // сортує масив на місці
        Console.WriteLine();
        Console.WriteLine("Після HeapSort:");
        PrintTable(tasks);                        // той самий масив, вже впорядкований
        Console.WriteLine(stats);                 // SortStatistics.ToString() від Олександра
    }
    else if (sorterChoice is "2" or "3" or "4")
    {
        var index = int.Parse(sorterChoice) - 1;
        Console.WriteLine($"{algorithms[index].Name} ще не реалізований (етап 3, Олександр).");
    }
    else
    {
        Console.WriteLine("Невідомий пункт меню.");
    }
}

// Друк таблиці задач: шапка з фіксованими колонками + до 20 рядків.
// Ширини колонок ті самі, що в TaskItem.ToString(): 4, 32, 9, 10, 5 (усього 68).
void PrintTable(TaskItem[] tasks)
{
    Console.WriteLine($"{"№",4}  {"Назва",-32}  {"Пріоритет",-9}  {"Дедлайн",-10}  {"Год",5}");
    Console.WriteLine(new string('-', 68));
    foreach (var task in tasks.Take(20))
        Console.WriteLine(task);
    if (tasks.Length > 20)
        Console.WriteLine($"  ... і ще {tasks.Length - 20} задач");
}
