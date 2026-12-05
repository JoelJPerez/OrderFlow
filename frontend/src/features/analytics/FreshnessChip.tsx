import CloudDoneIcon from '@mui/icons-material/CloudDoneOutlined'
import CloudSyncIcon from '@mui/icons-material/CloudSyncOutlined'
import Chip from '@mui/material/Chip'
import Tooltip from '@mui/material/Tooltip'
import { formatDateTime } from '../../lib/format'
import { useGetReportingStatusQuery } from './analyticsApi'

// El sync corre cada 30 s: el chip se consulta al mismo ritmo para mostrar que avanza
const POLLING_MS = 30_000

/** Hasta cuándo llegan los datos: los reportes salen del almacén, no de la base operativa. */
export default function FreshnessChip() {
  const { data } = useGetReportingStatusQuery(undefined, { pollingInterval: POLLING_MS })

  return (
    <Tooltip title="Los reportes se calculan en el almacén analítico, que se sincroniza con los datos operativos cada 30 segundos.">
      {data?.dataAsOf ? (
        <Chip icon={<CloudDoneIcon />} label={`Datos al ${formatDateTime(data.dataAsOf)}`} variant="outlined" />
      ) : (
        <Chip icon={<CloudSyncIcon />} label="Sincronizando…" variant="outlined" color="warning" />
      )}
    </Tooltip>
  )
}
