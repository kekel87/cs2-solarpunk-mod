# Interfaces des mods CS2 : ce qu'on peut reprendre (recherche du 08/12/2026)

Code lu sur GitHub et API Paradox Mods. Reddit et forums : rien d'exploitable sur l'UI. Les chemins de module
cités existent dans le bundle UI 1.7.0f1 (`~/Documents/dev/cs2-decompile/ui/index.js`).

## Mods étudiés

| Mod | Licence | Ce qui est intéressant |
|-----|---------|------------------------|
| InfoLoom (Bruceyboy24804) — github.com/bruceyboy24804/InfoLoom | aucune (lecture seule) | Bouton `GameTopLeft` → panneaux déplaçables (`Panel`, `Scrollable`), tableau District Overview à onglets triable, graphes Chart.js et Sankey (budget via bindings vanilla), 5 sections dans le panneau sélectionné (`InfoRow`, `InfoSectionFoldout`) |
| Building Use, Resource Locator (rcav8tr) — github.com/rcav8tr/CS2Mod-BuildingUse | MIT | 7 infoviews (`InfoviewPrefab`), `extend` de `InfomodeItem`, sélecteur de district, légende en dégradé (`buildCssLinearGradient`), coloration des bâtiments par Harmony sur `ObjectColorSystem` |
| Trips View (ruzbeh0) — github.com/ruzbeh0/TripsDataView | aucune | Matrice origine-destination par district ; overlay `OverlayRenderSystem` (contours, cercles, lignes d'épaisseur √flux, `Projected \| DepthFadeBelow`) allumé à l'ouverture du panneau, éteint au démontage |
| City Stats (kendallroth) — github.com/kendallroth/cs2-city-stats | aucune | Bandeau d'icônes à anneau de progression vert → rouge, stats masquables |
| Anarchy, Move It… (yenyang) — github.com/yenyang/Anarchy | MIT | `VanillaComponentResolver` (composants et SCSS vanilla non exportés), `ToolButton` à tooltip titre + description, icônes `coui://uil/Standard/`, overlays à palette par contexte (Move It) |
| Traffic (krzychu124) | aucune | Panneau d'outil flottant, tooltips avec raccourci, overlays en jobs Burst |
| Find It, Road Builder (JadHajjar) | Road Builder MIT | `extend` de `AssetMenu`, `ToolOptionsPanel`, classes SCSS vanilla |

## Motifs pour nos panneaux

1. **Section de bâtiment** (déjà en place pour le hub) : une ligne d'état d'abord, le détail dans un `InfoSectionFoldout`.
2. **Panneau ville + district déplaçable** : bouton `GameTopLeft`, `Panel`, visibilité par `bindLocalValue`, onglets, tableau triable par district.
3. **Bandeau de vitaux** : icônes `Media/Game/Icons/*.svg` à anneau coloré (remplissage des hubs, déchets en attente).
4. **Infoview district** : `InfoviewPrefab` + `extend` de `InfomodeItem`. Colorer les bâtiments exige Harmony : plus tard.
5. **Rayon des hubs** : `DrawCircle` projeté, fond à alpha 0, épaisseur = rayon × 0,02 (comme `EffectRangeRenderSystem`) ; flux en lignes √flux.
6. **Réutiliser le vanilla** : `getModule` pour `info-row.module.scss`, `description-tooltip`.
7. **Tooltips titre + description** : `DescriptionTooltip`.
8. **Graphes** : barres CSS/SVG maison d'abord ; Chart.js alourdit le bundle.

Limites : pas de mesure de popularité, « bel aspect » déduit du code et des README, pas de captures en jeu.
