using System.Text.RegularExpressions;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Rendering.Tests;

/// <summary>The phone's description page: the same page as <see cref="DescriptionPage.Of"/>, except each mention is a link, so a long press can report it.</summary>
[Unit]
public class DescriptionPageMentionLinksTests
{
    private static readonly Uri Clone = new("https://example.com/clone/");

    private const string Ana = "[Ana](contact:a1 \"{firstName}\")";
    private const string Bo = "[Bo Li](contact:b2 \"{fullName}\")";

    private static string Links(string markdown, bool dark = false) => DescriptionPage.WithMentionLinks(markdown, dark, Clone);

    private static void AssertTag(string html, string pattern) =>
        Assert.Matches(new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline), html);

    /// <summary>The (number, address, text) of every link that carries data-mention, in page order.</summary>
    private static (string Number, string Address, string Text)[] MentionLinks(string page) =>
        Regex.Matches(page, "<a\\b([^>]*\\bdata-mention=\"([^\"]*)\"[^>]*)>(.*?)</a>", RegexOptions.Singleline)
            .Select(m => (m.Groups[2].Value, Regex.Match(m.Groups[1].Value, "\\bhref=\"([^\"]*)\"").Groups[1].Value,
                Regex.Replace(m.Groups[3].Value, "<[^>]*>", "")))
            .ToArray();

    [Fact]
    public void Shows_a_mention_as_a_link_to_its_contact_address_with_the_mention_look_and_number()
    {
        var page = Links($"Hi {Ana}");

        AssertTag(page, "<a\\b(?=[^>]*\\bclass=\"mention\")(?=[^>]*\\bdata-mention=\"0\")(?=[^>]*\\bhref=\"contact:a1\")[^>]*>Ana</a>");
    }

    [Fact]
    public void Shows_no_mention_span()
    {
        var page = Links($"{Ana} and {Bo}");

        Assert.DoesNotContain("<span class=\"mention\"", page, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Numbers_mentions_from_0_in_the_order_they_appear_each_with_its_own_address()
    {
        var page = Links($"{Ana} then {Bo} then {Ana}");

        Assert.Equal([("0", "contact:a1", "Ana"), ("1", "contact:b2", "Bo Li"), ("2", "contact:a1", "Ana")], MentionLinks(page));
    }

    [Fact]
    public void Numbers_a_mention_in_a_heading_a_list_item_and_a_quote_in_document_order()
    {
        var page = Links($"# {Ana}\n\n- {Bo}\n\n> {Ana}");

        Assert.Equal(["0", "1", "2"], MentionLinks(page).Select(m => m.Number));
    }

    [Fact]
    public void Numbers_the_mentions_exactly_as_the_mention_list_finds_them_in_the_same_Markdown()
    {
        var markdown = $"[Ana](contact:a1) `{Ana}`\n\n# {Bo}\n\n- {Ana}\n- [![f](images/a.png)](contact:c3 \"{{fullName}}\") {Bo}";

        var links = MentionLinks(Links(markdown));

        var found = Mentions.In(markdown, title: false);
        Assert.Equal(found.Count, links.Length);
        Assert.Equal(Enumerable.Range(0, found.Count).Select(n => n.ToString()), links.Select(m => m.Number));
        Assert.Equal(found.Select(m => m.StoredText), links.Select(m => m.Text));
    }

    [Fact]
    public void Keeps_the_bold_of_a_mentions_text_inside_its_link()
    {
        var page = Links("[**Ana**](contact:a1 \"{firstName}\")");

        AssertTag(page, "<a\\b[^>]*\\bclass=\"mention\"[^>]*><strong>Ana</strong></a>");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Shows_a_mention_link_without_an_underline(bool dark)
    {
        var page = Links(Ana, dark);

        AssertTag(page, "<style>.*\\.mention\\s*\\{[^}]*text-decoration\\s*:\\s*none");
    }

    [Fact]
    public void Shows_a_web_link_beside_a_mention_as_a_link_without_the_mention_look()
    {
        var page = Links($"{Ana} and [site](https://example.org)");

        AssertTag(page, "<a\\b(?![^>]*mention)[^>]*href=\"https://example.org\"[^>]*>site</a>");
        Assert.Equal([("0", "contact:a1", "Ana")], MentionLinks(page));
    }

    [Theory]
    [InlineData("[Ana](contact:a1)")]
    [InlineData("[![face](images/a.png)](contact:a1 \"{fullName}\")")]
    [InlineData("[Ana][p]\n\n[p]: contact:a1 \"{firstName}\"")]
    [InlineData("`[Ana](contact:a1 \"{firstName}\")`")]
    public void Does_not_make_a_mention_link_of_a_contact_link_that_is_not_a_mention(string notMention)
    {
        var page = Links($"{notMention}\n\n{Bo}");

        Assert.Equal([("0", "contact:b2", "Bo Li")], MentionLinks(page));
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain text with **bold**, `code` and a [link](https://example.org)")]
    [InlineData("# T\n\n![a](images/a.png) :red[x] [Ana](contact:a1)\n\n- [![f](images/a.png)](contact:c3 \"{fullName}\")")]
    public void Returns_the_same_page_as_Of_when_the_text_holds_no_mention(string markdown)
    {
        foreach (var dark in new[] { false, true })
        {
            Assert.Equal(DescriptionPage.Of(markdown, dark, Clone), Links(markdown, dark));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Differs_from_Of_only_in_the_tag_that_holds_each_mention(bool dark)
    {
        var markdown = $"# T\n\n![a](images/a.png) text **bold** {Ana} and {Bo}\n\n- {Ana}";

        var asSpans = Regex.Replace(
            Links(markdown, dark),
            "<a\\b[^>]*\\bdata-mention=\"(\\d+)\"[^>]*>(.*?)</a>",
            "<span class=\"mention\" data-mention=\"$1\">$2</span>",
            RegexOptions.Singleline);

        Assert.Equal(DescriptionPage.Of(markdown, dark, Clone), asSpans);
    }

    [Fact]
    public void Keeps_the_content_security_policy_and_runs_no_script()
    {
        var page = Links(Ana);

        Assert.Contains("default-src 'none'; img-src https://example.com/clone/; style-src 'unsafe-inline'", page);
        Assert.DoesNotContain("<script", page, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("script-src", page, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Leaves_the_page_of_Of_showing_a_mention_as_a_plain_span()
    {
        var page = DescriptionPage.Of(Ana, false, Clone);

        AssertTag(page, "<span class=\"mention\"[^>]*>Ana</span>");
        Assert.DoesNotContain("contact:", page, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("https://example.com/clone")]
    [InlineData("ftp://example.com/clone/")]
    [InlineData("file:///C:/clone/")]
    [InlineData("https://example.com/clone/?query")]
    [InlineData("https://example.com/clone/#fragment")]
    public void Refuses_a_clone_address_that_is_not_an_http_or_https_address_ending_in_a_slash(string address)
    {
        Assert.Throws<ArgumentException>(() => DescriptionPage.WithMentionLinks(Ana, false, new Uri(address)));
    }

    [Fact]
    public void Refuses_a_relative_clone_address()
    {
        Assert.Throws<ArgumentException>(() =>
            DescriptionPage.WithMentionLinks(Ana, false, new Uri("clone/", UriKind.Relative)));
    }

    [Fact]
    public void Refuses_null_Markdown()
    {
        Assert.Throws<ArgumentNullException>(() => DescriptionPage.WithMentionLinks(null!, false, Clone));
    }

    [Fact]
    public void Refuses_a_null_clone_address()
    {
        Assert.Throws<ArgumentNullException>(() => DescriptionPage.WithMentionLinks(Ana, false, null!));
    }
}
