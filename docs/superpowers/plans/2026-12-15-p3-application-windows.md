# Plan 3 : application Windows installable — plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Donner au chargé d'étude une application Windows installable qui suit le parcours en 7 étapes du cahier des charges, du choix de l'EPN à l'export Excel et PDF, en s'appuyant sur le moteur de calcul (plan 1) et l'import du dossier (plan 2).

**Architecture:** Trois nouvelles couches au-dessus de l'existant. `Mse.Application` (net10.0) porte les services sans interface : calcul d'un dossier, dépôt SQLite, import d'un PDF, application d'une proposition validée. `Mse.Presentation` (net10.0) porte les ViewModels MVVM testables sous Linux. `Mse.App` (net10.0-windows, WPF) ne contient que les vues et le démarrage. Les PDF sont produits par `Mse.Etats` (MigraDoc). Un installateur Inno Setup par utilisateur est publié par la CI.

**Tech Stack:** C# .NET 10, WPF, CommunityToolkit.Mvvm 8.4, EF Core 10 + SQLite, ClosedXML, PdfPig, PDFsharp-MigraDoc 6.2, Tesseract 5.2, Inno Setup 6, xUnit.

**Spec:** cahier des charges « Appli masse salariale EPN » (Claude Doc https://claude.ai/artifact/CcoGFd7o1gT5TcDMq2mBQs), sections Parcours, États de sortie, Choix techniques ; décisions d'ABDEL du 15/12 (mémoire projet).

## Global Constraints

- Français partout dans l'interface ; dire « exercice », jamais « campagne ».
- Tous les taux sont des paramètres de l'exercice, modifiables à l'écran ; valeurs 2027 par défaut : point 233,456 ; résidence 15 % ; CGRAE 16,67 % / 8,33 % ; IS 1,2 % ; TA 0,4 % ; TFPC 1,2 %.
- Rien n'entre dans le calcul avant validation de l'import par le chargé d'étude ; la saisie à la main reste toujours possible.
- Les données restent sur le poste : base `%LOCALAPPDATA%\MasseSalarialeEpn\mse.db`, conservée à la désinstallation.
- Installation sans droits d'administrateur ; installateur unique avec OCR (tessdata fra) embarqué.
- Export Excel en valeurs (pas de liens) ; PDF en A4 paysage, Arial, montants entiers avec séparateur de milliers.
- Version dans `Directory.Build.props` (1.0.0 pour cette livraison), section obligatoire dans `HISTORIQUE-DES-VERSIONS.md`.
- Dépôt privé : le lien de téléchargement demande d'être connecté à GitHub (ABDEL est propriétaire).

## Review Focus

- Dossier PDF de 84 pages : l'import tourne en arrière-plan avec progression et annulation, l'interface ne gèle pas (test Task 3 avec moteur OCR factice et jeton d'annulation).
- Proposition validée sur un EPN qui a déjà des données : les glissements importés remplacent ceux de l'import précédent, mais ajustements et observations saisis à la main sont conservés (test Task 2).
- Cellule corrigée à la main (indice, date d'effet) : la ligne et la fiche se recalculent immédiatement (test Task 6).
- Compte inconnu ou montant vide dans le budget saisi : message clair, pas d'exception non gérée (tests Task 1 et 6).
- PDF avec texte natif (non scanné) : lu sans OCR, mêmes lecteurs (test Task 3).

---

### Task 1 : Calcul d'un dossier complet

**Files:** `src/Mse.Application/Mse.Application.csproj`, `src/Mse.Application/CalculDossier.cs`, `tests/Mse.Application.Tests/CalculDossierTests.cs`, ajout des deux projets au `MasseSalarialeEpn.slnx`.

**Interfaces:**
- Consumes: `DossierEpn` et ses `VersCalcul()` (plan 1), `CalculGlissement`, `CalculSortie`, `CalculPrime`, `Ventilation`, `CalculFiche` (plan 1).
- Produces: `sealed record ResultatDossier(IReadOnlyList<(GlissementSaisi Saisie, ResultatGlissement Resultat)> Glissements, IReadOnlyList<(SortieSaisie Saisie, ResultatSortie Resultat)> Sorties, IReadOnlyList<(PrimeSaisie Saisie, ResultatPrime Resultat)> Primes, IReadOnlyDictionary<string, MontantCompte> SortiesParCompte, IReadOnlyDictionary<string, MontantCompte> EntreesParCompte, IReadOnlyList<LigneFicheCalculee> Fiche, IReadOnlyList<string> Erreurs)` ; `static ResultatDossier CalculDossier.Calculer(DossierEpn d, ParametresExercice p)`.
- Règles : entrées = glissements + primes dont l'écart est positif ; sorties = retraites, décès + primes dont l'écart est négatif (montants rendus positifs). Une ligne qui fait échouer le calcul (date manquante, indice 0) est exclue et nommée dans `Erreurs` ; un compte budget hors fiche va dans `Erreurs` au lieu de lever.

- [ ] Tests : dossier avec le glissement de référence du plan 1 (AI 1000, NI 1100, effet 01/07/2026, ITS 40 000, brut 400 000) → `EntreesParCompte["629131"]` = 5 799 et fiche 629131 cohérente ; une retraite (solde 300 000, 12 mois) → `SortiesParCompte` ; prime 663910 ancien 100 000 nouveau 60 000 → en sortie ; glissement à indice 0 → exclu, `Erreurs` le nomme ; budget sur compte « 999999 » → `Erreurs`, pas d'exception.
- [ ] Rouge → implémenter → vert → commit « application : calcul d'un dossier complet ».

### Task 2 : Dépôt local et application d'une proposition validée

**Files:** `src/Mse.Application/DepotDossiers.cs`, `src/Mse.Application/AppliquerImport.cs`, `src/Mse.Donnees/Entites.cs` (+ `ParametresSaisis`), migration `AjoutParametres`, tests.

**Interfaces:**
- Produces: `sealed class DepotDossiers(MseContext db)` avec `IReadOnlyList<Epn> ListerEpn(string? recherche)` (sigle, nom ou section, sans accents ni casse), `Epn AjouterEpn(string sigle, string nom, string section, string programme, string type)` (sigle unique, sinon `InvalidOperationException` au message français), `DossierEpn Ouvrir(int epnId, int annee)` (crée le dossier s'il n'existe pas), `void Enregistrer()`, `ParametresExercice Parametres(int annee)` / `void EnregistrerParametres(ParametresExercice p)` (2027 par défaut).
- Produces: `static void AppliquerImport.Appliquer(DossierEpn d, IEnumerable<AgentGlissement> glissementsValides, IEnumerable<SaisieBudget> budgetValide)` — remplace les glissements marqués `Origine = "import"` (nouveau champ `GlissementSaisi.Origine`, « saisie » par défaut), garde les glissements saisis à la main ; pour le budget, met à jour voté, actuel, exécution, demande et garde ajustement et observation.

- [ ] Tests (SQLite en fichier temporaire) : recherche « tourisme » trouve CIT ; sigle en double refusé ; `Ouvrir` deux fois rend le même dossier ; appliquer deux fois le même import ne double pas les glissements ; un glissement « saisie » survit à un réimport ; l'ajustement 1 000 000 de 629131 survit au réimport ; paramètres modifiés relus.
- [ ] Rouge → implémenter → vert → commit « application : dépôt local et application de l'import ».

### Task 3 : Import d'un PDF en arrière-plan (scanné ou texte)

**Files:** `src/Mse.Import/Pdf/PdfTexte.cs`, `src/Mse.Application/ImportPdf.cs`, tests.

**Interfaces:**
- Produces: `static PageLue PdfTexte.Lire(int numero, UglyToad.PdfPig.Content.Page page)` — mots PdfPig convertis en `MotLu` (Y inversé, coordonnées ×(300/72) pour retrouver l'échelle d'un scan 300 dpi, confiance 100).
- Produces: `sealed class ImportPdf(IMoteurOcr ocr)` avec `Task<(PropositionImport Proposition, IReadOnlyList<PageImage> Pages)> LireAsync(string chemin, ParametresExercice p, IProgress<(int Page, int Total)> progression, CancellationToken annulation)` — page `ATexte` → `PdfTexte`, sinon OCR ; une page qui lève est remplacée par une page vide (anomalie de l'assembleur).
- [ ] Tests : PDF de texte généré (PDFsharp, « BULLETIN DE SOLDE », « Matricule 100 001 A ») → page classée Bulletin sans appel OCR (moteur factice qui compte les appels) ; progression reçoit (1,2) puis (2,2) ; annulation après la page 1 → `OperationCanceledException` ; moteur qui lève → proposition avec anomalie « Page n ».
- [ ] Rouge → implémenter → vert → commit « application : import PDF en arrière-plan ».

### Task 4 : États PDF

**Files:** `src/Mse.Etats/ExportPdf.cs` (PDFsharp-MigraDoc 6.2), `tests/Mse.Etats.Tests/ExportPdfTests.cs`.

**Interfaces:**
- Produces: `static void ExportPdf.Fiche(string chemin, string sigle, string nom, int annee, IReadOnlyList<LigneFicheCalculee> lignes)` et `static void ExportPdf.Recap(string chemin, string sigle, string nom, int annee, IReadOnlyDictionary<string, MontantCompte> sorties, IReadOnlyDictionary<string, MontantCompte> entrees)` — mêmes colonnes et mêmes règles que `ExportExcel` (code sans « C- », sous-totaux en gras, ligne Total), A4 paysage, en-tête « {sigle} — {nom} », pied « Page n / N ».
- Résolveur de polices : Arial de Windows si présente, sinon police libre embarquée (Liberation Sans, ressource) pour que les tests passent sous Linux.
- [ ] Tests : le PDF produit se relit avec PdfPig et contient « 629131 », « 956 119 » (fiche de référence du plan 1) et « Total » ; compte inconnu au récap → `ArgumentException` comme l'Excel.
- [ ] Rouge → implémenter → vert → commit « états : fiche et récap en PDF ».

### Task 5 : ViewModels de l'accueil et du dossier

**Files:** `src/Mse.Presentation/` (CommunityToolkit.Mvvm) : `AccueilViewModel.cs`, `DossierViewModel.cs`, `IDialogues.cs`, tests `tests/Mse.Presentation.Tests/`.

**Interfaces:**
- Produces: `interface IDialogues { string? ChoisirPdf(); string? EnregistrerSous(string nomPropose, string filtre); void Erreur(string message); }` (implémentée par l'App, factice dans les tests).
- Produces: `AccueilViewModel(DepotDossiers depot)` : `Recherche` (filtre en direct), `Epns`, `Exercice` (2027), `NouvelEpn…` + `AjouterEpnCommand`, `OuvrirCommand(Epn)` → événement `DossierOuvert(DossierViewModel)`.
- Produces: `DossierViewModel(DepotDossiers depot, DossierEpn d, ImportPdf import, IDialogues dialogues)` : onglets `Etape` (Import, Controle, Glissements, Sorties, AutresPrimes, Budget, Recap, Export) ; `Recalculer()` appelé à chaque modification, qui expose `Resultat` (Task 1) et `Erreurs` ; `ExporterExcelCommand`, `ExporterPdfCommand` (fiche + récap, noms « Fiche {sigle} {annee}.xlsx », « Récap {sigle} {annee}.pdf »…).
- [ ] Tests : la recherche filtre ; l'ajout d'un EPN l'ouvre ; modifier le nouvel indice d'une ligne de glissement change `Resultat.Fiche` 629131 sans autre action ; exporter appelle `EnregistrerSous` puis écrit les 4 fichiers ; un export annulé (null) n'écrit rien.
- [ ] Rouge → implémenter → vert → commit « présentation : accueil et dossier ».

### Task 6 : ViewModel de contrôle de l'import et tableaux éditables

**Files:** `src/Mse.Presentation/ControleImportViewModel.cs`, `LignesViewModels.cs`, tests.

**Interfaces:**
- Produces: `ControleImportViewModel(PropositionImport p, IReadOnlyList<PageImage> pages)` : `Glissements` (lignes éditables : matricule, nom, catégorie, AI, NI, date d'effet, ITS, brut, `Anomalies`, `AVerifier` = au moins une anomalie), `Budget` (compte, voté, actuel, exécution, demande, anomalie), `AnomaliesGenerales`, `PageAffichee` (image de la première page source de la ligne choisie), `PeutValider` (faux tant qu'une ligne a un indice 0 ou une date vide), `ValiderCommand` → `AppliquerImport` puis `Recalculer()`.
- Produces: lignes éditables des tableaux Glissements, Sorties (motif Retraite/Décès, primes mensuelles par compte), Autres primes, Budget ; chaque `PropertyChanged` déclenche `DossierViewModel.Recalculer()` et affiche les montants calculés de la ligne.
- [ ] Tests : proposition des fixtures du plan 2 → 4 lignes dont 3 `AVerifier` ; `PeutValider` faux puis vrai après saisie des indices et dates manquants ; choisir l'agent 1 affiche la page 36 ; valider écrit 4 glissements dans le dossier ; une montant budget vide saisi → 0 et message, pas d'exception.
- [ ] Rouge → implémenter → vert → commit « présentation : contrôle de l'import et tableaux ».

### Task 7 : Application WPF

**Files:** `src/Mse.App/` (net10.0-windows, `UseWPF`, `EnableWindowsTargeting`) : `App.xaml(.cs)`, `Theme.xaml`, `Vues/AccueilVue.xaml`, `Vues/DossierVue.xaml` (onglets du parcours), `Vues/ControleImportVue.xaml` (grille + image de la page, zoom), `Vues/ParametresVue.xaml`, `Dialogues.cs` ; `tests/Mse.App.Tests` (net10.0-windows, exécuté sur la CI Windows).

- Démarrage : ouvre la base par défaut, `Migrate()`, `ReferentielEpn.Initialiser`, crée `MoteurTesseract(DossierParDefaut)` à la première importation seulement ; toute exception non gérée → boîte « Erreur » en français et journal `%LOCALAPPDATA%\MasseSalarialeEpn\journal.txt`.
- Lignes `AVerifier` sur fond ambre ; montants alignés à droite, format « N0 » fr-FR ; barre de progression et bouton Annuler pendant l'import.
- [ ] Test (STA, CI Windows) : chaque vue s'instancie avec ses ViewModels sur une base temporaire et se mesure sans exception ; capture PNG de chaque vue en artefact CI.
- [ ] Commit « app : écrans WPF du parcours ».

### Task 8 : Installateur et lien de téléchargement

**Files:** `installateur/MasseSalarialeEpn.iss`, `.github/workflows/ci.yml` (job `publication` sur `main`), `Directory.Build.props` (Version 1.0.0), `HISTORIQUE-DES-VERSIONS.md`, `tests/Mse.Calcul.Tests/VersionTests.cs`.

- `dotnet publish src/Mse.App -c Release -r win-x64 --self-contained` (natifs Tesseract x64 et tessdata inclus), puis Inno Setup : `PrivilegesRequired=lowest`, installation dans `{localappdata}\Programs\MasseSalarialeEpn`, raccourci menu Démarrer et bureau, nom « Masse salariale EPN ».
- Job `publication` : sur push vers `main`, construit l'installateur, crée la release `v{Version}` si absente et met à jour la release `derniere-version` ; lien fixe `https://github.com/Pekarga/MASSE-SALARIALE-EPN/releases/download/derniere-version/MasseSalarialeEpn-Installation.exe`.
- [ ] Test : `HISTORIQUE-DES-VERSIONS.md` contient une section pour la version de `Directory.Build.props`.
- [ ] Commit « livraison : installateur Windows et publication » ; pousser, CI verte (tests + job windows + artefact installateur sur la branche).

---

**Hors plan 3 :** dossier fourni en Excel (aucun exemple reçu) ; tableaux contractuels, arriérés, recrutements lus depuis le dossier (saisie à la main d'ici là) ; comparaison entre exercices (hors périmètre de la première version).
