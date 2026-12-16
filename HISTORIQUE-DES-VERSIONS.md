# Historique des versions

Chaque livraison relève la version dans `Directory.Build.props` et ajoute ici une section du même numéro.

## 1.0.0 (décembre 2026)

Première version installable sous Windows.

- Liste des 143 EPN du récap, recherche et ajout d'un EPN.
- Import du dossier PDF scanné de l'EPN (lecture OCR intégrée, sans connexion internet) : agents, bulletins, actes de promotion, projet de budget, état SIGOBE.
- Écran d'import en quatre zones d'ajout (dossier de l'EPN, situation d'exécution, notifications, arrêté), plusieurs PDF par zone, lus ensemble ; les pages de « Situation d'exécution » et « Arrêté » sont lues comme ces pièces sans classement automatique.
- Notification budgétaire (zone « Notifications ») : le montant notifié par compte donne le budget voté et le budget actuel, à la place du projet de budget ; la demande reste celle du projet de l'EPN.
- Contrôle de l'import à l'écran, page scannée à côté ; les montants douteux sont signalés, jamais devinés ; rien n'entre dans le calcul avant validation.
- Calcul des glissements catégoriels (ancien indice du bulletin, nouvel indice de l'acte, point d'indice 233,456), retraites et décès de l'année, autres primes, budget par compte.
- Récap et fiche budget en Excel et en PDF.
- Taux de l'exercice modifiables (point d'indice, charges).
- Présentation : bandeau anthracite avec le logo de l'application, bande d'accueil (utilisateur, dernières connexions), bouton orange « Notifications » (lignes non calculées du dossier), sections grises et boutons gris.
- Logo propre à l'application (icône du programme, du raccourci et de l'installateur).
- Base de données locale dans `%LOCALAPPDATA%\MasseSalarialeEpn`, conservée à la désinstallation.
