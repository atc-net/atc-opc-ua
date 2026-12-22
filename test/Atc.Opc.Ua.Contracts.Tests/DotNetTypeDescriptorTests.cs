namespace Atc.Opc.Ua.Contracts.Tests;

public sealed class DotNetTypeDescriptorTests
{
    [Fact]
    public void ToString_ShouldGiveItsKindItsNameAndItsClrTypeName()
        => new DotNetTypeDescriptor
            {
                Kind = DotNetTypeKind.Enum,
                Name = "OperatingMode",
                ClrTypeName = "int",
            }
            .ToString()
            .Should().Be("Kind: Enum, Name: OperatingMode, ClrTypeName: int");

    [Fact]
    public void ToString_EnumMember_ShouldGiveItsNameAndItsValue()
        => new DotNetEnumMember { Name = "Auto", Value = 2 }.ToString().Should().Be("Auto = 2");

    [Fact]
    public void ToString_Field_ShouldGiveItsNameAndItsTypeName()
        => new DotNetFieldDescriptor { Name = "YEAR", Type = new DotNetTypeDescriptor { Name = "UInt16" } }
            .ToString()
            .Should().Be("YEAR: UInt16");

    [Fact]
    public void ToString_OptionalField_ShouldMarkItWithAQuestionMark()
        => new DotNetFieldDescriptor { Name = "YEAR", Type = new DotNetTypeDescriptor { Name = "UInt16" }, IsOptional = true }
            .ToString()
            .Should().Be("YEAR: UInt16?");

    [Fact]
    public void ToString_FieldWithoutType_ShouldSayUnknown()
        => new DotNetFieldDescriptor { Name = "YEAR" }.ToString().Should().Be("YEAR: unknown");
}