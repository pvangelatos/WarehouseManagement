using WarehouseManagement.Domain.StockMovements;

namespace WarehouseManagement.Domain.UnitTests.StockMovements;

public class MovementDirectionExtensionsTests
{
    [Theory]
    [InlineData(MovementDirection.In, MovementDirection.Out)]
    [InlineData(MovementDirection.Out, MovementDirection.In)]
    public void Opposite_ValidDirection_ReturnsOppositeDirection(MovementDirection input, MovementDirection expected)
    {
        // Act & Assert
        Assert.Equal(expected, input.Opposite());
    }

    [Fact]
    public void Opposite_UnknownDirection_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var unknownDirection = (MovementDirection)999;

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => unknownDirection.Opposite());

        // Assert
        Assert.Equal("direction", exception.ParamName);
        Assert.Equal(unknownDirection, exception.ActualValue);
    }
}
