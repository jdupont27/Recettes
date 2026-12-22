# 🍳 Extracteur de Recettes Intelligent

Application web moderne conçue pour numériser et organiser vos recettes. 
Grâce à l'intelligence artificielle, l'application analyse une photo 
(manuscrite ou imprimée) ou une vidéo Youtube et extrait automatiquement les ingrédients 
et les étapes de préparation.

https://recetteapp.fly.dev/

L'inscription nécessite un code d'invitation (mode bêta) — voir `.env.example`.

---

## 🚀 Fonctionnalités Clés

* **IA & Vision :** Extraction automatique des ingrédients via **Google Gemini API** (photo ou vidéo YouTube).
* **Image générée par IA :** Pas de photo du plat ? Un bouton crée une image générique de la recette à partir du titre et des ingrédients (modèle d'image Gemini « Nano Banana »).
* **Valeur nutritive estimée par IA :** Un interrupteur « Afficher la valeur nutritive » dans les formulaires de recette fait estimer par Gemini les valeurs par portion (calories, lipides, glucides, protéines, sodium, vitamines, etc.) à partir des ingrédients. Le tableau, inspiré de l'étiquette canadienne, s'affiche sous les ingrédients. L'estimation est gardée en cache et n'est recalculée que si les ingrédients ou les portions changent (même clé `Gemini:ApiKey` et même modèle `Gemini:Model` que l'extraction).
* **Gestion de Contenu :** CRUD complet pour organiser vos recettes personnelles.
* **Stockage Cloud :** Hébergement des images sur **Amazon S3** (par défaut) ou sur **Cloudflare R2**, au choix par la configuration (voir « Stockage des photos » plus bas).
* **Comptes & sécurité :** Authentification ASP.NET Identity, réinitialisation de mot de passe par courriel.
* **Déploiement Moderne :** Containerisation avec **Docker** et hébergement sur **Fly.io**.
* **Base de données :** Persistance des données sur **PostgreSQL** (via Aiven).

---

## 🚢 Déploiement

Hébergement principal sur **Fly.io** (machine en veille automatique —
`auto_stop_machines` — pour réduire les coûts). Chaque fusion sur `master`
est déployée automatiquement par GitHub Actions après la compilation et les
tests ; `deploy-fly.bat` reste disponible pour un déploiement manuel. Voir
`DEPLOY_FLY.md` pour la configuration initiale et les secrets.

Le script `deploy.bat` (AWS App Runner) est conservé dans le repo : le
service AWS est fermé pour l'instant, mais le script permet d'y redéployer
rapidement au besoin (même base de données Aiven et même bucket S3).

---

## 🛠️ Stack Technique

| Technologie | Utilisation |
| :--- | :--- |
| **ASP.NET Core 10** | Framework principal (Blazor Server) |
| **Fly.io** | Hébergement de l'application (conteneur) |
| **Amazon S3** ou **Cloudflare R2** | Stockage des images |
| **Google Gemini API** | Intelligence Artificielle (analyse d'images et de vidéos, image de recette, valeur nutritive) |
| **Resend** | Envoi de courriels (réinitialisation de mot de passe) |
| **Entity Framework Core** | Mapping de données (Code First) |
| **PostgreSQL** | Base de données relationnelle (Aiven) |
| **Docker** | Containerisation et portabilité |


## 🖼️ Stockage des photos (Amazon S3 ou Cloudflare R2)

Sans `AWS__BucketName`, les photos restent sur le disque local (`wwwroot/uploads`).
Avec `AWS__BucketName`, elles vont sur **Amazon S3** — c'est le comportement par
défaut. Pour utiliser **Cloudflare R2** à la place, il suffit de changer la
configuration ; aucun nouveau secret n'est nécessaire.

| Variable | Amazon S3 (défaut) | Cloudflare R2 |
| :--- | :--- | :--- |
| `AWS__BucketName` | Nom du bucket S3 | Nom du bucket R2 |
| `AWS__Region` | Région du bucket (ex. `us-east-2`) | Ignorée |
| `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY` | Clés IAM | Clés d'un jeton d'API R2 (lecture et écriture sur le bucket) |
| `AWS__ServiceUrl` | Vide | `https://<ID_DU_COMPTE>.r2.cloudflarestorage.com` |
| `AWS__PublicBaseUrl` | Vide (`https://<bucket>.s3.amazonaws.com`) ou un CDN | **Obligatoire** : domaine public du bucket, ex. `https://pub-xxxx.r2.dev` ou un domaine perso |

Avec `AWS__ServiceUrl`, l'application ajoute à l'envoi les deux options que
Cloudflare demande pour le SDK AWS .NET (`DisablePayloadSigning` et
`DisableDefaultChecksumValidation`). Elle s'arrête avec un message clair si
`AWS__PublicBaseUrl` manque. Le bucket R2 doit être lisible publiquement
(sous-domaine `r2.dev` ou domaine perso), comme le bucket S3 actuel.

**Photos existantes :** les recettes gardent l'adresse enregistrée de leur photo.
Après le passage à R2, les anciennes photos s'affichent tant que le bucket S3
reste accessible. Pour tout déplacer, copier les objets `recettes/...` de S3
vers R2 (même clé), puis remplacer le début des adresses dans la base, par exemple :

```sql
UPDATE "Recettes"
SET "CheminImage" = replace("CheminImage",
    'https://recettesbucket.s3.amazonaws.com/', 'https://pub-xxxx.r2.dev/')
WHERE "CheminImage" LIKE 'https://recettesbucket.s3.amazonaws.com/%';
```

Pour revenir à S3, retirer `AWS__ServiceUrl` et `AWS__PublicBaseUrl` et
remettre les clés IAM.

---

## 🗺️ Roadmap

Ce projet est un prototype fonctionnel. Les améliorations prévues incluent :

- [x] **Health Checks** — Endpoint `/health` qui vérifie la DB, S3 et l'API Gemini
- [x] **CI** — Pipeline GitHub Actions (build + vérifications) sur chaque push/PR
- [x] **Tests unitaires** — Ajout de tests automatisés pour les
      handlers CQRS et la logique de permissions
- [x] **CD** — Déploiement automatique vers Fly.io à la suite d'une CI réussie
- [ ] **Domaine de courriel vérifié** — pour l'envoi direct des courriels de
      réinitialisation de mot de passe (actuellement en mode relais manuel)
