[![NuGet Version](https://img.shields.io/nuget/v/atc.opc.ua.svg?logo=nuget&style=for-the-badge)](https://www.nuget.org/packages/atc.opc.ua)

# Atc.Opc.Ua

A .NET library and CLI tool for OPC UA: connect to servers, read and write nodes, call methods, scan and browse the address space, and monitor values with subscriptions that survive a lost connection.

> Upgrading from 3.x? See [Upgrading to 4.0](#upgrading-to-40).

# Table of Contents

- [Features](#features)
- [Quick Start](#quick-start)
- [OpcUaClient](#opcuaclient)
  - [Dependency injection](#dependency-injection)
  - [When a call fails](#when-a-call-fails)
  - [Reading nodes](#reading-nodes)
  - [Writing nodes and calling methods](#writing-nodes-and-calling-methods)
  - [Reading enum DataTypes](#reading-enum-datatypes)
  - [Subscriptions](#subscriptions)
    - [How subscriptions work](#how-subscriptions-work)
  - [Configuring security](#configuring-security)
  - [Trusting a server](#trusting-a-server)
    - [Moving to Validate](#moving-to-validate)
  - [Configuring client options](#configuring-client-options)
  - [Keep-alive and reconnect](#keep-alive-and-reconnect)
  - [Best practices](#best-practices)
- [Browsing the address space](#browsing-the-address-space)
- [Scanning the address space](#scanning-the-address-space)
  - [Comparing two scans](#comparing-two-scans)
- [Simulating a PLC](#simulating-a-plc)
  - [The layout file](#the-layout-file)
    - [Data types: built-in and your own](#data-types-built-in-and-your-own)
    - [Arrays and structures](#arrays-and-structures)
    - [Values at start](#values-at-start)
    - [Mistakes in a layout](#mistakes-in-a-layout)
  - [Running the simulator](#running-the-simulator)
- [Samples](#samples)
- [CLI Tool](#cli-tool)
  - [Installation](#installation)
  - [Update](#update)
  - [Usage](#usage)
  - [Server certificates in the CLI](#server-certificates-in-the-cli)
  - [Scanning from the CLI](#scanning-from-the-cli)
  - [Reading enum DataType definitions](#reading-enum-datatype-definitions)
- [Upgrading to 4.0](#upgrading-to-40)
- [Requirements](#requirements)
- [How to contribute](#how-to-contribute)

# Features

- 🔌 **Connect** anonymously or with a username and password, with a self-signed or your own application certificate.
- 🔐 **Check the server's certificate**, with an audit mode that logs what would fail before you enforce it.
- 🔄 **Keep-alive and reconnect** in the background when the connection is lost.
- 📖 **Read** variables, objects with their children, and enum DataType definitions.
- ✍️ **Write** variables and **call methods**.
- 🗺️ **Scan** the address space into a tree, and **compare** two scans to find added and removed nodes.
- 🌳 **Browse** the address space one level at a time, e.g. for tree views.
- 🔔 **Subscribe** to nodes and receive their value changes. Subscriptions survive a lost connection.
- 💻 **CLI tool** `atc-opc-ua` for the same operations from a terminal, which keeps itself up to date.

# Quick Start

Connect to an OPC UA server, read a node and disconnect:

```csharp
using Atc.Opc.Ua.Services;
using Microsoft.Extensions.Logging;

using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
using var client = new OpcUaClient(loggerFactory);

await client.ConnectAsync(
    new Uri("opc.tcp://opcuaserver.com:48010"),
    CancellationToken.None);

var nodeVariable = await client.ReadNodeVariableAsync(
    "ns=2;s=Demo.Dynamic.Scalar.Float",
    includeSampleValue: true,
    cancellationToken: CancellationToken.None);

Console.WriteLine(nodeVariable is null
    ? "The node doesn't exist"
    : $"Value: {nodeVariable.SampleValue}");

await client.DisconnectAsync(CancellationToken.None);
```

A failed call throws, e.g. when the server can't be reached; see [When a call fails](#when-a-call-fails).

The logger factory is optional: `new OpcUaClient()` logs nothing. The client also hands it to the OPC UA stack, whose own log lines use categories that start with `Opc.Ua.`, e.g. `Opc.Ua.CertificateManager`. To see only the stack's warnings and errors, add a filter: `builder.AddFilter("Opc.Ua", LogLevel.Warning)`.

# OpcUaClient

## Dependency injection

After installing the [NuGet package](https://www.nuget.org/packages/atc.opc.ua), register the services:

```csharp
services.AddLogging();
services.AddOptions();

services.AddTransient<IOpcUaClient, OpcUaClient>();
services.AddTransient<IOpcUaScanner, OpcUaScanner>();
services.AddTransient<IOpcUaNodeBrowser, OpcUaNodeBrowser>();
```

Then use them in your services:

```csharp
public sealed class MyService(IOpcUaClient opcUaClient)
{
    public async Task ReadDataAsync(CancellationToken cancellationToken)
    {
        await opcUaClient.ConnectAsync(
            new Uri("opc.tcp://opcuaserver.com:48010"),
            cancellationToken);

        try
        {
            var nodeVariable = await opcUaClient.ReadNodeVariableAsync(
                "ns=2;s=Demo.Dynamic.Scalar.Float",
                includeSampleValue: true,
                cancellationToken: cancellationToken);

            // Process the data...
        }
        finally
        {
            await opcUaClient.DisconnectAsync(CancellationToken.None);
        }
    }
}
```

## When a call fails

A failed call throws. A read returns `null` only when the node doesn't exist.

| What happened | What's thrown |
|---|---|
| The server reports an error, e.g. a wrong password or a rejected write | `ServiceResultException` from the OPC UA stack. Its `StatusCode` is the server's, e.g. `BadUserAccessDenied`. |
| The call needs a connection, and the client isn't connected | `InvalidOperationException` |
| A node id is missing or invalid, the node is of another class than the call reads, e.g. an Object read as a Variable, or a method argument can't be converted to its data type | `ArgumentException` |
| The client refuses the server's certificate when connecting | `ServiceResultException` with the certificate's problem, e.g. `BadCertificateUntrusted`. See [Trusting a server](#trusting-a-server). |
| Your `CancellationToken` was cancelled | `OperationCanceledException`, with the stack's exception (`BadRequestInterrupted`) as `InnerException` |

```csharp
try
{
    await client.WriteNodeAsync("ns=2;s=Demo.Dynamic.Scalar.Float", 100.5f, cancellationToken);
}
catch (ServiceResultException ex) when (ex.StatusCode == StatusCodes.BadTypeMismatch)
{
    Console.WriteLine("The value's type doesn't match the node's data type");
}
```

One node doesn't fail a call that reads many:

- **A child node that doesn't exist or may not be read** is skipped with a warning when reading an object or scanning, i.e. when reading or browsing it fails with `BadNodeIdUnknown`, `BadUserAccessDenied`, `BadNotReadable`, `BadSecurityModeInsufficient` or `BadAttributeIdInvalid`. Any other failure, e.g. a dropped connection or a timeout, fails the call, so a broken connection doesn't leave out the rest of the tree as skipped. A scan returns the skipped nodes in `SkippedNodeIds`; `ReadNodeObjectAsync` and `ReadNodeVariableAsync` add them to `skippedNodeIds` when you pass a collection.
- **A node that doesn't exist** is left out by `ReadNodeVariablesAsync` and `ReadEnumDataTypesAsync`, with a warning.

## Reading nodes

```csharp
// One variable, with its current value; null when the node doesn't exist
var variable = await client.ReadNodeVariableAsync(
    "ns=2;s=Demo.Dynamic.Scalar.Float",
    includeSampleValue: true,
    cancellationToken: cancellationToken);

// Several variables at once; a node that doesn't exist is left out
var variables = await client.ReadNodeVariablesAsync(
    ["ns=2;s=Demo.Dynamic.Scalar.Float", "ns=2;s=Demo.Dynamic.Scalar.Int32"],
    includeSampleValues: true,
    cancellationToken: cancellationToken);

// An object, with its child objects and variables; null when the node doesn't exist
var nodeObject = await client.ReadNodeObjectAsync(
    "ns=2;s=Demo.Dynamic.Scalar",
    includeObjects: true,
    includeVariables: true,
    includeSampleValues: true,
    cancellationToken: cancellationToken);
```

A variable's `SampleValue` is text formatted with the invariant culture: `21.5`, also on a machine with Danish settings. Date and time values use the round-trip format `O`, e.g. `2026-11-10T20:42:24.0000000Z`. Its type is in `DataTypeOpcUa` and `DataTypeDotnet`.

## Writing nodes and calling methods

```csharp
// One variable. The value's .NET type must match the node's data type, e.g. float for Float.
await client.WriteNodeAsync(
    "ns=2;s=Demo.Dynamic.Scalar.Float",
    100.5f,
    cancellationToken);

// One variable, with the value as text, e.g. from a user; converted by the node's own data type
await client.WriteNodeTextAsync(
    "ns=2;s=Demo.Dynamic.Scalar.Float",
    "100.5",
    cancellationToken);

// Several variables at once; throws when the server rejects any of the values, but writes the ones it accepts
await client.WriteNodesAsync(
    new Dictionary<string, object>(StringComparer.Ordinal)
    {
        ["ns=2;s=Demo.Dynamic.Scalar.Float"] = 100.5f,
        ["ns=2;s=Demo.Dynamic.Scalar.Int32"] = 42,
    },
    cancellationToken);

// A method: the object that has it, the method itself, and its input arguments as text; returns its output arguments
var results = await client.ExecuteMethodAsync(
    parentNodeId: "ns=2;s=MyDevice",
    methodNodeId: "ns=2;s=MyDevice.Multiply",
    arguments: ["3", "4"],
    cancellationToken);
```

**Values as text**, for `WriteNodeTextAsync` and method arguments, use the format sample values have, so a value read as text can be written back as it is: a number with a `.` as decimal point and no thousands separator, e.g. `21.5` (`21,5` isn't a number), `True` or `False`, a date and time in ISO 8601, e.g. `2026-11-30T08:00:00Z`, a Guid, and an enum value as its number, e.g. `8`. A date and time without a time zone is read as UTC, and one with an offset is converted to UTC. The data types that can be given as text are `Boolean`, `SByte`, `Byte`, `Int16`, `UInt16`, `Int32`, `UInt32`, `Int64`, `UInt64`, `Float`, `Double`, `String`, `DateTime`, `Guid` and enums; a structure or an array can't be, and throws an `ArgumentException`, as does text that isn't a valid value, e.g. `'21,5' isn't a valid Float for node 'ns=2;s=Demo.Dynamic.Scalar.Float'.`

A method's arguments are converted by the data types the method gives them, which the client reads from the method's `InputArguments`, so you give only the texts, in the method's order. Before anything is sent, a wrong number of arguments throws an `ArgumentException`, e.g. `Method 'ns=2;s=MyDevice.Multiply' takes 2 arguments, but 3 were given.`, and so does a text that isn't valid, e.g. `'abc' isn't a valid Double for argument 2 ('b') of method 'ns=2;s=MyDevice.Multiply'.` A method that doesn't exist throws a `ServiceResultException` with `BadNodeIdUnknown`.

The result has one entry for each output argument, in the method's order. An output without a value has the data type `None` and an empty value.

## Reading enum DataTypes

The client can read OPC UA enumeration DataType definitions, which is useful for displaying enum options in UIs or mapping numeric values to their symbolic names.

OPC UA enumerations can be defined in two ways:

- **EnumStrings**: a simple `LocalizedText[]` where the array index is the enum value (e.g. `ServerState`).
- **EnumValues**: an `EnumValueType[]` with an explicit Value, Name, DisplayName and Description (e.g. vendor-specific enums).

The client detects and handles both. A node that isn't an enumeration DataType throws `ArgumentException`.

```csharp
// One enum DataType; null when the node doesn't exist
var enumDataType = await client.ReadEnumDataTypeAsync(
    "i=852", // ServerState
    cancellationToken);

if (enumDataType is not null)
{
    Console.WriteLine($"Enum: {enumDataType.Name} ({enumDataType.Members.Count} members)");

    foreach (var member in enumDataType.Members.OrderBy(x => x.Value))
    {
        Console.WriteLine($"  {member.Value} = {member.Name}");
    }
}

// Several enum DataTypes at once
var enumDataTypes = await client.ReadEnumDataTypesAsync(
    ["i=852", "ns=3;i=3063"],
    cancellationToken);
```

`OpcUaEnumDataType` contains:

- `NodeId`, `Name`, `DisplayName`, `Description`: the DataType's metadata.
- `HasEnumValues`: `true` when it's defined with EnumValues, `false` for EnumStrings.
- `Members`: the `OpcUaEnumMember`s with `Value`, `Name`, `DisplayName` and `Description`.

## Subscriptions

Monitor node values with a subscription. The client manages the subscription and its monitored nodes, and raises an event for each value change.

```csharp
using var client = new OpcUaClient(loggerFactory);
await client.ConnectAsync(serverUri, cancellationToken);

// Receive value changes
client.NodeValueChanged += (sender, e) =>
{
    if (!e.IsGood)
    {
        Console.WriteLine($"{e.DisplayName}: {e.StatusCodeName}");
        return;
    }

    if (e.TryGetValue<double>(out var number))
    {
        Console.WriteLine($"{e.DisplayName} = {number}");
    }
    else
    {
        Console.WriteLine($"{e.DisplayName} = {e.ValueAsText} ({e.DataTypeName})");
    }
};

// One subscription per client; its options apply to every node it monitors
await client.CreateSubscriptionAsync(
    new SubscriptionOptions
    {
        PublishingIntervalMs = 250,
        SamplingIntervalMs = 250,
        QueueSize = 10,
    },
    cancellationToken);

// Monitor one node; it gets a handle. Throws when the server rejects the node.
var temperatureHandle = await client.SubscribeToNodeAsync("ns=2;s=Temperature", cancellationToken: cancellationToken);

// Monitor many nodes at once, with a result per node
var results = await client.SubscribeToNodesAsync(
    ["ns=2;s=Pressure", "ns=2;s=Flow", "ns=2;s=Level"],
    cancellationToken);

// Each result says whether its node is monitored
foreach (var rejected in results.Where(x => !x.Succeeded))
{
    Console.WriteLine($"{rejected.NodeId}: {rejected.ErrorMessage}");
}

// ... values arrive through NodeValueChanged ...

// Stop monitoring one node, or all of them
await client.UnsubscribeFromNodeAsync(temperatureHandle, cancellationToken);
await client.UnsubscribeAllAsync(cancellationToken);

// Clean up
await client.RemoveSubscriptionAsync(cancellationToken);
await client.DisconnectAsync(cancellationToken);
```

The `MonitoredNodeValue` of each value change has:

- `MonitoredItemHandle`, `NodeId`, `DisplayName`: which node it is.
- `Value`: the value as a .NET value, e.g. `21.5f` for a Float, `true` for a Boolean or a `DateTime` in UTC for a DateTime, `DateTime.MinValue` when OPC UA has no date. A LocalizedText is its text, a NodeId its text form, and a structure its text.
- `TryGetValue<T>`: the value as the type you want. It converts when nothing is lost: a whole number to another integer type it fits in, or any number to `double`. A number with decimals is never converted to an integer.
- `ValueAsText`: the value as text, formatted with the invariant culture (`21.5`, also on a machine with Danish settings). Date and time values use the round-trip format `O`.
- `DataTypeName`, `AccessLevel`: the node's data type (e.g. `Float`) and access level, read once when subscribing.
- `ServerTimestamp`, `SourceTimestamp`: when the value was produced and sent.
- `StatusCode`, `StatusCodeName`, `IsGood`: the value's quality, e.g. `Good` or `BadNodeIdUnknown`. `IsGood` checks the severity, so a Good value with extra information, such as the Overflow bit when the queue dropped values, is still Good.

Good to know:

- **One subscription per client.** Its publishing interval, sampling interval and queue size apply to every node it monitors.
- **`SubscribeToNodeAsync` throws when the server rejects the node,** e.g. with `BadNodeIdUnknown` for a node that doesn't exist. With `SubscribeToNodesAsync`, only that node fails: check each result. If the call itself fails, e.g. when the connection drops, it throws, and no node is monitored.
- **Use `SubscribeToNodesAsync` for many nodes.** It needs three round trips to the server, however many nodes there are: one read of the nodes' display names, data types and access levels, one read of data type names it hasn't seen before (usually skipped), and one call that creates all monitored items. Calling `SubscribeToNodeAsync` in a loop costs two or three round trips per node.
- **`NodeValueChanged` is raised on a thread of the OPC UA stack.** Keep handlers short and thread-safe, and hand long work over to another thread.
- **Subscription calls may come from several threads;** they run one at a time.
- **The subscription survives a lost connection,** with the same handles. See [How subscriptions work](#how-subscriptions-work).

### How subscriptions work

| Part | What it is |
|---|---|
| Subscription | One per client, on the server. It has the publishing interval, sampling interval and queue size. |
| Monitored node | A node the subscription watches. The server sends its value changes. |
| Handle | The client's own number for a monitored node, returned by `SubscribeToNodeAsync`. Unique for the client's lifetime. |
| Registry | The client's list of monitored nodes by handle, with the data type and access level read when subscribing. |

The handle belongs to the client, not to the OPC UA stack or the server. That's why it stays the same when the stack replaces its own objects after a reconnect.

**Subscribing and receiving values:**

```mermaid
sequenceDiagram
    participant App as Your code
    participant Client as OpcUaClient
    participant Registry
    participant Server as OPC UA server
    App->>Client: SubscribeToNodeAsync("StepUp")
    Note over Client: One subscription call at a time
    Client->>Server: Read the display name, data type and access level
    Client->>Server: Read the data type's name, unless it's known already
    Client->>Registry: Add handle 2 with its data type and access level
    Client->>Server: Create the monitored item with handle 2
    alt The server accepts the node
        Server-->>Client: Good
        Client-->>App: Handle 2
    else The server rejects it, e.g. BadNodeIdUnknown
        Server-->>Client: Bad
        Client->>Registry: Remove handle 2
        Client-->>App: Throws ServiceResultException BadNodeIdUnknown
    end
    loop Every value change
        Server-->>Client: New value for handle 2
        Client->>Registry: Look up handle 2
        Client-->>App: NodeValueChanged with handle 2, the value and the data type
    end
```

**After a lost connection.** The client sends keep-alive requests. After a few failed ones (`MaxFailuresBeforeReconnect`), it reconnects:

```mermaid
flowchart TD
    A[Keep-alive requests fail] --> B[The client reconnects]
    B --> C{Does the server still have the session?}
    C -- "Yes, e.g. the server was frozen" --> D[Same session and subscription: nothing changes]
    C -- "No, e.g. the server restarted" --> E[The OPC UA stack creates a new session and copies the subscription to it]
    E --> F[The client finds the copy and points its handles at the copied items]
    F --> G[Values keep arriving with the same handles. Unsubscribing and removing keep working]
```

The registry before and after a server restart:

| Handle | Before: item on the old session | After: item on the new session |
|---|---|---|
| 1 | CurrentTime | CurrentTime, the copy |
| 2 | StepUp | StepUp, the copy |

If the stack couldn't copy the subscription, the client drops it and logs a warning. Call `CreateSubscriptionAsync` again to receive values.

**Threads:**

```mermaid
flowchart LR
    App[Your subscription calls] -->|one at a time| Gate[Subscription gate]
    Gate --> Sub[(The subscription)]
    Reconnect[Reconnect, on a stack thread] --> Sub
    Values[Value changes, on stack threads] --> Registry[(Registry)]
    Registry --> Event[NodeValueChanged]
```

The [reconnect sample](#samples) shows both reconnect cases against Microsoft's OPC PLC simulator in Docker.

## Configuring security

By default, the `OpcUaClient` creates its own self-signed certificate to present to OPC UA servers. To use your own certificate, configure `OpcUaSecurityOptions`: the certificate stores, the application certificate and other security settings.

> The client creates its certificate stores, including the private key, under `PkiRootPath` relative to the working directory. Keep that folder out of source control, e.g. with `opc/` in `.gitignore`.

The values below are the defaults, except `SubjectName`, which defaults to `CN=` and the application name, e.g. `CN=OpcUaClient`. A plain name, e.g. `YourApp`, becomes `CN=YourApp`.

```json
{
  "OpcUaSecurityOptions": {
    "PkiRootPath": "opc/pki",
    "ApplicationCertificate": {
      "StoreType": "Directory",
      "StorePath": "own",
      "SubjectName": "CN=YourApp"
    },
    "RejectedCertificates": {
      "StoreType": "Directory",
      "StorePath": "rejected"
    },
    "TrustedIssuerCertificates": {
      "StoreType": "Directory",
      "StorePath": "issuers"
    },
    "TrustedPeerCertificates": {
      "StoreType": "Directory",
      "StorePath": "trusted"
    },
    "AddAppCertToTrustedStore": true,
    "ServerCertificateValidation": "Validate",
    "AutoAcceptUntrustedCertificates": false,
    "MinimumCertificateKeySize": 2048,
    "RejectSha1SignedCertificates": true,
    "RejectUnknownRevocationStatus": true,
    "AllowUnencryptedUserNameTokens": false
  }
}
```

```csharp
services
    .AddOptions<OpcUaSecurityOptions>()
    .Bind(configuration.GetRequiredSection(nameof(OpcUaSecurityOptions)))
    .ValidateDataAnnotations()
    .ValidateOnStart();

services.AddTransient<IOpcUaClient, OpcUaClient>();
```

These `OpcUaSecurityOptions` decide whether the client accepts a server's certificate; see [Trusting a server](#trusting-a-server):

| Setting | Default | What it does |
|---|---|---|
| `ServerCertificateValidation` | `Validate` | `Validate`: a certificate with a problem is refused. `Audit`: it's accepted, and logged as a warning when `Validate` would refuse it. `AcceptAny`: it's accepted without checking. A few problems are refused whatever the setting; see [Trusting a server](#trusting-a-server). |
| `AutoAcceptUntrustedCertificates` | `false` | Accepts a certificate whose only problem is that it isn't in `trusted/` yet. An expired certificate, a key that's too small or an unknown CA is still a problem. It applies with every `ServerCertificateValidation` value. |
| `MinimumCertificateKeySize` | `2048` | The smallest key, in bits, a server's certificate may have. |
| `RejectSha1SignedCertificates` | `true` | Refuses certificates signed with SHA-1. |
| `RejectUnknownRevocationStatus` | `true` | A CA-signed certificate needs the CA's revocation list, next to the CA's certificate: in `trusted/crl/` or `issuers/crl/`. |
| `AllowUnencryptedUserNameTokens` | `false` | Sends a username and password even when they wouldn't be encrypted: the server's user token policy doesn't encrypt them, and neither does the connection. Off, such a connection fails. |

> `AcceptAny` still encrypts the connection, but the client can't tell the real server from anything in between. Use it only on a network you trust.

Connecting with a username and password:

```csharp
await opcUaClient.ConnectAsync(
    new Uri("opc.tcp://opcuaserver.com:48010"),
    userName: "myuser",
    password: "mypassword",
    cancellationToken);
```

## Trusting a server

On a connection with security, the client and the server check each other's certificate:

```mermaid
flowchart LR
    Client["OpcUaClient<br/>its certificate is in own/"] -- "presents its certificate:<br/>the server checks it" --> Server["OPC UA server"]
    Server -- "presents its certificate:<br/>the client checks it" --> Client
```

- **The server checks the client's certificate.** That's set up on the server, e.g. by trusting the client's certificate there.
- **The client checks the server's certificate,** as `OpcUaSecurityOptions` says. That's what this section is about.

**When a certificate is checked.** On an endpoint with security, and whenever the client sends a username and password, because it encrypts the password with the server's certificate. With a username and password, the client uses an endpoint with security; when the server offers none, it uses one without security and logs a warning. Without them, it uses an endpoint without security if the server offers one. Only an anonymous connection on an endpoint without security exchanges no certificates.

**The folders,** under `PkiRootPath` (default `opc/pki`):

| Folder | What's in it | Who puts it there |
|---|---|---|
| `own/` | The client's certificate and private key | The client, on its first connect, unless you put your own there |
| `trusted/certs/`, `trusted/crl/` | Server certificates and CA certificates the client trusts, and those CAs' revocation lists | You |
| `issuers/certs/`, `issuers/crl/` | CA certificates that only complete a chain, and their revocation lists. They don't make a certificate trusted | You |
| `rejected/certs/` | Server certificates the client refused | The OPC UA stack, when it refuses one |

The folder names are the `StorePath` of `ApplicationCertificate`, `TrustedPeerCertificates`, `TrustedIssuerCertificates` and `RejectedCertificates`.

**How the client judges a server's certificate:**

```mermaid
flowchart TD
    A["The server presents its certificate"] --> B{"Does the OPC UA stack<br/>find a problem?"}
    B -- "No: in trusted/, valid now,<br/>key big enough" --> OK(["Accepted"])
    B -- "Yes, one no setting accepts" --> X(["Refused, whatever the settings"])
    B -- "Yes" --> C{"Is the only problem 'not trusted yet',<br/>and AutoAcceptUntrustedCertificates on?"}
    C -- "Yes" --> OK
    C -- "No" --> D{"ServerCertificateValidation"}
    D -- "AcceptAny" --> OK
    D -- "Audit" --> W(["Accepted, with a warning:<br/>why Validate would refuse it, and the fix"])
    D -- "Validate" --> R(["Refused: the connection fails,<br/>and the certificate is saved in rejected/certs/"])
```

The problems the OPC UA stack looks for: the certificate isn't in `trusted/` yet; it has expired or isn't valid yet; its key is smaller than `MinimumCertificateKeySize`, or it's signed with SHA-1 while `RejectSha1SignedCertificates` is on; a CA signed it that the client can't find; the CA's revocation list is missing while `RejectUnknownRevocationStatus` is on; it's revoked. Some problems are refused whatever the settings, also with `AcceptAny` and `Audit`: a CA the client can't find, i.e. it's in neither `trusted/` nor `issuers/` and the server doesn't send it; a revoked certificate; an application URI that doesn't match the server's; a malformed certificate. The log says what to do. The settings are described in [Configuring security](#configuring-security).

**Trusting a refused certificate:**

- **Self-signed**, i.e. its issuer is the server itself, as on most PLCs: copy it from `rejected/certs/` to `trusted/certs/`, and connect again.
- **Signed by a CA,** to trust every server the CA signs: put the CA's certificate into `trusted/certs/` and its revocation list into `trusted/crl/`.
- **Signed by a CA,** to trust only this server: copy its certificate from `rejected/certs/` to `trusted/certs/`, and put the CA's certificate into `issuers/certs/` and its revocation list into `issuers/crl/`.

A CA's revocation list goes next to the CA's certificate, in the same folder. A CA in `issuers/` alone makes nothing trusted.

**Which certificate a server presents.** After `ConnectAsync`, `GetConnectionInfo()` describes the connection: the endpoint with its security mode and policy, the ways the server accepts a user on it, with how a password travels, and the server's certificate: its subject, issuer, validity, key, application URIs and host names, as the certificate writes them. It's `null` when the client isn't connected, so it can't show a certificate the client refused: for that, the warning in the log names it, and it's saved in `rejected/certs/`; or connect once with `Audit` or `AutoAcceptUntrustedCertificates` to look at it.

```csharp
if (client.GetConnectionInfo() is { } connection)
{
    logger.LogInformation(
        "Connected to {EndpointUrl} ({SecurityMode}, {SecurityPolicy})",
        connection.EndpointUrl,
        connection.SecurityMode,
        connection.SecurityPolicy);

    if (connection.ServerCertificate is { } certificate)
    {
        logger.LogInformation(
            "Server certificate {Subject}, valid to {ValidTo:yyyy-MM-dd}, host names {HostNames}",
            certificate.Subject,
            certificate.ValidTo,
            string.Join(", ", certificate.HostNames));
    }
}
```

The CLI's `testconnection` prints it; see [Server certificates in the CLI](#server-certificates-in-the-cli).

### Moving to Validate

`Validate` is the default. To switch an installation that accepts every certificate without risk:

1. Set `ServerCertificateValidation` to `Audit`. Every certificate is still accepted, except the few no setting accepts, and each one that `Validate` would refuse is logged as a warning with the reason and the fix.
2. Let it run until it has connected to every server, and search the logs for "would have failed".
3. Apply the fixes the warnings name, then set `Validate`.

Under `Audit`, a certificate isn't saved in `rejected/certs/`, because it's accepted. To get a self-signed server's certificate file, connect once with `Validate`, or export it on the server.

The problems, and what to do:

| Status code | What it means | What to do |
|---|---|---|
| `BadCertificateUntrusted` | The certificate isn't in `trusted/` yet | Self-signed: copy it from `rejected/certs/` to `trusted/certs/`. Signed by a CA: put the CA's certificate into `trusted/certs/` and its revocation list into `trusted/crl/`. Or turn on `AutoAcceptUntrustedCertificates` |
| `BadCertificateChainIncomplete` | A CA the client can't find signed it, and the server doesn't send it | Put the CA's certificate into `trusted/certs/` and its revocation list into `trusted/crl/`. No setting accepts it otherwise |
| `BadCertificateRevocationUnknown` | The CA's revocation list is missing | Put it next to the CA's certificate: into `trusted/crl/` or `issuers/crl/`. Or turn off `RejectUnknownRevocationStatus` |
| `BadCertificateTimeInvalid` | It has expired or isn't valid yet | Check the clock, or renew the server's certificate |
| `BadCertificatePolicyCheckFailed` | Its key is too small, or it's signed with SHA-1 | Renew the server's certificate, or lower `MinimumCertificateKeySize` or turn off `RejectSha1SignedCertificates` |
| `BadCertificateRevoked` | It's revoked | The server needs a new certificate. No setting accepts it |
| `BadCertificateUriInvalid` | Its application URI doesn't match the server's | Renew the server's certificate. No setting accepts it |
| `BadCertificateUseNotAllowed` | Its key usage doesn't allow this use | Renew the server's certificate |

## Configuring client options

`OpcUaClientOptions` sets the client application's name and the OPC UA session timeout:

```json
{
  "OpcUaClientOptions": {
    "ApplicationName": "MyOpcUaClientApp",
    "SessionTimeoutMilliseconds": 1800000
  }
}
```

```csharp
services
    .AddOptions<OpcUaClientOptions>()
    .Bind(configuration.GetRequiredSection(nameof(OpcUaClientOptions)))
    .ValidateDataAnnotations()
    .ValidateOnStart();
```

The defaults are `ApplicationName` = `OpcUaClient` and `SessionTimeoutMilliseconds` = 1,800,000 (30 minutes).

## Keep-alive and reconnect

The client watches the connection with OPC UA keep-alive requests. After a number of failed requests in a row, it reconnects in the background. Tune or turn this off with `OpcUaClientKeepAliveOptions`; the values below are the defaults:

```json
{
  "OpcUaClientKeepAliveOptions": {
    "Enable": true,
    "IntervalMilliseconds": 15000,
    "MaxFailuresBeforeReconnect": 3,
    "ReconnectPeriodMilliseconds": 10000
  }
}
```

```csharp
services
    .AddOptions<OpcUaClientKeepAliveOptions>()
    .Bind(configuration.GetRequiredSection(nameof(OpcUaClientKeepAliveOptions)))
    .ValidateDataAnnotations()
    .ValidateOnStart();
```

`IsConnected()` tells whether the client has a session, not whether the server still answers. While the connection is down, it stays `true`, calls fail with the stack's status code, e.g. `BadConnectionClosed`, and the client reconnects in the background. `ConnectAsync` does nothing then; to start over instead, call `DisconnectAsync` first. Don't use `IsConnected()` as a health check: the keep-alive warnings below show a connection that's down.

When the session was closed without disconnecting the client, e.g. through the `Session` property, `ConnectAsync` disposes it first, waiting at most 5 seconds for the server, and drops its subscription. Create the subscription again after connecting.

What gets logged:

- **Warning** for each failed keep-alive request until a reconnect starts, and when the reconnect starts.
- **Information** when the session is reconnected, when keep-alive requests succeed again without a reconnect, when a reconnect had to replace the session with a new one (the old one is disposed), and when a subscription is restored on a new session.

## Best practices

- **Pass a `CancellationToken`** to every call. Use `CancellationToken.None` only for work that mustn't be cancelled.

  ```csharp
  using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
  await client.ConnectAsync(serverUri, cts.Token);
  ```

- **Dispose the client**, e.g. with `using`, to release the session and its resources.

- **Catch failures where you can handle them,** e.g. per server in a loop over several, so one unreachable server doesn't stop the others. Disconnect in a `finally`:

  ```csharp
  foreach (var serverUri in serverUris)
  {
      try
      {
          await client.ConnectAsync(serverUri, cancellationToken);

          try
          {
              var scan = await scanner.ScanAsync(client, options, cancellationToken);
              // ...
          }
          finally
          {
              await client.DisconnectAsync(CancellationToken.None);
          }
      }
      catch (ServiceResultException ex)
      {
          logger.LogError(ex, "Scanning {ServerUri} failed", serverUri);
      }
  }
  ```

- **Disconnect explicitly** with `DisconnectAsync` before disposing, for a clean shutdown. It does nothing when the client isn't connected.

- **Reuse a connected client** for many operations, instead of creating a new one each time.

# Browsing the address space

`IOpcUaNodeBrowser` browses the address space one level at a time, e.g. for a tree view that loads as it expands. It uses a connected `IOpcUaClient`. To read a whole part of the address space at once, see [Scanning the address space](#scanning-the-address-space).

```csharp
var browser = new OpcUaNodeBrowser(loggerFactory);

// The children of the Objects folder
var children = await browser.BrowseChildrenAsync(
    client,
    "i=85",
    cancellationToken);

foreach (var child in children)
{
    Console.WriteLine($"{child.DisplayName} ({child.NodeClass}) HasChildren={child.HasChildren}");
}

// All attributes of one node; null when the node doesn't exist
var attributes = await browser.ReadNodeAttributesAsync(
    client,
    "ns=2;s=Temperature",
    cancellationToken);

if (attributes is not null)
{
    Console.WriteLine($"Value: {attributes.Value}, Writable: {attributes.IsWritable}");
}
```

# Scanning the address space

`IOpcUaScanner` reads a part of the address space into a tree: a starting object with its child objects and variables.

```csharp
var scanner = new OpcUaScanner(loggerFactory);

var result = await scanner.ScanAsync(
    client,
    new OpcUaScannerOptions
    {
        StartingNodeId = "ns=2;s=Demo.Dynamic.Scalar",
        ObjectDepth = 2,
        VariableDepth = 1,
        IncludeSampleValues = true,
    },
    cancellationToken);

// result.Root is the starting object, with its child objects and variables
foreach (var skipped in result.SkippedNodeIds)
{
    // A node that couldn't be read, e.g. without access: it's missing from the tree, or is in it without its children
    Console.WriteLine($"Skipped {skipped}");
}
```

The scan throws when it fails as a whole, e.g. with `BadNodeIdUnknown` when the starting node doesn't exist.

To go through the whole tree, `result.Root.SelfAndDescendants()` gives the starting node, then every node under it, each one before its children, e.g. to list every variable with its sample value. `GetChildren()` gives the nodes directly under one node: an object's child objects, then its variables.

| Option | Default | Description |
|---|---|---|
| `StartingNodeId` | the Objects folder (`i=85`) | Where the scan starts. |
| `ObjectDepth` | 100 | How many levels of child objects to follow. |
| `VariableDepth` | 100 | How many levels of child variables to follow. |
| `IncludeSampleValues` | `false` | Read each variable's current value into `SampleValue`. |
| `IncludeObjectNodeIds`, `ExcludeObjectNodeIds` | empty | Objects to scan, or to skip. |
| `IncludeVariableNodeIds`, `ExcludeVariableNodeIds` | empty | Variables to scan, or to skip. |

The filters are applied while the scan runs, so skipped branches are never browsed. When a node is both included and excluded, it's excluded. An include list works as an allow-list: nodes not on it are skipped.

## Comparing two scans

`NodeTreeDiffer` compares two scans by NodeId, e.g. to find the nodes a server added or removed since the last scan:

A node the current scan skipped looks deleted, though it may still exist, so leave the skipped nodes out of the deleted ones:

```csharp
var comparison = NodeTreeDiffer.Diff(currentScan.Root, previousScan.Root);

// comparison.AddedNodes, comparison.DeletedNodes and comparison.UnchangedNodes
var skipped = currentScan.SkippedNodeIds.ToHashSet(StringComparer.Ordinal);
var deleted = comparison.DeletedNodes.Where(x => !skipped.Contains(x.NodeId));
```

A node in `SkippedNodeIds` can also be one whose children couldn't be browsed; nodes below it are missing from the scan too.

# Simulating a PLC

`Atc.Opc.Ua.Simulation` is an OPC UA server that looks like a PLC: its address space comes from a **layout** file, and what changes, from a **rules** file.

## The layout file

A layout describes the address space: its namespaces, its data types, and the tree of objects and variables under the server's Objects folder.

```jsonc
{
  "namespaces": [ "urn:atc:sim:plant" ],   // ns=2 (ns=0 and ns=1 are OPC UA's and the server's own)
  "dataTypes": [
    { "name": "Motor", "kind": "Structure", "nodeId": "ns=2;s=MotorType",
      "fields": [ { "name": "Speed", "type": "Float" }, { "name": "Running", "type": "Boolean" } ] },
    { "name": "OperatingState", "kind": "Enum", "nodeId": "ns=2;s=OperatingState",
      "values": { "Stop": 4, "Run": 8 } }
  ],
  "nodes": [
    { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
      { "variable": "state", "nodeId": "ns=2;s=Line.state", "dataType": "OperatingState", "initialValue": "Run" },
      { "variable": "temperature", "nodeId": "ns=2;s=Line.temperature", "dataType": "Float", "initialValue": 21.5 },
      { "variable": "pump", "nodeId": "ns=2;s=Line.pump", "dataType": "Motor",
        "arrayOf": { "count": 2, "name": "pump[{i}]" }, "initialValue": { "Speed": 0, "Running": false } }
    ] }
  ]
}
```

- **Namespaces:** the first entry is `ns=2`, the next `ns=3`, and so on; `ns=0` is OPC UA's own and `ns=1` the server's. The server numbers them the same way, and stops with an error if they differ, so a NodeId a layout gives a node, e.g. `ns=2;s=Line`, is the one a client reads it by. A NodeId names its namespace by index, `ns=2;s=Line`, or by URI, `nsu=urn:atc:sim:plant;s=Line`.
- **Nodes:** the key says what a node is, and holds its name: `"object": "Line"` or `"variable": "temperature"`. An object holds objects and variables; a variable holds only variables.
- **Writable:** `"writable": true` lets a client write a variable, e.g. a set-point; without it, a variable is read-only for clients. For now, only a single value of a built-in type or an enum can be writable, not an array or a structure.
- **NodeIds** are written out exactly, also S7-style ones with quotes and spaces, e.g. `ns=4;s="Root.Objects.Line"`. Each node has its own.
- **Comments** (`//`) and trailing commas are allowed; property names are case-sensitive.

### Data types: built-in and your own

A variable's `dataType`, and a structure field's `type`, is either a **built-in type** or the **name of a data type of your own**, declared in `dataTypes`.

| Built-in type | Values | `initialValue`, e.g. |
|---|---|---|
| `Boolean` | `true` or `false` | `true` |
| `SByte` | -128 to 127 | `-5` |
| `Byte` | 0 to 255 | `200` |
| `Int16` | -32,768 to 32,767 | `-300` |
| `UInt16` | 0 to 65,535 | `60000` |
| `Int32` | -2,147,483,648 to 2,147,483,647 | `-70000` |
| `UInt32` | 0 to 4,294,967,295 | `4000000000` |
| `Int64` | 64-bit whole numbers | `-5000000000` |
| `UInt64` | 64-bit whole numbers from 0 | `10000000000000000000` |
| `Float` | 32-bit floating point | `21.5` |
| `Double` | 64-bit floating point | `2.25` |
| `String` | text | `"m/s"` |
| `DateTime` | a date and time, as text | `"2026-11-26T07:45:30Z"` |

Your own data types, in `dataTypes`, each with a `name` (not a built-in type's), a `kind` and a `nodeId`:

- **`"kind": "Structure"`**: named `fields`, each of a built-in type or another of your data types, e.g. a `Motor` with `Speed` and `Running`. A field can be a structure itself, e.g. a `DTL` timestamp in a `Clock`; a structure can't contain itself. Its `initialValue` is an object with some or all of its fields, e.g. `{ "Speed": 0, "Running": false }`. Each structure also gets a node of its own, its **encoding**, which tells a client how the structure's values are packed. Its NodeId is `<nodeId>.DefaultBinary`, e.g. `ns=2;s=MotorType.DefaultBinary`, after OPC UA's name for values packed as bytes, `Default Binary`; no node in the layout can have that NodeId.
- **`"kind": "Enum"`**: named integer `values`, e.g. `{ "Stop": 4, "Run": 8 }`. Its `initialValue` is a name, `"Run"`, or a number, `8`. Each enum also gets a node of its own, its **`EnumValues`**, which lists its values for a client. Its NodeId is `<nodeId>.EnumValues`, e.g. `ns=2;s=OperatingState.EnumValues`; no node in the layout can have that NodeId either.

### Arrays and structures

`"arrayOf": { "count": 2, "name": "pump[{i}]" }` makes a variable an array, with one child variable per element: `pump[0]` and `pump[1]`. A structure variable gets one child variable per field, and a field that's a structure gets its own children in turn. The simulator creates these children; you don't write them. Each child's NodeId is its parent's, with `.` and its name added:

| Node | NodeId |
|---|---|
| `pump` | `ns=2;s=Line.pump` |
| `pump[0]` | `ns=2;s=Line.pump.pump[0]` |
| `pump[0]` → `Speed` | `ns=2;s=Line.pump.pump[0].Speed` |
| An S7-style parent, `ns=4;s="Root.pump"` | `ns=4;s="Root.pump.pump[0]"`, inside the quotes |
| A numeric parent, `ns=2;i=1001` | `ns=2;s=1001.pump[0]` |

An array's `initialValue` is one value for every element, or a list with one value per element, e.g. `[ 1.5, 2.5 ]`. A structure's children start with their field's value: with `[ { "Speed": 1.5 }, { "Speed": 2.5 } ]`, `pump[1]` → `Speed` starts at `2.5`.

### Values at start

When the server starts, every variable has its `initialValue`. Without one, it starts as a PLC's memory does:

| Type | Without an `initialValue` |
|---|---|
| Numbers | `0` |
| `Boolean` | `false` |
| `String` | `""`, empty text |
| `DateTime` | no date, OPC UA's minimum date |
| An enum | `0`, even when `0` isn't one of its values |

- A `DateTime` without an offset, e.g. `"2026-11-26T07:45:30"`, is in UTC.
- An enum's value is its number, an `Int32`: `state` reads as `8`.
- A structure's value is its fields' values, packed. A client unpacks it with the structure's definition, which the server publishes. Each field is also a variable of its own, e.g. `Line.pump.pump[0].Speed`.
- An array's value holds all its elements' values: `Line.pump` reads as two `Motor`s, and `Line.pump.pump[1]` as the second. An array of an enum reads as `Int32` numbers.
- Every value starts with the same **SourceTimestamp**, the time the server started, and the status `Good`.

### Mistakes in a layout

The simulator checks the layout before it starts, and lists every problem with its place in the file:

```text
plant.layout.json isn't a valid layout:
  $.nodes[0].children[1].dataType: 'Floatt' is neither a built-in type (e.g. Float, Int32, String) nor a name in dataTypes.
  $.nodes[0].children[2].initialValue: 300 isn't a valid Byte (a number in its range).
  $.nodes[1].nodeId: 'ns=2;s=Line.pump.pump[1]' is already used by $.nodes[0].children[2] (element pump[1]).
```

In code, a layout with mistakes throws a `SimulationFileException`. Its `Errors` list every problem: where it is (`JsonPath`) and what's wrong (`Message`).

## Running the simulator

`OpcUaSimulator` runs the server in your own process:

```csharp
await using var simulator = new OpcUaSimulator(
    new OpcUaSimulatorOptions { LayoutPath = "plant.layout.json" },
    loggerFactory);

await simulator.StartAsync(cancellationToken);

// Clients connect to opc.tcp://<machine name>:4840, or opc.tcp://localhost:4840 on the same machine

await simulator.StopAsync(cancellationToken);
```

`StartAsync` reads the layout before anything else, so a layout with mistakes throws before a port is opened. It returns once clients can connect. `StopAsync` disconnects the clients and frees the port; disposing the simulator does the same.

The start time, the values' SourceTimestamp, comes from the system's clock. To start at a fixed time, e.g. in a test, pass a `TimeProvider`: `new OpcUaSimulator(options, loggerFactory, new FakeTimeProvider(startTime))`. Both are optional: `new OpcUaSimulator(options)` logs nothing and uses the system's clock.

| Option | Default | What it is |
|---|---|---|
| `LayoutPath` | (required) | The layout file. |
| `Port` | `4840` | The port the server listens on, on every network interface. |
| `HostNames` | the machine's name and `localhost` | The names clients reach the server by, e.g. `host.docker.internal` for a client in a container on the same machine. They're in the server's endpoint URLs and on its certificate. |
| `PkiPath` | `Atc.Opc.Ua.Simulation/pki` in the user's local application data | The folder of the server's certificates. |

The server has one endpoint, without security, for anonymous clients. It makes its certificate on its first start. When a host name is added later, it makes a new one with every host name, and logs a warning.

# Samples

| Sample | Shows |
|---|---|
| `sample/Atc.Opc.Ua.Sample` | Reading enum DataTypes, scanning with a variable filter, and reading variables on a timer with reconnect. |
| `sample/Atc.Opc.Ua.Subscription.Sample` | Browsing, reading attributes, subscribing and unsubscribing. |
| `sample/Atc.Opc.Ua.Reconnect.Sample` | A subscription surviving a frozen and a restarted server. |

The first two connect to a local server at `opc.tcp://127.0.0.1:49320`. The reconnect sample uses Microsoft's OPC PLC simulator in Docker:

```powershell
docker run -d --name opcplc -p 50000:50000 mcr.microsoft.com/iotedge/opc-plc:2.15.11 --pn=50000 --autoaccept --ut --ph=localhost
dotnet run --project sample/Atc.Opc.Ua.Reconnect.Sample -- --docker
```

With `--docker`, it freezes and restarts the container itself, and checks that the values come back and that unsubscribing and removing still work. Without it, it monitors until Ctrl+C, and you run `docker pause opcplc`, `docker unpause opcplc` or `docker restart opcplc` yourself.

# CLI Tool

`atc-opc-ua` is a cross-platform command-line tool for the same operations.

## Installation

Install it as a .NET global tool; it needs the .NET 10 runtime:

```powershell
dotnet tool install --global atc-opc-ua
```

Or follow the instructions on [NuGet](https://www.nuget.org/packages/atc-opc-ua/) to install a specific version.

## Update

The CLI keeps itself up to date. When a command starts, it checks NuGet for a newer version, at most once a day. When there is one, it runs `dotnet tool update --global atc-opc-ua` itself, and the new version is used from the next run. If that fails, it prints the command to run yourself:

```powershell
dotnet tool update --global atc-opc-ua
```

To skip the check, add `--no-update-check` to the command, or set `ATC_OPC_UA_NO_UPDATE_CHECK=1`. It never runs on CI, i.e. when `CI`, `TF_BUILD` or `GITHUB_ACTIONS` is set.

## Usage

Run `atc-opc-ua --help` for the commands; every command has its own `--help` too:

```powershell
atc-opc-ua --help

USAGE:
    atc-opc-ua.exe [OPTIONS] <COMMAND>

EXAMPLES:
    atc-opc-ua.exe testconnection -s opc.tcp://opcuaserver.com:48010
    atc-opc-ua.exe testconnection -s opc.tcp://opcuaserver.com:48010 -u username -p password
    atc-opc-ua.exe testconnection -s opc.tcp://opcuaserver.com:48010 -u username -p password --auto-accept
    atc-opc-ua.exe testconnection -s opc.tcp://opcuaserver.com:48010 -u username -p password --certificate-validation Audit
    atc-opc-ua.exe testconnection -s opc.tcp://opcuaserver.com:48010 --no-update-check
    atc-opc-ua.exe node scan -s opc.tcp://opcuaserver.com:48010 --starting-node-id "ns=2;s=Demo.Dynamic.Scalar" --object-depth 2 --variable-depth 1
    atc-opc-ua.exe method execute -s opc.tcp://opcuaserver.com:48010 --parent-node-id "ns=2;s=Demo.Method" --method-node-id "ns=2;s=Demo.Method.Multiply" --argument 3 --argument 4

OPTIONS:
    -h, --help    Prints help information

COMMANDS:
    testconnection    Tests if a connection can be made to a given server
    node              Operations related to nodes
    method            Operations related to methods
```

Every command, with an example. Add `-u <username> -p <password>` to any of them to connect with a username:

| Command | What it does |
|---|---|
| `testconnection` | Tests if a connection can be made to the server. |
| `node read object` | Reads an object with its child objects and variables. |
| `node read variable single` / `multi` | Reads one or more variables. |
| `node read datatype single` / `multi` | Reads one or more enum DataType definitions. |
| `node write variable single` | Writes a value to a variable. |
| `node scan` | Scans part of the address space into a tree. |
| `method execute` | Calls a method with arguments. |

```powershell
atc-opc-ua testconnection -s opc.tcp://opcuaserver.com:48010
atc-opc-ua node read object -s opc.tcp://opcuaserver.com:48010 -n "ns=2;s=Demo.Dynamic.Scalar"
atc-opc-ua node read variable single -s opc.tcp://opcuaserver.com:48010 -n "ns=2;s=Demo.Dynamic.Scalar.Float"
atc-opc-ua node read variable multi -s opc.tcp://opcuaserver.com:48010 -n "ns=2;s=Demo.Dynamic.Scalar.Float" -n "ns=2;s=Demo.Dynamic.Scalar.Int32"
atc-opc-ua node read datatype single -s opc.tcp://opcuaserver.com:48010 -n "i=852"
atc-opc-ua node write variable single -s opc.tcp://opcuaserver.com:48010 -n "ns=2;s=Demo.Dynamic.Scalar.Float" --value 100.5
atc-opc-ua node scan -s opc.tcp://opcuaserver.com:48010 --starting-node-id "ns=2;s=Demo.Dynamic.Scalar" --object-depth 2 --variable-depth 1
atc-opc-ua method execute -s opc.tcp://opcuaserver.com:48010 --parent-node-id "ns=2;s=Demo.Method" --method-node-id "ns=2;s=Demo.Method.Multiply" --argument 3 --argument 4
```

## Server certificates in the CLI

The CLI checks a server's certificate as the library does, with `Validate`; see [Trusting a server](#trusting-a-server). Its certificate folders are `opc/pki` in the working directory. Against a server it doesn't trust yet, a connection with a username fails:

```text
Server certificate 'CN=OpcPlc, O=OPC Foundation' (9D5B27C6CA6D39E2FC707DF432E77E70555751AA) rejected: BadCertificateUntrusted. To trust it, copy it from 'opc/pki/rejected/certs' to 'opc/pki/trusted/certs', or, if it's signed by a CA, put the CA certificate into 'opc/pki/trusted/certs' and its CRL into 'opc/pki/trusted/crl', or set AutoAcceptUntrustedCertificates.
[801A0000] (BadCertificateUntrusted) 'Could not verify security on OpenSecureChannel response.'
The server's certificate isn't trusted. Rerun with --auto-accept to accept it, or trust it as the warning above says.
```

Every command that connects has two options for it:

- `--auto-accept`: accept a server certificate that isn't trusted yet. Only that problem is accepted: an expired certificate or one with too small a key is still refused.
- `--certificate-validation <MODE>`: `Validate` (the default), `Audit` (accept, but warn when `Validate` would refuse) or `AcceptAny` (accept without checking).

`testconnection` shows the endpoint it used, how the server accepts a user on it, and the certificate the server presents, here for the OPC PLC simulator in Docker, started with `--defaultuser=user1 --defaultpassword=password1`:

```powershell
atc-opc-ua testconnection -s opc.tcp://localhost:50001 -u user1 -p password1 --auto-accept
```

```text
Endpoint: opc.tcp://localhost:50001/ (SignAndEncrypt, Aes256_Sha256_RsaPss)
User tokens:
  Anonymous
  UserName: the password is encrypted (Aes256_Sha256_RsaPss)
  Certificate (Aes256_Sha256_RsaPss)
Server certificate:
  Subject:     CN=OpcPlc, O=OPC Foundation
  Issuer:      self-signed
  Thumbprint:  9D5B27C6CA6D39E2FC707DF432E77E70555751AA
  Valid:       2026-11-24 00:00 UTC to 2027-11-24 00:00 UTC
  Key:         RSA 2048 bit, signed with sha256RSA
  URI:         urn:OpcPlc:localhost
  Host names:  613cf85e8bcd
```

The host name is the container's, because the simulator puts its machine name on its certificate. On an endpoint whose user token doesn't encrypt the password, `User tokens` says `UserName: the password would be sent as it is, which the client refuses unless AllowUnencryptedUserNameTokens is on`.

## Scanning from the CLI

`node scan` builds the object and variable tree from a starting node (default: the Objects folder):

```powershell
atc-opc-ua node scan -s opc.tcp://opcuaserver.com:48010 --starting-node-id "ns=2;s=Demo.Dynamic.Scalar" --object-depth 2 --variable-depth 1 --include-sample-values
```

Key options:

- `--starting-node-id`: the starting object (the Objects folder when omitted or empty).
- `--object-depth`: how deep to follow objects (0 = only the starting object). Default 1.
- `--variable-depth`: how deep to follow nested variables (0 = only direct variables). Default 0.
- `--include-sample-values`: read a value for each variable.
- `--include-object-node-id`, `--exclude-object-node-id`: objects to scan, or to skip. Repeatable.
- `--include-variable-node-id`, `--exclude-variable-node-id`: variables to scan, or to skip. Repeatable.

The filters work as in [Scanning the address space](#scanning-the-address-space). For example, only one variable, and skipping an object:

```powershell
atc-opc-ua node scan -s opc.tcp://opcuaserver.com:48010 --starting-node-id "ns=2;s=Demo.Dynamic.Scalar" --include-variable-node-id "ns=2;s=Demo.Dynamic.Scalar.Float" --exclude-object-node-id "ns=2;s=Unwanted.Object"
```

## Reading enum DataType definitions

```powershell
# One enum DataType (e.g. ServerState)
atc-opc-ua node read datatype single -s opc.tcp://opcuaserver.com:48010 -n "i=852"

# Several enum DataTypes
atc-opc-ua node read datatype multi -s opc.tcp://opcuaserver.com:48010 -n "i=852" -n "ns=3;i=3063"
```

The output is a table of the enum's members with their Value, Name, DisplayName and Description.

# Upgrading to 4.0

4.0 requires .NET 10, is built on version 2.0 of the OPC Foundation's OPC UA stack, throws on failures instead of returning tuples, checks server certificates, adds subscriptions and address space browsing, and changes how values are formatted and how reconnects are logged. Go through this list when you upgrade from 3.x.

## Changes that need code changes

**.NET 10 is required.** 4.0 targets `net10.0` (3.x targeted `net9.0`). The CLI tool needs the .NET 10 runtime.

**The `Microsoft.Extensions` packages are version 11.** The OPC UA stack needs `Microsoft.Extensions.Logging`, `Options`, `Configuration` and `DependencyInjection` 11.0.0, which run on .NET 10. A project that references any of them at 10.x gets a package downgrade error (`NU1605`); reference 11.0.0 instead.

**The OPC UA stack is version 2.0.** 3.x used OPC Foundation's 1.5. Code that only uses this library's own types needs no change. Code that uses the stack's types, e.g. through `IOpcUaClient.Session`, or a `NodeId`, `StatusCode` or `Variant` of its own, may: `NodeId` and `StatusCode` are structs, arrays are `ArrayOf<T>`, and most session calls are async. See the OPC Foundation's [migration guide](https://github.com/OPCFoundation/UA-.NETStandard/tree/2.0.4/docs/migrate/2.0.x).

**`ApplicationConfigurationFactory` is internal.** `OpcUaClient` builds the stack's configuration itself. To use the stack directly, use `IOpcUaClient.Session`.

**`ITransportQuotaConfig` is gone.** Nothing in the library used it. The client's transport limits, e.g. the 4 MB message size, are as before.

**`OpcUaClient`, `OpcUaScanner` and `OpcUaNodeBrowser` take an optional `ILoggerFactory`, last,** instead of an `ILogger<T>` first. Pass the factory, or nothing for no logging. With dependency injection, nothing changes.

```csharp
// 3.x
var client = new OpcUaClient(loggerFactory.CreateLogger<OpcUaClient>(), securityOptions);
var scanner = new OpcUaScanner(loggerFactory.CreateLogger<OpcUaScanner>());

// 4.0
var client = new OpcUaClient(securityOptions, loggerFactory);
var scanner = new OpcUaScanner(loggerFactory);
```

**Failures throw instead of returning `(Succeeded, …, ErrorMessage)`.** Every method of `IOpcUaClient`, `IOpcUaScanner` and `IOpcUaNodeBrowser` returns its result, or a `Task`, and throws when it fails; a read returns `null` only for a node that doesn't exist. See [When a call fails](#when-a-call-fails).

```csharp
// 3.x
var (succeeded, nodeVariable, errorMessage) = await client.ReadNodeVariableAsync(nodeId, includeSampleValue: true);

// 4.0: throws on failure; null when the node doesn't exist
var nodeVariable = await client.ReadNodeVariableAsync(nodeId, includeSampleValue: true);
```

**Server certificates are checked.** 3.x accepted every server certificate, whatever `OpcUaSecurityOptions` said. 4.0 checks them (`ServerCertificateValidation` = `Validate`), so a connection with a username to a server whose certificate isn't in `trusted/` fails with `BadCertificateUntrusted`. Choose one:

- Trust the server's certificate; see [Trusting a server](#trusting-a-server).
- Set `AutoAcceptUntrustedCertificates` to `true`, to accept certificates that aren't trusted yet, but not expired ones.
- Set `ServerCertificateValidation` to `Audit`, to keep accepting every certificate and log what `Validate` would refuse; see [Moving to Validate](#moving-to-validate).
- Set `ServerCertificateValidation` to `AcceptAny`, to accept every certificate without checking, as 3.x did. A few problems are refused whatever the setting, e.g. a CA the client can't find; see [Trusting a server](#trusting-a-server).

```json
{
  "OpcUaSecurityOptions": {
    "ServerCertificateValidation": "Audit"
  }
}
```

**`ScanAsync` returns the tree and the skipped nodes.** `NodeScanResult` is `(Root, SkippedNodeIds)`; `Succeeded` and `ErrorMessage` are gone. When comparing scans, leave the skipped nodes out of the deleted ones, see [Comparing two scans](#comparing-two-scans).

**`ReadNodeObjectAsync` and `ReadNodeVariableAsync` have a new optional `skippedNodeIds` parameter** before `cancellationToken`. A call that passes the token by position doesn't compile; pass it by name, `cancellationToken: ct`.

**Your own implementations of `IOpcUaClient`** get new members: `Session`, `NodeValueChanged`, `CreateSubscriptionAsync`, `RemoveSubscriptionAsync`, `SubscribeToNodeAsync`, `SubscribeToNodesAsync`, `UnsubscribeFromNodeAsync`, `UnsubscribeAllAsync` and `WriteNodeTextAsync`. Add them to your implementation. Mocks, e.g. with NSubstitute, need no change.

**`DataTypeInfoResolver`, `ResolvedDataTypeInfo` and `NodeExtensions` are internal.** They're what the client uses to fill a variable's `DataTypeOpcUa` and `DataTypeDotnet`, which work as before.

**`OpUaDataType` is renamed `OpcUaDataType`,** the type of `NodeVariable.DataTypeOpcUa`. Only code that names the type, e.g. `new OpUaDataType { … }`, needs the new name. Scan files are unchanged, as the JSON uses the property names, not the type's name.

**`DataTypeResolver` and `IDataTypeResolver` are gone.** They turned a .NET type name, e.g. `float`, into a type, for the CLI's writes. To write a value given as text, use `WriteNodeTextAsync`, which converts it by the node's own data type.

**`ExecuteMethodAsync` takes the arguments as text only,** and converts each by the data type the method gives it. `MethodExecutionParameter` is gone:

```csharp
// 3.x
var results = await client.ExecuteMethodAsync(parentNodeId, methodNodeId,
[
    new MethodExecutionParameter(OpcUaDataEncodingType.Double, "3"),
    new MethodExecutionParameter(OpcUaDataEncodingType.Double, "4"),
]);

// 4.0
var results = await client.ExecuteMethodAsync(parentNodeId, methodNodeId, ["3", "4"]);
```

**`OpcUaValidationHelper` is gone.** It checked the CLI's `--data-types` and `--data-values`, which are gone too.

**`OpcUaToDotNetDataTypeMapper` is gone.** It named a variable's .NET type from its `ArrayDimensions`, which servers often leave empty for an array. A variable read with the client has its .NET type in `NodeVariable.DataTypeDotnet`, e.g. `ClrTypeName` `int[]`.

**`NodeJsonConverter` is gone.** A scan tree saves and reads back with `JsonSerializer` and any options: each node's JSON starts with `"$type": "object"` or `"$type": "variable"`, as before. Remove the `Converters.Add(new NodeJsonConverter())` line. Scan files saved with 3.x read as before.

**`OpcUaDisconnectException` is gone.** No version of the library threw it. `DisconnectAsync` releases the session even when closing it on the server fails.

**`NodeIdExtensions`, `ReferenceDescriptionExtensions`, `VariableNodeExtensions` and `TransportQuotaConfigExtensions` are internal.** They work on the stack's own types, e.g. `NodeId` and `VariableNode`, to fill the client's results and set up its connection, which work as before. `IdTypeExtensions` is gone: instead of `idType.GetIdentifierTypeName()`, use `idType.ToString()`, which gives the same text, e.g. `Numeric`.

**`BrowserFactory` is internal.** It sets up the stack's `Browser` for the client's reads and for `IOpcUaNodeBrowser`, which work as before.

## Changes in behaviour

**Sample values use the invariant culture.** In 3.x, `NodeVariable.SampleValue` was formatted with the machine's culture, e.g. `21,5` on Danish settings. In 4.0 it's `21.5` everywhere, and date and time values use the round-trip format `O`, e.g. `2026-11-10T20:42:24.0000000Z`. An app that runs with the invariant culture, as containers usually do, only sees the change for dates and times. A DateTime with no date is still `DateTime.MinValue`, now `0001-01-01T00:00:00.0000000Z`.

**The CLI updates itself.** When a command starts, it checks NuGet for a newer `atc-opc-ua` once a day, and installs it with `dotnet tool update --global`. Add `--no-update-check` to skip it. See [Update](#update). It also prints a new startup banner instead of the text header.

**A child node that doesn't exist or may not be read is skipped** with a warning, instead of failing the whole read or scan. Any other failure, e.g. a dropped connection, still fails it.

**The variable depth counts as documented.** `nodeVariableReadDepth`, the scanner's `VariableDepth` and the CLI's `--variable-depth` and `--node-variable-read-depth` are how many levels of child variables are read below an object's own variables, or below the variable a read starts at. In 3.x, an object read with depth 0 returned none of its variables, and from depth 2 up each level counted twice, so depth 3 read as deep as depth 2. Depths 1 and 2 read the same as before.

**A negative depth throws** an `ArgumentOutOfRangeException` in `ReadNodeVariableAsync`, `ReadNodeVariablesAsync` and `ReadNodeObjectAsync`, as the scanner already did. 3.x read it as 0.

**The OPC UA stack's own log lines reach your logging.** 3.x gave the stack no logger, so its lines were lost, e.g. why a connection failed. They use categories that start with `Opc.Ua.`, so a filter on that prefix sets how many you see. The CLI shows only the stack's warnings and errors.

**The client sets up its certificate on the first connect.** In 3.x, `new OpcUaClient(...)` read or created the client's certificate, and blocked the calling thread while it did, e.g. a desktop app's UI thread. In 4.0 the constructor only keeps the options: the first `ConnectAsync` sets up the certificate, and throws the `CertificateValidationException` that the constructor threw in 3.x.

**Array values are JSON text,** e.g. `[1,2]` and `["a","b;c"]`, in sample values, subscription values and method results. 3.x used `{1|2}`, which couldn't be read back when an element contained `|`. A Byte array is `[1,255]` like any other array, and an XmlElement array holds the elements' XML.

**A variable is an array by its ValueRank.** 3.x read a variable as an array only when the server gave its `ArrayDimensions`, which servers often leave empty, e.g. for an array of any length; such an array was read as a single value. Now `DataTypeOpcUa.IsArray` is `true` and `DataTypeDotnet` is an array type, e.g. `int[]`, so a scan saved with 3.x can show these variables differently from a new one.

**A UriString variable's data type is `String`.** 3.x described a variable of the data type UriString (`i=23751`) as a structure, with the .NET type `object`. Its `DataTypeOpcUa` and `DataTypeDotnet` are now `String` and `string`, as for the other string subtypes, e.g. `LocaleId`.

**Method results are formatted like sample values:** with the invariant culture, dates and times in the round-trip format `O`, and arrays as JSON. 3.x used the machine's culture, and `System.Int32[]` for an array.

**A node without a display name has the `DisplayName` `""`,** instead of `null`.

**A saved scan keeps `DataTypeOpcUa.Identifier`.** 3.x left it out of the JSON, so a scan read back from a file had it empty.

**Reading a scan file is stricter.** `"$type"` must be the first property of a node, and a value of the wrong JSON kind or an unknown enum name throws a `JsonException`; 3.x skipped them. A scan file saved with 2.x, whose `DataTypeDotnet` is text, e.g. `"Variant"`, throws too; 3.x read it as `null`.

**`NodeClass`, `OpcUaDataType.Kind` and `DotNetTypeDescriptor.Kind` are JSON text,** e.g. `"Variable"` and `"Primitive"`, whatever the serializer options, also outside a scan tree. Nulls and empty lists in a scan follow your options; 3.x always wrote `"DataTypeDotnet": null` and left out empty enum member and field lists.

**A value of a .NET type OPC UA has no data type for, e.g. `decimal`, throws** an `ArgumentException` when you write it: `A value of type Decimal can't be written to an OPC UA node.`

**Node id text is checked more strictly.** A trailing space, e.g. `"i=85 "`, or an unknown identifier type, e.g. `ns=2;x=1`, which 3.x read as the string id `x=1`, throws an `ArgumentException`: `'ns=2;x=1' isn't a valid node id.`

**A server certificate's key must have at least 2048 bits.** `MinimumCertificateKeySize` was 1024 in 3.x. A server with a 1024-bit key is refused with `BadCertificatePolicyCheckFailed`; renew its certificate, or set `MinimumCertificateKeySize` to `1024`.

**A password isn't sent unencrypted.** When neither the server's user token policy nor the connection encrypts the password, the connect fails with a message naming `AllowUnencryptedUserNameTokens`. 3.x sent the password as it was. To allow it for a server you trust, e.g. an older PLC on a closed network:

```json
{
  "OpcUaSecurityOptions": {
    "AllowUnencryptedUserNameTokens": true
  }
}
```

With a username and password, the client still connects to a server that offers no endpoint with security, as 3.x did, and now logs a warning. The server's certificate is checked then too, because the password is encrypted with it; see [Trusting a server](#trusting-a-server).

**The client's application URI comes from its certificate.** With `OpcUaClientOptions.ApplicationUri` empty, the default, the client uses the URI in its existing certificate, so a certificate made by another tool keeps working. A new certificate gets `urn:<host name>:<ApplicationName>`. Set `ApplicationUri` to use another one; it must match the certificate's.

**Numbers as text are read strictly.** A method argument and `WriteNodeTextAsync` take a `.` as decimal point and no thousands separator, on every machine. In 3.x, a method argument `21,5` for a Double was read as 215, and `$5` as 5; now they throw an `ArgumentException`.

**A method argument that can't be converted throws.** `ExecuteMethodAsync` throws an `ArgumentException` that names the argument, e.g. `'abc' isn't a valid Int32 for argument 2 ('b') of method 'ns=2;s=MyDevice.Multiply'.`, before anything is sent. 3.x left such an argument out and called the method with the rest. Arguments of a data type that can't be given as text, e.g. a structure or an array, throw too, as does a wrong number of arguments, which 3.x sent for the server to refuse. A `DateTime` argument without a time zone is read as UTC. See [Writing nodes and calling methods](#writing-nodes-and-calling-methods).

**Method results keep every output argument.** An output without a value is returned with the data type `None` and an empty value. 3.x left it out, so the outputs after it moved up a position.

**Cancellation throws `OperationCanceledException`.** In 3.x, a cancelled call returned `(false, message)`.

**`WriteNodesAsync` checks every node.** In 3.x, only the first node's result was checked.

**The CLI writes a value as text, without a data type.** `node write variable single` takes `--value`, e.g. `--value 21.5`, and converts it by the node's own data type; `--data-type` and `--data-value` are gone. The number format is the same on every machine: in 3.x it was the machine's, so `21.5` failed on Danish settings and `21,5` was needed.

**The CLI calls a method with arguments as text, without data types.** `method execute` takes `--argument` once for each argument, in the method's order, e.g. `--argument 3 --argument 4`, and converts each by the data type the method gives it; `--data-types` and `--data-values` are gone.

**The CLI checks server certificates.** A command with `-u` and `-p` fails against a server whose certificate isn't trusted yet; add `--auto-accept`, or trust the certificate. `testconnection` shows the endpoint, how the server accepts a user on it, and the server's certificate. See [Server certificates in the CLI](#server-certificates-in-the-cli).

**The CLI exits with 1 when a command fails,** e.g. when a node doesn't exist. In 3.x, only a failed connection did that.

**Keep-alive and reconnects are logged at Warning and Information.** In 3.x, failed keep-alive requests and reconnects were logged at Trace, so they didn't show by default. See [Keep-alive and reconnect](#keep-alive-and-reconnect).

**Failures aren't logged by the library.** The exception carries the error; log it where you catch it. The event ids of the removed failure logs aren't used anymore, and 10047 ("Skipped node …") is a Warning instead of an Error.

**A variable's enum data type is found the way `ReadEnumDataTypeAsync` finds it.** When an enum's DataTypeDefinition has no members, its EnumValues and then its EnumStrings are tried. 3.x stopped there and showed the variable's data type as a structure.

**A variable without a value is logged at Debug.** In 3.x, a null value with a Good status, e.g. of a variable of the Null data type, logged the warning "Could not retrieve value" on every read and scan.

# Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- [OPCFoundation.NetStandard.Opc.Ua.Client](https://www.nuget.org/packages/OPCFoundation.NetStandard.Opc.Ua.Client) 2.0.4

# How to contribute

[Contribution Guidelines](https://atc-net.github.io/introduction/about-atc#how-to-contribute)

[Coding Guidelines](https://atc-net.github.io/introduction/about-atc#coding-guidelines)
