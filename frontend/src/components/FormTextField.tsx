import TextField, { type TextFieldProps } from '@mui/material/TextField'
import { Controller, type Control, type FieldPath, type FieldValues } from 'react-hook-form'

type Props<TValues extends FieldValues, TTransformed> = Omit<
  TextFieldProps,
  'name' | 'value' | 'defaultValue' | 'onChange' | 'onBlur' | 'error'
> & {
  control: Control<TValues, unknown, TTransformed>
  name: FieldPath<TValues>
}

/**
 * TextField de MUI conectado a react-hook-form. Muestra el error del campo, venga de zod
 * (cliente) o de la API (400 por campo, puesto con setError).
 */
export default function FormTextField<TValues extends FieldValues, TTransformed = TValues>({
  control,
  name,
  helperText,
  ...props
}: Props<TValues, TTransformed>) {
  return (
    <Controller
      control={control}
      name={name}
      render={({ field: { ref, value, ...field }, fieldState }) => (
        <TextField
          {...props}
          {...field}
          value={value ?? ''}
          inputRef={ref}
          error={Boolean(fieldState.error)}
          helperText={fieldState.error?.message ?? helperText}
        />
      )}
    />
  )
}
