using Microsoft.EntityFrameworkCore;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Infrastructure.Persistence;

namespace RecipeApp.Infrastructure.Repositories;

/// <summary>Favoris et notes personnelles — contexte frais par méthode (thread-safe Blazor Server).</summary>
public class AnnotationsRepository : IAnnotationsRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;

    public AnnotationsRepository(IDbContextFactory<AppDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<bool> EstFavoriAsync(Guid utilisateurId, Guid recetteId, CancellationToken annulation = default)
    {
        await using var ctx = await _factory.CreateDbContextAsync(annulation);
        return await ctx.Favoris.AnyAsync(f => f.UtilisateurId == utilisateurId && f.RecetteId == recetteId, annulation);
    }

    public async Task<bool> BasculerFavoriAsync(Guid utilisateurId, Guid recetteId, CancellationToken annulation = default)
    {
        await using var ctx = await _factory.CreateDbContextAsync(annulation);
        var supprimes = await ctx.Favoris
            .Where(f => f.UtilisateurId == utilisateurId && f.RecetteId == recetteId)
            .ExecuteDeleteAsync(annulation);
        if (supprimes > 0)
            return false;

        ctx.Favoris.Add(new Favori { UtilisateurId = utilisateurId, RecetteId = recetteId, DateAjout = DateTime.UtcNow });
        await ctx.SaveChangesAsync(annulation);
        return true;
    }

    public async Task<IReadOnlyList<Recette>> ObtenirRecettesFavoritesAsync(Guid utilisateurId, CancellationToken annulation = default)
    {
        await using var ctx = await _factory.CreateDbContextAsync(annulation);
        var datesAjout = await ctx.Favoris
            .Where(f => f.UtilisateurId == utilisateurId)
            .ToDictionaryAsync(f => f.RecetteId, f => f.DateAjout, annulation);
        if (datesAjout.Count == 0)
            return [];

        var ids = datesAjout.Keys.ToList();
        var recettes = await ctx.Recettes
            .Where(r => ids.Contains(r.Id))
            .Where(r => r.Visibilite == Visibilite.Publique
                || r.AuteurId == utilisateurId
                || (r.Visibilite == Visibilite.Partagee && r.Partages.Any(p => p.UtilisateurId == utilisateurId)))
            .Include(r => r.RecetteCategories).ThenInclude(rc => rc.Categorie)
            .Include(r => r.RecetteEtiquettes).ThenInclude(re => re.Etiquette)
            .AsNoTracking()
            .ToListAsync(annulation);

        return recettes.OrderByDescending(r => datesAjout[r.Id]).ToList();
    }

    public async Task<NotePersonnelle?> ObtenirNoteAsync(Guid utilisateurId, Guid recetteId, CancellationToken annulation = default)
    {
        await using var ctx = await _factory.CreateDbContextAsync(annulation);
        return await ctx.NotesPersonnelles.AsNoTracking()
            .FirstOrDefaultAsync(n => n.UtilisateurId == utilisateurId && n.RecetteId == recetteId, annulation);
    }

    public async Task EnregistrerNoteAsync(NotePersonnelle note, CancellationToken annulation = default)
    {
        await using var ctx = await _factory.CreateDbContextAsync(annulation);
        var existante = await ctx.NotesPersonnelles
            .FirstOrDefaultAsync(n => n.UtilisateurId == note.UtilisateurId && n.RecetteId == note.RecetteId, annulation);

        var vide = string.IsNullOrWhiteSpace(note.Texte) && note.Evaluation is null;
        if (vide)
        {
            if (existante is not null)
            {
                ctx.NotesPersonnelles.Remove(existante);
                await ctx.SaveChangesAsync(annulation);
            }
            return;
        }

        if (existante is null)
        {
            ctx.NotesPersonnelles.Add(note);
        }
        else
        {
            existante.Texte = note.Texte;
            existante.Evaluation = note.Evaluation;
            existante.DateModification = note.DateModification;
        }
        await ctx.SaveChangesAsync(annulation);
    }
}
