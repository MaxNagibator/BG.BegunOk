namespace BG.BegunOk.Orders.Api.IntegrationTests.DbApi.Entities;

/// <summary>
/// Карточка каталога для подготовки HTTP-сценариев.
/// </summary>
public sealed record CatalogProductTestEntity : BaseTestEntity
{
    public CatalogProductTestEntity(string id, string article)
    {
        Id = id;
        Article = article;
    }

    public string Id { get; set; }
    public string Article { get; set; }
    public string Name { get; set; } = "Тестовый товар";
    public string Category { get; set; } = "Напитки";
    public string Size { get; set; } = "1 л";
    public int Price { get; set; } = 100;
    public string Icon { get; set; } = "📦";
    public string Color { get; set; } = "blue";
    public long Revision { get; set; } = 1;
}
