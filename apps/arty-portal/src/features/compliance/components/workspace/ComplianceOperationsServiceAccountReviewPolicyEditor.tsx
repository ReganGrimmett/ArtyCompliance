import {
  Alert,
  Button,
  FormControlLabel,
  MenuItem,
  Stack,
  Switch,
  TextField,
  Typography,
} from '@mui/material'

import {
  readServiceAccountReviewPolicy,
  resetServiceAccountReviewPolicy,
  serviceAccountReviewCadenceOptions,
  withServiceAccountAllowedReviewCadences,
  withServiceAccountDefaultReviewCadence,
  withServiceAccountGovernanceExpiration,
} from '../../models/complianceOperationsServiceAccountReviewPolicyModel'

type Props = Readonly<{
  configuration: Readonly<Record<string, unknown>>
  disabled: boolean
  onChange: (value: Record<string, unknown>) => void
}>

export default function ComplianceOperationsServiceAccountReviewPolicyEditor(
  props: Props,
) {
  const policy = readServiceAccountReviewPolicy(props.configuration)

  const reset = () => {
    if (!props.disabled) {
      props.onChange(resetServiceAccountReviewPolicy(props.configuration))
    }
  }

  if (policy.status === 'invalid') {
    return (
      <Stack spacing={2}>
        <Alert severity="error">{policy.message}</Alert>
        <Typography variant="body2">
          The invalid values are preserved until you explicitly reset this policy.
          Detection rules, exclusions, and existing account schedules are not edited here.
        </Typography>
        <Button variant="outlined" disabled={props.disabled} onClick={reset}>
          Reset review cadence policy
        </Button>
      </Stack>
    )
  }

  const selectedDefault =
    policy.defaultReviewCadenceKey !== null &&
    policy.allowedReviewCadenceKeys.includes(policy.defaultReviewCadenceKey)
      ? policy.defaultReviewCadenceKey
      : ''

  return (
    <Stack spacing={2} role="group" aria-label="Service Account review cadence policy">
      <Typography variant="body1">
        Choose the review periods permitted in this workspace, then select a default.
        Removing the default requires an explicit replacement; Arty does not choose one for you.
      </Typography>

      {policy.status !== 'ready' ? (
        <Alert severity={policy.status === 'incomplete' ? 'warning' : 'info'}>
          {policy.message}
        </Alert>
      ) : null}

      <Stack
        direction={{ xs: 'column', md: 'row' }}
        useFlexGap
        spacing={1.5}
        sx={{ flexWrap: 'wrap', alignItems: 'flex-start' }}
      >
        {serviceAccountReviewCadenceOptions.map(option => (
          <FormControlLabel
            key={option.key}
            label={option.label}
            control={
              <Switch
                disabled={props.disabled}
                checked={policy.allowedReviewCadenceKeys.includes(option.key)}
                onChange={event => {
                  if (props.disabled) return
                  const next = event.target.checked
                    ? [...policy.allowedReviewCadenceKeys, option.key]
                    : policy.allowedReviewCadenceKeys.filter(key => key !== option.key)
                  props.onChange(
                    withServiceAccountAllowedReviewCadences(props.configuration, next),
                  )
                }}
              />
            }
          />
        ))}
      </Stack>

      <TextField
        fullWidth
        select
        label="Default review cadence"
        value={selectedDefault}
        disabled={props.disabled || policy.allowedReviewCadenceKeys.length === 0}
        required={policy.allowedReviewCadenceKeys.length > 0}
        error={policy.status === 'incomplete'}
        helperText={policy.status === 'incomplete'
          ? policy.message
          : 'Only explicitly allowed cadences can be selected as the default.'}
        onChange={event => {
          if (props.disabled) return
          props.onChange(
            withServiceAccountDefaultReviewCadence(
              props.configuration,
              event.target.value,
            ),
          )
        }}
      >
        <MenuItem value="" disabled>Select an allowed cadence</MenuItem>
        {serviceAccountReviewCadenceOptions
          .filter(option => policy.allowedReviewCadenceKeys.includes(option.key))
          .map(option => (
            <MenuItem key={option.key} value={option.key}>{option.label}</MenuItem>
          ))}
      </TextField>

      <TextField
        fullWidth
        select
        label="Governance expiration period"
        value={typeof props.configuration.governanceExpirationCadenceKey === 'string'
          ? props.configuration.governanceExpirationCadenceKey : ''}
        disabled={props.disabled || policy.status !== 'ready'}
        helperText="Optional expiration of Arty governance approval, calculated from the selected start date after a human review. This does not expire Microsoft credentials or disable accounts."
        onChange={event => {
          if (props.disabled) return
          props.onChange(withServiceAccountGovernanceExpiration(
            props.configuration, event.target.value || null,
          ))
        }}
      >
        <MenuItem value="">No separate governance expiration</MenuItem>
        {serviceAccountReviewCadenceOptions.map(option => (
          <MenuItem key={option.key} value={option.key}>{option.label}</MenuItem>
        ))}
      </TextField>

      <Typography variant="body2" color="text.secondary">
        These are tenant-owned review settings. Saving them does not rewrite stored
        account dates, historical governance records, or Microsoft identity data.
      </Typography>
    </Stack>
  )
}
