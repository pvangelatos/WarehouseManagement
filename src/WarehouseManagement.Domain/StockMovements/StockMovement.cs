using WarehouseManagement.Domain.Exceptions;
using WarehouseManagement.Domain.Items;
using WarehouseManagement.Domain.Locations;

namespace WarehouseManagement.Domain.StockMovements;

public sealed class StockMovement
{
    public Guid Id { get; }
    public Guid ItemId { get; }
    public Guid LocationId { get; }
    public MovementType Type { get; }
    public Quantity Quantity { get; }
    public DateOnly DocumentDate { get; }
    public DateTimeOffset RecordedAt { get; }
    public string RecordedBy { get; }
    public SupplierDocument? SupplierDocument { get; }
    public AdjustmentReason? AdjustmentReason { get; }

    public Guid? TransferId { get; }

    public Guid? ReversedMovementId { get; }
    public MovementType? ReversedMovementType { get; }
    public string? ReversalReason { get; }

    public MovementDirection Direction => Type is MovementType.Reversal
        ? (ReversedMovementType ?? throw new InvalidOperationException($"Reversal movement {Id} has no reversed movement type.")).Direction().Opposite()
        : Type.Direction();

    private StockMovement(
        Guid id,
        Guid itemId,
        Guid locationId,
        MovementType type,
        Quantity quantity,
        DateOnly documentDate,
        DateTimeOffset recordedAt,
        string recordedBy,
        SupplierDocument? supplierDocument,
        AdjustmentReason? adjustmentReason,
        Guid? transferId,
        Guid? reversedMovementId,
        MovementType? reversedMovementType,
        string? reversalReason)
    {
        Id = id;
        ItemId = itemId;
        LocationId = locationId;
        Type = type;
        Quantity = quantity;
        DocumentDate = documentDate;
        RecordedAt = recordedAt;
        RecordedBy = recordedBy;
        SupplierDocument = supplierDocument;
        AdjustmentReason = adjustmentReason;
        TransferId = transferId;
        ReversedMovementId = reversedMovementId;
        ReversedMovementType = reversedMovementType;
        ReversalReason = reversalReason;
    }

    public static StockMovement CreateReceipt(
        Item item,
        Location location,
        decimal quantity,
        SupplierDocument supplierDocument,
        DateOnly documentDate,
        DateTimeOffset recordedAt,
        string recordedBy)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(supplierDocument);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedBy);

        ValidateItemStatus(item, MovementType.Receipt);

        ValidateLocationStatus(location);

        Quantity quantityValue = CreatePositiveQuantity(quantity, item.UnitOfMeasure);

        ValidateDocumentDate(documentDate, recordedAt);

        return new StockMovement(
            Guid.CreateVersion7(),
            item.Id,
            location.Id,
            MovementType.Receipt,
            quantityValue,
            documentDate,
            recordedAt,
            recordedBy,
            supplierDocument,
            adjustmentReason: null,
            transferId: null,
            reversedMovementId: null,
            reversedMovementType: null,
            reversalReason: null);
    }

    public static StockMovement CreateIssue(
        Item item,
        Location location,
        decimal quantity,
        DateOnly documentDate,
        DateTimeOffset recordedAt,
        string recordedBy)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedBy);

        ValidateItemStatus(item, MovementType.Issue);

        ValidateLocationStatus(location);

        Quantity quantityValue = CreatePositiveQuantity(quantity, item.UnitOfMeasure);

        ValidateDocumentDate(documentDate, recordedAt);

        return new StockMovement(
            Guid.CreateVersion7(),
            item.Id,
            location.Id,
            MovementType.Issue,
            quantityValue,
            documentDate,
            recordedAt,
            recordedBy,
            supplierDocument: null,
            adjustmentReason: null,
            transferId: null,
            reversedMovementId: null,
            reversedMovementType: null,
            reversalReason: null);
    }

    public static StockMovement CreateAdjustment(
        Item item,
        Location location,
        MovementType type,
        AdjustmentReason adjustmentReason,
        decimal quantity,
        DateOnly documentDate,
        DateTimeOffset recordedAt,
        string recordedBy)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedBy);

        if (type is not (MovementType.AdjustmentIncrease or MovementType.AdjustmentDecrease))
            throw new ArgumentException($"Movement type must be AdjustmentIncrease or AdjustmentDecrease. Provided: {type}", nameof(type));

        ValidateItemStatus(item, type);

        ValidateLocationStatus(location);

        Quantity quantityValue = CreatePositiveQuantity(quantity, item.UnitOfMeasure);

        ValidateAdjustmentReason(adjustmentReason, type);

        ValidateDocumentDate(documentDate, recordedAt);

        return new StockMovement(
            Guid.CreateVersion7(),
            item.Id,
            location.Id,
            type,
            quantityValue,
            documentDate,
            recordedAt,
            recordedBy,
            supplierDocument: null,
            adjustmentReason: adjustmentReason,
            transferId: null,
            reversedMovementId: null,
            reversedMovementType: null,
            reversalReason: null);
    }

    public static (StockMovement Out, StockMovement In) CreateTransfer(
        Item item,
        Location source,
        Location destination,
        decimal quantity,
        DateOnly documentDate,
        DateTimeOffset recordedAt,
        string recordedBy)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedBy);

        ValidateItemStatus(item, MovementType.TransferOut);
        ValidateLocationStatus(source);
        ValidateLocationStatus(destination);

        if (source.Id == destination.Id)
            throw new BusinessRuleException("Source and destination locations must be different for a transfer.");

        Quantity quantityValue = CreatePositiveQuantity(quantity, item.UnitOfMeasure);

        ValidateDocumentDate(documentDate, recordedAt);

        Guid transferId = Guid.CreateVersion7();

        StockMovement transferOut = new StockMovement(
            Guid.CreateVersion7(),
            item.Id,
            source.Id,
            MovementType.TransferOut,
            quantityValue,
            documentDate,
            recordedAt,
            recordedBy,
            supplierDocument: null,
            adjustmentReason: null,
            transferId: transferId,
            reversedMovementId: null,
            reversedMovementType: null,
            reversalReason: null);

        StockMovement transferIn = new StockMovement(
            Guid.CreateVersion7(),
            item.Id,
            destination.Id,
            MovementType.TransferIn,
            quantityValue,
            documentDate,
            recordedAt,
            recordedBy,
            supplierDocument: null,
            adjustmentReason: null,
            transferId: transferId,
            reversedMovementId: null,
            reversedMovementType: null,
            reversalReason: null);

        return (transferOut, transferIn);
    }

    public static StockMovement CreateReversal(
        StockMovement original,
        Item item,
        Location location,
        string reason,
        DateOnly documentDate,
        DateTimeOffset recordedAt,
        string recordedBy)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedBy);

        if (item.Id != original.ItemId)
            throw new ArgumentException(
                $"Item mismatch for reversal. Provided item {item.Sku.Value} ({item.Id}) does not match original item ({original.ItemId}).",
                nameof(item));

        if (location.Id != original.LocationId)
            throw new ArgumentException(
                $"Location mismatch for reversal. Provided location {location.Code} ({location.Id}) does not match original location ({original.LocationId}).",
                nameof(location));

        if (original.Type is MovementType.Reversal)
            throw new BusinessRuleException($"Cannot reverse a reversal movement {original.Id}.");

        if (original.Type is MovementType.TransferIn or MovementType.TransferOut)
            throw new BusinessRuleException($"Transfer movement {original.Id} can only be reversed together with its paired movement.");

        ValidateItemStatus(item, MovementType.Reversal);
        ValidateLocationStatus(location);

        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException("Reversal reason is required.");

        ValidateReversalDocumentDate(documentDate, original);

        ValidateDocumentDate(documentDate, recordedAt);

        return new StockMovement(
            Guid.CreateVersion7(),
            original.ItemId,
            original.LocationId,
            MovementType.Reversal,
            original.Quantity,
            documentDate,
            recordedAt,
            recordedBy,
            supplierDocument: null,
            adjustmentReason: null,
            transferId: null,
            reversedMovementId: original.Id,
            reversedMovementType: original.Type,
            reversalReason: reason);
    }

    private static void ValidateItemStatus(Item item, MovementType movementType)
    {
        if (!movementType.IsAllowedFor(item.Status))
            throw new BusinessRuleException($"Movement type {movementType} is not allowed for item {item.Sku.Value} with status {item.Status}.");
    }

    private static void ValidateLocationStatus(Location location)
    {
        if (location.Status is not LocationStatus.Active)
            throw new BusinessRuleException($"Location {location.Code} with status {location.Status} does not allow stock movements.");
    }

    private static Quantity CreatePositiveQuantity(decimal quantity, UnitOfMeasure unitOfMeasure)
    {
        Quantity quantityValue = Quantity.Create(quantity, unitOfMeasure);

        if (quantityValue.Value <= 0)
            throw new BusinessRuleException("Quantity must be greater than zero.");

        return quantityValue;
    }

    private static void ValidateAdjustmentReason(AdjustmentReason adjustmentReason, MovementType movementType)
    {
        if (!adjustmentReason.IsAllowedForAdjustment(movementType))
            throw new BusinessRuleException($"Adjustment reason {adjustmentReason} is not allowed for movement type {movementType}.");
    }

    private static void ValidateDocumentDate(DateOnly documentDate, DateTimeOffset recordedAt)
    {
        DateOnly recordedDate = DateOnly.FromDateTime(recordedAt.DateTime);

        if (documentDate > recordedDate)
            throw new BusinessRuleException(
                $"Document date {documentDate:yyyy-MM-dd} cannot be after recording date {recordedDate:yyyy-MM-dd}.");
    }

    private static void ValidateReversalDocumentDate(DateOnly documentDate, StockMovement original)
    {
        if (documentDate < original.DocumentDate)
            throw new BusinessRuleException(
                $"Reversal document date {documentDate:yyyy-MM-dd} cannot be before the original movement's document date {original.DocumentDate:yyyy-MM-dd}.");
    }
}
