using System;
using System.Text.Json.Serialization;

namespace ConsoleApp3.shop
{
    // ENUMы магазина
    public enum Availability { InStock, OutOfStock, Preorder }
    public enum Category { Weapon, Armor, Artifact, Potion, Misc }
    public enum Condition { New, Used, Refurbished }

    // Модель записи товара в магазине
    public class ShopItem
    {
        // Ключ в словаре (Id) — строка, генерируемый GUID по умолчанию
        public string Id { get; set; }

        // Ссылка на объект из игры — сохраняем как имя/идентификатор (InternalItemName)
        public string InternalItemName { get; set; }

        // Enums
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Availability Availability { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Category Category { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Condition? Condition { get; set; }

        // Строковые поля
        public string SellerName { get; set; }
        public string Description { get; set; }

        // Числовые поля
        public int StockCount { get; set; }     // >= 0
        public double Price { get; set; }       // >= 0

        // Автогенерируемое поле
        public DateTime DateAdded { get; set; }

        // Новый флаг проклятия
        public bool IsCursed { get; set; } = false;

        public ShopItem()
        {
            // конструктор для десериализации
        }

        public static class ShopService
        {
            public static ShopManager Manager { get; set; }
        }

        // Удобный фабричный метод при интерактивном создании
        public static ShopItem CreateNew()
        {
            var it = new ShopItem();
            it.Id = Guid.NewGuid().ToString();
            it.DateAdded = DateTime.UtcNow;
            return it;
        }

        public override string ToString()
        {
            return $"Id={Id} | {InternalItemName} | Cat={Category} | Avail={Availability} | Price={Price} | Stock={StockCount} | Condition={Condition?.ToString() ?? "N/A"} | Seller={SellerName} | Cursed={IsCursed} | Added={DateAdded:yyyy-MM-dd}";
        }

        // Валидация полей при вставке/обновлении
        public void Validate()
        {
            if (Price < 0) throw new ArgumentException("Price must be >= 0");
            if (StockCount < 0) throw new ArgumentException("StockCount must be >= 0");
            if (string.IsNullOrWhiteSpace(InternalItemName)) throw new ArgumentException("InternalItemName required");
            if (string.IsNullOrWhiteSpace(SellerName)) SellerName = "Unknown";
            // Доп. проверки — при необходимости
        }
    }
}
