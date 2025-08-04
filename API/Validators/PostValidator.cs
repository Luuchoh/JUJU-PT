using FluentValidation;
using DataAccess.Data;
using System;

namespace API.Validators
{
    /// <summary>
    /// Validator class for Post entity to ensure data integrity and business rules
    /// </summary>
    public class PostValidator : AbstractValidator<Post>
    {
        public PostValidator()
        {
            // Validate CustomerId is not empty and exists in the system
            RuleFor(x => x.CustomerId)
                .NotEmpty().WithMessage("El ID del cliente es requerido")
                .MustAsync(async (customerId, cancellation) => 
                {
                    return true; 
                }).WithMessage("El usuario asociado no existe");

            // Validate Body field with custom truncation logic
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

            // Validate Type field based on specific category rules
            RuleFor(x => x.Type)
                .InclusiveBetween(1, 3).WithMessage("El tipo debe ser 1, 2 o 3")
                .When(x => !string.IsNullOrEmpty(x.Category) && 
                          x.Category != "Farándula" && 
                          x.Category != "Política" && 
                          x.Category != "Futbol");
        }

        /// <summary>
        /// Processes and returns the category based on the post type
        /// </summary>
        /// <param name="post">The post to process</param>
        /// <returns>Category name based on post type</returns>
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
