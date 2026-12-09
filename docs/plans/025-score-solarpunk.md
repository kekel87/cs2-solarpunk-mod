# Plan 025 : score « ville solarpunk » (module 20, phase finale)

statut: in-progress (lancé en autonomie le 09/12, choix de Claude à relire par Michaël)

## Ce que tu verras en jeu

- En tête du panneau « Ville solarpunk », une ligne « Score solarpunk » en pourcentage, avec une infobulle qui dit
  comment il est calculé.
- Le score monte quand on remplace la voiture, le fossile, les camions et quand on ajoute des stockages.

## Mécanique

`Info/SolarpunkInfoUISystem.UpdateScore`, recalculé avec le reste du panneau quand il est ouvert : moyenne de quatre
parts, chacune à 1 au mieux.

| Part | Calcul |
|---|---|
| Sans voiture | 1 − part modale de la voiture (déjà dans le panneau) |
| Électricité | part renouvelable de la capacité des centrales (déjà dans le panneau) |
| Livraisons | petits véhicules / (camions + petits véhicules) ; 1 s'il n'y a aucune livraison |
| Stockage | capacité des batteries / (consommation × 4 h), plafonné à 1 ; 1 sans consommation |

## Étapes

- [x] 1. Score à 4 parts dans le panneau de ville, textes FR/EN
- [~] 2. Parts suivantes : chaleur faite (logements hors îlot de chaleur, 15 %) ; déchets par rail pas retenu
- [~] 3. Scénario « transformer une ville » (objectifs de score par palier)

## Suivi

- 09/12 : étape 1. Vérifié en jeu en appelant `UpdateScore` par le débogueur (panneau fermé) : 0,636 = (1 + 0 + 1 +
  500 000 / (229 092 × 4)) / 4. Rendu dans le panneau pas vu (ouvrir le panneau demande un clic).
- 09/12 : **pondération (revue game-designer)** 30/30/25/15 (sans voiture, petites livraisons, renouvelable,
  stockage) au lieu de la moyenne ; part des livraisons lissée sur les mêmes 10 échantillons que la part modale (elle
  clignotait). Vérifié : 0,683 = 0,30 + 0,30 + 0,15 × 0,553. À calibrer sur une sauvegarde vanilla.
- 09/12 : étape 3, premier pas. Sous le score, le nom du palier atteint : ville carbonée (< 25 %), en transition
  (dès 25 %), ville verte (dès 50 %), ville solarpunk (dès 75 %). Infobulle corrigée (elle disait « moyenne »,
  c'est une pondération 30/30/25/15). Textes FR/EN vérifiés dans le dictionnaire actif ; rendu pas vu. Reste à
  décider avec Michaël : un vrai scénario (sauvegarde de départ, objectifs, récompense) ou seulement les paliers.
- 09/12 : étape 3, guidage. Choix de Claude : pas de scénario avec récompense, qui demanderait de sauvegarder la
  progression (contraire à « retirer le mod ne casse rien »). Sous le palier : les 5 parts une à une, puis
  « {palier suivant} dans N points, meilleur levier : {part} », le levier étant la part au plus grand écart pondéré
  (poids × (1 − part)). Binding `scoreParts` (clé, poids, part). Vérifié : 0,94 / 0 / 0,88 / 0,55 / 0 juste après
  chargement (livraisons et chaleur pas encore mesurées). Rendu pas vu (bouton du panneau introuvable à l'aveugle :
  les boutons en haut à gauche ouvrent Placemaker).
- 09/12 : **rendu vu** dans le panneau (FR) : 5 parts, « Ville verte : encore 1 %, meilleur levier : Livraisons sans
  camion ». Corrigé au passage : textes FR des parts rangés par erreur dans le dictionnaire anglais ; 4 lignes
  fantômes (clés React vides au premier rendu, désormais liste vide avant le premier calcul et clé = index) ;
  pluriel « 1 points » (écart en %). Panneau rendu défilable (`Scrollable`, hauteur max écran − 220rem) : il dépassait
  l'écran et cachait la section chaleur. Défilement pas vu (l'ordre des boutons en haut à gauche change d'un
  lancement à l'autre avec Placemaker).
- 09/12 : relecture `game-designer`. Part « livraisons » pondérée par les marchandises transportées
  (`DeliveryTruck.m_Amount`, véhicules au retour exclus) au lieu du nombre de véhicules : un camion porte ce que
  portent dix vélos. Cible de stockage ramenée de 4 h à 2 h de consommation (4 h coûtaient 9 à 23 M dans la ville de
  test). Poids gardés. Reste à faire : calibrer sur une sauvegarde vanilla.
