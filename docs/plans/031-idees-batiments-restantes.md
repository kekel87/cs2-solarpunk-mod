# Plan 031 : les idées à bâtiments du lot E qui restent

Statut : en attente de Michaël (09/12/2026). Suite du plan 030, lot E. Trois idées sont faites (consigne au hub,
chaleur du métro récupérée, centrale de froid fluvial, commit `6e42fd1`). Les sept autres demandent une décision ou
une vérification avant de coder : chacune est décrite ci-dessous avec ce qui bloque.

## Ce que tu verras en jeu

Rien de nouveau tant que les questions ci-dessous ne sont pas tranchées. Chaque idée débloquée suivra son propre
plan, avec son résultat visible.

## Idées et blocages

| Idée | Piste | Ce qui bloque |
|------|-------|---------------|
| Usine embranchée au rail | Politique de district « industrie embranchée » : les entreprises industrielles du district achètent et vendent par la gare de fret la plus proche, sans camion (comme la vente du hub) | Un bâtiment zoné ne peut pas recevoir d'amélioration (`ServiceUpgrade` = bâtiments de service seulement). La politique est faisable, mais c'est une mécanique d'économie à part entière : plan et passage `game-designer` |
| Gare de fret à sélecteur de ressources | Le joueur choisit dans le panneau de la gare ce qu'elle traite | Le choix doit être gardé par bâtiment, donc un composant **sauvegardé** du mod. Retirer le mod laisserait un composant inconnu dans la sauvegarde : à vérifier que le jeu le saute sans casser le chargement (règle « sauvegarde sacrée ») |
| Sociétés privées de logistique douce | Entreprise de transport du jeu (`TransportCompany`) dotée de nos vélos-cargo | Faisabilité non vérifiée dans le décompilé ; recherche d'abord |
| Quai voyageurs souterrain, gare mixte autonome | Quai voyageurs à −20 m (le quai fret souterrain existe déjà) | Les voyageurs doivent descendre au quai : il faut une liaison piétonne surface → −20 m (escaliers, ascenseurs) que je ne sais pas encore construire sûrement. À étudier sur la gare souterraine vanilla (`TO_UndergroundRailStation01`). La gare mixte de surface existe déjà (quai fret + quai voyageurs sur une gare) |
| Métro de marchandises | Même technique que le tram fret (clones en voie de métro) + quai fret de métro souterrain au hub | Le tram fret n'est pas encore vérifié de bout en bout (lot F) : le vérifier d'abord, puis cloner |
| Fret fluvial (péniches) | Cargo et quai clonés en petit gabarit | Le jeu ne connaît que l'eau de mer profonde pour les cargos (tirant d'eau, canaux) : recherche dans le décompilé |
| Pods de location sur rail | Capsule sur rail | Un véhicule du jeu ne change pas de réseau en route : il faudrait patcher le calcul d'itinéraire (Harmony, dernier recours). Gros chantier, à confirmer |

## Questions à Michaël

1. Gare à sélecteur : accepter un composant sauvegardé du mod, si un test de retrait montre que la partie charge
   quand même ? Défaut : oui après le test, sinon on abandonne l'idée.
2. Ordre : tram fret vérifié puis métro de marchandises en premier ? Défaut : oui, c'est le cœur du cap « sans camion ».
3. Pods : on les garde en idée long terme sans les coder ? Défaut : oui (Harmony sur le calcul d'itinéraire).
