# Masse salariale EPN — Plan 1 : moteur de calcul et fiche budget

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Une bibliothèque C# testée qui reproduit au franc près les calculs des 6 classeurs 2027 (glissements, retraites, décès, primes trimestrielles), ventile les montants par compte en rappel et encours, et produit la fiche budget N+1 d'un EPN, enregistrée en base locale et exportable en Excel.

**Architecture:** `Mse.Calcul` = calcul pur, sans E/S (paramètres de l'exercice, règles par tableau, ventilation par compte, fiche). `Mse.Donnees` = base SQLite locale (EF Core) qui stocke EPN, exercices, agents saisis et budget. `Mse.Etats` = export Excel (ClosedXML). L'import OCR (plan 2) et l'interface WPF + PDF + installateur (plan 3) viendront s'appuyer dessus.

**Tech Stack:** C# / .NET 10, xUnit, EF Core 10 + Microsoft.EntityFrameworkCore.Sqlite, ClosedXML.

**Spec:** Claude Doc « Appli masse salariale EPN : cahier des charges » (https://claude.ai/artifact/CcoGFd7o1gT5TcDMq2mBQs), copie dans `docs/specs/2026-12-15-cahier-des-charges.md`. Classeurs de référence : `docs/reference/` (les 6 .xlsx d'ABDEL).

## Global Constraints

- Montants en `decimal`, jamais en `double`. Arrondi Excel `ROUND(x,0)` = `Math.Round(x, 0, MidpointRounding.AwayFromZero)`, appliqué exactement là où le classeur l'applique (et nulle part ailleurs).
- Paramètres 2027 (modifiables par exercice, jamais codés en dur dans les règles) : point d'indice 233,456 ; résidence 15 % ; CGRAE patronale 16,67 % ; CGRAE salarié 8,33 % ; IS patronal 1,2 % ; TA 0,4 % ; TFPC 1,2 %.
- Ratio d'impôt salarié = ITS ÷ brut imposable ; 0 si brut imposable vide ou nul.
- Mois dus = `DATEDIF(début, fin, "M") + (jour(fin) − jour(début)) / 30` ; 0 si pas de date.
- FDFP (1,6 %) est affiché mais n'entre dans aucun total (comme les classeurs).
- Vocabulaire : « exercice », jamais « campagne ». Textes de l'interface et des états en français.
- Tout reste local : aucune connexion réseau.

## Review Focus

- Date d'effet postérieure au 31/12/N+1 ou vide → 0 mois, aucun montant, pas d'exception (test Task 2).
- Date d'effet en 2027 (pas de rappel) → rappel = 0, encours = mois réels et non 12 (test Task 2 : les classeurs donnent rappel = total × (G−12)/G, négatif si G < 12 ; on borne à 0 et on garde encours = total − rappel).
- Brut imposable à 0 avec ITS renseigné → ratio 0, pas de division par zéro (test Task 1).
- Agent de catégorie inconnue ou vide → ventilé sur 661900 « Autres catégories » (test Task 4).
- Somme rappel + encours ≠ total à cause des arrondis → l'écart est porté sur l'encours pour que rappel + encours = total exactement (test Task 2).

---

### Task 1 : Solution, paramètres, arrondi et durées

**Files:**
- Create: `MasseSalarialeEpn.sln`, `Directory.Build.props` (Version 0.1.0, Nullable enable, TreatWarningsAsErrors), `src/Mse.Calcul/Mse.Calcul.csproj`, `src/Mse.Calcul/ParametresExercice.cs`, `src/Mse.Calcul/Excel.cs`, `tests/Mse.Calcul.Tests/Mse.Calcul.Tests.csproj`, `tests/Mse.Calcul.Tests/ExcelTests.cs`, `.github/workflows/ci.yml` (windows-latest, `dotnet test`)

**Interfaces:**
- Produces: `record ParametresExercice(int Annee, decimal PointIndice, decimal TauxResidence, decimal TauxCgraePatronal, decimal TauxCgraeSalarie, decimal TauxIs, decimal TauxTa, decimal TauxTfpc)` avec `static ParametresExercice Exercice2027` ; `DateOnly FinExercice => new(Annee, 12, 31)`.
- Produces: `static class Excel { decimal Round(decimal x); decimal MoisDus(DateOnly? debut, DateOnly fin); decimal Ratio(decimal its, decimal brutImposable); }`

- [ ] **Step 1: Tests**
```csharp
[Fact] public void Round_demi_vers_le_haut() { Assert.Equal(3m, Excel.Round(2.5m)); Assert.Equal(-3m, Excel.Round(-2.5m)); }
[Fact] public void MoisDus_1er_juillet_2026_au_31_decembre_2027() => Assert.Equal(18m, Excel.MoisDus(new(2026,7,1), new(2027,12,31)));
[Fact] public void MoisDus_15_mars_2026() => Assert.Equal(21m + 16m/30m, Excel.MoisDus(new(2026,3,15), new(2027,12,31)));
[Fact] public void MoisDus_sans_date() => Assert.Equal(0m, Excel.MoisDus(null, new(2027,12,31)));
[Fact] public void MoisDus_date_apres_fin() => Assert.Equal(0m, Excel.MoisDus(new(2028,2,1), new(2027,12,31)));
[Fact] public void Ratio_brut_nul() => Assert.Equal(0m, Excel.Ratio(30000m, 0m));
[Fact] public void Ratio_normal() => Assert.Equal(0.075m, Excel.Ratio(30000m, 400000m));
```
- [ ] **Step 2:** `dotnet test` → échec de compilation (types absents).
- [ ] **Step 3:** Implémenter `ParametresExercice` et `Excel`. `MoisDus` : mois pleins entre les deux dates (comme DATEDIF "M"), plus `(fin.Day − debut.Day)/30m` ; 0 si `debut` null ou `debut > fin`.
- [ ] **Step 4:** `dotnet test` → 7 tests verts.
- [ ] **Step 5:** Commit « socle : paramètres d'exercice, arrondi et durées Excel ».

### Task 2 : Glissements catégoriels (total, rappel, encours)

**Files:**
- Create: `src/Mse.Calcul/Glissements/AgentGlissement.cs`, `src/Mse.Calcul/Glissements/CalculGlissement.cs`, `tests/Mse.Calcul.Tests/GlissementTests.cs`

**Interfaces:**
- Consumes: `ParametresExercice`, `Excel`.
- Produces: `record AgentGlissement(string Matricule, string Nom, string Emploi, string Categorie, DateOnly? DateEffet, int AncienIndice, int NouvelIndice, decimal Its, decimal BrutImposable)`.
- Produces: `record MontantsGlissement(decimal SoldeNet, decimal ResidenceNette, decimal CgraePatronal, decimal Is, decimal Ta, decimal Tfpc, decimal Fdfp, decimal CgraeSalarie, decimal ImpotSalarie) { decimal Total; }` (Total = somme sans Fdfp).
- Produces: `record ResultatGlissement(decimal Mois, MontantsGlissement Total, MontantsGlissement Rappel, MontantsGlissement Encours)` ; `static ResultatGlissement CalculGlissement.Calculer(AgentGlissement a, ParametresExercice p)`.

Formules (classeur « CALCUL GLIS. 2027 », colonnes O à AA) : G = MoisDus(DateEffet, 31/12/N) ; O = (NI−AI) × point × G ; P = ROUND(O×(1−(cgraeSal+ratio))) ; Q = O×15 % ; R = ROUND(Q×(1−ratio)) ; S = ROUND(O+Q) ; T = ROUND(O×cgraePat) ; U = ROUND(S×IS) ; V = ROUND(S×TA) ; W = ROUND(S×TFPC) ; Y = ROUND(O×cgraeSal) ; Z = ROUND(S×ratio). Rappel de chaque montant m = ROUND(m/G×(G−12)), borné à 0 ; Encours = m − Rappel.

- [ ] **Step 1: Tests** (valeurs recalculées depuis les formules du classeur ; AI 1000, NI 1100, effet 01/07/2026, ITS 40 000, brut 400 000 → ratio 0,1)
```csharp
var r = CalculGlissement.Calculer(new("251272M","YOMAN","Conseiller","A3",new(2026,7,1),1000,1100,40000m,400000m), ParametresExercice.Exercice2027);
Assert.Equal(18m, r.Mois);
Assert.Equal(343194m, r.Total.SoldeNet); Assert.Equal(56730m, r.Total.ResidenceNette);
Assert.Equal(70051m, r.Total.CgraePatronal); Assert.Equal(5799m, r.Total.Is); Assert.Equal(1933m, r.Total.Ta);
Assert.Equal(5799m, r.Total.Tfpc); Assert.Equal(35004m, r.Total.CgraeSalarie); Assert.Equal(48325m, r.Total.ImpotSalarie);
Assert.Equal(566835m, r.Total.Total);
Assert.Equal(114398m, r.Rappel.SoldeNet); Assert.Equal(188944m, r.Rappel.Total);
Assert.Equal(r.Total.Total, r.Rappel.Total + r.Encours.Total);
```
plus `Glissement_effet_en_2027_rappel_nul` (effet 01/03/2027 → Rappel.Total = 0, Encours.Total = Total.Total) et `Glissement_sans_date_tout_a_zero`.
- [ ] **Step 2:** `dotnet test --filter Glissement` → échec.
- [ ] **Step 3:** Implémenter `CalculGlissement.Calculer`.
- [ ] **Step 4:** `dotnet test --filter Glissement` → vert.
- [ ] **Step 5:** Commit « calcul des glissements catégoriels ».

### Task 3 : Sorties d'agents (retraites, décès) et primes trimestrielles

**Files:**
- Create: `src/Mse.Calcul/Sorties/AgentSortant.cs`, `src/Mse.Calcul/Sorties/CalculSortie.cs`, `src/Mse.Calcul/Primes/LignePrime.cs`, `src/Mse.Calcul/Primes/CalculPrime.cs`, tests `SortieTests.cs`, `PrimeTests.cs`

**Interfaces:**
- Produces: `enum MotifSortie { Retraite, Deces }` ; `record AgentSortant(string Matricule, string Nom, string Emploi, string Categorie, MotifSortie Motif, decimal Mois, decimal SoldeBase, decimal Its, decimal BrutImposable, IReadOnlyDictionary<string, decimal> PrimesMensuelles)` — clé = numéro de compte (ex. "663100").
- Produces: `record ResultatSortie(decimal SoldeNet, decimal ResidenceNette, decimal CgraePatronal, decimal Is, decimal Ta, decimal Tfpc, decimal CgraeSalarie, decimal ImpotSalarie, IReadOnlyDictionary<string, decimal> Primes) { decimal TotalSalaire; decimal Total; }` ; `static ResultatSortie CalculSortie.Calculer(AgentSortant a, ParametresExercice p)`.
- Produces: `record LignePrime(string Matricule, string Nom, string Compte, decimal AncienMontant, decimal NouveauMontant, DateOnly? DateEffet)` ; `record ResultatPrime(decimal TrimestresRappel, decimal Rappel, decimal Encours)` ; `static ResultatPrime CalculPrime.Calculer(LignePrime l, ParametresExercice p)`.

Formules « CALCUL RETRAITES 2027 » (pas d'arrondi) : K = Mois × SoldeBase ; L = K×(1−(cgraeSal+ratio)) ; M = K×15 % ; N = M×(1−ratio) ; O = K+M ; P = K×cgraePat ; Q = O×IS ; R = O×TA ; S = O×TFPC ; U = K×cgraeSal ; V = O×ratio ; total salaire W = L+N+P+Q+R+S+U+V ; chaque prime = mensuel × Mois. Primes « AUTRES AVANTAGES » : écart = nouveau − ancien ; rappel = ROUND(MoisDus(effet, 31/12/N−1)/3 × écart) ; encours = écart × 4.

- [ ] **Step 1: Tests** : retraite SoldeBase 300 000, ITS 30 000, brut 400 000, 12 mois → SoldeNet 3 030 120 ; ResidenceNette 499 500 ; CgraePatronal 600 120 ; Is 49 680 ; Ta 16 560 ; Tfpc 49 680 ; CgraeSalarie 299 880 ; ImpotSalarie 310 500 ; TotalSalaire 4 856 040 ; prime 663100 de 50 000/mois → 600 000. Décès : mêmes chiffres (même règle). Prime : ancien 100 000, nouveau 150 000, effet 01/07/2026 → rappel = ROUND(6/3 × 50 000) = 100 000, encours 200 000.
- [ ] **Step 2:** `dotnet test --filter "Sortie|Prime"` → échec.
- [ ] **Step 3:** Implémenter.
- [ ] **Step 4:** → vert.
- [ ] **Step 5:** Commit « calcul des retraites, décès et primes trimestrielles ».

### Task 4 : Plan de comptes et ventilation par compte

**Files:**
- Create: `src/Mse.Calcul/Comptes/PlanComptes.cs`, `src/Mse.Calcul/Comptes/Ventilation.cs`, `tests/Mse.Calcul.Tests/VentilationTests.cs`

**Interfaces:**
- Produces: `record Compte(string Numero, string Libelle, string Bloc /* "Permanent" | "Contractuel" | "Charges" */)` ; `static IReadOnlyList<LigneFiche> PlanComptes.Fiche` — les lignes de la fiche dans l'ordre de l'onglet `OIPR_BP_2027` (lignes 10 à 117 : comptes et sous-totaux, numéros comme « 663300-1 » conservés), `record LigneFiche(string Code, string Libelle, bool EstSousTotal, IReadOnlyList<string> Composants)`.
- Produces: `record MontantCompte(string Compte, decimal Rappel, decimal Encours) { decimal Total; }` ; `static class Ventilation { IEnumerable<MontantCompte> Glissement(AgentGlissement a, ResultatGlissement r); IEnumerable<MontantCompte> Sortie(AgentSortant a, ResultatSortie r); IEnumerable<MontantCompte> Prime(LignePrime l, ResultatPrime r); IReadOnlyDictionary<string, MontantCompte> Cumuler(IEnumerable<MontantCompte>); }`

Correspondance (onglets « TRANSPO » des classeurs) : IS → 629131 ; TA → 629132 ; TFPC → 629133 ; impôt salarié → 629134 ; CGRAE salarié → 648110 ; CGRAE patronal → 648120 ; solde net → 661100/661200/661300/661400 selon la 1re lettre de la catégorie (A/B/C/D), sinon 661900 ; résidence → 663300 ; sorties : rappel = 0, encours = montant (12 mois de l'exercice).

- [ ] **Step 1: Tests** : la ventilation du glissement de Task 2 donne 661100 Total 343 194 et 629134 Total 48 325 ; somme des comptes = 566 835 ; catégorie « » → 661900 ; `PlanComptes.Fiche` contient 59 comptes et le dernier code est « Total Général Charges de personnel ».
- [ ] **Step 2–4:** rouge → implémenter → vert (`dotnet test --filter Ventilation`).
- [ ] **Step 5:** Commit « plan de comptes et ventilation ».

### Task 5 : Fiche budget N+1

**Files:**
- Create: `src/Mse.Calcul/Fiche/LigneBudget.cs`, `src/Mse.Calcul/Fiche/CalculFiche.cs`, `tests/Mse.Calcul.Tests/FicheTests.cs`

**Interfaces:**
- Produces: `record SaisieBudget(string Compte, decimal BudgetVote, decimal BudgetActuel, decimal Execution, decimal Ajustement, decimal DemandeEpn, string? Observation)`.
- Produces: `record LigneFicheCalculee(string Code, string Libelle, bool EstSousTotal, decimal BudgetVote, decimal BudgetActuel, decimal Execution, decimal Sorties, decimal Entrees, decimal Resultat, decimal Ajustement, decimal Projet, decimal DemandeEpn, decimal Ecart)` ; `static IReadOnlyList<LigneFicheCalculee> CalculFiche.Calculer(IEnumerable<SaisieBudget> budget, IReadOnlyDictionary<string, MontantCompte> sorties, IReadOnlyDictionary<string, MontantCompte> entrees)`.

Règles : Résultat = budget actuel − sorties + entrées ; Projet = Résultat + Ajustement ; Écart = Projet − Demande EPN ; sous-totaux = somme de leurs composants, colonne par colonne.

- [ ] **Step 1: Tests** : compte 629131 budget actuel 1 000 000, sorties 49 680, entrées 5 799, ajustement 0, demande 1 000 000 → résultat 956 119, projet 956 119, écart −43 881 ; le sous-total « Sous-Total Taxes et impôts directs » vaut la somme de 629131 à 629139 ; compte absent de la saisie → zéros.
- [ ] **Step 2–4:** rouge → implémenter → vert.
- [ ] **Step 5:** Commit « fiche budget N+1 ».

### Task 6 : Base locale SQLite

**Files:**
- Create: `src/Mse.Donnees/Mse.Donnees.csproj`, `src/Mse.Donnees/MseContext.cs`, `src/Mse.Donnees/Entites.cs`, migration initiale, `tests/Mse.Donnees.Tests/PersistanceTests.cs`

**Interfaces:**
- Produces: entités `Epn(Id, Sigle, Nom, Ministere, Programme, Type)`, `DossierEpn(Id, EpnId, Annee)`, `GlissementSaisi`, `SortieSaisie`, `PrimeSaisie`, `BudgetSaisi` (mêmes champs que les records des tâches 2 à 5, plus `DossierEpnId`) ; `static MseContext MseContext.Ouvrir(string cheminFichier)` qui applique les migrations ; `static string MseContext.CheminParDefaut` = `%LOCALAPPDATA%\MasseSalarialeEpn\mse.db`.
- Produces: `Task<int> ReferentielEpn.ImporterDepuisRecap(MseContext db, string cheminRecapXlsx)` : lit les EPN de la feuille « Récap des entrées et sortIes » / colonnes sigle et ministère du récap 2027 ; n'ajoute pas un sigle déjà présent.

- [ ] **Step 1: Tests** (fichier temporaire) : un dossier avec 1 glissement et 1 budget relu à l'identique après réouverture ; import du récap de `docs/reference/` → au moins 140 EPN, ré-import → 0 ajout.
- [ ] **Step 2–4:** rouge → implémenter → vert.
- [ ] **Step 5:** Commit « base locale SQLite et référentiel EPN ».

### Task 7 : Export Excel du récap et de la fiche

**Files:**
- Create: `src/Mse.Etats/Mse.Etats.csproj`, `src/Mse.Etats/ExportExcel.cs`, `tests/Mse.Etats.Tests/ExportExcelTests.cs`

**Interfaces:**
- Produces: `static void ExportExcel.Fiche(string chemin, string sigleEpn, string nomEpn, int annee, IReadOnlyList<LigneFicheCalculee> lignes)` — une feuille « Fiche budget {annee} », en-têtes ( a ) à ( j ) comme `OIPR_BP_2027`, valeurs (pas de formules ni de liens), sous-totaux en gras, format `# ##0`, police Arial.
- Produces: `static void ExportExcel.Recap(string chemin, ..., IReadOnlyDictionary<string, MontantCompte> sorties, IReadOnlyDictionary<string, MontantCompte> entrees)` — colonnes Compte, Libellé, Sorties rappel, Sorties encours, Entrées rappel, Entrées encours.

- [ ] **Step 1: Tests** : exporter la fiche de Task 5, la relire avec ClosedXML : cellule du projet 629131 = 956 119 ; aucune cellule ne contient de formule.
- [ ] **Step 2–4:** rouge → implémenter → vert.
- [ ] **Step 5:** Commit « export Excel du récap et de la fiche » ; pousser, CI verte.

---

**Plans suivants :** Plan 2 = import du dossier PDF scanné (Tesseract fra embarqué, redressement, classement des pages par type, lecture des états de glissement, bulletins de solde, projet de budget, état SIGOBE, écran de contrôle). Plan 3 = interface WPF (parcours en 7 étapes), export PDF, installateur sans droits admin et lien de téléchargement.
