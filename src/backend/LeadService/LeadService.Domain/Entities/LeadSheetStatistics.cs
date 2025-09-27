using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// LeadSheet statistics entity for tracking usage and performance metrics
/// Separates statistics concerns from main leadsheet entity
/// </summary>
public class LeadSheetStatistics
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public int DownloadCount { get; private set; }
    public int ViewCount { get; private set; }
    public int PurchaseCount { get; private set; }
    public int FavoriteCount { get; private set; }
    public decimal AverageRating { get; private set; }
    public int RatingCount { get; private set; }
    public DateTime? LastDownloadedAt { get; private set; }
    public DateTime? LastViewedAt { get; private set; }
    public DateTime? LastPurchasedAt { get; private set; }
    public DateTime? LastRatedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private LeadSheetStatistics() { }

    public static LeadSheetStatistics Create(Guid leadSheetId)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        var statistics = new LeadSheetStatistics
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            DownloadCount = 0,
            ViewCount = 0,
            PurchaseCount = 0,
            FavoriteCount = 0,
            AverageRating = 0m,
            RatingCount = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        statistics._domainEvents.Add(new LeadSheetStatisticsCreatedEvent(statistics.Id, leadSheetId));
        return statistics;
    }

    public void IncrementDownloadCount()
    {
        DownloadCount++;
        LastDownloadedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetDownloadedEvent(Id, LeadSheetId, DownloadCount));
    }

    public void IncrementViewCount()
    {
        ViewCount++;
        LastViewedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetViewedEvent(Id, LeadSheetId, ViewCount));
    }

    public void IncrementPurchaseCount()
    {
        PurchaseCount++;
        LastPurchasedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetPurchasedEvent(Id, LeadSheetId, PurchaseCount));
    }

    public void AddToFavorites()
    {
        FavoriteCount++;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetFavoritedEvent(Id, LeadSheetId, FavoriteCount));
    }

    public void RemoveFromFavorites()
    {
        if (FavoriteCount > 0)
        {
            FavoriteCount--;
            UpdatedAt = DateTime.UtcNow;

            _domainEvents.Add(new LeadSheetUnfavoritedEvent(Id, LeadSheetId, FavoriteCount));
        }
    }

    public void UpdateRating(decimal newRating, decimal previousRating = 0m)
    {
        if (newRating < 0 || newRating > 5)
            throw new DomainException("Rating must be between 0 and 5");

        bool isNewRating = previousRating == 0m;

        if (isNewRating)
        {
            RatingCount++;
            AverageRating = ((AverageRating * (RatingCount - 1)) + newRating) / RatingCount;
        }
        else
        {
            // Update existing rating
            AverageRating = ((AverageRating * RatingCount) - previousRating + newRating) / RatingCount;
        }

        // Round to 2 decimal places
        AverageRating = Math.Round(AverageRating, 2);
        LastRatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetRatingUpdatedEvent(Id, LeadSheetId, AverageRating, RatingCount, isNewRating));
    }

    public void RemoveRating(decimal ratingToRemove)
    {
        if (RatingCount == 0)
            throw new DomainException("Cannot remove rating when rating count is zero");

        if (ratingToRemove < 0 || ratingToRemove > 5)
            throw new DomainException("Rating to remove must be between 0 and 5");

        if (RatingCount == 1)
        {
            AverageRating = 0m;
            RatingCount = 0;
        }
        else
        {
            AverageRating = ((AverageRating * RatingCount) - ratingToRemove) / (RatingCount - 1);
            AverageRating = Math.Round(AverageRating, 2);
            RatingCount--;
        }

        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetRatingRemovedEvent(Id, LeadSheetId, AverageRating, RatingCount));
    }

    public void ResetStatistics()
    {
        DownloadCount = 0;
        ViewCount = 0;
        PurchaseCount = 0;
        FavoriteCount = 0;
        AverageRating = 0m;
        RatingCount = 0;
        LastDownloadedAt = null;
        LastViewedAt = null;
        LastPurchasedAt = null;
        LastRatedAt = null;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetStatisticsResetEvent(Id, LeadSheetId));
    }

    // Computed properties
    public bool IsPopular => DownloadCount > 100 || PurchaseCount > 50 || FavoriteCount > 25;

    public bool IsHighlyRated => AverageRating >= 4.0m && RatingCount >= 5;

    public bool IsRecentlyActive => 
        (LastViewedAt.HasValue && (DateTime.UtcNow - LastViewedAt.Value).TotalDays <= 7) ||
        (LastDownloadedAt.HasValue && (DateTime.UtcNow - LastDownloadedAt.Value).TotalDays <= 7);

    public string GetPopularityLevel()
    {
        if (DownloadCount > 1000 || PurchaseCount > 500) return "Very Popular";
        if (DownloadCount > 500 || PurchaseCount > 100) return "Popular";
        if (DownloadCount > 100 || PurchaseCount > 25) return "Moderately Popular";
        if (DownloadCount > 10 || PurchaseCount > 5) return "Somewhat Popular";
        return "New";
    }

    public decimal GetConversionRate()
    {
        if (ViewCount == 0) return 0m;
        return Math.Round((decimal)PurchaseCount / ViewCount * 100, 2);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

// Statistics events
public record LeadSheetStatisticsCreatedEvent(Guid StatisticsId, Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetDownloadedEvent(Guid StatisticsId, Guid LeadSheetId, int TotalDownloads) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetViewedEvent(Guid StatisticsId, Guid LeadSheetId, int TotalViews) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetPurchasedEvent(Guid StatisticsId, Guid LeadSheetId, int TotalPurchases) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetFavoritedEvent(Guid StatisticsId, Guid LeadSheetId, int TotalFavorites) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetUnfavoritedEvent(Guid StatisticsId, Guid LeadSheetId, int TotalFavorites) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetRatingUpdatedEvent(Guid StatisticsId, Guid LeadSheetId, decimal AverageRating, int RatingCount, bool IsNewRating) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetRatingRemovedEvent(Guid StatisticsId, Guid LeadSheetId, decimal AverageRating, int RatingCount) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetStatisticsResetEvent(Guid StatisticsId, Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}