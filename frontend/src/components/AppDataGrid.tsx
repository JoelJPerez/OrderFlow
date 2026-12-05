import { DataGrid, type DataGridProps, type GridValidRowModel } from '@mui/x-data-grid'
import { esES } from '@mui/x-data-grid/locales'

const localeText = esES.components.MuiDataGrid.defaultProps.localeText

/**
 * DataGrid con la configuración común de la app: textos en español, sin menú de columnas,
 * sin selección de filas y sin ordenar por columna (el orden lo define la API).
 */
export default function AppDataGrid<R extends GridValidRowModel>({ sx, ...props }: DataGridProps<R>) {
  return (
    <DataGrid<R>
      localeText={localeText}
      autoHeight
      disableColumnMenu
      disableColumnSorting
      disableRowSelectionOnClick
      sx={[{ bgcolor: 'background.paper' }, ...(Array.isArray(sx) ? sx : [sx])]}
      {...props}
    />
  )
}
