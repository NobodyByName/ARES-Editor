using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.Fields;
using Ares.Editor.Core.Names;

namespace Ares.Editor.Core.Tests;

/// <summary>The content library: edits are saved as changes to the shipped files, and files written by hand keep their layout.</summary>
public sealed class ContentLibraryTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_changed_value_keeps_the_layout_around_it()
    {
        const string Text = "{\n  \"range\": { \"min\": 1.50, \"max\": 2 },\n  \"points\": [\n    [1, 2], [3, 4],\n    [5, 6]\n  ]\n}\n";
        JsonNode root = JsonNode.Parse(Text)!;

        JsonEdit.Set((JsonObject)root["range"]!, "max", 3);
        ((JsonArray)root["points"]!).RemoveAt(1);

        Assert.Equal("{\n  \"range\": { \"min\": 1.50, \"max\": 3 },\n  \"points\": [\n    [1, 2],\n    [5, 6]\n  ]\n}\n", JsonTextPatcher.Patch(Text, root));
    }

    [Fact]
    public void Saving_writes_only_the_difference_and_leaves_the_shipped_file_alone()
    {
        const string Shipped = """{ "damage": 1, "zones": { "head": 0.1, "legs": 0.4 }, "tags": ["a", "b"], "old": true }""";
        ContentFile file = Open(Shipped);
        JsonEdit.Set((JsonObject)file.Root["zones"]!, "head", 0.2);
        ((JsonArray)file.Root["tags"]!).Add("c");
        ((JsonObject)file.Root).Remove("old");
        file.Touch();

        file.Save();

        Assert.Equal(Shipped, File.ReadAllText(file.FilePath));
        Assert.Equal("{\n  \"zones\": { \"head\": 0.2 },\n  \"tags\": [\"a\", \"b\", \"c\"],\n  \"old\": { \"$remove\": true }\n}\n", File.ReadAllText(file.ChangesPath));
        Assert.Equal((false, true), (file.IsDirty, file.IsChanged));
        Assert.True(JsonNode.DeepEquals(file.Root, Reopen().Root));
    }

    [Fact]
    public void Entries_with_an_id_are_changed_added_and_removed_one_by_one()
    {
        ContentFile file = Open("""[{ "offerId": 1, "title": "A" }, { "offerId": 2, "title": "B" }, { "offerId": 3, "title": "C" }]""", "trader-offers.json");
        JsonArray offers = (JsonArray)file.Root;
        JsonEdit.Set((JsonObject)offers[1]!, "title", "B2");
        offers.RemoveAt(2);
        offers.Insert(0, new JsonObject { ["offerId"] = JsonEdit.New(9), ["title"] = "New" });
        file.Touch();

        file.Save();

        Assert.Equal("""
            [
              { "offerId": 9, "title": "New" },
              { "offerId": 2, "title": "B2" },
              { "offerId": 3, "$remove": true }
            ]

            """, File.ReadAllText(file.ChangesPath));
        // The server puts what is added last, so that is where the editor shows it.
        Assert.Equal([1, 2, 9], ((JsonArray)file.Root).Select(offer => JsonEdit.Id(offer, "offerId")));
    }

    [Fact]
    public void The_shown_price_is_written_only_when_it_does_not_follow_the_cost()
    {
        ContentFile file = Open("""
            [{ "offerId": 1, "cost": { "discriminant": "itemAmounts", "itemAmounts": [{ "gameAssetId": 5, "amount": 10 }] },
               "costPackage": { "costItems": [{ "gameAssetId": 5, "amount": 10, "durability": 1 }] } }]
            """, "trader-offers.json");
        JsonObject offer = (JsonObject)((JsonArray)file.Root)[0]!;
        JsonEdit.Set((JsonObject)offer["cost"]!["itemAmounts"]![0]!, "amount", 25);
        JsonEdit.Set((JsonObject)offer["costPackage"]!["costItems"]![0]!, "amount", 25);
        file.Touch();
        Assert.Equal("[\n  { \"offerId\": 1, \"cost\": { \"itemAmounts\": [{ \"gameAssetId\": 5, \"amount\": 25 }] } }\n]\n", file.ToChangesText());

        JsonEdit.Set((JsonObject)offer["costPackage"]!["costItems"]![0]!, "amount", 7);

        Assert.Contains("costPackage", file.ToChangesText(), StringComparison.Ordinal);
    }

    [Fact]
    public void Two_entries_with_the_same_id_are_refused_before_anything_is_written()
    {
        ContentFile file = Open("""{ "rules": [{ "name": "A" }] }""", "loot-rules.json");
        ((JsonArray)file.Root["rules"]!).Add(new JsonObject { ["name"] = "A" });
        file.Touch();

        Assert.Contains("twice", Assert.Throws<EditorDataException>(file.Save).Message, StringComparison.Ordinal);
        Assert.False(File.Exists(file.ChangesPath));
    }

    [Fact]
    public void Changes_written_by_hand_are_read_and_keep_their_layout()
    {
        _folder.Write("my-changes/file.json", "{\n    \"b\": 2,\n    \"a\": 5\n}");
        ContentFile file = Open("""{ "a": 1, "b": 2, "c": 3 }""");
        Assert.Equal((5, false, true), (JsonEdit.Number(file.Root, "a"), file.IsDirty, file.IsChanged));

        JsonEdit.Set((JsonObject)file.Root, "a", 6);
        file.Touch();
        file.Save();

        // "b" has the shipped value, but the operator wrote it, so it stays.
        JsonObject written = (JsonObject)JsonNode.Parse(File.ReadAllText(file.ChangesPath))!;
        Assert.Equal((6, 2, 2), (JsonEdit.Number(written, "a"), JsonEdit.Number(written, "b"), written.Count));
    }

    [Fact]
    public void Going_back_to_the_shipped_file_takes_the_changes_away()
    {
        _folder.Write("my-changes/file.json", """{ "a": 5 }""");
        ContentFile file = Open("""{ "a": 1 }""");

        file.RestoreShipped();
        Assert.True(file.IsDirty);
        file.Save();

        Assert.False(File.Exists(file.ChangesPath));
        Assert.Equal((false, false), (file.IsDirty, file.IsChanged));
    }

    [Fact]
    public void Changes_the_server_refuses_are_refused()
    {
        _folder.Write("content/file.json", """{ "a": 1 }""");
        _folder.Write("my-changes/file.json", """{ "b": { "$remove": true } }""");
        Assert.Contains("nothing to take out", Assert.Throws<EditorDataException>(Library).Message, StringComparison.Ordinal);

        File.Delete(Path.Combine(_folder.Path, "my-changes", "file.json"));
        _folder.Write("my-changes/fiel.json", "{}");
        Assert.Contains("fiel.json", Assert.Throws<EditorDataException>(Library).Message, StringComparison.Ordinal);
        return;

        ContentLibrary Library() => ContentLibrary.Load(Path.Combine(_folder.Path, "content"), Path.Combine(_folder.Path, "my-changes"));
    }

    [Fact]
    public void Walks_and_settings_of_plugins_are_left_alone()
    {
        _folder.Write("content/file.json", """{ "a": 1 }""");
        _folder.Write("content/walks/leaper/run.json", "{}");
        _folder.Write("my-changes/walks/leaper/walk.json", "{}");
        _folder.Write("my-changes/plugins/hello.json", "{}");

        ContentLibrary library = ContentLibrary.Load(Path.Combine(_folder.Path, "content"), Path.Combine(_folder.Path, "my-changes"));

        Assert.Equal("file.json", Assert.Single(library.Files).Name);
    }

    [Fact]
    public void Edits_all_over_the_shipped_files_come_back_from_their_changes()
    {
        Random random = new(7);
        foreach (ContentFile file in Shipped().Files)
        {
            for (int round = 0; round < 4; round++)
            {
                file.Revert();
                foreach (JsonNode node in Values(file.Root).OrderBy(_ => random.Next()).Take(12).ToArray())
                {
                    Change(node, random);
                }

                file.Touch();
                JsonNode? changes = file.ToChangesText() is { } text ? JsonNode.Parse(text) : null;
                Assert.Equal(file.IsDirty, changes is not null);
            }
        }
    }

    [Fact]
    public void New_entries_look_like_their_neighbours()
    {
        const string Text = "{\n  \"inline\": [\n    { \"item\": \"A\" }\n  ],\n  \"wide\": [\n    {\n      \"id\": 1,\n      \"tags\": []\n    }\n  ],\n  \"none\": []\n}\n";
        JsonNode root = JsonNode.Parse(Text)!;

        ((JsonArray)root["inline"]!).Add(new JsonObject { ["item"] = "B" });
        ((JsonArray)root["wide"]!).Add(JsonNode.Parse("{\"id\":2,\"tags\":[]}"));
        ((JsonArray)root["none"]!).Add(JsonEdit.New(1));

        Assert.Equal("{\n  \"inline\": [\n    { \"item\": \"A\" },\n    { \"item\": \"B\" }\n  ],\n  \"wide\": [\n    {\n      \"id\": 1,\n      \"tags\": []\n    },\n    "
            + "{\n      \"id\": 2,\n      \"tags\": []\n    }\n  ],\n  \"none\": [1]\n}\n", JsonTextPatcher.Patch(Text, root));
    }

    [Fact]
    public void Undoing_an_edit_leaves_the_file_clean()
    {
        ContentFile file = Open("{ \"a\": 1.0 }");
        JsonEdit.Set((JsonObject)file.Root, "a", 2);
        file.Touch();
        Assert.True(file.IsDirty);

        JsonEdit.Set((JsonObject)file.Root, "a", 1);
        file.Touch();

        Assert.False(file.IsDirty);
        Assert.Null(file.ToChangesText());
    }

    [Fact]
    public void A_file_changed_by_something_else_is_not_overwritten()
    {
        ContentFile file = Open("{ \"a\": 1 }");
        JsonEdit.Set((JsonObject)file.Root, "a", 2);
        file.Touch();
        _folder.Write("my-changes/file.json", "{ \"a\": 5 }");

        Assert.Throws<EditorDataException>(file.Save);
        Assert.Equal("{ \"a\": 5 }", File.ReadAllText(file.ChangesPath));
    }

    [Fact]
    public void Every_shipped_file_keeps_its_text_until_a_value_changes()
    {
        Assert.All(Shipped().Files, file =>
        {
            string text = File.ReadAllText(file.FilePath);
            Assert.Equal(text, JsonTextPatcher.Patch(text, file.Root));
        });
    }

    [Fact]
    public void Changing_one_number_of_a_shipped_file_changes_one_line()
    {
        foreach (ContentFile file in Shipped().Files)
        {
            string text = File.ReadAllText(file.FilePath);
            string[] before = text.Split('\n');
            JsonNode[] numbers = [.. Values(file.Root).Where(value => JsonEdit.Number(value) is not null)];
            if (numbers.Length == 0)
            {
                continue;
            }

            JsonNode last = numbers[^1];
            last.ReplaceWith(JsonEdit.New(JsonEdit.Number(last)!.Value + 1));

            string[] after = JsonTextPatcher.Patch(text, file.Root).Split('\n');
            Assert.Equal(before.Length, after.Length);
            Assert.Equal(1, before.Zip(after).Count(pair => pair.First != pair.Second));
        }
    }

    [Fact]
    public void Copying_and_removing_entries_of_shipped_lists_touches_nothing_else()
    {
        foreach (ContentFile file in Shipped().Files)
        {
            string before = File.ReadAllText(file.FilePath);
            foreach (JsonArray list in Values(file.Root).OfType<JsonArray>().Where(list => list.Count > 1).Take(20).ToArray())
            {
                JsonNode? copy = list[^1]?.DeepClone();
                list.Add(copy);
                string longer = JsonTextPatcher.Patch(before, file.Root);
                Assert.True(longer.Length > before.Length, file.Name);
                Assert.True(JsonNode.DeepEquals(JsonNode.Parse(longer), file.Root), file.Name);
                list.RemoveAt(list.Count - 1);
            }

            Assert.Equal(before, JsonTextPatcher.Patch(before, file.Root));
        }
    }

    [Fact]
    public void Fields_show_metres_percent_and_help()
    {
        FieldSpec range = FieldDescriber.Describe("arcs/wasp.json", ["awareness", "hearing", "nearMissRadius"], JsonValue.Create(1000));
        FieldSpec share = FieldDescriber.Describe("player-damage.json", ["hitZones", "headTop"], JsonValue.Create(0.13));
        FieldSpec force = FieldDescriber.Describe("bull-rush.json", ["raider", "full"], JsonValue.Create("medium"));
        FieldSpec durability = FieldDescriber.Describe("loot-contents.json", ["profiles", "extraStack", "entries", "durability"], JsonValue.Create(60));

        Assert.Equal(("m", 0.01m), (range.Unit, range.Scale));
        Assert.Contains("bullet passing this close", range.Help, StringComparison.Ordinal);
        Assert.Equal(FieldKind.Percent, share.Kind);
        Assert.Equal(FieldKind.Choice, force.Kind);
        Assert.Equal(("%", 1m), (durability.Unit, durability.Scale));
    }

    [Theory]
    [InlineData("DA_Item_BasicCamera", "Basic Camera")]
    [InlineData("DA_EnemyType_LightDrone_02", "Light Drone 02")]
    [InlineData("TheDam", "The Dam")]
    public void Technical_names_become_words(string technical, string words) => Assert.Equal(words, Words.Of(technical));

    [Fact]
    public void Nearly_every_id_of_the_shipped_content_has_a_name()
    {
        RealData.RequireGameData();
        ContentLibrary library = Shipped();
        ContentNames names = new(NameBook.Load(RealData.GameDataDirectory!), library);
        string[] unknown = [.. library.Files.Where(file => !file.Name.StartsWith("maps/", StringComparison.Ordinal)).SelectMany(file => Values(file.Root).OfType<JsonObject>()
            .Select(node => (File: file.Name, Id: JsonEdit.Id(node, "gameAssetId")))).Where(entry => entry.Id != 0 && names.Of(entry.Id).Kind == ThingKind.Unknown)
            .GroupBy(entry => entry.File, entry => entry.Id).Select(group => $"{group.Key}: {group.Distinct().Count()} ({string.Join(", ", group.Distinct().Take(4))})")];

        TestContext.Current.TestOutputHelper?.WriteLine(string.Join('\n', unknown));
        Assert.All(library.In("arcs"), file => Assert.NotNull(ArcCatalog.Find(Path.GetFileNameWithoutExtension(file.Name))));
        Assert.DoesNotContain(unknown, line => line.StartsWith("trader-offers", StringComparison.Ordinal) || line.StartsWith("scrappy", StringComparison.Ordinal));
    }

    private static IEnumerable<JsonNode> Values(JsonNode? node)
    {
        if (node is null)
        {
            yield break;
        }

        yield return node;
        IEnumerable<JsonNode?> children = node switch
        {
            JsonObject members => members.Select(member => member.Value),
            JsonArray entries => entries,
            _ => [],
        };
        foreach (JsonNode value in children.SelectMany(Values))
        {
            yield return value;
        }
    }

    // Changes a number, or adds to, copies in or takes out of a list, as the tabs do.
    private static void Change(JsonNode node, Random random)
    {
        if (JsonEdit.Number(node) is { } number && node.Parent is not null && node.Parent is not JsonObject { Parent: JsonArray })
        {
            node.ReplaceWith(JsonEdit.New(number + 1));
        }
        else if (node is JsonArray { Count: > 1 } list)
        {
            if (random.Next(2) == 0)
            {
                list.RemoveAt(random.Next(list.Count));
            }
            else if (list[^1] is JsonObject last && last.DeepClone() is JsonObject copy && last.Select(member => member.Key).FirstOrDefault(name => name.EndsWith("Id", StringComparison.Ordinal) || name is "name" or "id" or "item") is { } key)
            {
                copy[key] = JsonEdit.Text(copy, key) is null ? JsonEdit.New(random.Next()) : $"New {random.Next()}";
                list.Insert(random.Next(list.Count), copy);
            }
        }
    }

    // Nothing is saved, so the changes folder can be one that does not exist.
    private static ContentLibrary Shipped() => ContentLibrary.Load(Path.GetDirectoryName(RealData.ContentFile("loot-rules.json"))!, Path.Combine(Path.GetTempPath(), "ares-editor-no-changes"));

    private ContentFile Open(string text, string name = "file.json")
    {
        _folder.Write($"content/{name}", text);
        return Reopen(name);
    }

    private ContentFile Reopen(string name = "file.json") => ContentFile.Load(Path.Combine(_folder.Path, "content"), Path.Combine(_folder.Path, "my-changes"), name);
}
