interface ImportMetaEnv {
  /** URL base de la API, sin barra final. En desarrollo viene de .env.development. */
  readonly VITE_API_URL: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
