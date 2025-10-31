using System;
using System.IO;
using System.Linq;

namespace ConsoleApp3.shop
{
    // Класс ShopCLI является консольным интерфейсом для управления магазином
    // Позволяет выполнять команды, фильтровать, добавлять и сохранять товары
    public static class ShopCLI
    {
        // Принимает аргументы командной строки, загружает данные магазина и запускает цикл команд
        public static void Run(string[] args)
        {
            try
            {
                var manager = new ShopManager(); // создаёт экземпляр менеджера магазина

                // Получает путь к JSON-файлу из аргументов или спрашиваем вручную
                string path = null;
                if (args != null && args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
                    path = args[0];

                if (string.IsNullOrWhiteSpace(path))
                {
                    Console.Write("Введите путь к JSON файлу магазина (или Enter для shop.json): ");
                    var p = Console.ReadLine();
                    path = string.IsNullOrWhiteSpace(p) ? "shop.json" : p.Trim();
                }

                // Попытка загрузить магазин из файла
                try
                {
                    manager.LoadFromFile(path);
                    Console.WriteLine($"Загружено {manager.Items.Count} элементов из {path} (инициализировано {manager.InitializedAt:u})");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Не удалось загрузить файл: {ex.Message}. Начинаем с пустой коллекции.");
                }

                // Запускаем интерактивный цикл команд
                CommandLoop(manager, path);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Критическая ошибка в модуле магазина: {ex.Message}");
            }
        }

        // Основной цикл командного интерфейса
        private static void CommandLoop(ShopManager manager, string path)
        {
            Console.WriteLine("Модуль магазина запущен. Введите 'help' для списка команд.");
            bool exit = false;

            // Пока пользователь не введёт "exit" — работа продолжается
            while (!exit)
            {
                Console.Write("\nshop> ");
                var line = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(line)) continue;

                // Разделяем строку на команду и аргументы
                var parts = line.Trim().Split(' ', 2);
                var cmd = parts[0].Trim();
                var arg = parts.Length > 1 ? parts[1].Trim() : "";

                try
                {
                    switch (cmd.ToLowerInvariant())
                    {
                        case "help":
                            PrintHelp(); // вывод списка доступных команд
                            break;

                        case "info":
                            // Краткая информация о коллекции
                            Console.WriteLine($"Тип коллекции: Dictionary<string,ShopItem>");
                            Console.WriteLine($"Дата инициализации: {manager.InitializedAt:u}");
                            Console.WriteLine($"Количество элементов: {manager.Items.Count}");
                            break;

                        case "show":
                            // Показ всех товаров
                            foreach (var it in manager.ShowAll()) Console.WriteLine(it);
                            break;

                        case "insert":
                            // Вставка нового товара
                            var item = InteractiveReadShopItem();
                            manager.Insert(item);
                            Console.WriteLine($"Вставлен элемент с Id={item.Id}");
                            break;

                        case "update":
                            // Обновление существующего товара по Id
                            if (string.IsNullOrWhiteSpace(arg)) { Console.WriteLine("Использование: update id"); break; }
                            if (!manager.TryGet(arg, out var existing)) { Console.WriteLine("Элемент с таким id не найден."); break; }

                            Console.WriteLine("Текущее значение:");
                            Console.WriteLine(existing);

                            var newItem = InteractiveReadShopItem(existing.Id, existing.DateAdded);
                            manager.Insert(newItem);
                            Console.WriteLine("Обновлено.");
                            break;

                        case "remove_key":
                            // Удаление по Id
                            if (string.IsNullOrWhiteSpace(arg)) { Console.WriteLine("Использование: remove_key id"); break; }
                            if (manager.RemoveById(arg)) Console.WriteLine("Удалено.");
                            else Console.WriteLine("Не найдено.");
                            break;

                        case "clear":
                            // Очистка всей коллекции
                            Console.Write("Подтвердите очистку коллекции (yes): ");
                            var ans = Console.ReadLine();
                            if (ans?.ToLowerInvariant() == "yes")
                            {
                                manager.Clear();
                                Console.WriteLine("Коллекция очищена.");
                            }
                            else Console.WriteLine("Отмена.");
                            break;

                        case "save":
                            // Сохранение текущих данных магазина в файл
                            manager.SaveToFile(path);
                            Console.WriteLine($"Сохранено в {path}");
                            break;

                        case "execute_script":
                            // Выполнение списка команд из файла
                            if (string.IsNullOrWhiteSpace(arg)) { Console.WriteLine("execute_script file_name"); break; }
                            RunScript(manager, arg, path);
                            break;

                        // Фильтрация по определённым полям
                        case "filter_category":
                        case "filter_condition":
                        case "filter_availability":
                        case "filter_isscursed":
                        case "filter_sellername":
                        case "filter_price":
                            var idx = cmd.IndexOf('_');
                            var field = cmd.Substring(idx + 1);
                            var res = manager.FilterBy(field, arg);
                            foreach (var i in res) Console.WriteLine(i);
                            break;

                        // Альтернативный способ фильтрации
                        case string s when s.StartsWith("filter_"):
                            var field2 = cmd.Substring("filter_".Length);
                            var res2 = manager.FilterBy(field2, arg);
                            foreach (var i in res2) Console.WriteLine(i);
                            break;

                        // Группировка по полю
                        case string g when g.StartsWith("group_by_"):
                            var field3 = cmd.Substring("group_by_".Length);
                            var groups = manager.GroupByField(field3);
                            foreach (var gr in groups)
                                Console.WriteLine($"{gr.key} => Count={gr.count}, AvgPrice={gr.avgPrice:F2}");
                            break;

                        // Замена, если цена нового товара меньше
                        case "replace_if_lower":
                            if (string.IsNullOrWhiteSpace(arg)) { Console.WriteLine("Использование: replace_if_lower id"); break; }
                            if (!manager.TryGet(arg, out var exi)) { Console.WriteLine("Элемент не найден."); break; }

                            Console.WriteLine("Введите новый элемент (будет сравнение по полю Price):");
                            var candidate = InteractiveReadShopItem(arg, exi.DateAdded);

                            if (manager.ReplaceIfLower(arg, candidate))
                                Console.WriteLine("Заменено (цена меньше).");
                            else
                                Console.WriteLine("Не заменено (цена не меньше).");
                            break;

                        case "exit":
                            // Выход из программы
                            exit = true;
                            break;

                        default:
                            // Если команда не найдена
                            Console.WriteLine("Неизвестная команда. help для списка.");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    // Любая ошибка при выполнении команды
                    Console.WriteLine($"Ошибка: {ex.Message}");
                }
            }

            // После выхода — предлагаем сохранить изменения
            Console.Write("Выйти. Желаете сохранить коллекцию? (yes/no): ");
            var saveAns = Console.ReadLine();
            if (saveAns?.ToLowerInvariant() == "yes")
            {
                try
                {
                    manager.SaveToFile(path);
                    Console.WriteLine($"Сохранено в {path}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка при сохранении: {ex.Message}");
                }
            }
        }

        // Список команд
        private static void PrintHelp()
        {
            Console.WriteLine(@"Список команд:
 help — показать справку
 info — информация о коллекции
 show — вывести все элементы
 insert — добавить элемент (интерактивно)
 update id — обновить элемент
 remove_key id — удалить элемент по id
 clear — очистить коллекцию
 save — сохранить в файл
 execute_script file_name — выполнить команды из файла
 filter_<field> <value> — фильтрация (пример: filter_Category Weapon)
 group_by_<field> — группировка (пример: group_by_Category)
 replace_if_lower id — заменить элемент, если цена нового меньше
 exit — выйти");
        }

        // Интерактивное создание или редактирование товара
        private static ShopItem InteractiveReadShopItem(string forcedId = null, DateTime? forcedDateAdded = null)
        {
            var item = ShopItem.CreateNew();

            if (!string.IsNullOrWhiteSpace(forcedId)) item.Id = forcedId;
            if (forcedDateAdded.HasValue) item.DateAdded = forcedDateAdded.Value;

            Console.Write("InternalItemName (имя предмета): ");
            item.InternalItemName = Console.ReadLine();

            // Доступность
            Console.WriteLine("Availability: " + string.Join(", ", Enum.GetNames(typeof(Availability))));
            while (true)
            {
                Console.Write("Availability: ");
                var a = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(a)) { item.Availability = Availability.InStock; break; }
                if (Enum.TryParse<Availability>(a, true, out var av)) { item.Availability = av; break; }
                Console.WriteLine("Неверное значение. Повторите.");
            }

            // Категория
            Console.WriteLine("Category: " + string.Join(", ", Enum.GetNames(typeof(Category))));
            while (true)
            {
                Console.Write("Category: ");
                var c = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(c)) { item.Category = Category.Misc; break; }
                if (Enum.TryParse<Category>(c, true, out var cat)) { item.Category = cat; break; }
                Console.WriteLine("Неверное значение. Повторите.");
            }

            // Состояние 
            Console.WriteLine("Condition: " + string.Join(", ", Enum.GetNames(typeof(Condition))));
            while (true)
            {
                Console.Write("Condition (пусто = N/A): ");
                var cond = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(cond)) { item.Condition = null; break; }
                if (Enum.TryParse<Condition>(cond, true, out var cc)) { item.Condition = cc; break; }
                Console.WriteLine("Неверное значение. Повторите.");
            }

            // Имя продавца
            Console.Write("SellerName: ");
            item.SellerName = Console.ReadLine();

            // Описание предмета
            Console.Write("Description: ");
            item.Description = Console.ReadLine();

            // Количество на складе
            while (true)
            {
                Console.Write("StockCount (целое >=0): ");
                var s = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(s)) { item.StockCount = 0; break; }
                if (int.TryParse(s, out var sc) && sc >= 0) { item.StockCount = sc; break; }
                Console.WriteLine("Неверный ввод.");
            }

            // Цена
            while (true)
            {
                Console.Write("Price (число >=0): ");
                var p = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(p)) { item.Price = 0; break; }
                if (double.TryParse(p, out var pr) && pr >= 0) { item.Price = pr; break; }
                Console.WriteLine("Неверный ввод.");
            }

            // Признак проклятия
            while (true)
            {
                Console.Write("IsCursed (true/false, пусто=false): ");
                var c = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(c)) { item.IsCursed = false; break; }
                if (bool.TryParse(c, out var b)) { item.IsCursed = b; break; }
                Console.WriteLine("Неверный ввод.");
            }

            Console.WriteLine("Элемент создан/обновлён.");
            return item;
        }

        // Выполнение команд из текстового файла 
        private static void RunScript(ShopManager manager, string scriptFile, string path)
        {
            if (!File.Exists(scriptFile)) { Console.WriteLine("Файл скрипта не найден."); return; }
            var lines = File.ReadAllLines(scriptFile);

            foreach (var line in lines.Select(l => l.Trim()))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue; // пропускаем комментарии

                Console.WriteLine($"> {line}");
                var parts = line.Split(' ', 2);
                var cmd = parts[0];
                var arg = parts.Length > 1 ? parts[1] : "";

                try
                {
                    switch (cmd.ToLowerInvariant())
                    {
                        case "save":
                            manager.SaveToFile(path);
                            Console.WriteLine($"Saved to {path}");
                            break;

                        case "show":
                            foreach (var it in manager.ShowAll()) Console.WriteLine(it);
                            break;

                        case "info":
                            Console.WriteLine($"Count={manager.Items.Count}");
                            break;

                        case "clear":
                            manager.Clear();
                            Console.WriteLine("Cleared");
                            break;

                        case string s when s.StartsWith("remove_key"):
                            var id = arg;
                            if (manager.RemoveById(id))
                                Console.WriteLine("Removed");
                            else
                                Console.WriteLine("Not found");
                            break;

                        default:
                            Console.WriteLine($"Команда '{cmd}' не поддерживается в скриптах (или требует интерактивного ввода).");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка выполнения строки '{line}': {ex.Message}");
                }
            }
        }
    }
}
