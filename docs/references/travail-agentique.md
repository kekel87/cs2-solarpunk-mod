# Travail agentique autonome avec Claude Code (recherche du 08/12/2026)

Sources lues le 08/12/2026. Certaines fonctions dépendent de la version de Claude Code (`/goal`, mode auto).

## Recommandations, par impact

1. **Contrôle pass/fail exécutable sur le vrai résultat, preuve exigée** (sortie de commande, capture) — code.claude.com/docs/en/best-practices ; anthropic.com/engineering/effective-harnesses-for-long-running-agents (piloter l'app comme un humain rattrape ce que les tests ratent). Chez nous : build, jeu, log, lecture ECS, capture.
2. **« Fini » mesurable et borné par lot** : `/goal <état mesurable, preuve, ce qui ne doit pas changer, ou stop après N tours>` ; hook `Stop` qui bloque (code 2) si le contrôle échoue — code.claude.com/docs/en/goal.
3. **Lots d'une fonctionnalité, liste de statuts + fichier de progression**, statut basculé seulement après vérification, commit par lot, routine de démarrage fixe — effective-harnesses. Chez nous : tableau de suivi du plan 014.
4. **Moins de demandes de permission** : mode auto + règles étroites ; après 3 blocages d'affilée ou 20 au total, le mode repasse en questions — code.claude.com/docs/en/permission-modes.
5. **Garde-fous durs en `deny` et hooks, pas en CLAUDE.md** ; git est le vrai filet (commits fréquents) ; le mode auto autorise le push sur la branche par défaut — best-practices, permission-modes.
6. **Mono-fil par défaut** ; paralléliser la lecture, le bruit et la relecture ; ~4× de tokens pour un agent, ~15× en multi-agent — docs sub-agents ; anthropic.com/engineering/multi-agent-research-system. Une seule instance du jeu limite les tests en parallèle.
7. **Relecture par un contexte neuf, sur la spec, sans le style** — anthropic.com/engineering/harness-design-long-running-apps.
8. **Mémoire sur disque**, CLAUDE.md < 200 lignes, hook `SessionStart` (matcher `compact`), section « Compact instructions » — docs context-window, memory, hooks-guide.
9. **Harnais écrit pour l'agent** : sorties courtes, `ERROR` + raison sur une ligne, logs en fichier, mode rapide — anthropic.com/engineering/building-c-compiler.
10. **Coût** : `/clear` entre tâches, sous-agents simples sur un modèle léger, `/usage` — code.claude.com/docs/en/costs.

## Contesté ou incertain

- La doc récente classe « dis-lui de continuer » et « sous-agents pour protéger le contexte » parmi les conseils
  obsolètes ; le billet sur les harnais dit l'inverse pour des modèles plus anciens.
- Le mode auto n'est pas une frontière de sécurité (17 % de faux négatifs sur 52 cas, anthropic.com/engineering/claude-code-auto-mode).
- `/goal` juge la conversation sans rien exécuter : d'où la preuve (point 1).
- Multi-agents : le compilateur C (16 agents) contre Cognition (« mono-fil par défaut », cognition.com/blog/dont-build-multi-agents).
- La relecture humaine reste le goulot (simonwillison.net/2025/Oct/5/parallel-coding-agents/). Chiffres presque tous auto-déclarés.
