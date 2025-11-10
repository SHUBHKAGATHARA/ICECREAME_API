using FluentValidation;
using ICECREAMEAPI_API1.Models;

namespace IceCreameAPI_API1.Validator
{
    public class BrandValidator : AbstractValidator<Brand>
    {
        public BrandValidator()
        {
            RuleFor(b => b.BrandName)
                .NotEmpty().WithMessage("Brand name is required.")
                .Length(2, 100).WithMessage("Brand name must be between 2 and 100 characters.");

            RuleFor(b => b.Description)
                .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");
        }
    }
}
