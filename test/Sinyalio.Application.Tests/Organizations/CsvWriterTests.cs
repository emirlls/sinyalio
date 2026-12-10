using Shouldly;
using Sinyalio.Organizations;
using Xunit;

namespace Sinyalio.Application.Tests.Organizations;

public class CsvWriterTests
{
    [Theory]
    [InlineData("Sokak lambası", "Sokak lambası")]
    [InlineData("a, b", "\"a, b\"")]
    [InlineData("\"tırnak\"", "\"\"\"tırnak\"\"\"")]
    [InlineData("=HYPERLINK(\"x\")", "\"'=HYPERLINK(\"\"x\"\")\"")]
    [InlineData("-5", "'-5")]
    [InlineData(null, "")]
    public void Cells_are_quoted_and_never_run_as_formulas(string? cell, string expected)
    {
        CsvWriter.Escape(cell).ShouldBe(expected);
    }

    [Fact]
    public void Rows_end_with_crlf()
    {
        CsvWriter.Write(["a", "b"], [["1", "2"]]).ShouldBe("a,b\r\n1,2\r\n");
    }
}
