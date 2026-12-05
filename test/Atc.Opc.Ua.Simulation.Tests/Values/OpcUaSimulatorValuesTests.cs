namespace Atc.Opc.Ua.Simulation.Tests.Values;

/// <summary>
/// The values a client reads from <see cref="ValuesSimulator"/> right after it starts.
/// </summary>
public sealed class OpcUaSimulatorValuesTests(ValuesSimulator simulator) : IClassFixture<ValuesSimulator>
{
    [Fact]
    public async Task StartAsync_VariableWithALayoutValue_ShouldReadThatValue()
        => (await simulator.ReadAsync("ns=2;s=Line.count")).WrappedValue.Should().Be(new Variant(7));

    [Fact]
    public async Task StartAsync_VariableWithoutALayoutValue_ShouldReadItsTypesZero()
        => (await simulator.ReadAsync("ns=2;s=Line.level")).WrappedValue.Should().Be(new Variant(0f));

    [Fact]
    public async Task StartAsync_Variable_ShouldHaveTheStartTimeAsSourceTimestampAndBeGood()
    {
        // Act
        var value = await simulator.ReadAsync("ns=2;s=Line.slots");

        // Assert
        value.SourceTimestamp.Should().Be(new DateTimeUtc(ValuesSimulator.StartTime));
        value.StatusCode.Should().Be(StatusCodes.Good);
    }

    [Fact]
    public async Task StartAsync_Enumeration_ShouldReadItsNumberAsInt32()
        => (await simulator.ReadAsync("ns=2;s=Line.mode")).WrappedValue.Should().Be(new Variant(8));

    [Fact]
    public async Task StartAsync_ArrayOfAnEnumeration_ShouldReadTheirNumbersAsAnInt32Array()
        => (await simulator.ReadAsync("ns=2;s=Line.modes")).WrappedValue.Should().Be(new Variant(new[] { 4, 8 }.ToArrayOf()));

    [Fact]
    public async Task StartAsync_Structure_ShouldDecodeWithTheServersTypes()
    {
        // Arrange
        await LoadServerTypesAsync();

        // Act
        var slot = Decode((await simulator.ReadAsync("ns=2;s=Line.slot")).WrappedValue);

        // Assert
        slot["deviceId"].Should().Be(new Variant("pump-1"));
        slot["deviceValue"].Should().Be(new Variant(21.5f));
        Decode(slot["lastSeen"])["YEAR"].Should().Be(new Variant((ushort)2026));
    }

    [Fact]
    public async Task StartAsync_ArrayOfStructures_ShouldDecodeEachElement()
    {
        // Arrange
        await LoadServerTypesAsync();

        // Act
        var slots = (await simulator.ReadAsync("ns=2;s=Line.slots")).WrappedValue.GetExtensionObjectArray();

        // Assert
        slots.Count.Should().Be(2);
        Decode(new Variant(slots[1]))["deviceId"].Should().Be(new Variant("pump-2"));
    }

    /// <summary>
    /// A structure's fields, decoded with the server's types.
    /// </summary>
    private static IStructure Decode(Variant value)
    {
        value.GetExtensionObject().TryGetValue(out IEncodeable encodeable).Should().BeTrue();

        return encodeable.Should().BeAssignableTo<IStructure>().Subject;
    }

    /// <summary>
    /// Loads the server's structure and enumeration types into the client's session, so it decodes their values.
    /// </summary>
    private async Task LoadServerTypesAsync()
    {
        using var types = ComplexTypeSystem.Create(simulator.Session, DefaultTelemetry.Create(_ => { }));
        (await types.LoadAsync(ct: TestContext.Current.CancellationToken)).Should().BeTrue();
    }
}