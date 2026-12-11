using Shouldly;
using Sinyalio.Managers.Signals.Matching;
using Xunit;

namespace Sinyalio.Signals.Matching;

public class TrigramSimilarityTests
{
    [Fact]
    public void Identical_text_is_fully_similar() =>
        TrigramSimilarity.Of("Cadde lambaları yanmıyor", "Cadde lambaları yanmıyor").ShouldBe(1);

    [Fact]
    public void Unrelated_text_is_not_similar() =>
        TrigramSimilarity.Of("çöp toplanmıyor", "internet kesik").ShouldBeLessThan(0.1);

    [Fact]
    public void Close_wording_is_mostly_similar() =>
        TrigramSimilarity.Of("Cadde lambaları yanmıyor", "cadde lambası yanmıyor").ShouldBeGreaterThan(0.5);

    [Fact]
    public void Turkish_casing_does_not_matter() =>
        TrigramSimilarity.Of("İSTASYON ÖNÜ", "istasyon önü").ShouldBe(1);

    [Fact]
    public void Text_without_letters_or_digits_has_no_similarity()
    {
        TrigramSimilarity.Of("!!!", "!!!").ShouldBe(0);
        TrigramSimilarity.Of(null, "x").ShouldBe(0);
    }
}
