# Masse salariale EPN — Plan 2 : lecture du dossier PDF scanné

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `Mse.Import` lit le dossier PDF scanné d'un EPN (modèle unique, exemple : Côte d'Ivoire Tourisme, 84 pages d'images) et produit une **proposition d'import** : agents en glissement, budget par compte, exécution SIGOBE, avec pour chaque valeur sa page d'origine, sa confiance et les anomalies détectées. Rien n'est écrit en base : l'écran de contrôle (plan 3) valide.

**Architecture:** quatre couches, chacune testable seule.
1. `PdfScanne` extrait l'image JPEG de chaque page (PdfPig, pas de rendu).
2. `IMoteurOcr` renvoie des **mots positionnés** (texte, boîte, confiance) ; implémentation `MoteurTesseract` (Tesseract 5, modèle `fra`, hors ligne), qui essaie 0°, 90° et 270° et garde la rotation de meilleure confiance.
3. `Lignes` regroupe les mots en lignes de tableau par position verticale ; `Nombres` lit les montants « 1 238 487 », « 322.170 ».
4. Lecteurs par type de pièce (bulletin, état des glissements, acte, projet de budget, état SIGOBE) qui travaillent sur des lignes de mots, puis `AssembleurDossier` qui croise les pièces par matricule.

Les couches 3 et 4 sont du calcul pur, testé sous Linux et Windows à partir de **sorties OCR réelles enregistrées** (fichiers TSV Tesseract des pages du dossier CIT, noms anonymisés). La couche 2 a un test d'intégration sur Windows (CI).

**Tech Stack:** .NET 10, UglyToad.PdfPig, Tesseract (NuGet charlesw, binaires Windows x64) + `tessdata/fra.traineddata` (modèle « best » de tesseract-ocr/tessdata_best, licence Apache 2.0), xUnit.

**Spec:** cahier des charges (Claude Doc https://claude.ai/artifact/CcoGFd7o1gT5TcDMq2mBQs), section « Dossier de l'EPN et import ». Plan 1 : `docs/superpowers/plans/2026-12-15-p1-moteur-calcul.md` (types consommés).

## Global Constraints

- Décision ABDEL du 15/12 : écart de glissement = (nouvel indice de l'**acte** − ancien indice du **bulletin**) × 233,456. L'état des glissements de l'EPN sert **uniquement au contrôle**.
- Décision ABDEL du 15/12 : tous les dossiers EPN suivent le modèle CIT.
- Budget voté et budget actuel N lus dans le projet de budget de l'EPN ; exécution lue dans l'état SIGOBE du dossier (colonne « EngVisecf », engagements visés CF).
- Aucune valeur lue n'entre en base sans validation : le résultat est une `PropositionImport`.
- Tout fonctionne hors ligne. Aucune donnée réelle d'agent (nom) dans le dépôt : les fixtures sont anonymisées (`AGENT 1`, `AGENT 2`…), montants et matricules fictifs mais de même forme.
- Montants en `decimal`.

## Review Focus

- Page tournée à 90° ou 270° (la moitié des pages du dossier CIT) → lue après redressement (test Task 2, intégration Windows).
- Chiffre mal lu (« SAT » pour 5 171, « 323 8427 » pour « 323 842 Z ») → la ligne est signalée, jamais convertie en un montant faux silencieux (tests Task 3 et 5).
- Agent de l'état des glissements sans bulletin ou sans acte → anomalie « pièce manquante », glissement proposé incomplet, pas d'exception (test Task 7).
- Sous-total imprimé ≠ somme des lignes lues → anomalie sur le tableau entier (tests Task 5 et 6).
- Page d'un type inconnu (courrier, arrêté sans rapport) → classée « Autre » et ignorée (test Task 4).

---

### Task 1 : Projet `Mse.Import`, extraction des images du PDF

**Files:** `src/Mse.Import/Mse.Import.csproj` (réf. Mse.Calcul, PdfPig), `src/Mse.Import/Pdf/PdfScanne.cs`, `tests/Mse.Import.Tests/` (projet + `PdfScanneTests.cs`), `tests/Mse.Import.Tests/Fixtures/deux-pages.pdf` (PDF de 2 pages-images générées, sans données réelles).

**Interfaces:**
- Produces: `record PageImage(int Numero, byte[] Image, bool ATexte, string? Texte)` ; `static IReadOnlyList<PageImage> PdfScanne.Lire(string chemin)` — pour une page avec texte natif (PDF non scanné), `ATexte = true` et `Texte` rempli : l'OCR sera alors sauté.

- [ ] Test : `deux-pages.pdf` → 2 pages, numéros 1 et 2, images non vides, `ATexte == false`. Un PDF texte (généré dans le test) → `ATexte == true`.
- [ ] Rouge → implémenter (`page.GetImages()` → plus grande image, `TryGetPng`/`RawBytes`) → vert → commit « import : extraction des pages du PDF ».

### Task 2 : Moteur OCR Tesseract

**Files:** `src/Mse.Import/Ocr/MotLu.cs`, `src/Mse.Import/Ocr/IMoteurOcr.cs`, `src/Mse.Import/Ocr/MoteurTesseract.cs`, `src/Mse.Import/Ocr/Tsv.cs`, `src/Mse.Import/tessdata/fra.traineddata` (copié en sortie), tests `TsvTests.cs`, `MoteurTesseractTests.cs`.

**Interfaces:**
- Produces: `record MotLu(string Texte, int X, int Y, int Largeur, int Hauteur, float Confiance)` ; `record PageLue(int Numero, int Rotation, IReadOnlyList<MotLu> Mots)`.
- Produces: `interface IMoteurOcr { PageLue Lire(PageImage page); }` ; `sealed class MoteurTesseract(string dossierTessdata) : IMoteurOcr, IDisposable` — mode `PageSegMode.SingleBlock` (psm 6) ; essaie les rotations 0, 90, 270 et garde celle dont la confiance moyenne des mots est la plus haute.
- Produces: `static PageLue Tsv.Lire(int numero, string contenuTsv)` — lit le format TSV de Tesseract (niveau 5 = mot) ; sert aux fixtures et aux tests.

- [ ] Test `TsvTests` : un TSV de 3 mots → 3 `MotLu` avec boîtes et confiances ; lignes de niveau ≠ 5 ignorées ; confiance −1 ignorée.
- [ ] Test `MoteurTesseractTests` (exécuté seulement là où les binaires existent, c.-à-d. Windows ; marquer `[Trait("Categorie","Ocr")]` et filtrer en local Linux par `--filter Categorie!=Ocr`, la CI Windows lance tout) : image générée « BULLETIN DE SOLDE 322 170 » tournée de 90° → rotation détectée 90 et mots « BULLETIN », « 322 », « 170 » retrouvés.
- [ ] Rouge → implémenter → vert → commit « import : moteur OCR Tesseract hors ligne ».

### Task 3 : Lignes de tableau et lecture des nombres

**Files:** `src/Mse.Import/Texte/Lignes.cs`, `src/Mse.Import/Texte/Nombres.cs`, `src/Mse.Import/Texte/Matricules.cs`, tests associés.

**Interfaces:**
- Produces: `record LigneMots(int Y, IReadOnlyList<MotLu> Mots) { string Texte; }` ; `static IReadOnlyList<LigneMots> Lignes.Regrouper(IReadOnlyList<MotLu> mots)` — deux mots sont sur la même ligne si leurs centres verticaux diffèrent de moins de 0,6 × hauteur médiane ; mots triés par X.
- Produces: `static decimal? Nombres.Montant(string texte)` — accepte « 1 238 487 », « 322.170 », « 48 325 », « 7004 » ; renvoie `null` dès qu'un caractère autre que chiffre, espace, point ou virgule de milliers apparaît (« SAT », « 5O0 ») ; `static IEnumerable<(decimal Valeur, int X)> Nombres.MontantsDe(LigneMots l)` regroupe les mots numériques voisins (écart < 1,5 largeur de chiffre) en un montant.
- Produces: `static string? Matricules.Normaliser(string texte)` — forme canonique `NNNNNNL` depuis « 251 272 M », « 251272M », « 251: 272M » ; `null` si 6 chiffres + 1 lettre introuvables (« 323 8427 » → `null`).

- [ ] Tests : les exemples ci-dessus, plus « 1 238 487 185 773 » sur une ligne de mots espacés donne deux montants 1 238 487 et 185 773 selon les écarts X.
- [ ] Rouge → implémenter → vert → commit « import : lignes, montants et matricules ».

### Task 4 : Classement des pages

**Files:** `src/Mse.Import/Pieces/TypePiece.cs`, `src/Mse.Import/Pieces/Classement.cs`, test.

**Interfaces:**
- Produces: `enum TypePiece { Bulletin, EtatGlissements, Acte, ProjetBudget, EtatSigobe, Autre }` ; `static TypePiece Classement.Classer(PageLue page)` — mots-clés sans accents ni casse : « BULLETIN DE SOLDE » ; « ETAT DES GLISSEMENTS » ; « CERTIFICAT DE PRISE DE SERVICE », « ARRETE », « DECISION » avec un matricule ; « PROJET DE MASSE SALARIALE » + « TABLEAU RECAPITULATIF » ; « SITUATION D'EXECUTION » + « EPN » ; sinon `Autre`.

- [ ] Tests sur les fixtures TSV anonymisées des pages CIT (une par type) + une page de courrier → `Autre`.
- [ ] Rouge → implémenter → vert → commit « import : classement des pages ».

### Task 5 : Lecteurs bulletin et acte

**Files:** `src/Mse.Import/Pieces/LecteurBulletin.cs`, `src/Mse.Import/Pieces/LecteurActe.cs`, `src/Mse.Import/Pieces/PostesBulletin.cs`, tests + fixtures `bulletin-1.tsv`, `acte-1.tsv`, `certificat-1.tsv`.

**Interfaces:**
- Produces: `record ValeurLue<T>(T? Valeur, int Page, float Confiance, string? Anomalie)`.
- Produces: `record BulletinLu(int Page, ValeurLue<string> Matricule, ValeurLue<string> Nom, ValeurLue<string> Categorie, ValeurLue<int> Indice, ValeurLue<decimal> SoldeBase, ValeurLue<decimal> Its, ValeurLue<decimal> BrutImposable, IReadOnlyDictionary<string, decimal> PrimesParCompte)` ; `static BulletinLu LecteurBulletin.Lire(PageLue page)`.
- `PostesBulletin` : code poste → compte (124 → solde de base ; 228 → 663500 ; 271 → 663200 ; 425 → résidence, contrôle seulement ; 799 → ITS ; 743 → retenue pension, contrôle) ; un code inconnu avec un montant → anomalie « poste non reconnu ».
- Produces: `record ActeLu(int Page, IReadOnlyList<string> Matricules, ValeurLue<int> NouvelIndice, ValeurLue<DateOnly> DateEffet, string? Grade)` ; `static ActeLu LecteurActe.Lire(PageLue page)` — date d'effet après « à compter du » / « avec effet du » / « a effectivement pris service le » (jour, mois en lettres, année) ; nouvel indice après « indice ».
- [ ] Tests (fixture bulletin CIT anonymisée) : matricule 251272M, catégorie A3, indice 1380, solde de base 322 170, ITS 42 804, primes {663500: 20 000, 663200: 60 000}. Brut imposable illisible dans la fixture → `Anomalie` renseignée, `Valeur` null. Acte : matricule, indice, date d'effet.
- [ ] Rouge → implémenter → vert → commit « import : lecture des bulletins et des actes ».

### Task 6 : Lecteurs état des glissements, projet de budget, état SIGOBE

**Files:** `src/Mse.Import/Pieces/LecteurEtatGlissements.cs`, `LecteurProjetBudget.cs`, `LecteurSigobe.cs`, tests + fixtures.

**Interfaces:**
- Produces: `record LigneEtatGlissement(ValeurLue<string> Matricule, string Nom, string CategorieAncienne, string CategorieNouvelle, decimal? SoldeBaseAncien, decimal? SoldeBaseNouveau)` ; `record EtatGlissementsLu(int Page, IReadOnlyList<LigneEtatGlissement> Lignes, IReadOnlyList<string> Anomalies)` — blocs « ANCIEN INDICE » / « NOUVEAU INDICE » appariés par matricule ; sous-total « S/TOTAL » comparé à la somme des lignes (anomalie si différent).
- Produces: `record MontantLu(string Compte, ValeurLue<decimal> Montant)` ; `record ProjetBudgetLu(IReadOnlyList<MontantLu> BudgetVote, IReadOnlyList<MontantLu> BudgetActuel, IReadOnlyList<MontantLu> Demande, IReadOnlyList<string> Anomalies)` — comptes à 8 chiffres « 62913100 » ramenés au code de la fiche (« 629131 », et « -1 » pour 663300/663500/663990/669900 du bloc permanent) ; colonnes identifiées par la position X des en-têtes « Dotation », « Exécution », « Demande 2027 de l'EPN » ; sous-totaux comparés.
- Produces: `record SigobeLu(IReadOnlyList<MontantLu> Execution, DateOnly? DateComptable, IReadOnlyList<string> Anomalies)` — colonne « EngVisecf ».
- [ ] Tests sur fixtures anonymisées : 4 agents appariés dans l'état des glissements ; sous-total 1 238 487 vérifié ; dans le projet de budget, 629131 demande = 5 199 814 ; dans SIGOBE, 665950 exécution = 132 500 000 et date comptable 02/07/2026 ; un montant illisible → anomalie, pas de valeur.
- [ ] Rouge → implémenter → vert → commit « import : états de glissement, projet de budget et SIGOBE ».

### Task 7 : Assemblage du dossier

**Files:** `src/Mse.Import/AssembleurDossier.cs`, `src/Mse.Import/PropositionImport.cs`, test.

**Interfaces:**
- Consumes: `AgentGlissement`, `SaisieBudget` (plan 1), lecteurs des tâches 5 et 6.
- Produces: `record GlissementPropose(AgentGlissement Agent, IReadOnlyList<int> Pages, IReadOnlyList<string> Anomalies)` ; `record PropositionImport(IReadOnlyList<GlissementPropose> Glissements, IReadOnlyList<SaisieBudget> Budget, IReadOnlyList<(int Page, TypePiece Type)> Pages, IReadOnlyList<string> Anomalies)` ; `static PropositionImport AssembleurDossier.Assembler(IEnumerable<PageLue> pages, ParametresExercice p)`.
- Règles : un agent par matricule de l'état des glissements ; ancien indice, ITS, brut imposable, catégorie depuis son bulletin ; nouvel indice et date d'effet depuis son acte ou certificat (le plus récent) ; contrôle : (NI − AI) × point comparé à (solde nouveau − solde ancien) de l'état, anomalie si l'écart dépasse 1 F ; budget = projet de budget (voté, actuel, demande) + SIGOBE (exécution), ajustement 0.
- [ ] Tests : dossier de fixtures complet → 4 glissements, dont 1 avec anomalie « acte introuvable » (retiré exprès de la fixture) ; budget 629131 rempli ; une page `Autre` listée et ignorée.
- [ ] Rouge → implémenter → vert → commit « import : assemblage du dossier en proposition » ; pousser, CI verte.

---

**Hors plan 2 (noté pour plus tard) :** le dossier CIT ne contient pas de liste de départs à la retraite ni de décès : ces tableaux restent en saisie (plan 3) jusqu'à réception d'un dossier qui en contient. Les pièces contractuels (bordereau non permanent, CNPS) et les arriérés (CMU, revalorisation) suivront le même schéma lecteur + fixture.
