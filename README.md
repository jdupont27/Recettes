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
* **Stockage Cloud :** Hébergement des images sur **Amazon S3**.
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
| **Amazon S3** | Stockage des images |
| **Google Gemini API** | Intelligence Artificielle (analyse d'images et de vidéos, image de recette, valeur nutritive) |
| **Resend** | Envoi de courriels (réinitialisation de mot de passe) |
| **Entity Framework Core** | Mapping de données (Code First) |
| **PostgreSQL** | Base de données relationnelle (Aiven) |
| **Docker** | Containerisation et portabilité |


## 🗺️ Roadmap

Ce projet est un prototype fonctionnel. Les améliorations prévues incluent :

- [x] **Health Checks** — Endpoint `/health` qui vérifie la DB, S3 et l'API Gemini
- [x] **CI** — Pipeline GitHub Actions (build + vérifications) sur chaque push/PR
- [x] **Tests unitaires** — Ajout de tests automatisés pour les
      handlers CQRS et la logique de permissions
- [x] **CD** — Déploiement automatique vers Fly.io à la suite d'une CI réussie
- [ ] **Domaine de courriel vérifié** — pour l'envoi direct des courriels de
      réinitialisation de mot de passe (actuellement en mode relais manuel)
