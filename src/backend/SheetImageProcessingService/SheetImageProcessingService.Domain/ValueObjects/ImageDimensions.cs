namespace SheetImageProcessingService.Domain.ValueObjects;

/// <summary>
/// Represents the dimensions of an image.
/// </summary>
public sealed record ImageDimensions
{
    /// <summary>
    /// Gets the width in pixels.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// Gets the height in pixels.
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ImageDimensions"/> class.
    /// </summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <exception cref="ArgumentException">Thrown when width or height is less than or equal to zero.</exception>
    public ImageDimensions(int width, int height)
    {
        if (width <= 0)
            throw new ArgumentException("Width must be greater than zero.", nameof(width));
        
        if (height <= 0)
            throw new ArgumentException("Height must be greater than zero.", nameof(height));

        Width = width;
        Height = height;
    }

    /// <summary>
    /// Creates thumbnail dimensions (300x400).
    /// </summary>
    public static ImageDimensions Thumbnail => new(300, 400);

    /// <summary>
    /// Creates preview width with auto height.
    /// </summary>
    public static ImageDimensions PreviewWidth(int width) => new(width, int.MaxValue);
}
