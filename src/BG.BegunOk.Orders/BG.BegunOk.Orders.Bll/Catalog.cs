namespace BG.BegunOk.Orders.Bll;

public sealed class Catalog
{
    private readonly Dictionary<string, Product> byId = Products.ToDictionary(product => product.Id);

    public static IReadOnlyList<Product> Products { get; } =
    [
        new("milk", "РњРѕР»РѕРєРѕ 3,2%", "РњРѕР»РѕС‡РЅРѕРµ", "930 РјР»", 129, "рџҐ›", "blue"),
        new("croissant", "РљСЂСѓР°СЃСЃР°РЅ СЃР»РёРІРѕС‡РЅС‹Р№", "Р’С‹РїРµС‡РєР°", "75 Рі", 99, "рџҐђ", "peach"),
        new("banana", "Р‘Р°РЅР°РЅС‹", "РћРІРѕС‰Рё Рё С„СЂСѓРєС‚С‹", "500 Рі", 119, "рџЌЊ", "yellow"),
        new("avocado", "РђРІРѕРєР°РґРѕ РҐР°СЃСЃ", "РћРІРѕС‰Рё Рё С„СЂСѓРєС‚С‹", "1 С€С‚.", 159, "рџҐ‘", "green"),
        new("yogurt", "Р™РѕРіСѓСЂС‚ СЃ С‡РµСЂРЅРёРєРѕР№", "РњРѕР»РѕС‡РЅРѕРµ", "140 Рі", 79, "рџ«ђ", "lilac"),
        new("bread", "РҐР»РµР± РЅР° Р·Р°РєРІР°СЃРєРµ", "Р’С‹РїРµС‡РєР°", "350 Рі", 149, "рџЌћ", "peach"),
        new("tomato", "РўРѕРјР°С‚С‹ С‡РµСЂСЂРё", "РћРІРѕС‰Рё Рё С„СЂСѓРєС‚С‹", "250 Рі", 169, "рџЌ…", "rose"),
        new("juice", "РЎРѕРє Р°РїРµР»СЊСЃРёРЅРѕРІС‹Р№", "РќР°РїРёС‚РєРё", "1 Р»", 189, "рџЌЉ", "yellow")
    ];

    public Product? Get(string id) => byId.GetValueOrDefault(id);
}

public sealed record Product(string Id, string Name, string Category, string Size, int Price, string Icon, string Color);
