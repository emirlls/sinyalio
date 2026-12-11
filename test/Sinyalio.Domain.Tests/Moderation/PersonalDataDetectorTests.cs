using Shouldly;
using Sinyalio.Moderation.Screening;
using Xunit;

namespace Sinyalio.Moderation;

public class PersonalDataDetectorTests
{
    [Theory]
    [InlineData("Ara beni 0532 123 45 67")]
    [InlineData("+90 (532) 123-45-67")]
    [InlineData("5321234567")]
    [InlineData("0222 333 44 55")]
    [InlineData("0532.123.45.67 numaram")]
    [InlineData("mail: ali.veli@ornek.com")]
    [InlineData("TC 10000000146")]
    [InlineData("plaka 26 ABC 123")]
    [InlineData("26abc123")]
    [InlineData("PLAKA 34 İST 42")]
    public void Personal_data_is_found(string text)
    {
        PersonalDataDetector.Contains(text).ShouldBeTrue();
    }

    [Theory]
    [InlineData("12345678901")]
    [InlineData("2026 yılında başladı")]
    [InlineData("3 gündür yanmıyor")]
    [InlineData("No: 15 Kat: 2")]
    [InlineData("Sokakta 40 metre çukur var")]
    [InlineData("")]
    public void Ordinary_text_is_not_personal_data(string text)
    {
        PersonalDataDetector.Contains(text).ShouldBeFalse();
    }
}
