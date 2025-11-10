using FluentValidation;
using ICECREAMEAPI_API1.Models;

namespace IceCreameAPI_API1.Validator
{
    public class OrderItemValidator : AbstractValidator<OrderItem>
    {
        public OrderItemValidator()
        {
            RuleFor(oi => oi.OrderId)
                .NotNull().WithMessage("Order ID is required.")
                .GreaterThan(0).WithMessage("Order ID must be greater than 0.");

            RuleFor(oi => oi.ProductId)
                .NotNull().WithMessage("Product ID is required.")
                .GreaterThan(0).WithMessage("Product ID must be greater than 0.");

            RuleFor(oi => oi.Quantity)
                .NotNull().WithMessage("Quantity is required.")
                .GreaterThan(0).WithMessage("Quantity must be greater than 0.");

            RuleFor(oi => oi.UnitPrice)
                .NotNull().WithMessage("Unit price is required.")
                .GreaterThan(0).WithMessage("Unit price must be greater than 0.");
        }
    }
}