using LeadService.Domain.Exceptions;

namespace LeadService.Domain.ValueObjects;

public class Rating : IEquatable<Rating>
{
    public int Value { get; }
    public string? Review { get; }
    public DateTime CreatedAt { get; }

    private Rating(int value, string? review, DateTime createdAt)
    {
        Value = value;
        Review = review;
        CreatedAt = createdAt;
    }

    public static Rating Create(int value, string? review = null)
    {
        if (value < 1 || value > 5)
            throw new DomainException("Rating value must be between 1 and 5");

        if (!string.IsNullOrWhiteSpace(review) && review.Length > 1000)
            throw new DomainException("Review cannot exceed 1000 characters");

        return new Rating(value, review?.Trim(), DateTime.UtcNow);
    }

    public bool HasReview => !string.IsNullOrWhiteSpace(Review);

    public override string ToString() => 
        HasReview ? $"{Value}/5 stars: {Review}" : $"{Value}/5 stars";

    public bool Equals(Rating? other)
    {
        return other != null && Value == other.Value && Review == other.Review;
    }

    public override bool Equals(object? obj) => Equals(obj as Rating);

    public override int GetHashCode() => HashCode.Combine(Value, Review);

    public static bool operator ==(Rating? left, Rating? right) => 
        left?.Equals(right) ?? right is null;

    public static bool operator !=(Rating? left, Rating? right) => !(left == right);
}