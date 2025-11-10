using FluentValidation;
using ICECREAMEAPI_API1.Models;

namespace IceCreameAPI_API1.Validator
{
    public class ContactMessageValidator : AbstractValidator<ContactMessage>
    {
        public ContactMessageValidator()
        {
            RuleFor(m => m.Name)
                .NotEmpty().WithMessage("Name is required.")
                .Length(2, 100).WithMessage("Name must be between 2 and 100 characters.");

            RuleFor(m => m.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Invalid email format.");

            RuleFor(m => m.Subject)
                .NotEmpty().WithMessage("Subject is required.")
                .Length(2, 150).WithMessage("Subject must be between 2 and 150 characters.");

            RuleFor(m => m.Message)
                .NotEmpty().WithMessage("Message content is required.")
                .Length(10, 1000).WithMessage("Message must be between 10 and 1000 characters.");

            RuleFor(m => m.CreatedAt)
                .NotNull().WithMessage("Created date is required.");
        }
    }
}
