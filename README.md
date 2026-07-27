# RPG_S-F

API backend d'un jeu de rôle, développée en **ASP.NET Core (.NET 10)** selon les principes de la **Clean Architecture**. Le projet expose une API REST documentée via OpenAPI/Swagger, une couche temps réel via SignalR, et s'appuie sur PostgreSQL pour la persistance.

## Sommaire

- [Stack technique](#stack-technique)
- [Architecture](#architecture)
- [Prérequis](#prérequis)
- [Configuration](#configuration)
- [Démarrage](#démarrage)
- [Base de données et migrations](#base-de-données-et-migrations)
- [Tests](#tests)
- [Bootstrap du premier administrateur](#bootstrap-du-premier-administrateur)
- [CI/CD](#cicd)

## Stack technique

| Domaine | Technologie |
|---|---|
| Runtime / langage | .NET 10, C# |
| Framework web | ASP.NET Core Web API |
| ORM | Entity Framework Core 10 (Npgsql) |
| Base de données | PostgreSQL 17 |
| Authentification | ASP.NET Core Identity, JWT (Bearer), Google Auth |
| Temps réel | SignalR (`GameHub`) |
| Documentation API | OpenAPI / Swagger (Swashbuckle) |
| Tests | xUnit, NSubstitute, Testcontainers (PostgreSQL), `Mvc.Testing` |
| Conteneurisation | Docker, Docker Compose |
| CI/CD | Azure Pipelines |

## Architecture

Le backend suit une architecture en 4 couches (Clean Architecture) :

```
API            → Point d'entrée HTTP, composition root, controllers, SignalR hub
Application    → Cas d'usage, DTOs, interfaces (contrats), services métier
Domain         → Cœur métier pur (entités, enums, exceptions), sans dépendance
Infrastructure → Implémentations techniques : EF Core, repositories, Identity, JWT
```

Règle de dépendances :

```
API → Application → Domain
 ↓         ↓
Infrastructure → Domain
```

Le **Domain** ne dépend de rien ; toutes les autres couches en dépendent. L'**API** joue le rôle de composition root et enregistre explicitement les services d'`Application` et d'`Infrastructure`.

## Prérequis

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/) et Docker Compose
- (Optionnel, pour les migrations en local) l'outil EF Core CLI :

```bash
dotnet tool install --global dotnet-ef
```

## Configuration

La configuration se fait via variables d'environnement. Copiez le fichier d'exemple et renseignez vos valeurs :

```bash
cp .env.example .env
```

Variables attendues :

| Variable | Description |
|---|---|
| `POSTGRES_DB` / `POSTGRES_USER` / `POSTGRES_PASSWORD` | Paramètres de la base PostgreSQL |
| `JWT_SECRET` | Secret de signature JWT (min. 32 caractères) |
| `JWT_ISSUER` / `JWT_AUDIENCE` | Émetteur et audience des tokens |
| `ADMIN_SEED_EMAIL` / `ADMIN_SEED_PASSWORD` | Identifiants du premier administrateur (voir plus bas) |

> Le fichier `.env` est ignoré par Git. En développement hors Docker, utilisez les [User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) plutôt que `appsettings.json` pour les secrets.

## Démarrage

### Avec Docker Compose (recommandé)

Lance la base PostgreSQL et l'API :

```bash
docker compose up --build
```

L'API est alors disponible sur `http://localhost:8080` (endpoint de santé : `http://localhost:8080/health`).

### En local (hors Docker)

```bash
dotnet restore
dotnet run --project API
```

## Base de données et migrations

Les migrations EF Core sont pilotées depuis le projet `Infrastructure`, avec `API` comme startup project.

```bash
# Créer une migration
dotnet ef migrations add <Name> --project Infrastructure --startup-project API

# Appliquer les migrations
dotnet ef database update --project Infrastructure --startup-project API
```

Voir [`MIGRATIONS.md`](MIGRATIONS.md) pour l'ensemble des commandes (rollback, script SQL, drop, etc.).

## Tests

Le projet `API.IntegrationTests` contient des tests d'intégration s'exécutant contre une base PostgreSQL éphémère via Testcontainers.

```bash
dotnet test
```

## CI/CD

L'intégration continue est configurée via Azure Pipelines ([`azure-pipelines.yml`](azure-pipelines.yml)).
