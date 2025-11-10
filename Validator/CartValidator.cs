using FluentValidation;
using ICECREAMEAPI_API1.Models;

namespace IceCreameAPI_API1.Validator
{
    public class CartValidator : AbstractValidator<Cart>
    {
        public CartValidator()
        {
            RuleFor(c => c.CartItemName)
                .NotEmpty().WithMessage("Cart item name is required.")
                .Length(2, 100).WithMessage("Cart item name must be between 2 and 100 characters.");

            RuleFor(c => c.UserId)
                .NotNull().WithMessage("User ID is required.")
                .GreaterThan(0).WithMessage("User ID must be greater than 0.");

            RuleFor(c => c.ProductId)
                .NotNull().WithMessage("Product ID is required.")
                .GreaterThan(0).WithMessage("Product ID must be greater than 0.");

            RuleFor(c => c.Quantity)
                .NotNull().WithMessage("Quantity is required.")
                .GreaterThan(0).WithMessage("Quantity must be greater than 0.");

            RuleFor(c => c.CreatedAt)
                .NotNull().WithMessage("Created date is required.");
        }
    }
}
