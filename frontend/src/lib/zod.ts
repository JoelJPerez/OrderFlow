import { z } from 'zod'
import es from 'zod/v4/locales/es.js'

// Mensajes por defecto de zod en español (las reglas con mensaje propio lo sobrescriben).
// Se configura aquí y no en main.tsx para que zod solo se descargue con los formularios.
z.config(es())

export { z }
