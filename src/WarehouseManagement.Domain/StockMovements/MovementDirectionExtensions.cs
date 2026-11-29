namespace WarehouseManagement.Domain.StockMovements;

public static class MovementDirectionExtensions
{
    public static MovementDirection Opposite(this MovementDirection direction)
    {
        return direction switch
        {
            MovementDirection.In => MovementDirection.Out,
            MovementDirection.Out => MovementDirection.In,
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, $"Unknown movement direction: {direction}."),
        };
    }
}
