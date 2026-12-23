namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// What <see cref="OpcUaClient.GetConnectionInfo"/> says about a real connection, to <see cref="WritableSimulator"/>,
/// which offers one endpoint, without security, for anonymous users.
/// </summary>
public sealed class OpcUaClientConnectionInfoTests(WritableSimulator simulator) : IClassFixture<WritableSimulator>
{
    [Fact]
    public void GetConnectionInfo_Connected_ShouldDescribeTheEndpointAndItsUserTokens()
    {
        // Act
        var connection = simulator.Client.GetConnectionInfo();

        // Assert
        connection.Should().BeEquivalentTo(new
        {
            SecurityMode = OpcUaSecurityMode.None,
            SecurityPolicy = "None",
            UserNameSent = false,
            UserTokens = new[]
            {
                new { TokenType = OpcUaUserTokenType.Anonymous, SecurityPolicy = "None", PasswordProtection = (OpcUaPasswordProtection?)null },
            },
            ServerCertificate = (OpcUaServerCertificateInfo?)null,
        });
        connection.Should().Match<OpcUaConnectionInfo>(x => x.EndpointUrl.StartsWith("opc.tcp://localhost:", StringComparison.Ordinal));
    }

    [Fact]
    public void GetConnectionInfo_NotConnected_ShouldBeNull()
    {
        // Arrange
        using var client = new OpcUaClient();

        // Act
        var connection = client.GetConnectionInfo();

        // Assert
        connection.Should().BeNull();
    }
}