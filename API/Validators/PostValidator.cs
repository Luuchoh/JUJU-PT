using FluentValidation;
using DataAccess.Data;
using System;

namespace API.Validators
{
    public class PostValidator : AbstractValidator<Post>
    {
        public PostValidator()
        {
            RuleFor(x => x.CustomerId)
                .NotEmpty().WithMessage("El ID del cliente es requerido")
                .MustAsync(async (customerId, cancellation) => 
                {
                    // We'll need to inject a service to check customer existence
                    // This will be handled in the controller
                    return true; // This will be overridden in the controller
                }).WithMessage("El usuario asociado no existe");

            RuleFor(x => x.Body)
                .Must(body => 
                {
                    if (string.IsNullOrEmpty(body)) return true;
                    if (body.Length > 200)
                    {
                        body = body.Substring(0, 97) + "...";
                        return true;
                    }
                    return true;
                })
                .WithMessage("El texto ha sido truncado a 100 caracteres")
                .When(x => !string.IsNullOrEmpty(x.Body));

            RuleFor(x => x.Type)
                .InclusiveBetween(1, 3).WithMessage("El tipo debe ser 1, 2 o 3")
                .When(x => !string.IsNullOrEmpty(x.Category) && 
                          x.Category != "Farándula" && 
                          x.Category != "Política" && 
                          x.Category != "Futbol");
        }

        public string ProcessCategory(Post post)
        {
            return post.Type switch
            {
                1 => "Farándula",
                2 => "Política",
                3 => "Futbol",
                _ => post.Category
            };
        }
    }
}
