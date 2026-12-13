# MediaLib - Gestion de bibliothèque

Application complète de gestion de bibliothèque composée d'une **Web API ASP.NET Core** et d'une **interface Blazor Web App**, avec authentification JWT, gestion des rôles, catalogue, auteurs, catégories et emprunts.

## Sommaire

- [Architecture](#architecture)
- [Prérequis](#prérequis)
- [Démarrage rapide](#démarrage-rapide)
- [Comptes de test](#comptes-de-test)
- [Fonctionnalités](#fonctionnalités)
- [Règles métier](#règles-métier)
- [API REST](#api-rest)
- [Sécurité](#sécurité)
- [Tests effectués](#tests-effectués)
- [Choix techniques et écarts par rapport au sujet](#choix-techniques-et-écarts-par-rapport-au-sujet)
- [Dépannage](#dépannage)

## Architecture

```
MediaLib.sln
├── Directory.Build.props            # Cible net9.0, audit NuGet désactivé
├── src/
│   ├── MediaLib.Shared/             # DTOs et constantes partagés
│   ├── MediaLib.Api/                # Web API REST (Minimal APIs)
│   │   ├── Data/                    # DbContext, seed, migrations EF Core
│   │   ├── Endpoints/               # Auth, livres, auteurs, catégories, emprunts, utilisateurs
│   │   ├── Infrastructure/          # Middleware d'exceptions, validation, mapping
│   │   ├── Models/                  # Entités EF Core
│   │   ├── Options/                 # JwtOptions
│   │   └── Services/                # Logique métier + JWT
│   └── MediaLib.Web/                # Blazor Web App (Interactive Server)
│       ├── Components/
│       │   ├── Layout/              # MainLayout, NavMenu
│       │   ├── Pages/               # Toutes les pages de l'application
│       │   └── Shared/              # RedirectToLogin
│       └── Services/                # Session, ApiClient, AuthenticationStateProvider
```

- **Base de données** : SQL Server LocalDB (`MSSQLLocalDB`), base `MediaLibDb`.
- **API** : `http://localhost:5204`
- **Interface** : `http://localhost:5291`
- **Swagger** : `http://localhost:5204/swagger`
- **OpenAPI** : `http://localhost:5204/openapi/v1.json`

## Prérequis

- [.NET SDK 9.0](https://dotnet.microsoft.com/download/dotnet/9.0) (le projet cible `net9.0`)
- SQL Server LocalDB (installé avec Visual Studio ou SQL Server Express)
- `dotnet-ef` (uniquement pour gérer les migrations) :

```powershell
dotnet tool install --global dotnet-ef
```

## Démarrage rapide

À la racine du dépôt :

```powershell
dotnet restore
```

La base est créée, migrée et peuplée automatiquement au premier démarrage de l'API. Pour la créer manuellement :

```powershell
dotnet ef database update --project src/MediaLib.Api
```

Lancer les deux projets dans **deux terminaux** :

```powershell
# Terminal 1 - API
dotnet run --project src/MediaLib.Api

# Terminal 2 - Interface Blazor
dotnet run --project src/MediaLib.Web
```

Ouvrir ensuite `http://localhost:5291`.

> L'API et l'interface utilisent HTTP en développement (pas de redirection HTTPS) pour simplifier l'exécution locale.

## Comptes de test

| Rôle | Email | Mot de passe |
|---|---|---|
| Membre | `membre@medialib.local` | `Membre123!` |
| Bibliothécaire | `biblio@medialib.local` | `Biblio123!` |
| Admin | `admin@medialib.local` | `Admin123!` |

Données initiales : **10 auteurs**, **5 catégories**, **30 livres**.

## Fonctionnalités

### Catalogue public
- Liste paginée des livres.
- Recherche par titre, auteur ou ISBN.
- Filtres par catégorie et disponibilité.
- Fiche détaillée d'un livre avec résumé, auteur, catégorie et exemplaires disponibles.

### Espace membre
- Inscription (rôle `Membre` par défaut).
- Connexion / déconnexion.
- Emprunt d'un livre disponible (21 jours).
- Consultation de ses propres emprunts (en cours et historique).
- Modification de son profil.
- Rafraîchissement automatique du token.

### Espace bibliothécaire
- CRUD complet des livres.
- CRUD complet des auteurs.
- CRUD complet des catégories.
- Liste de tous les emprunts, filtrable par statut.
- Enregistrement des retours.
- Consultation des utilisateurs.

### Espace administrateur
- Tout ce que peut faire un bibliothécaire.
- Gestion des rôles des utilisateurs.
- Activation / désactivation des comptes.
- Liste complète des utilisateurs.

## Règles métier

- Un membre ne peut pas dépasser **5 emprunts en cours**.
- Un livre sans exemplaire disponible ne peut pas être emprunté.
- La durée d'un emprunt est de **21 jours**.
- Un livre ne peut pas être supprimé s'il possède des emprunts.
- Un auteur ou une catégorie ne peut pas être supprimé s'il est lié à des livres.
- L'ISBN est unique et doit contenir **10 ou 13 caractères** (chiffres et éventuel `X` final).
- Un membre ne peut consulter que ses propres emprunts.
- Le nombre d'exemplaires disponibles est recalculé à chaque emprunt / retour.

## API REST

| Méthode | Route | Accès | Description |
|---|---|---|---|
| POST | `/api/auth/inscription` | Anonyme | Créer un compte Membre |
| POST | `/api/auth/connexion` | Anonyme | Obtenir un access token + refresh token |
| POST | `/api/auth/refresh` | Anonyme | Renouveler l'access token |
| POST | `/api/auth/deconnexion` | Anonyme | Révoquer le refresh token |
| GET | `/api/auth/moi` | Authentifié | Profil courant |
| PUT | `/api/auth/moi` | Authentifié | Modifier son profil |
| GET | `/api/livres` | Anonyme | Catalogue paginé + recherche + filtres |
| GET | `/api/livres/{id}` | Anonyme | Détail d'un livre |
| POST | `/api/livres` | Bibliothécaire/Admin | Créer un livre |
| PUT | `/api/livres/{id}` | Bibliothécaire/Admin | Modifier un livre |
| DELETE | `/api/livres/{id}` | Bibliothécaire/Admin | Supprimer un livre |
| GET | `/api/auteurs` | Anonyme | Liste des auteurs |
| GET | `/api/auteurs/{id}` | Anonyme | Détail d'un auteur |
| POST/PUT/DELETE | `/api/auteurs` | Bibliothécaire/Admin | Gestion des auteurs |
| GET | `/api/categories` | Anonyme | Liste des catégories |
| GET | `/api/categories/{id}` | Anonyme | Détail d'une catégorie |
| POST/PUT/DELETE | `/api/categories` | Bibliothécaire/Admin | Gestion des catégories |
| GET | `/api/emprunts/moi` | Authentifié | Mes emprunts |
| POST | `/api/emprunts` | Membre/Bibliothécaire/Admin | Emprunter un livre |
| POST | `/api/emprunts/{id}/retour` | Bibliothécaire/Admin | Retourner un livre |
| GET | `/api/emprunts` | Bibliothécaire/Admin | Tous les emprunts (filtres `enRetard`, `enCours`, `utilisateurId`) |
| GET | `/api/utilisateurs` | Admin | Liste des utilisateurs |
| PUT | `/api/utilisateurs/{id}/role` | Admin | Changer le rôle |
| PUT | `/api/utilisateurs/{id}/activation` | Admin | Activer / désactiver |

Les erreurs utilisent le format **ProblemDetails**. Les codes HTTP respectent les conventions REST (`200`, `201`, `204`, `400`, `401`, `403`, `404`, `409`).

## Sécurité

- **JWT** signé HMAC-SHA256, access token de 15 minutes, refresh token de 7 jours.
- **Refresh tokens rotatifs** : l'ancien token est révoqué à chaque rafraîchissement.
- **Verrouillage de compte** après 5 échecs de connexion (15 minutes).
- **Politiques d'autorisation** nommées : `PeutGererCatalogue`, `PeutEmprunter`, `EstAdmin`.
- **Rôles** : `Membre`, `Bibliothecaire`, `Admin` (hiérarchie Admin > Bibliothécaire > Membre).
- **Rate limiting** sur les routes d'authentification (10 requêtes / minute par IP).
- **Validation** systématique des DTOs (DataAnnotations + filtre d'endpoint).
- **CORS** restreint à l'origine de l'interface Blazor.
- **Mots de passe** hachés par ASP.NET Core Identity.
- Côté Blazor, le JWT et le refresh token sont stockés dans `ProtectedLocalStorage` (chiffrés et signés par Data Protection), jamais dans le HTML ni dans un cookie non protégé.
- L'API reste la seule frontière de sécurité : les attributs `[Authorize]` de l'interface ne font que masquer les pages et rediriger l'utilisateur.

### Stockage des jetons et risques (XSS / CSRF)

Le choix retenu est `ProtectedLocalStorage` + en-tête `Authorization: Bearer`.

- **XSS** : c'est le risque principal. Même si la valeur stockée est chiffrée et signée par Data Protection, un script injecté dans la page peut agir au nom de l'utilisateur via le circuit Blazor ou exfiltrer des données affichées. Mitigations : encodage automatique de Razor, validation des entrées, absence d'injection de HTML non maîtrisé, et CSP stricte en production.
- **CSRF** : risque fortement réduit car l'API n'utilise pas de cookie d'authentification ambiant. Le jeton est envoyé explicitement dans l'en-tête `Authorization`, et CORS restreint l'origine. Une protection anti-CSRF classique (`SameSite` + antiforgery) serait nécessaire si l'on passait à un cookie HttpOnly.
- **Alternative** : un cookie HttpOnly + session serveur protégerait le jeton contre la lecture par XSS, mais introduirait un risque CSRF à traiter et complexifierait le mode Blazor WebAssembly.

## Tests effectués

- Build complet de la solution sans avertissement.
- Tests HTTP de l'API : login admin, profil, création d'emprunt, liste des emprunts, filtre bibliothécaire, refus anonyme (401), Swagger et OpenAPI.
- Test de bout en bout dans un navigateur (Edge headless via Playwright) :
  - redirection d'un visiteur non connecté vers `/connexion?returnUrl=...` ;
  - connexion membre, consultation des emprunts, recherche catalogue, emprunt d'un livre, déconnexion ;
  - connexion bibliothécaire, suivi des emprunts et enregistrement d'un retour, gestion des livres ;
  - connexion admin, accès à l'administration des utilisateurs ;
  - persistance de la session après rechargement de page.

## Conformité au cahier des charges

### Points conformes

- Architecture en 3 projets (`MediaLib.Api`, `MediaLib.Shared`, `MediaLib.Web`) et références correctes.
- EF Core code first + migration + seed (10 auteurs, 5 catégories, 30 livres, 3 comptes de test).
- Entités et règles métier demandées : 5 emprunts maximum, durée de 21 jours, ISBN unique de 10 ou 13 caractères, disponibilité, suppression d'auteur/catégorie bloquée si lié.
- Tous les endpoints demandés, avec codes HTTP adaptés, validation DataAnnotations, services injectés et métadonnées OpenAPI (nom, résumé, réponses possibles).
- Identity + rôles `Membre`, `Bibliothecaire`, `Admin`, JWT + refresh token, politiques nommées, rate limiting et vérification de propriété des ressources.
- Blazor : `AuthenticationStateProvider` personnalisé, `<AuthorizeView>`, `[Authorize(Roles = "...")]`, état d'authentification en cascade (`AddCascadingAuthenticationState()`), redirection avec `returnUrl` et rafraîchissement automatique du jeton.
- Toutes les pages demandées : accueil, catalogue, détail, connexion/inscription, mes emprunts, gestion du catalogue, suivi des emprunts, administration.
- SQL Server LocalDB et Swagger UI : choix explicitement autorisés par le sujet.

### Écarts assumés

| Sujet | Implémentation | Raison |
|---|---|---|
| .NET 10 / ASP.NET Core 10 | **.NET 9 (`net9.0`)** | Seul SDK installé dans l'environnement ; le code est compatible avec une migration vers .NET 10. |
| Blazor WebAssembly ou Auto | **Blazor Web App Interactive Server** | Le stockage sécurisé des jetons et les appels API côté serveur simplifient la sécurité. Le mode interactif est désactivé au prerendering. |

### Options facultatives non retenues

- Confirmation d'adresse e-mail.
- Authentification externe OAuth / OpenID Connect.

## Dépannage

- **Port déjà utilisé** : arrêter le processus qui écoute sur `5204` ou `5291` :

```powershell
Get-NetTCPConnection -LocalPort 5204,5291 -State Listen |
  ForEach-Object { taskkill /PID $_.OwningProcess /T /F }
```

- **Réinitialiser la base** :

```powershell
dotnet ef database drop --project src/MediaLib.Api --force
dotnet ef database update --project src/MediaLib.Api
```

- **LocalDB introuvable** : vérifier avec `sqllocaldb info MSSQLLocalDB`, puis démarrer l'instance avec `sqllocaldb start MSSQLLocalDB`.

- **Changer les URLs** : modifier `Properties/launchSettings.json` et `appsettings.json` (`ApiBaseUrl` côté Web, `Cors:Origines` côté API).
