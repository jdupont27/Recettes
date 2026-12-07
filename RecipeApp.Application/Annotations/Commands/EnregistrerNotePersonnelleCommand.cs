using FluentValidation;
using MediatR;
using RecipeApp.Application.Common.Securite;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Interfaces;

namespace RecipeApp.Application.Annotations.Commands;

/// <summary>Enregistre la note privée et l'évaluation (1 à 5) de l'utilisateur. Vide = suppression.</summary>
public record EnregistrerNotePersonnelleCommand(Guid RecetteId, Guid UtilisateurId, string? Texte, int? Evaluation) : IRequest<bool>;

public class EnregistrerNotePersonnelleCommandValidator : AbstractValidator<EnregistrerNotePersonnelleCommand>
{
    public EnregistrerNotePersonnelleCommandValidator()
    {
        RuleFor(c => c.Texte).MaximumLength(4000).WithMessage("La note ne peut pas dépasser 4000 caractères.");
        RuleFor(c => c.Evaluation).InclusiveBetween(1, 5).When(c => c.Evaluation.HasValue)
            .WithMessage("L'évaluation doit être entre 1 et 5 étoiles.");
    }
}

public class EnregistrerNotePersonnelleCommandHandler : IRequestHandler<EnregistrerNotePersonnelleCommand, bool>
{
    private readonly IRecetteRepository _recettes;
    private readonly IAnnotationsRepository _annotations;

    public EnregistrerNotePersonnelleCommandHandler(IRecetteRepository recettes, IAnnotationsRepository annotations)
    {
        _recettes = recettes;
        _annotations = annotations;
    }

    public async Task<bool> Handle(EnregistrerNotePersonnelleCommand commande, CancellationToken annulation)
    {
        var recette = await _recettes.ObtenirParIdAsync(commande.RecetteId, annulation)
            ?? throw new KeyNotFoundException($"Recette {commande.RecetteId} introuvable.");
        if (!DroitsRecette.PeutLire(recette, commande.UtilisateurId))
            throw new UnauthorizedAccessException("Vous n'avez pas accès à cette recette.");

        await _annotations.EnregistrerNoteAsync(new NotePersonnelle
        {
            UtilisateurId = commande.UtilisateurId,
            RecetteId = commande.RecetteId,
            Texte = string.IsNullOrWhiteSpace(commande.Texte) ? null : commande.Texte.Trim(),
            Evaluation = commande.Evaluation,
            DateModification = DateTime.UtcNow
        }, annulation);
        return true;
    }
}
