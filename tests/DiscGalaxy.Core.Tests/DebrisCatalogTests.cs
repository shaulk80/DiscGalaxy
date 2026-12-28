using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class DebrisCatalogTests
{
    private const string ValidJson = """
        {
          "kinds": [
            {
              "id": "plate",
              "outline": [ { "x": -40, "y": -30 }, { "x": 40, "y": -30 }, { "x": 0, "y": 40 } ],
              "circles": [ { "x": 0, "y": 5, "radius": 30 } ]
            },
            {
              "id": "beam",
              "outline": [ { "x": -90, "y": -10 }, { "x": 90, "y": -10 }, { "x": 90, "y": 10 }, { "x": -90, "y": 10 } ],
              "circles": [ { "x": -40, "y": 0, "radius": 12 }, { "x": 40, "y": 0, "radius": 12 } ]
            }
          ]
        }
        """;

    /// <summary>How far the outline and the circles of a kind may differ, in pixels at scale 1.</summary>
    private const double MaxMisfit = 10;

    public static TheoryData<string> Kinds()
    {
        return [.. GameDataFiles.Debris().Kinds.Select(kind => kind.Id)];
    }

    [Fact]
    public void Valid_json_is_parsed()
    {
        var catalog = DebrisCatalog.Parse(ValidJson).Value!;

        Assert.Equal(["plate", "beam"], catalog.Kinds.Select(kind => kind.Id));
        Assert.Equal(3, catalog.Find("plate")!.Shape.Corners.Count);
        Assert.Equal([new DebrisCircle(-40, 0, 12), new DebrisCircle(40, 0, 12)], catalog.Find("beam")!.Circles);
        Assert.Null(catalog.Find("couch"));
    }

    [Theory]
    [InlineData("\"kinds\": [", "\"unused\": [")]
    [InlineData("\"kinds\": [", "\"kinds\": null, \"unused\": [")]
    [InlineData("\"id\": \"plate\"", "\"id\": \" \"")]
    [InlineData("\"id\": \"plate\"", "\"id\": \"beam\"")]
    [InlineData("{ \"x\": 0, \"y\": 40 }", "{ \"x\": 0, \"y\": -30 }")]
    [InlineData(", { \"x\": 0, \"y\": 40 }", "")]
    [InlineData("\"outline\": [ { \"x\": -40", "\"outline\": null, \"unused\": [ { \"x\": -40")]
    [InlineData("{ \"x\": 0, \"y\": 5, \"radius\": 30 }", "")]
    [InlineData("{ \"x\": 0, \"y\": 5, \"radius\": 30 }", "null")]
    [InlineData("\"radius\": 30", "\"radius\": 0")]
    [InlineData("\"circles\": [ { \"x\": 0", "\"circles\": null, \"unused\": [ { \"x\": 0")]
    public void Bad_or_missing_values_return_an_error(string validText, string badText)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = DebrisCatalog.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Debris data", result.Error);
    }

    /// <summary>What is bumped is what is seen: along its whole edge, a kind's outline lies on the rim of its circles.</summary>
    [Theory]
    [MemberData(nameof(Kinds))]
    public void The_circles_of_a_kind_match_its_outline(string id)
    {
        var kind = GameDataFiles.Debris().Find(id)!;

        Assert.All(Edge(kind.Shape), point =>
        {
            var offRim = kind.Circles.Min(circle => (point - circle.Shape.Center).Length - circle.Radius);
            Assert.InRange(offRim, -MaxMisfit, MaxMisfit);
        });
    }

    [Fact]
    public void The_debris_field_holds_every_kind()
    {
        var used = GameDataFiles.Arena("debris-field").Pieces.Select(piece => piece.Kind.Id).ToHashSet();

        Assert.All(GameDataFiles.Debris().Kinds, kind => Assert.Contains(kind.Id, used));
    }

    /// <summary>Points along the outline, twenty per edge.</summary>
    private static IEnumerable<Vec2> Edge(Polygon outline)
    {
        const int PerEdge = 20;
        return outline.Corners.Index().SelectMany(entry =>
        {
            var next = outline.Corners[(entry.Index + 1) % outline.Corners.Count];
            return Enumerable.Range(0, PerEdge).Select(step => entry.Item + ((next - entry.Item) * ((double)step / PerEdge)));
        });
    }
}
