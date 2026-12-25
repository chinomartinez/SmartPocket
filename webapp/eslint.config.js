import { readdirSync } from 'node:fs'
import js from '@eslint/js'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import tseslint from 'typescript-eslint'
import { globalIgnores } from 'eslint/config'

// Límites entre features (ver "Reglas de arquitectura" en AGENTS.md). Las de composición reúnen
// componentes de otras; todas las demás son de dominio. Sumar una acá es una decisión del usuario.
const COMPOSITION_FEATURES = ['dashboard']

const features = readdirSync(new URL('./src/features', import.meta.url), { withFileTypes: true })
  .filter((entry) => entry.isDirectory())
  .map((entry) => entry.name)

/** Rutas a otras features, con el alias o relativas. */
const importsFrom = (names) => `^(@/features/|(\\.\\./)+(features/)?)(${names.join('|')})`

const featureBoundaries = features.map((feature) => {
  const isComposition = COMPOSITION_FEATURES.includes(feature)
  const others = features.filter((name) => name !== feature)
  const forbidden = isComposition
    ? others.filter((name) => COMPOSITION_FEATURES.includes(name))
    : others
  const patterns = []

  if (forbidden.length > 0) {
    patterns.push({
      regex: `${importsFrom(forbidden)}(/|$)`,
      message: 'Una feature no importa otra: mové lo compartido a components/, hooks/ o utils/.',
    })
  }

  if (isComposition) {
    const domain = others.filter((name) => !COMPOSITION_FEATURES.includes(name))
    patterns.push({
      // Los componentes van en PascalCase; schemas, helpers y hooks, en camelCase.
      regex: `${importsFrom(domain)}/(.*/)?[a-z][^/]*$`,
      caseSensitive: true,
      message: 'De otra feature solo se importan componentes, no schemas, helpers ni hooks.',
    })
  }

  return {
    files: [`src/features/${feature}/**/*.{ts,tsx}`],
    rules: { 'no-restricted-imports': ['error', { patterns }] },
  }
})

export default tseslint.config([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      js.configs.recommended,
      tseslint.configs.recommended,
      reactHooks.configs['recommended-latest'],
      reactRefresh.configs.vite,
    ],
    languageOptions: {
      ecmaVersion: 2020,
      globals: globals.browser,
    },
  },
  {
    // Componentes de shadcn/ui: exportan sus variantes y hooks junto al componente, como los genera
    // la CLI. Separarlos complicaría actualizarlos.
    files: ['src/components/ui/**/*.{ts,tsx}'],
    rules: {
      'react-refresh/only-export-components': 'off',
    },
  },
  {
    files: ['src/features/**/*.{ts,tsx}'],
    rules: {
      'no-restricted-syntax': [
        'error',
        {
          selector:
            "CallExpression[callee.property.name='slice'][callee.object.callee.property.name='toISOString']",
          message: 'Usá los helpers de @/utils/dateHelpers en lugar de toISOString().slice().',
        },
        {
          selector:
            "CallExpression[callee.property.name='slice'][arguments.0.value=0][arguments.1.value=10]",
          message: 'Usá toDateOnly() o formatDateOnlyLabel() de @/utils/dateHelpers.',
        },
        {
          selector: "CallExpression[callee.property.name='split'][arguments.0.value='T']",
          message: 'Usá los helpers date-only de @/utils/dateHelpers.',
        },
        {
          selector: "NewExpression[callee.name='Date'][arguments.0.type='Literal']",
          message: 'Parseá fechas con los helpers de @/utils/dateHelpers.',
        },
      ],
    },
  },
  ...featureBoundaries,
])
