import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Autocomplete,
  Chip,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  complianceChangeReviewErrorMessage,
  listComplianceChangeReviewRemediationCandidates,
  type ComplianceOperationsRemediationCandidate,
  type ComplianceOperationsRemediationCandidatesResponse,
} from '../../../../services/api/complianceOperationsChangeReviews'

import type {
  ComplianceRequestScope,
} from '../../security/complianceOperationsAccess'

import type {
  ComplianceChangeReviewCategory,
} from '../../models/complianceOperationsChangeReviewWorkspaceModel'

export type ComplianceOperationsRemediationSelection =
  Readonly<{
    kind:
      'Task'
      | 'Finding'
      | 'POAM'
    id: string
  }>

type Props =
  Readonly<{
    readScope:
      () =>
        ComplianceRequestScope
        | null
    scopeKey: string
    changeReviewId: string
    categoryKey: ComplianceChangeReviewCategory
    value:
      ComplianceOperationsRemediationSelection
      | null
    disabled?: boolean
    onChange:
      (
        value:
          ComplianceOperationsRemediationSelection
          | null,
      ) => void
  }>

export default function
  ComplianceOperationsChangeReviewRemediationPicker(
    props: Props,
  ) {
  const [
    search,
    setSearch,
  ] =
    useState(
      '',
    )

  const normalizedSearch =
    search.trim()

  const requestKey =
    `${props.scopeKey}:${props.changeReviewId}:${normalizedSearch}`

  const [
    responseState,
    setResponseState,
  ] =
    useState<{
      key: string
      value:
        ComplianceOperationsRemediationCandidatesResponse
    } | null>(
      null,
    )

  const [
    errorState,
    setErrorState,
  ] =
    useState<{
      key: string
      message: string
    } | null>(
      null,
    )

  useEffect(
    () => {
      const controller =
        new AbortController()

      let active =
        true

      void listComplianceChangeReviewRemediationCandidates(
        props.readScope,
        {
          changeReviewId:
            props.changeReviewId,
          categoryKey:
            props.categoryKey,
          search:
            normalizedSearch,
          take:
            50,
        },
        controller.signal,
      )
        .then(
          value => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setResponseState({
                key:
                  requestKey,
                value,
              })
              setErrorState(
                null,
              )
            }
          },
        )
        .catch(
          caught => {
            if (
              active &&
              !controller
                .signal
                .aborted
            ) {
              setErrorState({
                key:
                  requestKey,
                message:
                  complianceChangeReviewErrorMessage(
                    caught,
                  ),
              })
            }
          },
        )

      return () => {
        active =
          false
        controller.abort()
      }
    },
    [
      normalizedSearch,
      props.categoryKey,
      props.changeReviewId,
      props.readScope,
      requestKey,
    ],
  )

  const response =
    responseState?.key ===
      requestKey
      ? responseState.value
      : null

  const error =
    errorState?.key ===
      requestKey
      ? errorState.message
      : null

  const loading =
    !response &&
    !error

  const options =
    useMemo(
      () =>
        response?.items ??
        [],
      [
        response,
      ],
    )

  const selectedOption =
    useMemo(
      () =>
        options.find(
          item =>
            item.kind ===
              props.value?.kind &&
            item.id ===
              props.value?.id,
        ) ??
        null,
      [
        options,
        props.value,
      ],
    )

  const availableKinds =
    response
      ?.availableKinds
      .join(', ') ??
    null

  return (
    <Stack
      spacing={1.5}
      aria-label="Select existing remediation"
    >
      <Typography
        variant="subtitle2"
        sx={{
          fontWeight:
            800,
        }}
      >
        Existing remediation
      </Typography>

      {error && (
        <Alert
          severity="error"
          variant="outlined"
        >
          {error}
        </Alert>
      )}

      {response &&
        response
          .availableKinds
          .length ===
          0 && (
        <Alert
          severity="warning"
          variant="outlined"
        >
          No remediation domains are visible under your current Task, Finding, and POA&amp;M permissions.
        </Alert>
      )}

      {availableKinds && (
        <Stack
          direction="row"
          spacing={1}
          useFlexGap
          sx={{
            flexWrap:
              'wrap',
          }}
        >
          {response!.availableKinds.map(
            kind => (
              <Chip
                key={
                  kind
                }
                size="small"
                label={
                  kind
                }
                variant="outlined"
              />
            ),
          )}
        </Stack>
      )}

      <Autocomplete<
        ComplianceOperationsRemediationCandidate,
        false,
        false,
        false
      >
        fullWidth
        options={
          options
        }
        value={
          selectedOption
        }
        loading={
          loading
        }
        disabled={
          props.disabled
        }
        inputValue={
          search
        }
        onInputChange={
          (
            _event,
            value,
            reason,
          ) => {
            if (
              reason ===
                'input' ||
              reason ===
                'clear'
            ) {
              setSearch(
                value.slice(
                  0,
                  200,
                ),
              )
            }
          }
        }
        onChange={
          (
            _event,
            value,
          ) =>
            props.onChange(
              value
                ? {
                    kind:
                      value.kind,
                    id:
                      value.id,
                  }
                : null,
            )
        }
        isOptionEqualToValue={
          (
            option,
            value,
          ) =>
            option.kind ===
              value.kind &&
            option.id ===
              value.id
        }
        getOptionLabel={
          option =>
            `${option.reference} - ${option.title}`
        }
        groupBy={
          option =>
            option.kind
        }
        renderOption={
          (
            optionProps,
            option,
          ) => (
            <li
              {...optionProps}
              key={
                `${option.kind}:${option.id}`
              }
            >
              <Stack
                spacing={0.25}
                sx={{
                  minWidth:
                    0,
                }}
              >
                <Typography
                  variant="body2"
                  sx={{
                    fontWeight:
                      700,
                  }}
                >
                  {option.reference} - {option.title}
                </Typography>
                <Typography
                  variant="caption"
                  color="text.secondary"
                >
                  {option.kind} - {option.status}
                </Typography>
              </Stack>
            </li>
          )
        }
        renderInput={
          params => (
            <TextField
              {...params}
              label="Search existing remediation"
              placeholder="Task, Finding, or POA&M"
              helperText="Only open, non-archived records visible under your current permissions are returned."
            />
          )
        }
      />

      {props.value &&
        !selectedOption && (
        <Alert
          severity="info"
          variant="outlined"
        >
          The currently selected remediation is retained, but it is outside the current search result. Clear the search to reload it or select a replacement.
        </Alert>
      )}
    </Stack>
  )
}