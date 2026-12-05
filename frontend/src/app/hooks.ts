import { useDispatch, useSelector } from 'react-redux'
import type { AppDispatch, RootState } from './store'

// Hooks tipados: los componentes no repiten los tipos del store
export const useAppDispatch = useDispatch.withTypes<AppDispatch>()
export const useAppSelector = useSelector.withTypes<RootState>()
