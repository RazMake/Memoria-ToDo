using System.Text.RegularExpressions;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Rendering.Tests;

/// <summary>The page of one image, for the phone's full-screen viewer: fitted and centered on black, zoomable, no script, images only from the clone.</summary>
[Unit]
public class ImagePageTests
{
    private static readonly Uri Clone = new("https://example.com/clone/");
    private const string Image = "https://example.com/clone/images/t1/i1.png";

    private static string Page(string image = Image) => ImagePage.Of(image, Clone);

    private static void AssertTag(string html, string pattern) =>
        Assert.Matches(new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline), html);

    private static string Style(string page) =>
        Regex.Match(page, "<style[^>]*>(.*?)</style>", RegexOptions.Singleline | RegexOptions.IgnoreCase).Groups[1].Value;

    private static string Policy(string page) =>
        Regex.Match(page, "<meta[^>]*http-equiv=\"Content-Security-Policy\"[^>]*content=\"([^\"]*)\"", RegexOptions.IgnoreCase).Groups[1].Value;

    [Fact]
    public void Makes_a_full_utf8_page()
    {
        var page = Page();

        AssertTag(page, "<html");
        AssertTag(page, "charset=.?utf-8");
    }

    [Fact]
    public void Shows_the_one_image_at_the_given_address()
    {
        var page = Page();

        Assert.Single(Regex.Matches(page, "<img\\b", RegexOptions.IgnoreCase));
        AssertTag(page, $"<img\\b[^>]*\\bsrc=\"{Regex.Escape(Image)}\"");
    }

    [Fact]
    public void Shows_nothing_else_on_the_page()
    {
        var body = Regex.Match(Page(), "<body[^>]*>(.*)</body>", RegexOptions.Singleline | RegexOptions.IgnoreCase).Groups[1].Value;

        Assert.Equal("", Regex.Replace(body, "<[^>]*>", "").Trim());
    }

    [Fact]
    public void Shows_the_image_on_a_black_background()
    {
        AssertTag(Style(Page()), "background(-color)?\\s*:\\s*(#000(000)?|black)\\b");
    }

    [Fact]
    public void Fits_the_image_to_the_screen()
    {
        var style = Style(Page());

        AssertTag(style, "object-fit\\s*:\\s*contain|max-width\\s*:\\s*100%[^}]*max-height\\s*:\\s*100%|max-height\\s*:\\s*100%[^}]*max-width\\s*:\\s*100%");
    }

    [Fact]
    public void Grows_a_small_image_to_fill_the_screen_keeping_its_shape()
    {
        var image = Regex.Match(Style(Page()), "(?:^|\\})\\s*img\\s*\\{([^}]*)\\}", RegexOptions.IgnoreCase).Groups[1].Value;

        AssertTag(image, "(?<!-)\\bwidth\\s*:\\s*100%");
        AssertTag(image, "(?<!-)\\bheight\\s*:\\s*100%");
        AssertTag(image, "object-fit\\s*:\\s*contain");
    }

    [Fact]
    public void Centers_the_image()
    {
        AssertTag(Style(Page()), "(align-items|justify-content|text-align)\\s*:\\s*center|margin\\s*:[^;}]*auto");
    }

    [Fact]
    public void Lets_the_user_zoom_up_to_five_times_through_the_viewport()
    {
        var viewport = Regex.Match(Page(), "<meta[^>]*name=\"viewport\"[^>]*content=\"([^\"]*)\"", RegexOptions.IgnoreCase).Groups[1].Value;

        AssertTag(viewport, "maximum-scale\\s*=\\s*5(\\.0+)?(,|;|$)");
        AssertTag(viewport, "width\\s*=\\s*device-width");
        Assert.DoesNotContain("user-scalable=no", viewport, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Holds_no_script_and_no_event_handler()
    {
        var page = Page();

        Assert.DoesNotContain("<script", page, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch(new Regex("\\son[a-z]+\\s*=", RegexOptions.IgnoreCase), page);
    }

    [Fact]
    public void Carries_the_content_security_policy_of_the_description_page()
    {
        var descriptionPolicy = Policy(DescriptionPage.Of("a", false, Clone));

        Assert.NotEmpty(descriptionPolicy);
        Assert.Equal(descriptionPolicy, Policy(Page()));
    }

    [Fact]
    public void Allows_no_script_in_the_content_security_policy()
    {
        Assert.DoesNotContain("script-src", Page(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Shows_an_image_of_a_clone_with_an_http_address()
    {
        var page = ImagePage.Of("http://10.0.2.2:8080/clone/a.png", new Uri("http://10.0.2.2:8080/clone/"));

        AssertTag(page, "<img\\b[^>]*\\bsrc=\"http://10.0.2.2:8080/clone/a.png\"");
        Assert.Contains("img-src http://10.0.2.2:8080/clone/", page);
    }

    [Fact]
    public void Writes_the_image_address_encoded_so_it_cannot_break_out_of_its_attribute()
    {
        var page = Page("https://example.com/clone/a.png?x=\"><script>alert(1)</script>&y=<b>");

        Assert.DoesNotContain("<script", page, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<b>", page, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&quot;&gt;&lt;script&gt;", page);
        Assert.Contains("&amp;y=", page);
    }

    [Theory]
    [InlineData("https://example.com/clone")]
    [InlineData("ftp://example.com/clone/")]
    [InlineData("file:///C:/clone/")]
    [InlineData("https://example.com/clone/?query")]
    [InlineData("https://example.com/clone/#fragment")]
    public void Refuses_a_clone_address_that_is_not_an_http_or_https_address_ending_in_a_slash(string address)
    {
        Assert.Throws<ArgumentException>(() => ImagePage.Of(Image, new Uri(address)));
    }

    [Fact]
    public void Refuses_a_relative_clone_address()
    {
        Assert.Throws<ArgumentException>(() => ImagePage.Of(Image, new Uri("clone/", UriKind.Relative)));
    }

    [Theory]
    [InlineData("https://evil.example/a.png")]
    [InlineData("http://example.com/clone/a.png")]
    [InlineData("https://example.com/clone-evil/a.png")]
    [InlineData("https://example.com/other/a.png")]
    [InlineData("https://example.com.evil.example/clone/a.png")]
    [InlineData("//evil.example/a.png")]
    [InlineData("images/a.png")]
    [InlineData("file:///C:/secret.png")]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("")]
    public void Refuses_an_image_address_that_does_not_begin_with_the_clone_address(string address)
    {
        Assert.Throws<ArgumentException>(() => ImagePage.Of(address, Clone));
    }

    [Fact]
    public void Refuses_a_null_image_address()
    {
        Assert.Throws<ArgumentNullException>(() => ImagePage.Of(null!, Clone));
    }

    [Fact]
    public void Refuses_a_null_clone_address()
    {
        Assert.Throws<ArgumentNullException>(() => ImagePage.Of(Image, null!));
    }
}
