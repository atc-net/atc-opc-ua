namespace Atc.Opc.Ua.CLI.Tests.Commands.Settings;

public sealed class OpcUaBaseCommandSettingsTests
{
    private const string ServerUrl = "opc.tcp://plc:4840";

    [Fact]
    public void Validate_ServerUrlWithoutCredentials_ShouldBeValid()
        => new OpcUaBaseCommandSettings { ServerUrl = ServerUrl }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_WithoutServerUrl_ShouldSayServerUrlIsNotSet()
        => new OpcUaBaseCommandSettings()
            .Validate().Message.Should().Be("--server-url is not set.");

    [Fact]
    public void Validate_ServerUrlWithoutOpcTcp_ShouldSayItMustBeginWithOpcTcp()
        => new OpcUaBaseCommandSettings { ServerUrl = "http://plc:4840" }
            .Validate().Message.Should().Be("--server-url must begin with opc.tcp://.");

    [Fact]
    public void Validate_CertificateValidationNotAValue_ShouldSayWhichValuesItCanBe()
        => new OpcUaBaseCommandSettings { ServerUrl = ServerUrl, CertificateValidation = default }
            .Validate().Message.Should().Be("--certificate-validation must be AcceptAny, Audit or Validate.");

    [Theory]
    [InlineData(ServerCertificateValidation.AcceptAny)]
    [InlineData(ServerCertificateValidation.Audit)]
    [InlineData(ServerCertificateValidation.Validate)]
    public void Validate_CertificateValidationValue_ShouldBeValid(
        ServerCertificateValidation validation)
        => new OpcUaBaseCommandSettings { ServerUrl = ServerUrl, CertificateValidation = validation }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_UserNameAndPassword_ShouldBeValid()
        => new OpcUaBaseCommandSettings { ServerUrl = ServerUrl, UserName = Given("admin"), Password = Given("secret") }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_UserNameAndEmptyPassword_ShouldBeValid()
        => new OpcUaBaseCommandSettings { ServerUrl = ServerUrl, UserName = Given("admin"), Password = Given("") }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_UserNameWithoutPassword_ShouldSayTheyMustBeGivenTogether()
        => new OpcUaBaseCommandSettings { ServerUrl = ServerUrl, UserName = Given("admin"), Password = NotGiven() }
            .Validate().Message.Should().Be("--username and --password must be given together.");

    [Fact]
    public void Validate_PasswordWithoutUserName_ShouldSayTheyMustBeGivenTogether()
        => new OpcUaBaseCommandSettings { ServerUrl = ServerUrl, UserName = NotGiven(), Password = Given("secret") }
            .Validate().Message.Should().Be("--username and --password must be given together.");

    [Fact]
    public void Validate_UserNameGivenWithoutAValue_ShouldSayBothMustHaveAValue()
        => new OpcUaBaseCommandSettings { ServerUrl = ServerUrl, UserName = GivenWithoutAValue(), Password = Given("secret") }
            .Validate().Message.Should().Be("--username and --password must both have a value.");

    [Fact]
    public void Validate_PasswordGivenWithoutAValue_ShouldSayBothMustHaveAValue()
        => new OpcUaBaseCommandSettings { ServerUrl = ServerUrl, UserName = Given("admin"), Password = GivenWithoutAValue() }
            .Validate().Message.Should().Be("--username and --password must both have a value.");

    /// <summary>
    /// An option given with a value, e.g. <c>-u admin</c>.
    /// </summary>
    private static FlagValue<string> Given(string value)
        => new() { IsSet = true, Value = value };

    /// <summary>
    /// An option given without a value, e.g. <c>-u</c> alone.
    /// </summary>
    private static FlagValue<string> GivenWithoutAValue()
        => new() { IsSet = true };

    /// <summary>
    /// An option that isn't given; the CLI still fills it in, as not set.
    /// </summary>
    private static FlagValue<string> NotGiven()
        => new();
}