using Microsoft.EntityFrameworkCore;

namespace RecipeApp.Infrastructure.Persistence;

/// <summary>
/// Applique les ajouts de schéma sur une base PostgreSQL existante.
/// <para>
/// L'application utilise <c>EnsureCreated</c>, qui crée le schéma complet sur une base vide
/// mais n'ajoute rien à une base déjà créée. Ces instructions idempotentes (IF NOT EXISTS)
/// complètent donc les bases existantes et sont sans effet sur une base neuve.
/// </para>
/// </summary>
public static class MiseAJourSchema
{
    private static readonly string[] Instructions =
    [
        // Option d'affichage de la valeur nutritive sur la recette
        """
        ALTER TABLE "Recettes"
            ADD COLUMN IF NOT EXISTS "AfficherValeurNutritive" boolean NOT NULL DEFAULT FALSE;
        """,

        // Valeur nutritive estimée (cache, 1-1 avec la recette)
        """
        CREATE TABLE IF NOT EXISTS "ValeursNutritives" (
            "RecetteId" uuid NOT NULL,
            "PortionGrammes" numeric(10,2) NULL,
            "Calories" numeric(10,2) NULL,
            "Lipides" numeric(10,2) NULL,
            "LipidesSatures" numeric(10,2) NULL,
            "LipidesTrans" numeric(10,2) NULL,
            "Cholesterol" numeric(10,2) NULL,
            "Sodium" numeric(10,2) NULL,
            "Glucides" numeric(10,2) NULL,
            "Fibres" numeric(10,2) NULL,
            "Sucres" numeric(10,2) NULL,
            "Proteines" numeric(10,2) NULL,
            "Potassium" numeric(10,2) NULL,
            "Calcium" numeric(10,2) NULL,
            "Fer" numeric(10,2) NULL,
            "VitamineA" numeric(10,2) NULL,
            "VitamineC" numeric(10,2) NULL,
            "VitamineD" numeric(10,2) NULL,
            "Magnesium" numeric(10,2) NULL,
            "Remarques" character varying(1000) NULL,
            "Empreinte" character varying(64) NOT NULL,
            "Modele" character varying(100) NULL,
            "DateEstimation" timestamp with time zone NOT NULL,
            CONSTRAINT "PK_ValeursNutritives" PRIMARY KEY ("RecetteId"),
            CONSTRAINT "FK_ValeursNutritives_Recettes_RecetteId" FOREIGN KEY ("RecetteId")
                REFERENCES "Recettes" ("Id") ON DELETE CASCADE
        );
        """
    ];

    public static async Task AppliquerAsync(AppDbContext contexte, CancellationToken annulation = default)
    {
        if (!contexte.Database.IsNpgsql())
            return;

        foreach (var instruction in Instructions)
            await contexte.Database.ExecuteSqlRawAsync(instruction, annulation);
    }
}
