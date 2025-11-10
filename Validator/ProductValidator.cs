using FluentValidation;
using ICECREAMEAPI_API1.Models;

namespace ICECREAMEAPI_API1.Validators // Corrected namespace
{
    public class ProductValidator : AbstractValidator<Product>
    {
        public ProductValidator()
        {
            RuleFor(p => p.ProductName)
                .NotEmpty().WithMessage("Product name must not be empty.")
                .Length(2, 50).WithMessage("Product name must be between 2 and 50 characters.");

            RuleFor(p => p.Description)
                .NotEmpty().WithMessage("Description must not be empty.")
                .MaximumLength(500).WithMessage("Description can't exceed 500 characters.");

            RuleFor(p => p.Price)
                .NotNull().WithMessage("Price is required.")
                .GreaterThan(0).WithMessage("Price must be greater than zero.");

            RuleFor(p => p.BrandId)
                .NotNull().WithMessage("Brand is required.");

            RuleFor(p => p.CategoryId)
                .NotNull().WithMessage("Category is required.");

            // Custom rule for image validation
            RuleFor(p => p.ProductFile)
                .NotNull().WithMessage("Product image is required.")
                .When(p => string.IsNullOrEmpty(p.ProductImage))
                .DependentRules(() => {
                    RuleFor(p => p.ProductFile!.Length)
                        .GreaterThan(0).WithMessage("Product image file cannot be empty.")
                        .When(p => p.ProductFile != null);
                    
                    RuleFor(p => p.ProductFile!.ContentType)
                        .Must(x => x != null && (x.Equals("image/jpeg") || x.Equals("image/jpg") || x.Equals("image/png") || x.Equals("image/gif")))
                        .WithMessage("Only .jpg, .jpeg, .png and .gif files are allowed.")
                        .When(p => p.ProductFile != null);
                    
                    RuleFor(p => p.ProductFile!.Length)
                        .LessThanOrEqualTo(5 * 1024 * 1024)
                        .WithMessage("Image file size cannot exceed 5MB.")
                        .When(p => p.ProductFile != null);
                });
            
        }
    }
}