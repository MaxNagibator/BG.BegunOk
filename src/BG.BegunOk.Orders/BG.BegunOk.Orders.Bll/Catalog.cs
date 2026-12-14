namespace BG.BegunOk.Orders.Bll;

public sealed class Catalog
{
    private readonly Dictionary<string, Product> byId = Products.ToDictionary(product => product.Id);

    public static IReadOnlyList<Product> Products { get; } =
    [
        new("milk", "Молоко 3,2%", "Молочное", "930 мл", 129, "🥛", "blue"),
        new("croissant", "Круассан сливочный", "Выпечка", "75 г", 99, "🥐", "peach"),
        new("banana", "Бананы", "Овощи и фрукты", "500 г", 119, "🍌", "yellow"),
        new("avocado", "Авокадо Хасс", "Овощи и фрукты", "1 шт.", 159, "🥑", "green"),
        new("yogurt", "Йогурт с черникой", "Молочное", "140 г", 79, "🫐", "lilac"),
        new("bread", "Хлеб на закваске", "Выпечка", "350 г", 149, "🍞", "peach"),
        new("tomato", "Томаты черри", "Овощи и фрукты", "250 г", 169, "🍅", "rose"),
        new("juice", "Сок апельсиновый", "Напитки", "1 л", 189, "🍊", "yellow")
    ];

    public Product? Get(string id) => byId.GetValueOrDefault(id);
}

public sealed record Product(string Id, string Name, string Category, string Size, int Price, string Icon, string Color);
