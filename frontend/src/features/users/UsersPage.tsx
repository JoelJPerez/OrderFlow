import PersonAddIcon from '@mui/icons-material/PersonAddAlt1Outlined'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import type { GridColDef } from '@mui/x-data-grid'
import { useState } from 'react'
import { toApiError } from '../../api/problemDetails'
import { PAGE_SIZE_OPTIONS } from '../../api/types'
import AppDataGrid from '../../components/AppDataGrid'
import PageHeader from '../../components/PageHeader'
import { formatDate } from '../../lib/format'
import { roleLabel } from '../auth/permissions'
import type { UserRole } from '../auth/types'
import CreateUserDialog from './CreateUserDialog'
import type { User } from './types'
import { useGetUsersQuery } from './usersApi'

const roleColor: Record<UserRole, 'primary' | 'secondary' | 'default'> = {
  Admin: 'primary',
  Operator: 'secondary',
  Viewer: 'default',
}

const columns: GridColDef<User>[] = [
  { field: 'fullName', headerName: 'Nombre', flex: 1, minWidth: 200 },
  { field: 'email', headerName: 'Email', flex: 1, minWidth: 240 },
  {
    field: 'role',
    headerName: 'Rol',
    width: 150,
    renderCell: ({ row }) => <Chip size="small" label={roleLabel[row.role]} color={roleColor[row.role]} />,
  },
  {
    field: 'createdAt',
    headerName: 'Alta',
    width: 150,
    valueFormatter: (value: string) => formatDate(value),
  },
]

/** Usuarios del tenant (solo Admin; la ruta y la API lo exigen). La lista es corta: se pagina en el cliente. */
export default function UsersPage() {
  const { data, error, isFetching } = useGetUsersQuery()
  const [dialog, setDialog] = useState({ open: false, key: 0 })

  return (
    <>
      <PageHeader
        title="Usuarios"
        subtitle="Personas de tu empresa con acceso a OrderFlow y su rol."
        actions={
          <Button
            variant="contained"
            startIcon={<PersonAddIcon />}
            onClick={() => setDialog((d) => ({ open: true, key: d.key + 1 }))}
          >
            Nuevo usuario
          </Button>
        }
      />

      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {toApiError(error).message}
        </Alert>
      )}

      <AppDataGrid
        rows={data ?? []}
        columns={columns}
        loading={isFetching}
        pageSizeOptions={PAGE_SIZE_OPTIONS}
        initialState={{ pagination: { paginationModel: { pageSize: 20 } } }}
      />

      <CreateUserDialog
        key={dialog.key}
        open={dialog.open}
        onClose={() => setDialog((d) => ({ ...d, open: false }))}
      />
    </>
  )
}
