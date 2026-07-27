namespace BackBase.API.IntegrationTests.Guild;

using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using DomainGuild = BackBase.Domain.Entities.Guild;

public sealed class GuildDomainTests
{
    private static readonly DateTime TestNow = new(2026, 7, 6, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid FounderUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private const string ValidName = "Knights of the Round";
    private const string ValidDescription = "The noblest guild of them all.";

    // ----- Guild.Create -----

    [Fact]
    public void Create_ValidInput_ReturnsInitializedGuild()
    {
        var guild = DomainGuild.Create(ValidName, ValidDescription, FounderUserId, TestNow);

        Assert.NotEqual(Guid.Empty, guild.Id);
        Assert.Equal(ValidName, guild.Name);
        Assert.Equal(ValidName.ToUpperInvariant(), guild.NormalizedName);
        Assert.Equal(ValidDescription, guild.Description);
        Assert.Equal(TestNow, guild.CreatedAt);
    }

    [Fact]
    public void Create_ValidInput_TrimsNameAndNormalizesUppercase()
    {
        var guild = DomainGuild.Create("  Awesome Guild  ", null, FounderUserId, TestNow);

        Assert.Equal("Awesome Guild", guild.Name);
        Assert.Equal("AWESOME GUILD", guild.NormalizedName);
    }

    [Fact]
    public void Create_ValidInput_TrimsDescription()
    {
        var guild = DomainGuild.Create(ValidName, "  Some description  ", FounderUserId, TestNow);

        Assert.Equal("Some description", guild.Description);
    }

    [Fact]
    public void Create_NullDescription_KeepsNull()
    {
        var guild = DomainGuild.Create(ValidName, null, FounderUserId, TestNow);

        Assert.Null(guild.Description);
    }

    [Fact]
    public void Create_WhitespaceOnlyDescription_NormalizesToNull()
    {
        var guild = DomainGuild.Create(ValidName, "   ", FounderUserId, TestNow);

        Assert.Null(guild.Description);
    }

    [Fact]
    public void Create_ValidInput_AddsChiefMembershipForFounder()
    {
        var guild = DomainGuild.Create(ValidName, ValidDescription, FounderUserId, TestNow);

        Assert.Single(guild.Memberships);
        var chief = guild.Memberships.First();
        Assert.NotEqual(Guid.Empty, chief.Id);
        Assert.Equal(guild.Id, chief.GuildId);
        Assert.Equal(FounderUserId, chief.UserId);
        Assert.Equal(GuildRole.Chief, chief.Role);
        Assert.Equal(TestNow, chief.JoinedAt);
    }

    // ----- Guards -----

    [Fact]
    public void Create_NullName_ThrowsDomainException_WithNameRequiredMessage()
    {
        var ex = Assert.Throws<DomainException>(() =>
            DomainGuild.Create(null!, ValidDescription, FounderUserId, TestNow));
        Assert.Equal(GuildDomainErrors.NameRequired, ex.Message);
    }

    [Fact]
    public void Create_EmptyName_ThrowsDomainException_WithNameRequiredMessage()
    {
        var ex = Assert.Throws<DomainException>(() =>
            DomainGuild.Create(string.Empty, ValidDescription, FounderUserId, TestNow));
        Assert.Equal(GuildDomainErrors.NameRequired, ex.Message);
    }

    [Fact]
    public void Create_WhitespaceName_ThrowsDomainException_WithNameRequiredMessage()
    {
        var ex = Assert.Throws<DomainException>(() =>
            DomainGuild.Create("   ", ValidDescription, FounderUserId, TestNow));
        Assert.Equal(GuildDomainErrors.NameRequired, ex.Message);
    }

    [Fact]
    public void Create_NameTooShort_ThrowsDomainException_WithNameLengthInvalidMessage()
    {
        var tooShort = new string('a', GuildConstants.NameMinLength - 1);

        var ex = Assert.Throws<DomainException>(() =>
            DomainGuild.Create(tooShort, ValidDescription, FounderUserId, TestNow));
        Assert.Equal(GuildDomainErrors.NameLengthInvalid, ex.Message);
    }

    [Fact]
    public void Create_NameTooLong_ThrowsDomainException_WithNameLengthInvalidMessage()
    {
        var tooLong = new string('a', GuildConstants.NameMaxLength + 1);

        var ex = Assert.Throws<DomainException>(() =>
            DomainGuild.Create(tooLong, ValidDescription, FounderUserId, TestNow));
        Assert.Equal(GuildDomainErrors.NameLengthInvalid, ex.Message);
    }

    [Fact]
    public void Create_DescriptionTooLong_ThrowsDomainException_WithDescriptionTooLongMessage()
    {
        var tooLong = new string('a', GuildConstants.DescriptionMaxLength + 1);

        var ex = Assert.Throws<DomainException>(() =>
            DomainGuild.Create(ValidName, tooLong, FounderUserId, TestNow));
        Assert.Equal(GuildDomainErrors.DescriptionTooLong, ex.Message);
    }

    [Fact]
    public void Create_EmptyFounderUserId_ThrowsDomainException_WithFounderUserIdRequiredMessage()
    {
        var ex = Assert.Throws<DomainException>(() =>
            DomainGuild.Create(ValidName, ValidDescription, Guid.Empty, TestNow));
        Assert.Equal(GuildDomainErrors.FounderUserIdRequired, ex.Message);
    }

    // ----- Guild.NormalizeName -----

    [Fact]
    public void NormalizeName_TrimsAndUppercases()
    {
        Assert.Equal("HELLO WORLD", DomainGuild.NormalizeName("  hello world  "));
    }

    [Fact]
    public void NormalizeName_UsesInvariantCulture_AllLowerReturnsUpper()
    {
        Assert.Equal("KNIGHTS", DomainGuild.NormalizeName("knights"));
    }

    [Fact]
    public void NormalizeName_MixedCase_ReturnsUpper()
    {
        Assert.Equal("KNIGHTS OF NI", DomainGuild.NormalizeName("Knights Of Ni"));
    }

    [Fact]
    public void NormalizeName_TrimsSurroundingWhitespace()
    {
        Assert.Equal("GUILD", DomainGuild.NormalizeName("\t guild \n"));
    }

    // ----- GuildMembership.Create (indirectly, via Guild.Create's factory usage) -----

    [Fact]
    public void GuildMembership_CreatedViaGuildCreate_HasNonEmptyIdAndCorrectFields()
    {
        var guild = DomainGuild.Create(ValidName, null, FounderUserId, TestNow);

        var membership = guild.Memberships.Single();

        Assert.NotEqual(Guid.Empty, membership.Id);
        Assert.Equal(guild.Id, membership.GuildId);
        Assert.Equal(FounderUserId, membership.UserId);
        Assert.Equal(GuildRole.Chief, membership.Role);
        Assert.Equal(TestNow, membership.JoinedAt);
    }
}
