using Sylvercode.StructDocExtractor.StdHtml.Model;

namespace Sylvercode.StructDocExtractor.Tests;

public class HtmlNodeDiscriminatorTests
{
    [Fact]
    public void PropertyInitialization_NormalizesHtmlTagName()
    {
        HtmlNodeDiscriminator discriminator = new()
        {
            TagName = "DIV",
        };

        Assert.Equal("div", discriminator.TagName);
    }

    [Fact]
    public void PropertyInitialization_PreservesPlainTextTagName()
    {
        HtmlNodeDiscriminator discriminator = new()
        {
            TagName = HtmlNodeDiscriminator.PlainTextTagName,
        };

        Assert.Equal(HtmlNodeDiscriminator.PlainTextTagName, discriminator.TagName);
    }
}
