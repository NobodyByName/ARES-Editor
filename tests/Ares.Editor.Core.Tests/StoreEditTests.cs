using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.Names;

namespace Ares.Editor.Core.Tests;

/// <summary>The store: what its tab changes, and that saving writes only that.</summary>
public sealed class StoreEditTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public StoreEditTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder.Path, "gamedata"));
        _folder.Write("gamedata/usable-items.json", """[{ "assetId": 1, "technicalName": "DA_Item_Lemon" }, { "assetId": 2, "technicalName": "DA_Item_Rifle" }]""");
        _folder.Write("content/store.json", """
            { "enabled": true, "packsForCoins": true, "currency": "DA_Item_Currency_Hard", "products": [
              { "productId": 10, "name": "Lemon", "cost": 300, "rewards": [{ "item": 1 }] }, { "productId": 11, "name": "Rifle", "cost": 300, "rewards": [{ "item": 2 }] },
              { "productId": 12, "name": "Pack", "cost": 50000, "currency": "DA_Item_GrindCurrency", "rewards": [{ "item": 1, "amount": 9 }] }, { "productId": 13, "name": "Set", "cost": 500, "bundle": [10] }],
              "views": [
                { "viewId": 1, "name": "Everything", "sections": [{ "sectionId": 100, "typeId": 5, "entries": [{ "entryId": 1000, "productId": 10, "place": 1 }, { "entryId": 1001, "productId": 11, "place": 1 }, { "entryId": 1002, "productId": 13, "place": 7 }] }] },
                { "viewId": 2, "name": "Front page", "sections": [{ "sectionId": 200, "typeId": 6, "entries": [{ "entryId": 2000, "productId": 10, "place": 0 }] }] }] }
            """);
        _folder.Write("content/store-texts.json", """{ "en": { "200": "FEATURED" }, "pt-BR": { "200": "DESTAQUES" } }""");
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_price_and_the_packs_are_one_line_each()
    {
        ContentFile file = Library().Require(StoreEdit.FileName);
        JsonEdit.Set((JsonObject)file.Root, "packsForCoins", false);
        JsonEdit.Set(Product(file, 10), "cost", 200);
        file.Touch();

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{ "packsForCoins": false, "products": [{ "productId": 10, "cost": 200 }] }"""), JsonNode.Parse(file.ToChangesText()!)));
        Saves(file);
    }

    [Fact]
    public void A_new_product_is_sold_for_what_its_kind_costs_and_stands_last()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(StoreEdit.FileName);
        ContentNames names = new(NameBook.Load(Path.Combine(_folder.Path, "gamedata")), library);

        JsonObject made = StoreEdit.Sell(library, names, names.Of(2));
        JsonObject copy = StoreEdit.Copy(library, Product(file, 12));

        Assert.Equal((300, "Rifle"), (JsonEdit.Number(made, "cost"), JsonEdit.Text(made, "name")));
        Assert.Equal("Pack (2)", JsonEdit.Text(copy, "name"));
        Assert.Equal([10, 11, 13, Id(made), Id(copy)], StoreEdit.InOrder(Section(file, 0)).Select(Id));
        Saves(file);
    }

    [Fact]
    public void A_removed_product_leaves_pages_and_bundles()
    {
        ContentFile file = Library().Require(StoreEdit.FileName);

        StoreEdit.Remove(file.Root, Product(file, 10));

        Assert.Empty(StoreEdit.Places(file.Root)[10]);
        Assert.False(Product(file, 13).ContainsKey("bundle"));
        Saves(file);
    }

    [Fact]
    public void Only_single_products_for_the_same_currency_join_a_bundle()
    {
        ContentFile file = Library().Require(StoreEdit.FileName);
        JsonObject bundle = Product(file, 13);
        Assert.Equal([11], StoreEdit.CanJoin(file.Root, bundle).Select(Id));
        Assert.Equal([true, false, false, true], StoreEdit.Products(file.Root).Select(product => StoreEdit.IsBundled(file.Root, product)));

        StoreEdit.AddToBundle(bundle, 11);
        StoreEdit.RemoveFromBundle(bundle, 10);

        Assert.Equal([11], StoreEdit.PartsOf(bundle));
        Saves(file);
    }

    [Fact]
    public void Moving_a_product_sets_the_places_the_store_sorts_by()
    {
        ContentFile file = Library().Require(StoreEdit.FileName);
        JsonObject section = Section(file, 0);

        StoreEdit.Move(section, StoreEdit.InOrder(section)[1], -1);
        Assert.Equal([11, 10, 13], StoreEdit.InOrder(section).Select(Id));
        StoreEdit.Move(section, StoreEdit.InOrder(section)[2], 1);

        Assert.Equal([11, 10, 13], StoreEdit.InOrder(section).Select(Id));
        Saves(file);
    }

    [Fact]
    public void A_row_comes_and_goes_with_its_titles()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(StoreEdit.FileName);
        ContentFile texts = library.Require(StoreEdit.TextsFileName);
        JsonObject page = StoreEdit.Pages(file.Root).Last();

        StoreEdit.AddRow(library, page, "MINE");
        JsonObject row = (JsonObject)page["sections"]![1]!;
        Assert.Equal((6, "MINE"), (JsonEdit.Number(row, "typeId"), TextEdit.Get(texts.Root, "en", [StoreEdit.Key(row)])));

        StoreEdit.RemoveRow(library, Section(file, 1));
        Assert.Equal((1, 0), (((JsonObject)texts.Root["en"]!).Count, ((JsonObject)texts.Root["pt-BR"]!).Count));
        Saves(file);
        Saves(texts);
    }

    [Fact]
    public void A_row_stays_one_while_its_English_title_is_empty()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(StoreEdit.FileName);
        JsonObject titles = (JsonObject)library.Require(StoreEdit.TextsFileName).Root;
        JsonObject page = StoreEdit.Pages(file.Root).Last();
        StoreEdit.AddRow(library, page, "MINE");
        JsonObject[] rows = [.. JsonEdit.Objects(page, "sections")];

        foreach (JsonObject row in rows)
        {
            TextEdit.Set(titles, "en", [StoreEdit.Key(row)], string.Empty);
        }

        Assert.All(rows, row => Assert.True(StoreEdit.IsRow(library, row)));
        TextEdit.Set(titles, "pt-BR", ["200"], string.Empty);
        Assert.True(StoreEdit.IsRow(library, rows[0]));
        Assert.False(StoreEdit.IsRow(library, Section(file, 0)));
    }

    private static long Id(JsonObject node) => JsonEdit.Id(node, "productId");

    private static JsonObject Product(ContentFile file, long id) => StoreEdit.Products(file.Root).Single(product => Id(product) == id);

    private static JsonObject Section(ContentFile file, int page) => (JsonObject)StoreEdit.Pages(file.Root).ElementAt(page)["sections"]![0]!;

    // What is saved leads to the same file again when it is read, as the server reads it.
    private void Saves(ContentFile file)
    {
        file.Touch();
        file.Save();
        Assert.False(file.IsDirty);
        Assert.True(JsonNode.DeepEquals(file.Root, Library().Require(file.Name).Root));
    }

    private ContentLibrary Library() => ContentLibrary.Load(Path.Combine(_folder.Path, "content"), Path.Combine(_folder.Path, "my-changes"));
}
