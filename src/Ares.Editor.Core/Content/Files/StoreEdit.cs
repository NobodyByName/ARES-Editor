using System.Globalization;
using System.Text.Json.Nodes;
using Ares.Editor.Core.Names;

namespace Ares.Editor.Core.Content.Files;

/// <summary>The products of the store and where they stand on its pages (<c>store.json</c>), with the titles of its rows (<c>store-texts.json</c>).</summary>
public static class StoreEdit
{
    /// <summary>The file with the products and pages.</summary>
    public const string FileName = "store.json";

    /// <summary>The file with the titles.</summary>
    public const string TextsFileName = "store-texts.json";

    private const string ProductId = "productId";
    private const string Currency = "currency";
    private const string Bundle = "bundle";
    private const string Rewards = "rewards";
    private const string Sections = "sections";
    private const string SectionId = "sectionId";
    private const string TypeId = "typeId";
    private const string Entries = "entries";
    private const string EntryId = "entryId";
    private const string Place = "place";

    /// <summary>The products.</summary>
    /// <param name="store">The file.</param>
    /// <returns>The products.</returns>
    public static IEnumerable<JsonObject> Products(JsonNode? store) => JsonEdit.Objects(store, "products");

    /// <summary>The pages.</summary>
    /// <param name="store">The file.</param>
    /// <returns>The pages.</returns>
    public static IEnumerable<JsonObject> Pages(JsonNode? store) => JsonEdit.Objects(store, "views");

    /// <summary>Every place a product is sold at.</summary>
    /// <param name="store">The file.</param>
    /// <returns>The entries, by product, with their page.</returns>
    public static ILookup<long, (JsonObject Page, JsonObject Entry)> Places(JsonNode? store) =>
        Pages(store).SelectMany(page => JsonEdit.Objects(page, Sections).SelectMany(section => JsonEdit.Objects(section, Entries)).Select(entry => (Page: page, Entry: entry))).ToLookup(place => JsonEdit.Id(place.Entry, ProductId));

    /// <summary>The entries of a section as the store shows them.</summary>
    /// <param name="section">The section.</param>
    /// <returns>The entries.</returns>
    public static IReadOnlyList<JsonObject> InOrder(JsonObject section) => [.. JsonEdit.Objects(section, Entries).OrderBy(entry => JsonEdit.Number(entry, Place))];

    /// <summary>Whether a product is a bundle of others.</summary>
    /// <param name="product">The product.</param>
    /// <returns>True if so.</returns>
    public static bool IsBundle(JsonObject product) => JsonEdit.List(product, Bundle) is { Count: > 0 };

    /// <summary>Sells a thing for what most products of its kind cost, in the section with the most products.</summary>
    /// <param name="library">The content files, which no new id may be in.</param>
    /// <param name="names">The names, which know what belongs to a thing.</param>
    /// <param name="thing">The thing.</param>
    /// <returns>The product.</returns>
    public static JsonObject Sell(ContentLibrary library, ContentNames names, GameThing thing)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(thing);
        JsonNode store = library.Require(FileName).Root;
        JsonObject[] single = [.. Products(store).Where(product => !IsBundle(product) && !product.ContainsKey(Currency))];
        JsonObject[] alike = [.. single.Where(product => First(product) is { } first && first.Kind == thing.Kind && first.Slot == thing.Slot)];
        double cost = (alike.Length > 0 ? alike : single).GroupBy(product => JsonEdit.Number(product, "cost") ?? 0).MaxBy(price => price.Count())?.Key ?? 0;
        return Add(library, store, new JsonObject { [ProductId] = null, ["name"] = thing.Name, ["cost"] = JsonEdit.New(cost), [Rewards] = new JsonArray([.. RewardEdit.Of(names.Book, thing.Id)]) });

        GameThing? First(JsonObject product) => JsonEdit.Objects(product, Rewards).Select(reward => names.Of(JsonEdit.Id(reward, "item"))).FirstOrDefault();
    }

    /// <summary>Sells a copy of a product, which has the same name and picture in the game.</summary>
    /// <param name="library">The content files, which no new id may be in.</param>
    /// <param name="product">The product.</param>
    /// <returns>The copy.</returns>
    public static JsonObject Copy(ContentLibrary library, JsonObject product)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(product);
        JsonObject copy = (JsonObject)product.DeepClone();
        JsonEdit.Set(copy, "name", $"{JsonEdit.Text(product, "name")} (2)");
        return Add(library, library.Require(FileName).Root, copy);
    }

    /// <summary>Takes a product out, from every page and bundle.</summary>
    /// <param name="store">The file.</param>
    /// <param name="product">The product.</param>
    public static void Remove(JsonNode store, JsonObject product)
    {
        long id = JsonEdit.Id(product, ProductId);
        foreach ((_, JsonObject entry) in Places(store)[id].ToArray())
        {
            ((JsonArray)entry.Parent!).Remove(entry);
        }

        foreach (JsonObject bundle in Products(store).Where(IsBundle))
        {
            RemoveFromBundle(bundle, id);
        }

        ((JsonArray?)product.Parent)?.Remove(product);
    }

    /// <summary>The products a bundle can be made of besides those it has: single ones for the same currency.</summary>
    /// <param name="store">The file.</param>
    /// <param name="bundle">The bundle.</param>
    /// <returns>The products.</returns>
    public static IEnumerable<JsonObject> CanJoin(JsonNode store, JsonObject bundle)
    {
        HashSet<long> parts = [.. PartsOf(bundle)];
        return Products(store).Where(product => product != bundle && !IsBundle(product) && JsonEdit.Text(product, Currency) == JsonEdit.Text(bundle, Currency) && !parts.Contains(JsonEdit.Id(product, ProductId)));
    }

    /// <summary>The products a bundle is made of.</summary>
    /// <param name="bundle">The bundle.</param>
    /// <returns>Their ids.</returns>
    public static IReadOnlyList<long> PartsOf(JsonObject bundle) => [.. (JsonEdit.List(bundle, Bundle) ?? []).Select(part => (long)(JsonEdit.Number(part) ?? 0))];

    /// <summary>Whether a product's currency has to stay: a bundle and its products cost the same one, and a bundle is no part of another.</summary>
    /// <param name="store">The file.</param>
    /// <param name="product">The product.</param>
    /// <returns>True if so.</returns>
    public static bool IsBundled(JsonNode store, JsonObject product) => IsBundle(product) || Products(store).Any(bundle => PartsOf(bundle).Contains(JsonEdit.Id(product, ProductId)));

    /// <summary>Adds a product to a bundle.</summary>
    /// <param name="bundle">The bundle.</param>
    /// <param name="product">The product's id.</param>
    public static void AddToBundle(JsonObject bundle, long product)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        if (JsonEdit.List(bundle, Bundle) is { } parts)
        {
            parts.Add(JsonEdit.New(product));
        }
        else
        {
            bundle[Bundle] = new JsonArray(JsonEdit.New(product));
        }
    }

    /// <summary>Takes a product out of a bundle.</summary>
    /// <param name="bundle">The bundle.</param>
    /// <param name="product">The product's id.</param>
    public static void RemoveFromBundle(JsonObject bundle, long product)
    {
        if (JsonEdit.List(bundle, Bundle) is not { } parts || parts.FirstOrDefault(part => (long?)JsonEdit.Number(part) == product) is not { } found)
        {
            return;
        }

        parts.Remove(found);
        if (parts.Count == 0)
        {
            bundle.Remove(Bundle);
        }
    }

    /// <summary>Puts a product last in a section.</summary>
    /// <param name="library">The content files, which the new id may not be in.</param>
    /// <param name="section">The section.</param>
    /// <param name="product">The product's id.</param>
    public static void Put(ContentLibrary library, JsonObject section, long product)
    {
        double last = JsonEdit.Objects(section, Entries).Max(entry => JsonEdit.Number(entry, Place)) ?? 0;
        JsonEdit.List(section, Entries)?.Add(new JsonObject { [EntryId] = JsonEdit.New(OfferEdit.NewId(library)), [ProductId] = JsonEdit.New(product), [Place] = JsonEdit.New(last + 1) });
    }

    /// <summary>Moves an entry among those of its section. The server sorts them by their <c>place</c>, not by the list.</summary>
    /// <param name="section">The section.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="by">How many places, -1 for one up.</param>
    public static void Move(JsonObject section, JsonObject entry, int by)
    {
        List<JsonObject> order = [.. InOrder(section)];
        int from = order.IndexOf(entry);
        int to = from + by;
        if (from < 0 || to < 0 || to >= order.Count)
        {
            return;
        }

        double[] places = [.. order.Select(other => JsonEdit.Number(other, Place) ?? 0)];
        order.RemoveAt(from);
        order.Insert(to, entry);
        for (int index = 1; index < places.Length; index++)
        {
            places[index] = Math.Max(places[index], places[index - 1] + 1);
        }

        for (int index = 0; index < places.Length; index++)
        {
            JsonEdit.Set(order[index], Place, places[index]);
        }
    }

    /// <summary>Adds a row of tiles at the end of a page that has some.</summary>
    /// <param name="library">The content files, which the new id may not be in.</param>
    /// <param name="page">The page.</param>
    /// <param name="title">The row's English title.</param>
    public static void AddRow(ContentLibrary library, JsonObject page, string title)
    {
        ArgumentNullException.ThrowIfNull(library);
        if (JsonEdit.List(page, Sections) is not { Count: > 0 } sections)
        {
            return;
        }

        long id = OfferEdit.NewId(library);
        sections.Add(new JsonObject { [SectionId] = JsonEdit.New(id), [TypeId] = sections[^1]![TypeId]?.DeepClone(), [Entries] = new JsonArray() });
        TextEdit.Set((JsonObject)library.Require(TextsFileName).Root, TextEdit.English, [Key(id)], title);
    }

    /// <summary>Takes a row out, with its titles; the server refuses a title without a row.</summary>
    /// <param name="library">The content files.</param>
    /// <param name="section">The row.</param>
    public static void RemoveRow(ContentLibrary library, JsonObject section)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(section);
        ((JsonArray)section.Parent!).Remove(section);
        foreach (JsonObject language in ((JsonObject)library.Require(TextsFileName).Root).Select(language => language.Value).OfType<JsonObject>())
        {
            language.Remove(Key(section));
        }
    }

    /// <summary>
    /// Whether a section is a row with a title of its own, also while its English one is empty: the server refuses a title in another
    /// language without it, so the row must still show what is missing.
    /// </summary>
    /// <param name="library">The content files.</param>
    /// <param name="section">The section.</param>
    /// <returns>True if some language has or shipped with a title for it, or the operator added it.</returns>
    public static bool IsRow(ContentLibrary library, JsonObject section)
    {
        ArgumentNullException.ThrowIfNull(library);
        ContentFile texts = library.Require(TextsFileName);
        return library.Require(FileName).ShippedOf(section) is null
            || new[] { texts.Root, texts.Shipped }.SelectMany(file => (JsonObject)file).Any(language => (language.Value as JsonObject)?.ContainsKey(Key(section)) == true);
    }

    /// <summary>How the titles name a section.</summary>
    /// <param name="section">The section.</param>
    /// <returns>Its id.</returns>
    public static string Key(JsonObject section) => Key(JsonEdit.Id(section, SectionId));

    private static string Key(long id) => id.ToString(CultureInfo.InvariantCulture);

    private static JsonObject Add(ContentLibrary library, JsonNode store, JsonObject product)
    {
        long id = OfferEdit.NewId(library);
        product[ProductId] = JsonEdit.New(id);
        JsonEdit.List(store, "products")?.Add(product);
        if (Pages(store).SelectMany(page => JsonEdit.Objects(page, Sections)).MaxBy(other => JsonEdit.List(other, Entries)?.Count ?? 0) is { } section)
        {
            Put(library, section, id);
        }

        return product;
    }
}
