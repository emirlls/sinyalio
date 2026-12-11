using Shouldly;
using Sinyalio.Moderation.Screening;
using Xunit;

namespace Sinyalio.Moderation;

public class AbusiveLanguageDetectorTests
{
    private static readonly AbusiveLanguageDetector Detector = new(["salak"]);

    [Theory]
    [InlineData("SALAK herif")]
    [InlineData("bu salak.")]
    [InlineData("salakça davranış")]
    public void Abusive_words_are_found(string text)
    {
        Detector.Contains(text).ShouldBeTrue();
    }

    [Theory]
    [InlineData("Salamura")]
    [InlineData("musalaka")]
    [InlineData("")]
    public void Ordinary_words_are_not_abusive(string text)
    {
        Detector.Contains(text).ShouldBeFalse();
    }

    [Fact]
    public void The_embedded_list_is_loaded()
    {
        AbusiveLanguageDetector.FromEmbeddedList().Contains("Bu ne salak iş").ShouldBeTrue();
    }

    [Fact]
    public void Turkish_dotted_capitals_are_lowered_the_Turkish_way()
    {
        TurkishText.Normalize("  İSTANBUL   Işık ").ShouldBe("istanbul ışık");
    }
}
