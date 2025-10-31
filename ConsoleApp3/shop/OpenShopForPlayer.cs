using System;
using System.Linq;
using static ConsoleApp3.shop.ShopItem;

namespace ConsoleApp3.shop
{
    // Класс для интеграции магазина с игровыми механиками
    public static class ShopIntegration
    {
        // Метод клонирования предмета из базы ItemDatabase в новый объект
        private static Item CloneItem(Item src)
        {
            if (src == null) return null; 

            // Если предмет — оружие, создается новый объект Weapon с теми же параметрами
            if (src is Weapon w) return new Weapon(w.Name, w.Value, w.Rarity, w.Category, w.DamageMin, w.DamageMax, w.Affinity);

            // Если предмет — броня, создается новый объект Armor
            if (src is Armor a) return new Armor(a.Name, a.Value, a.Rarity, a.Category, a.ArmorValue, a.Affinity);

            // Если предмет — зелье, создается новый объект Potion
            if (src is Potion p) return new Potion(p.Name, p.Value, p.Rarity, p.HealAmount, p.ManaAmount);

            // Если предмет — артефакт, создается новый объект Artifact
            if (src is Artifact ar) return new Artifact(ar.Name, ar.Value, ar.Rarity, ar.Description, ar.Effect);

            // fallback — если тип неизвестен, возвращаем null
            return null;
        }

        // Открытие магазин для игрока
        public static void OpenShopForPlayer(Player player)
        {
            var manager = ShopService.Manager;
            if (manager == null)
            {
                Console.WriteLine("Магазин временно недоступен (ShopManager не инициализирован).");
                return;
            }

            Console.WriteLine("\n--- Магазин ---");
            Console.WriteLine($"У вас золота: {player.Gold}");

            while (true) // основной цикл магазина
            {
                // Формируется список доступных товаров. Только с положительным StockCount и Availability InStock
                var available = manager.Items.Values
                    .Where(i => i.StockCount > 0 && i.Availability == Availability.InStock)
                    .OrderBy(i => i.Price) // сортировка по цене
                    .ToList();

                // Если нет товаров в наличии — выходим
                if (!available.Any())
                {
                    Console.WriteLine("В магазине нет товаров в наличии.");
                    break;
                }

                // Вывод ассортимента  с индексами
                Console.WriteLine("\nАссортимент (индекс) : Id | Название | Категория | Цена | Остаток | Торговец");
                for (int idx = 0; idx < available.Count; idx++)
                {
                    var it = available[idx];
                    Console.WriteLine($"{idx}) {it.Id} | {it.InternalItemName} | {it.Category} | {it.Price} | x{it.StockCount} | {it.SellerName}");
                }

                // Вывод доступных команд
                Console.WriteLine("\nКоманды: buy <индекс> | buyid <id> | inspect <индекс|id> | leave");
                Console.Write("shop> ");
                var line = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(line)) continue; // пропуск пустого ввода
                var parts = line.Trim().Split(' ', 2);
                var cmd = parts[0].ToLowerInvariant(); // команда
                var arg = parts.Length > 1 ? parts[1].Trim() : ""; // аргумент команды

                // Обработка команд
                if (cmd == "leave" || cmd == "exit")
                {
                    Console.WriteLine("Вы покинули магазин.");
                    break;
                }
                else if (cmd == "buy" && int.TryParse(arg, out int buyIdx))
                {
                    // Покупка по индексу в списке available
                    if (buyIdx < 0 || buyIdx >= available.Count) { Console.WriteLine("Неверный индекс."); continue; }
                    AttemptBuy(player, manager, available[buyIdx]);
                }
                else if (cmd == "buyid")
                {
                    // Покупка по Id
                    if (string.IsNullOrWhiteSpace(arg)) { Console.WriteLine("Укажите id."); continue; }
                    if (!manager.TryGet(arg, out var item)) { Console.WriteLine("Товар с таким id не найден."); continue; }
                    if (item.StockCount <= 0) { Console.WriteLine("Товар недоступен."); continue; }
                    AttemptBuy(player, manager, item);
                }
                else if (cmd == "inspect")
                {
                    // Просмотр подробной информации о товаре
                    ShopItem it = null;
                    if (int.TryParse(arg, out int idx2))
                    {
                        if (idx2 >= 0 && idx2 < available.Count) it = available[idx2];
                    }
                    else if (!string.IsNullOrWhiteSpace(arg))
                    {
                        manager.TryGet(arg, out it); // ищем по Id
                    }

                    if (it == null) { Console.WriteLine("Не найдено."); continue; }

                    Console.WriteLine("---- Подробно ----");
                    Console.WriteLine($"Id: {it.Id}\nName: {it.InternalItemName}\nCategory: {it.Category}\nPrice: {it.Price}\nStock: {it.StockCount}\nSeller: {it.SellerName}\nDesc: {it.Description}\nCursed: {it.IsCursed}");
                }
                else
                {
                    Console.WriteLine("Неизвестная команда магазина.");
                }
            } 
        }

        // Метод попытки покупки предмета игроком
        private static void AttemptBuy(Player player, ShopManager manager, ShopItem shopItem)
        {
            if (shopItem == null) return;

            // Проверка наличия товара
            if (shopItem.StockCount <= 0) { Console.WriteLine("Нет в наличии."); return; }

            // Проверка достаточно ли золота у игрока
            if (player.Gold < (int)Math.Ceiling(shopItem.Price))
            {
                Console.WriteLine($"Недостаточно золота. Нужено {shopItem.Price}, у вас {player.Gold}.");
                return;
            }

            // Поиск прототипа предмета в базе по InternalItemName
            var proto = ItemDatabase.AllItems.FirstOrDefault(i => string.Equals(i.Name, shopItem.InternalItemName, StringComparison.OrdinalIgnoreCase));

            if (proto == null)
            {
                // Если предмет не найден в базе — покупка возможна, но в инвентарь не добавляется
                Console.WriteLine("Товар не распознан в базе предметов — добавление в инвентарь пропущено, но покупка возможна (только уменьшение стока и списание золота).");
            }

            // Списание золота игрока
            bool spent = player.SpendGold((int)Math.Ceiling(shopItem.Price));
            if (!spent) { Console.WriteLine("Ошибка списания золота."); return; }

            // Уменьшение стока и обновление доступности
            shopItem.StockCount--;
            if (shopItem.StockCount <= 0)
            {
                shopItem.StockCount = 0;
                shopItem.Availability = Availability.OutOfStock;
            }

            // Если прототип найден — клонируем и добавляем в инвентарь игрока
            if (proto != null)
            {
                var newItem = CloneItem(proto);
                if (newItem != null)
                {
                    player.AddToInventory(newItem);
                    Console.WriteLine($"Куплено: {newItem}. Золото осталось: {player.Gold}");
                    if (shopItem.IsCursed)
                    {
                        Console.WriteLine("Предмет проклят! При использовании может наложиться негативный эффект.");
                    }
                    return;
                }
            }

            // Если прототип не найден — сообщаем о списании золота и уменьшении стока
            Console.WriteLine($"Покупка произведена (сток уменьшен). Золото осталось: {player.Gold}");
        }
    }
}
