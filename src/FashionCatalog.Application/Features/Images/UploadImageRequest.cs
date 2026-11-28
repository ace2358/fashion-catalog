using FashionCatalog.Domain.Entities;
using FluentValidation;

namespace FashionCatalog.Application.Features.Images;

/// <summary>
/// An uploaded image, already taken out of the HTTP form by the controller (no IFormFile in Application).
/// <see cref="Content"/> is null when the form had no file.
/// </summary>
public sealed record UploadImageRequest(Stream? Content, long Length, string? AltText)
{
    public const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    public UploadImageRequest Normalize() => this with
    {
        AltText = string.IsNullOrWhiteSpace(AltText) ? null : AltText.Trim(),
    };
}

public sealed class UploadImageRequestValidator : AbstractValidator<UploadImageRequest>
{
    public UploadImageRequestValidator()
    {
        // Reported under "file", the name of the form field.
        RuleFor(request => request.Content)
            .NotNull().WithMessage("Choose an image file.")
            .OverridePropertyName("File");
        RuleFor(request => request.Length)
            .InclusiveBetween(1, UploadImageRequest.MaxBytes)
            .WithMessage("The image must be between 1 byte and 5 MB.")
            .OverridePropertyName("File")
            .When(request => request.Content is not null);
        RuleFor(request => request.AltText).MaximumLength(ProductImage.AltTextMaxLength);
    }
}
