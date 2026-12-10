using Shouldly;
using Sinyalio.Entities.Areas;
using Xunit;

namespace Sinyalio.Areas;

public class AreaNameNormalizerTests
{
    [Theory]
    [InlineData("İSTANBUL", "istanbul")]
    [InlineData("Kadıköy", "kadikoy")]
    [InlineData("ISPARTA", "isparta")]
    [InlineData("  Çankaya   Merkez ", "cankaya merkez")]
    [InlineData("Şişli Mahallesi", "sisli mahallesi")]
    [InlineData("Gölbaşı", "golbasi")]
    [InlineData("Ağaçlı", "agacli")]
    [InlineData("Hâkimiyet", "hakimiyet")]
    public void Folds_turkish_letters_case_and_spaces(string input, string expected)
    {
        AreaNameNormalizer.Normalize(input).ShouldBe(expected);
    }
}
