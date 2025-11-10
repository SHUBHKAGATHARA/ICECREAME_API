//using FluentValidation;
//using ICECREAMEAPI_API1.Models;

//namespace ICECREAMEAPI_API1.Validator
//{
//    public class UserValidator : AbstractValidator<User>
//    {
//        public UserValidator()
//        {
//            RuleFor(u => u.UserName)
//                .NotEmpty().WithMessage("User name must not be empty.")
//                .Length(3, 20).WithMessage("User name must be between 3 and 20 characters.");

//            RuleFor(u => u.Email)
//                .NotEmpty().WithMessage("Email is required.")
//                .EmailAddress().WithMessage("Invalid email format.");

//            RuleFor(u => u.Password)
//                .NotEmpty().WithMessage("Password is required.")
//                .MinimumLength(6).WithMessage("Password must be at least 6 characters.")
//                .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
//                .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
//                .Matches("[0-9]").WithMessage("Password must contain at least one number.");

//            RuleFor(u => u.Role)
//                .NotEmpty().WithMessage("Role is required.")
//                .Must(role => role == "Admin" || role == "Shopkeeper" || role == "Customer")
//                .WithMessage("Role must be Admin, Shopkeeper, or Customer.");
//        }
//    }
//}
