# TodoApi — ASP.NET Core + MongoDB + JWT + Docker

API REST de gestion de tâches (Todo) construite avec ASP.NET Core et MongoDB, sécurisée par JWT avec gestion des rôles.

## Prérequis

- .NET 10 SDK
- Docker & Docker Compose (pour le déploiement conteneurisé)
- MongoDB (pour le développement local sans Docker)

## Lancer avec Docker

```bash
docker-compose up --build
```

L'API est accessible sur `http://localhost:8888`.

## Lancer en local

```bash
cd TodoApi
dotnet run
```

> MongoDB doit être lancé sur `localhost:27017`.

## Endpoints

### Authentification (`/api/auth`)

| Méthode | Route              | Description         | Auth requise |
|---------|--------------------|---------------------|-------------|
| POST    | `/api/auth/register` | Créer un compte   | Non         |
| POST    | `/api/auth/login`    | Se connecter      | Non         |

### Todo Items (`/api/todoitems`)

| Méthode | Route                    | Description           | Rôle requis |
|---------|--------------------------|-----------------------|-------------|
| GET     | `/api/todoitems`         | Lister les tâches     | User, Admin |
| GET     | `/api/todoitems/{id}`    | Détail d'une tâche    | User, Admin |
| POST    | `/api/todoitems`         | Créer une tâche       | Admin       |
| PUT     | `/api/todoitems/{id}`    | Modifier une tâche    | Admin       |
| DELETE  | `/api/todoitems/{id}`    | Supprimer une tâche   | Admin       |

## Tests

```bash
cd TodoApi.Tests
dotnet test
```

## Exemple d'utilisation

```bash
# Inscription
curl -X POST http://localhost:8888/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"Admin123!","role":"Admin"}'

# Connexion
curl -X POST http://localhost:8888/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"Admin123!"}'

# Utiliser le token retourné
curl http://localhost:8888/api/todoitems \
  -H "Authorization: Bearer <token>"
```
