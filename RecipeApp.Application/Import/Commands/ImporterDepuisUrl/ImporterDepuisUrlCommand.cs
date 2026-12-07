using MediatR;
using RecipeApp.Application.DTOs;

namespace RecipeApp.Application.Import.Commands.ImporterDepuisUrl;

/// <summary>Importe une recette depuis l'adresse d'une page web (site de recettes, blogue).</summary>
public record ImporterDepuisUrlCommand(string Url) : IRequest<RecetteExtraiteDto>;
