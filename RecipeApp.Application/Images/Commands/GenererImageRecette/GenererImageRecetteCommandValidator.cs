using FluentValidation;

namespace RecipeApp.Application.Images.Commands.GenererImageRecette;

public class GenererImageRecetteCommandValidator : AbstractValidator<GenererImageRecetteCommand>
{
    public GenererImageRecetteCommandValidator()
    {
        RuleFor(c => c.Titre)
            .NotEmpty().WithMessage("Entrez le titre de la recette avant de générer une image.")
            .MaximumLength(200).WithMessage("Le titre ne peut pas dépasser 200 caractères.");
    }
}
