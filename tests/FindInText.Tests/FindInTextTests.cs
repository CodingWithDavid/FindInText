using Bunit;
using FindInTextApp.Components;
using Microsoft.AspNetCore.Components;

namespace FindInText.Tests;

public class FindInTextTests : BunitContext
{
    public FindInTextTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void CaseInsensitiveMatches_HighlightsAllAndReportsCount()
    {
        var reportedCounts = new List<int>();
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Label, "incident report")
            .Add(x => x.Text, "A null reference occurred.\nRetry hit a NULL reference.\nNull Reference again.")
            .Add(x => x.MatchCountChanged, EventCallback.Factory.Create<int>(this, c => reportedCounts.Add(c))));

        cut.Find("input[type='search']").Input("null reference");

        var marks = cut.FindAll("mark");
        Assert.Equal(3, marks.Count);
        Assert.Equal("null reference", marks[0].TextContent);
        Assert.Equal("NULL reference", marks[1].TextContent);
        Assert.Equal("Null Reference", marks[2].TextContent);
        Assert.Contains("active", marks[0].ClassList);
        Assert.Equal("Match 1 of 3.", cut.Find("[role='status']").TextContent);
        Assert.Equal([3], reportedCounts);
    }

    [Fact]
    public void AdjacentMatches_AreNonOverlapping()
    {
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Text, "aaaa"));

        cut.Find("input[type='search']").Input("aa");

        var marks = cut.FindAll("mark");
        Assert.Equal(2, marks.Count);
        Assert.Equal("Match 1 of 2.", cut.Find("[role='status']").TextContent);
        Assert.Equal("aaaa", cut.Find(".content").TextContent);
    }

    [Fact]
    public void PhrasesSpanningLineBreaks_AreMatched()
    {
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Text, "first line\nsecond line\nthird"));

        cut.Find("input[type='search']").Input("line\nsecond");

        var marks = cut.FindAll("mark");
        Assert.Single(marks);
        Assert.Equal("line\nsecond", marks[0].TextContent);
        Assert.Equal("Match 1 of 1.", cut.Find("[role='status']").TextContent);
    }

    [Fact]
    public void EmptyQuery_NoResults_AndQueryLongerThanDocument_HandledCleanly()
    {
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Text, "short"));

        Assert.Equal("Enter a search phrase.", cut.Find("[role='status']").TextContent);
        Assert.All(cut.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));

        cut.Find("input[type='search']").Input("   ");
        Assert.Equal("Enter a search phrase.", cut.Find("[role='status']").TextContent);

        cut.Find("input[type='search']").Input("missing");
        Assert.Equal("No matches.", cut.Find("[role='status']").TextContent);
        Assert.Empty(cut.FindAll("mark"));
        Assert.All(cut.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));

        cut.Find("input[type='search']").Input("query much longer than the document itself");
        Assert.Equal("No matches.", cut.Find("[role='status']").TextContent);
        Assert.Empty(cut.FindAll("mark"));
    }

    [Fact]
    public void PreviousAndNext_WrapAroundWithMultipleAndSingleMatches()
    {
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Text, "one bug, two bug, three bug"));

        cut.Find("input[type='search']").Input("bug");

        var prev = cut.FindAll("button")[0];
        var next = cut.FindAll("button")[1];

        Assert.Equal("Match 1 of 3.", cut.Find("[role='status']").TextContent);

        prev.Click();
        Assert.Equal("Match 3 of 3.", cut.Find("[role='status']").TextContent);
        Assert.Contains("active", cut.FindAll("mark")[2].ClassList);

        next.Click();
        Assert.Equal("Match 1 of 3.", cut.Find("[role='status']").TextContent);
        Assert.Contains("active", cut.FindAll("mark")[0].ClassList);

        next.Click();
        Assert.Equal("Match 2 of 3.", cut.Find("[role='status']").TextContent);
        Assert.Contains("active", cut.FindAll("mark")[1].ClassList);

        // Single match wrap check
        cut.Find("input[type='search']").Input("two");
        Assert.Equal("Match 1 of 1.", cut.Find("[role='status']").TextContent);

        cut.FindAll("button")[1].Click();
        Assert.Equal("Match 1 of 1.", cut.Find("[role='status']").TextContent);

        cut.FindAll("button")[0].Click();
        Assert.Equal("Match 1 of 1.", cut.Find("[role='status']").TextContent);
    }

    [Fact]
    public void TypingKeepsFocusInSearch_NavigationFocusesActiveMatch()
    {
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Text, "alpha beta alpha"));

        cut.Find("input[type='search']").Input("alpha");
        Assert.Empty(JSInterop.Invocations);

        cut.FindAll("button")[1].Click();
        Assert.Contains(JSInterop.Invocations, inv => inv.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ClearingSearch_RemovesHighlightsWithoutChangingText()
    {
        const string original = "Line one.\nLine two with match.";
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Text, original));

        cut.Find("input[type='search']").Input("Line");
        Assert.Equal(2, cut.FindAll("mark").Count);

        cut.Find("input[type='search']").Input("");
        Assert.Empty(cut.FindAll("mark"));
        Assert.Equal(original, cut.Find(".content").TextContent);
        Assert.Equal("Enter a search phrase.", cut.Find("[role='status']").TextContent);
    }

    [Fact]
    public void HtmlLookingText_RendersAsLiteralTextNotMarkup()
    {
        const string payload = "Check <script>alert(1)</script> and <b>bold</b>";
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Text, payload));

        cut.Find("input[type='search']").Input("<script>");

        Assert.Empty(cut.FindAll("script"));
        Assert.Empty(cut.FindAll("b"));
        Assert.Single(cut.FindAll("mark"));
        Assert.Equal("<script>", cut.Find("mark").TextContent);
        Assert.Equal(payload, cut.Find(".content").TextContent);
    }

    [Fact]
    public void ReplacingDocument_RebuildsMatchesWithoutRaisingCallback()
    {
        var callbackCount = 0;
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Label, "note")
            .Add(x => x.Text, "error one and error two")
            .Add(x => x.MatchCountChanged, EventCallback.Factory.Create<int>(this, _ => callbackCount++)));

        cut.Find("input[type='search']").Input("error");
        Assert.Equal(1, callbackCount);
        Assert.Equal("Match 1 of 2.", cut.Find("[role='status']").TextContent);

        cut.Render(p => p
            .Add(x => x.Label, "note")
            .Add(x => x.Text, "single error only")
            .Add(x => x.MatchCountChanged, EventCallback.Factory.Create<int>(this, _ => callbackCount++)));

        Assert.Equal(1, callbackCount);
        Assert.Equal("Match 1 of 1.", cut.Find("[role='status']").TextContent);
        Assert.Single(cut.FindAll("mark"));
    }

    [Fact]
    public void AccessibilityStructure_UsesAssociatedLabelAndStatusRole()
    {
        var cut = Render<FindInTextApp.Components.FindInText>(p => p
            .Add(x => x.Label, "incident report")
            .Add(x => x.Text, "sample"));

        var label = cut.Find("label");
        Assert.Contains("Find in incident report", label.TextContent);
        Assert.NotNull(label.QuerySelector("input[type='search']"));
        Assert.Equal("incident report", cut.Find(".content").GetAttribute("aria-label"));
        Assert.NotNull(cut.Find("[role='status']"));
    }
}
