using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ConsoleApp3.shop
{
    // Класс ShopManager отвечает за загрузку, хранение и управление товарами магазина
    public class ShopManager
    {
        // Словарь всех товаров магазина
        public Dictionary<string, ShopItem> Items { get; private set; } = new();

        // Время инициализации менеджера магазина 
        public DateTime InitializedAt { get; private set; }

        // Настройки сериализации JSON 
        private JsonSerializerOptions jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        // Конструктор создаёт новый пустой менеджер и запоминает время инициализации
        public ShopManager()
        {
            InitializedAt = DateTime.UtcNow;
        }

        // Загружает коллекцию товаров из указанного JSON-файла
        public void LoadFromFile(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    // Если файл отсутствует, то создаём пустую коллекцию товаров
                    Items = new Dictionary<string, ShopItem>();
                    InitializedAt = DateTime.UtcNow;
                    return;
                }

                // Чтение данных из файла.
                using var fs = File.OpenRead(path);
                var dict = JsonSerializer.Deserialize<Dictionary<string, ShopItem>>(fs, jsonOptions);
                Items = dict ?? new Dictionary<string, ShopItem>();

                // Проверка, что у каждого товара есть Id и дата добавления
                foreach (var kv in Items)
                {
                    var it = kv.Value;
                    if (string.IsNullOrWhiteSpace(it.Id)) it.Id = kv.Key; // Если Id пуст - используем ключ словаря
                    if (it.DateAdded == default) it.DateAdded = DateTime.UtcNow; // Заполняем дату добавления, если отсутствует
                }

                InitializedAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                
                throw new InvalidOperationException($"Ошибка загрузки файла JSON: {ex.Message}", ex);
            }
        }

        // Сохранение текущие товары магазина в JSON-файл
        public void SaveToFile(string path)
        {
            try
            {
                using var fs = File.Create(path);
                JsonSerializer.Serialize(fs, Items, jsonOptions);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Ошибка сохранения в файл: {ex.Message}", ex);
            }
        }

        // Добавляет или обновляет товар в магазине
        public void Insert(ShopItem item)
        {
            item.Validate(); // Проверка корректности данных
            if (string.IsNullOrWhiteSpace(item.Id)) item.Id = Guid.NewGuid().ToString(); // Новый уникальный Id
            if (item.DateAdded == default) item.DateAdded = DateTime.UtcNow;
            Items[item.Id] = item; // Сохраняем товар в словарь
        }

        // Удаляет товар по Id
        public bool RemoveById(string id) => Items.Remove(id);

        // Попытка получить товар по Id
        public bool TryGet(string id, out ShopItem item) => Items.TryGetValue(id, out item);

        // Очищает весь список товаров 
        public void Clear() => Items.Clear();

        // Возвращает все товары в порядке добавления
        public IEnumerable<ShopItem> ShowAll() => Items.Values.OrderBy(x => x.DateAdded);

        // Заменяет существующий товар, если новая цена ниже текущей
        public bool ReplaceIfLower(string id, ShopItem newItem)
        {
            if (!Items.TryGetValue(id, out var existing)) return false;
            if (newItem.Price < existing.Price)
            {
                newItem.Id = id;
                newItem.DateAdded = existing.DateAdded;
                Items[id] = newItem;
                return true;
            }
            return false;
        }

        // Выполняет фильтрацию товаров по заданному полю и значению
        public IEnumerable<ShopItem> FilterBy(string field, string value)
        {
            field = field.ToLowerInvariant();
            switch (field)
            {
                case "category":
                    if (Enum.TryParse<Category>(value, true, out var cat))
                        return Items.Values.Where(i => i.Category == cat);
                    return Enumerable.Empty<ShopItem>();

                case "condition":
                    if (Enum.TryParse<Condition>(value, true, out var cond))
                        return Items.Values.Where(i => i.Condition == cond);
                    return Enumerable.Empty<ShopItem>();

                case "availability":
                    if (Enum.TryParse<Availability>(value, true, out var av))
                        return Items.Values.Where(i => i.Availability == av);
                    return Enumerable.Empty<ShopItem>();

                case "isscursed":
                case "iscursed":
                    if (bool.TryParse(value, out var b)) return Items.Values.Where(i => i.IsCursed == b);
                    return Enumerable.Empty<ShopItem>();

                case "sellername":
                    return Items.Values.Where(i =>
                        !string.IsNullOrEmpty(i.SellerName) &&
                        i.SellerName.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0);

                case "price":
                    if (double.TryParse(value, out var p)) return Items.Values.Where(i => Math.Abs(i.Price - p) < 1e-6);
                    return Enumerable.Empty<ShopItem>();

                default:
                    return Enumerable.Empty<ShopItem>();
            }
        }

        // Группирует товары по указанному полю 
        public IEnumerable<(string key, int count, double avgPrice)> GroupByField(string field)
        {
            field = field.ToLowerInvariant();
            switch (field)
            {
                case "category":
                    return Items.Values.GroupBy(i => i.Category.ToString())
                        .Select(g => (g.Key, g.Count(), g.Average(i => i.Price)));

                case "condition":
                    return Items.Values.GroupBy(i => i.Condition?.ToString() ?? "N/A")
                        .Select(g => (g.Key, g.Count(), g.Average(i => i.Price)));

                case "iscursed":
                case "isscursed":
                    return Items.Values.GroupBy(i => i.IsCursed.ToString())
                        .Select(g => (g.Key, g.Count(), g.Average(i => i.Price)));

                default:
                    return Enumerable.Empty<(string, int, double)>();
            }
        }
    }
}
