using FluentValidation;
using ICECREAMEAPI_API1.Models;

namespace IceCreameAPI_API1.Validator
{
    public class OrderValidator : AbstractValidator<Order>
    {
        public OrderValidator()
        {
            RuleFor(o => o.OrderName)
                .NotEmpty().WithMessage("Order name is required.")
                .Length(2, 100).WithMessage("Order name must be between 2 and 100 characters.");

            RuleFor(o => o.UserId)
                .NotNull().WithMessage("User ID is required.")
                .GreaterThan(0).WithMessage("User ID must be greater than 0.");

            RuleFor(o => o.OrderDate)
                .NotNull().WithMessage("Order date is required.")
                .LessThanOrEqualTo(DateTime.Now).WithMessage("Order date cannot be in the future.");

            RuleFor(o => o.TotalAmount)
                .NotNull().WithMessage("Total amount is required.")
                .GreaterThan(0).WithMessage("Total amount must be greater than 0.");
        }
    }
}
