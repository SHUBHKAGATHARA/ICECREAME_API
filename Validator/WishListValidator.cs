using FluentValidation;
using ICECREAMEAPI_API1.Models;

namespace IceCreameAPI_API1.Validator
{
    public class WishListValidator : AbstractValidator<WishList>
    {
        public WishListValidator()
        {
            RuleFor(w => w.WishListItemName)
                .NotEmpty().WithMessage("Wish list item name is required.")
                .Length(2, 100).WithMessage("Wish list item name must be between 2 and 100 characters.");

            RuleFor(w => w.UserId)
                .NotNull().WithMessage("User ID is required.")
                .GreaterThan(0).WithMessage("User ID must be greater than 0.");

            RuleFor(w => w.ProductId)
                .NotNull().WithMessage("Product ID is required.")
                .GreaterThan(0).WithMessage("Product ID must be greater than 0.");

            RuleFor(w => w.CreatedAt)
                .NotNull().WithMessage("Created date is required.")
                .LessThanOrEqualTo(DateTime.Now).WithMessage("Created date cannot be in the future.");
        }
    }
}
