import { useEffect, useState } from 'react'
import { Autocomplete, Box, TextField, Typography } from '@mui/material'
import {
  getApplicationPrincipalOptions,
  type ApplicationPrincipalKind, type ApplicationPrincipalOption,
} from '../../../services/api/applicationUsers'
import type { ApplicationUsersScope } from './applicationUsersModel'

export default function ApplicationPrincipalPicker({
  kind, label, scopeKey, readScope, value, onChange,
}: Readonly<{
  kind: ApplicationPrincipalKind
  label: string
  scopeKey: string
  readScope: () => ApplicationUsersScope | null
  value: ApplicationPrincipalOption | null
  onChange: (value: ApplicationPrincipalOption | null) => void
}>) {
  const [search, setSearch] = useState('')
  const queryKey = JSON.stringify([scopeKey, kind, search])
  const [result, setResult] = useState<{
    key: string; items: readonly ApplicationPrincipalOption[]; error: boolean
  } | null>(null)
  const current = result?.key === queryKey ? result : null

  useEffect(() => {
    const controller = new AbortController()
    let active = true
    const timer = setTimeout(() => {
      void getApplicationPrincipalOptions(readScope, kind, search, controller.signal)
        .then(items => {
          if (active && !controller.signal.aborted) setResult({ key: queryKey, items, error: false })
        })
        .catch(() => {
          if (active && !controller.signal.aborted) setResult({ key: queryKey, items: [], error: true })
        })
    }, 200)
    return () => { active = false; clearTimeout(timer); controller.abort() }
  }, [queryKey, kind, search, readScope])

  return (
    <Autocomplete<ApplicationPrincipalOption>
      value={value}
      options={current?.items ?? []}
      loading={!current}
      filterOptions={options => options}
      getOptionLabel={option => option.displayName}
      isOptionEqualToValue={(option, selected) => option.kind === selected.kind && option.id === selected.id}
      onChange={(_, selected) => onChange(selected)}
      onInputChange={(_, input, reason) => {
        if (reason === 'input') setSearch(input.slice(0, 200))
        if (reason === 'clear') setSearch('')
      }}
      noOptionsText={current?.error ? 'Unable to load authorized choices.' : 'No matching application principals.'}
      renderOption={(props, option) => {
        const { key, ...rest } = props
        return (
          <Box component="li" key={key} {...rest}>
            <Box>
              <Typography>{option.displayName}</Typography>
              {option.detail && <Typography variant="body2" color="text.secondary">{option.detail}</Typography>}
            </Box>
          </Box>
        )
      }}
      renderInput={params => (
        <TextField {...params} label={label}
          error={current?.error ?? false}
          helperText={current?.error ? 'Directory access could not be verified.' :
            kind === 'Role' ? 'Search roles assigned in this target.' : 'Search active Arty members, not discovered inventory users.'} />
      )}
      sx={{ minWidth: { xs: '100%', sm: 260 }, flex: 1 }}
    />
  )
}
