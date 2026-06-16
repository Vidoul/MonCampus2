# MonCampus - Documentation technique

> Plateforme de formation communautaire (mini-SaaS) - ASP.NET Core MVC / .NET 10 / C#.

---

## 1. Présentation

**MonCampus** est un espace de formation communautaire et gratuit. Il n'y a pas de rôle figé « élève » ou « formateur » : **chaque membre peut à la fois créer des formations et s'inscrire à celles des autres**.

Fonctions principales :

- Catalogue de cours avec recherche et filtres (catégorie, niveau).
- **Constructeur de cours modulaire** : sections + leçons de 5 types (texte, vidéo, lien, document, QCM).
- **Moteur de QCM** auto-corrigé (choix unique/multiple, points, chronomètre, seuil de réussite).
- Parcours apprenant : inscription, consultation des leçons, suivi de progression.
- **Tableau de bord** personnel (statistiques), **classement** par cours.
- **Suivi des élèves** côté formateur : progression et **réponses détaillées aux QCM** de chaque inscrit.

---

## 2. Stack technique

| Couche | Technologie |
|---|---|
| Framework | ASP.NET Core **MVC** (.NET 10) |
| Langage | C# 13 (`Nullable` + `ImplicitUsings` activés) |
| ORM | Entity Framework Core 10 (SQL Server provider) |
| Base de données | **SQL Server Express** (`.\SQLEXPRESS`) |
| Authentification | ASP.NET Core Identity (cookies) |
| Vues | Razor (`.cshtml`) |
| CSS | **Tailwind CSS** (Play CDN) + police Inter |
| Icônes | SVG en ligne (style Heroicons) via `Models/Icons.cs` |
| JS | jQuery (validation discrète) + vanilla minimal |

---

## 3. Prérequis & installation

- **.NET SDK 10** (`dotnet --version` ≥ 10.0).
- **SQL Server Express** installé et démarré (service `MSSQL$SQLEXPRESS`).
- Outil EF Core CLI (pour les migrations) :

```powershell
dotnet tool install --global dotnet-ef --version 10.0.5
```

### Configuration de la base

La chaîne de connexion est définie dans [`appsettings.json`](../MonCampus2/appsettings.json) :

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.\\SQLEXPRESS;Database=MonCampus2;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

> **Note historique** : le projet utilisait initialement LocalDB (`(localdb)\mssqllocaldb`), abandonné car son démarrage à froid était instable sur la machine de dev (« SQL Server process failed to start »). SQL Express tourne en service permanent : plus de cold-start. EF est en plus configuré avec `EnableRetryOnFailure` (résilience).

---

## 4. Lancement

```powershell
dotnet run --project MonCampus2/MonCampus2.csproj
```

- L'application écoute par défaut sur `http://localhost:5154` (voir `Properties/launchSettings.json`).
- **Au démarrage**, `Program.cs` exécute automatiquement :
  1. `db.Database.Migrate()` - applique les migrations en attente (crée la base si absente) ;
  2. `DbSeeder.SeedAsync()` - injecte les données de démonstration **si la base est vide**.

Aucune étape manuelle de création de base n'est nécessaire.

---

## 5. Architecture

Application **MVC** classique en 3 couches logiques :

```
Navigateur ──HTTP──► Controllers ──► EF Core (ApplicationDbContext) ──► SQL Express
                         │
                         └──► Vues Razor (.cshtml) ──► HTML + Tailwind
```

- **Controllers** : orchestrent la logique (autorisation, requêtes EF, redirections). Pas de couche service séparée - la logique métier (volontairement simple) vit dans les contrôleurs.
- **Models** : entités du domaine + énumérations + ViewModels + helpers (icônes, libellés).
- **Vues** : Razor fortement typées, partials réutilisables (`_CourseCard`, `_CourseFields`, `_LoginPartial`).
- **Identity** : Razor Pages dans la zone `Areas/Identity`.

---

## 6. Structure du projet

```
MonCampus2/
├── Program.cs                     # Configuration, pipeline, migration + seed au démarrage
├── appsettings.json               # Chaîne de connexion SQL Express
├── Controllers/
│   ├── HomeController.cs          # Accueil (landing + cours populaires)
│   ├── CoursesController.cs       # Catalogue, CRUD, builder, classement, suivi élèves
│   ├── QuizzesController.cs       # Éditeur de QCM, passage, notation, correction
│   ├── LearnController.cs         # Inscription, consultation, progression
│   ├── DashboardController.cs     # Tableau de bord personnel
│   └── ProfileController.cs       # Profil membre
├── Models/
│   ├── ApplicationUser.cs         # Utilisateur Identity étendu
│   ├── Course / Section / Lesson  # Contenu pédagogique
│   ├── Quiz / Question / AnswerOption
│   ├── Enrollment / LessonProgress / QuizAttempt / QuizAttemptAnswer
│   ├── Enums.cs                   # CourseCategory, CourseLevel, LessonType, QuestionType
│   ├── Icons.cs                   # Registre d'icônes SVG
│   ├── DisplayHelpers.cs          # Libellés FR, noms d'icônes, classes de badge
│   └── ViewModels/ViewModels.cs   # Modèles de vue
├── Data/
│   ├── ApplicationDbContext.cs    # DbSets + configuration des relations
│   ├── DbSeeder.cs                # Données de démonstration
│   └── Migrations/                # Migrations EF Core
├── Views/                         # Vues Razor (par contrôleur) + Shared
├── Areas/Identity/Pages/Account/  # Login, Register, Logout (français, surchargent le package)
└── wwwroot/                       # css/site.css, uploads/ (documents joints), libs
```

---

## 7. Modèle de données

```mermaid
erDiagram
    ApplicationUser ||--o{ Course : "crée (Author)"
    ApplicationUser ||--o{ Enrollment : "s'inscrit"
    ApplicationUser ||--o{ QuizAttempt : "passe"
    ApplicationUser ||--o{ LessonProgress : "termine"
    Course ||--o{ Section : contient
    Course ||--o{ Enrollment : reçoit
    Section ||--o{ Lesson : contient
    Lesson |o--|| Quiz : "référence (si type Quiz)"
    Quiz ||--o{ Question : contient
    Question ||--o{ AnswerOption : propose
    QuizAttempt ||--o{ QuizAttemptAnswer : détaille
    Quiz ||--o{ QuizAttempt : "objet de"
```

### Entités clés

- **Course** : `Title`, `Description`, `Category`, `Level`, `CoverImageUrl`, `IsPublished`, `AuthorId`. Possède des `Section` ordonnées.
- **Section** : titre + `Order`, regroupe des `Lesson`.
- **Lesson** : `Type` (`LessonType`) qui détermine le champ porteur de contenu :
  - `Texte` → `TextContent` (HTML) ;
  - `Video` / `Lien` → `Url` ;
  - `Document` → `DocumentPath` + `DocumentName` (fichier dans `wwwroot/uploads`) ;
  - `Quiz` → `QuizId`.
- **Quiz** : `PassingScore` (%), `TimeLimitMinutes` (0 = illimité), liste de `Question`.
- **Question** : `Text`, `Type` (`ChoixUnique`/`ChoixMultiple`), `Points`, liste d'`AnswerOption` (`IsCorrect`).
- **Enrollment** : `(UserId, CourseId)` - **unique** (index).
- **LessonProgress** : `(UserId, LessonId)` - **unique**, marque une leçon terminée.
- **QuizAttempt** : `ScorePercent`, `EarnedPoints`, `TotalPoints`, `Passed`, `SubmittedAt` + `QuizAttemptAnswer`.
- **QuizAttemptAnswer** : `QuestionId`, `SelectedOptionIds` (ids séparés par des virgules), `IsCorrect`.

### Règles de suppression (configurées dans `ApplicationDbContext`)

- Suppression d'un cours → cascade sur sections → leçons → (quiz → questions → options).
- L'auteur d'un cours est en `Restrict` (un cours n'est pas supprimé avec le compte).
- `QuizAttempt`/`QuizAttemptAnswer` en `NoAction` sur quiz/question pour éviter les chemins de cascade multiples (contrainte SQL Server).

---

## 8. Authentification & autorisation

- **Identity** avec `ApplicationUser : IdentityUser`, champs ajoutés : `FullName`, `Bio`, `AvatarUrl`, `CreatedAt`, propriété calculée `DisplayName`.
- `RequireConfirmedAccount = false` (démo, pas de serveur mail). Mot de passe : 6 caractères minimum, non-alphanumérique non requis.
- **Pas de rôles** : tout membre est égal ; les permissions sont basées sur la **propriété** (l'auteur d'un cours).
- Les pages **Connexion / Inscription / Déconnexion** sont des Razor Pages **françaises** placées dans `Areas/Identity/Pages/Account/` ; elles **surchargent** celles du package `Microsoft.AspNetCore.Identity.UI` (les pages locales sont prioritaires sur celles de la bibliothèque).

### Contrôles d'accès

| Action | Règle |
|---|---|
| Modifier/gérer un cours | `course.AuthorId == utilisateur courant`, sinon `Forbid()` |
| Voir le suivi des élèves / le classement | Auteur du cours uniquement |
| Passer un QCM | Inscrit au cours **ou** auteur (aperçu) |
| Voir une copie de QCM (`Quizzes/Result`) | **Propriétaire de la tentative** OU **auteur du cours** |
| Formulaires POST | Jeton anti-forgery (`[ValidateAntiForgeryToken]`) |

---

## 9. Le moteur de QCM

### Notation (algorithme)

À la soumission (`QuizzesController.Submit`) :

1. Pour chaque question, on lit les options cochées (`Request.Form["q_{questionId}"]`).
2. La réponse est **correcte si et seulement si l'ensemble coché == l'ensemble des bonnes options** (comparaison de jeux triés). Il n'y a **pas de points partiels** : tout ou rien par question.
3. `EarnedPoints` = somme des points des questions entièrement correctes ; `TotalPoints` = somme de tous les points.
4. `ScorePercent = round(100 × EarnedPoints / TotalPoints)`.
5. `Passed = ScorePercent ≥ Quiz.PassingScore`.
6. Si réussi, la leçon-QCM est marquée terminée (`LessonProgress`).

Chaque réponse est journalisée dans `QuizAttemptAnswer` (options choisies + correct/incorrect), ce qui permet la **correction détaillée** et la consultation par le formateur.

### Chronomètre

Si `TimeLimitMinutes > 0`, un minuteur JavaScript décompte côté client et **soumet automatiquement** le formulaire à zéro.

---

## 10. Interface & système d'icônes

- **Tailwind via Play CDN** : la configuration (couleur de marque `brand` = indigo, police Inter) est inline dans `Views/Shared/_Layout.cshtml`.
- **Aucun emoji** dans l'UI : les icônes sont des SVG en ligne fournis par `Models/Icons.cs` → `@Icons.Get("nom", "w-5 h-5")`.
- `DisplayHelpers` mappe les énumérations vers : libellé français (`.Label()`), clé d'icône (`.IconName()`), classes de badge Tailwind (`.BadgeClass()`).
- `wwwroot/css/site.css` ne contient plus que le style du contenu riche des leçons (`.lesson-content`) et des messages de validation.

> Tailwind Play CDN nécessite une connexion Internet côté navigateur (idéal en développement). Pour la production, compiler une feuille Tailwind via npm et la servir en statique.

---

## 11. Données de démonstration (`DbSeeder`)

Le seed s'exécute uniquement si **aucun cours** n'existe. Il crée 4 formateurs, 5 élèves, 6 cours, des inscriptions, des progressions et des tentatives de QCM réalistes (parts de bonnes réponses variables, certaines réussies, d'autres non).

Voir la table des comptes dans le [Manuel utilisateur](MANUEL-UTILISATEUR.md#comptes-de-démonstration).

**Réinitialiser la démo** (recrée des données fraîches) :

```powershell
dotnet ef database drop --force --project MonCampus2/MonCampus2.csproj
dotnet run --project MonCampus2/MonCampus2.csproj   # re-migre + re-seed
```

---

## 12. Base de données & migrations

```powershell
# Ajouter une migration après modification du modèle
dotnet ef migrations add NomDeLaMigration --project MonCampus2/MonCampus2.csproj

# Appliquer les migrations
dotnet ef database update --project MonCampus2/MonCampus2.csproj

# Lister les migrations
dotnet ef migrations list --project MonCampus2/MonCampus2.csproj
```

Migrations existantes : `CreateIdentitySchema` (Identity) puis `AddCommunityLearningModel` (modèle métier).

---

## 13. Limites connues & pistes d'évolution

**Pages encore en anglais** (par défaut du package Identity, non surchargées) : `Areas/Identity/Pages/Account/Manage/*` (sécurité du compte) et `AccessDenied`. À franciser au besoin sur le même principe (page locale prioritaire).

**Pistes d'extension** :

- Badges / gamification, certificat PDF de fin de cours.
- Réordonnancement des leçons par glisser-déposer.
- Export CSV/Excel des résultats, analyse par question (taux de réussite).
- Forum / commentaires par cours.
- API REST + Swagger.
- Build Tailwind compilé pour la production.

---

## 14. Déploiement (notes)

- Renseigner une chaîne de connexion de production (SQL Server hébergé) via variable d'environnement `ConnectionStrings__DefaultConnection` ou un secret.
- Désactiver le seed de démo ou le conditionner à l'environnement.
- Servir une feuille Tailwind compilée (au lieu du CDN).
- Activer HTTPS/HSTS (déjà prévu hors développement dans `Program.cs`).
- Configurer un fournisseur d'e-mail si l'on réactive `RequireConfirmedAccount`.
