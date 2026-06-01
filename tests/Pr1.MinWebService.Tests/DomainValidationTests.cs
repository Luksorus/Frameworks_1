using Pr1.MinWebService.Domain;
using Pr1.MinWebService.Errors;
using Xunit;

namespace Pr1.MinWebService.Tests;

public sealed class DomainValidationTests
{
    [Fact]
    public void ValidateForCreateRejectsEmptyName()
    {
        var request = new CreateItemRequest("   ", 100m);

        var ex = Assert.Throws<ValidationException>(() => ItemValidator.ValidateForCreate(request));

        Assert.Equal("validation", ex.Code);
        Assert.Contains("name", ex.Message);
    }

    [Fact]
    public void ValidateForCreateRejectsNegativePrice()
    {
        var request = new CreateItemRequest("Проектор", -1m);

        var ex = Assert.Throws<ValidationException>(() => ItemValidator.ValidateForCreate(request));

        Assert.Equal("validation", ex.Code);
        Assert.Contains("price", ex.Message);
    }

    [Fact]
    public void ValidateForCreateRejectsTooLongName()
    {
        var request = new CreateItemRequest(new string('A', ItemValidator.MaxNameLength + 1), 100m);

        var ex = Assert.Throws<ValidationException>(() => ItemValidator.ValidateForCreate(request));

        Assert.Equal("validation", ex.Code);
        Assert.Contains(ItemValidator.MaxNameLength.ToString(), ex.Message);
    }

    [Fact]
    public void ValidateForCreateNormalizesName()
    {
        var request = new CreateItemRequest("  Осциллограф  ", 12000m);

        var result = ItemValidator.ValidateForCreate(request);

        Assert.Equal("Осциллограф", result.Name);
        Assert.Equal(12000m, result.Price);
    }
}
