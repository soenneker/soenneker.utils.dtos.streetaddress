using Soenneker.Tests.HostedUnit;
using System;
using AwesomeAssertions;

namespace Soenneker.Utils.Dtos.StreetAddress.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class StreetAddressUtilTests : HostedUnitTest
{

    public StreetAddressUtilTests(Host host) : base(host)
    {
    }

    [Test]
    public void Parse_ValidAddress_ReturnsStreetAddress()
    {
        // Arrange
        const string address = "123 Main St, Apt 4B, Springfield, IL, 62704, USA, Near the big park";

        // Act
        Soenneker.Dtos.StreetAddress.StreetAddress result = StreetAddressUtil.Parse(address);

        // Assert
        result.Line1.Should().Be("123 Main St");
        result.Line2.Should().Be("Apt 4B");
        result.City.Should().Be("Springfield");
        result.State.Should().Be("IL");
        result.PostalCode.Should().Be("62704");
        result.Country.Should().Be("USA");
        result.AdditionalInfo.Should().Be("Near the big park");
    }

    [Test]
    public void Parse_USPS_address()
    {
        const string address = """
                               123 Street Address
                               Option Street 2
                               City ST 12345-9876
                               USA
                               """;

        Soenneker.Dtos.StreetAddress.StreetAddress result = StreetAddressUtil.Parse(address);

        result.Line1.Should().Be("123 Street Address");
        result.Line2.Should().Be("Option Street 2");
        result.City.Should().Be("City");
        result.State.Should().Be("ST");
        result.PostalCode.Should().Be("12345-9876");
        result.Country.Should().Be("USA");
    }

    [Test]
    public void Parse_InvalidAddress_ThrowsFormatException()
    {
        // Arrange
        const string address = "Invalid Address";

        // Act
        Action act = () => StreetAddressUtil.Parse(address);

        // Assert
        act.Should().Throw<FormatException>().WithMessage("The address string is not in the expected format.");
    }

    [Test]
    public void TryParse_ValidAddress_ReturnsTrueAndStreetAddress()
    {
        // Arrange
        var address = "123 Main St, Apt 4B, Springfield, IL, 62704, USA, Near the big park";

        // Act
        bool success = StreetAddressUtil.TryParse(address, out Soenneker.Dtos.StreetAddress.StreetAddress? result);

        // Assert
        success.Should().BeTrue();
        result.Should().NotBeNull();
        result!.Line1.Should().Be("123 Main St");
        result.Line2.Should().Be("Apt 4B");
        result.City.Should().Be("Springfield");
        result.State.Should().Be("IL");
        result.PostalCode.Should().Be("62704");
        result.Country.Should().Be("USA");
        result.AdditionalInfo.Should().Be("Near the big park");
    }

    [Test]
    public void TryParse_InvalidAddress_ReturnsFalse()
    {
        // Arrange
        const string address = "Invalid Address";

        // Act
        bool success = StreetAddressUtil.TryParse(address, out Soenneker.Dtos.StreetAddress.StreetAddress? result);

        // Assert
        success.Should().BeFalse();
        result.Should().BeNull();
    }

    [Test]
    public void TryParse_MissingOptionalFields_ReturnsTrueAndStreetAddress()
    {
        // Arrange
        const string address = "123 Main St, Springfield, IL, 62704";

        // Act
        bool success = StreetAddressUtil.TryParse(address, out Soenneker.Dtos.StreetAddress.StreetAddress? result);

        // Assert
        success.Should().BeTrue();
        result.Should().NotBeNull();
        result!.Line1.Should().Be("123 Main St");
        result.Line2.Should().BeNull();
        result.City.Should().Be("Springfield");
        result.State.Should().Be("IL");
        result.PostalCode.Should().Be("62704");
        result.Country.Should().BeNull();
        result.AdditionalInfo.Should().BeNull();
    }

    [Test]
    public void TryParse_CountryWithoutLine2_MapsFieldsCorrectly()
    {
        const string address = "123 Main St, Springfield, IL, 62704, USA";

        bool success = StreetAddressUtil.TryParse(address, out Soenneker.Dtos.StreetAddress.StreetAddress? result);

        success.Should().BeTrue();
        result.Should().NotBeNull();
        result!.Line1.Should().Be("123 Main St");
        result.Line2.Should().BeNull();
        result.City.Should().Be("Springfield");
        result.State.Should().Be("IL");
        result.PostalCode.Should().Be("62704");
        result.Country.Should().Be("USA");
        result.AdditionalInfo.Should().BeNull();
    }

    [Test]
    public void Region_codes_preserve_case_and_distinct_fields()
    {
        var mixed = StreetAddressUtil.Parse("1 St,City,tx,78701,Us, ");
        mixed.State.Should().Be("tx");
        mixed.Country.Should().Be("Us");
        mixed.AdditionalInfo.Should().BeEmpty();

        var multiline = StreetAddressUtil.Parse("  1 St  \r\n  Apt 2  \r\n  Austin TX 78701  \r\n  US  ");
        multiline.Line1.Should().Be("1 St");
        multiline.Line2.Should().Be("Apt 2");
        multiline.City.Should().Be("Austin");
        multiline.State.Should().Be("TX");
    }

    [Test]
    public void Region_codes_are_reused_across_parallel_calls()
    {
        var states = new string?[128];
        System.Threading.Tasks.Parallel.For(0, states.Length, i =>
        {
            states[i] = StreetAddressUtil.Parse("1 St,City,AB,12345,CA").State;
        });

        foreach (string? state in states)
        {
            state.Should().Be("AB");
            state.Should().BeSameAs(states[0]);
        }
    }
}
