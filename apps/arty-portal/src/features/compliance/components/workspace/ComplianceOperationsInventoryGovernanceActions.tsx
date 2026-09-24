import {
  type ReactNode,
  type FormEvent,
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Autocomplete,
  Box,
  Tooltip,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  Snackbar,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import InfoOutlinedIcon from '@mui/icons-material/InfoOutlined'

import type {
  ComplianceRequestScope,
} from '../../security/complianceOperationsAccess'

import {
  classificationGovernanceSnapshot,
  classificationTransitionRequiresReason,
  complianceServiceAccountSubtypes,
  complianceServiceAccountSubtypeLabel,
  normalizedExpectedSystems,
  serviceAccountGovernanceSnapshot,
  softwareProductConcurrencyToken,
  softwareProductGovernanceStatus,
  softwareVersionGovernanceTargets,
  type ComplianceInventoryOwnerCandidate,
  type ComplianceSoftwareVersionGovernanceTarget,
} from '../../models/complianceOperationsInventoryGovernanceModel'

import type {
  ComplianceOperationsInventoryDetailResponse,
} from '../../../../services/api/complianceOperationsInventoryDetail'

import {
  complianceInventoryGovernanceErrorMessage,
  confirmComplianceServiceAccount,
  excludeComplianceServiceAccount,
  getComplianceInventoryGovernanceCapabilities,
  governComplianceServiceAccount,
  governComplianceSoftwareProduct,
  governComplianceSoftwareVersion,
  searchComplianceInventoryOwnerCandidates,
  previewComplianceServiceAccountReviewSchedule,
  setComplianceDeviceClassification,
  setComplianceUserClassification,
  type ComplianceInventoryGovernanceCapabilities,
  type ComplianceSoftwareGovernanceDecision,
} from '../../../../services/api/complianceOperationsInventoryGovernance'

import {
  readServiceAccountSchedulePolicy,
  serviceAccountScheduleInput,
  serviceAccountGovernanceFormErrors,
  type ServiceAccountGovernanceForm as ServiceGovernanceForm,
  type ServiceAccountReviewSchedulePreview,
} from '../../models/complianceOperationsServiceAccountScheduleModel'

type ReadScope =
  () =>
    ComplianceRequestScope
    | null

type Props = {
  detail:
    ComplianceOperationsInventoryDetailResponse
  readScope:
    ReadScope
  onMutated:
    () => void
}

type DialogState =
  | {
      kind:
        'classification'
    }
  | {
      kind:
        'service-govern'
      detail: ComplianceOperationsInventoryDetailResponse
    }
  | {
      kind:
        'service-confirm'
      detail: ComplianceOperationsInventoryDetailResponse
    }
  | {
      kind:
        'service-exclude'
      detail: ComplianceOperationsInventoryDetailResponse
    }
  | {
      kind:
        'software-product'
      decision:
        ComplianceSoftwareGovernanceDecision
    }
  | {
      kind:
        'software-version'
    }
  | null

const emptyCapabilities:
  ComplianceInventoryGovernanceCapabilities = {
    organizationMutationAvailable:
      false,
    canUsersClassify:
      false,
    canDevicesClassify:
      false,
    canServiceAccountsGovern:
      false,
    canServiceAccountsConfirm:
      false,
    canServiceAccountsExclude:
      false,
    canSoftwareAuthorizeProduct:
      false,
    canSoftwareAuthorizeVersion:
      false,
    canSoftwareMarkUnauthorized:
      false,
  }

function nullable(
  value: string,
) {
  const normalized =
    value.trim()

  return normalized.length >
      0
    ? normalized
    : null
}

function ownerLabel(
  value:
    ComplianceInventoryOwnerCandidate,
) {
  const secondary =
    value.userPrincipalName ??
    value.email

  return secondary
    ? `${value.displayName} (${secondary})`
    : value.displayName
}

function OwnerPicker(
  props: {
    label: string
    value:
      ComplianceInventoryOwnerCandidate
      | null
    onChange:
      (
        value:
          ComplianceInventoryOwnerCandidate
          | null,
      ) => void
    readScope:
      ReadScope
    disabled: boolean
    required?: boolean
    error?: string
  },
) {
  const [
    inputValue,
    setInputValue,
  ] =
    useState(
      '',
    )

  const [
    options,
    setOptions,
  ] =
    useState<
      readonly ComplianceInventoryOwnerCandidate[]
    >(
      props.value
        ? [
            props.value,
          ]
        : [],
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      false,
    )

  useEffect(
    () => {
      const controller =
        new AbortController()

      const handle =
        window.setTimeout(
          () => {
            setLoading(
              true,
            )

            void searchComplianceInventoryOwnerCandidates(
              props.readScope,
              inputValue,
              controller.signal,
            )
              .then(
                values => {
                  if (
                    controller.signal.aborted
                  ) {
                    return
                  }

                  const combined =
                    props.value
                      ? [
                          props.value,
                          ...values.filter(
                            value =>
                              value.id
                                .toLowerCase() !==
                              props.value
                                ?.id
                                .toLowerCase(),
                          ),
                        ]
                      : values

                  setOptions(
                    combined,
                  )
                },
              )
              .catch(
                () => {
                  if (
                    !controller.signal.aborted
                  ) {
                    setOptions(
                      props.value
                        ? [
                            props.value,
                          ]
                        : [],
                    )
                  }
                },
              )
              .finally(
                () => {
                  if (
                    !controller.signal.aborted
                  ) {
                    setLoading(
                      false,
                    )
                  }
                },
              )
          },
          300,
        )

      return () => {
        window.clearTimeout(
          handle,
        )

        controller.abort()
      }
    },
    [
      inputValue,
      props.readScope,
      props.value,
    ],
  )

  return (
    <Autocomplete
      options={
        options
      }
      value={
        props.value
      }
      loading={
        loading
      }
      disabled={
        props.disabled
      }
      getOptionLabel={
        ownerLabel
      }
      isOptionEqualToValue={(
        option,
        value,
      ) =>
        option.id
          .toLowerCase() ===
        value.id
          .toLowerCase()
      }
      onInputChange={(
        _,
        value,
        reason,
      ) => {
        if (
          reason ===
          'input'
        ) {
          setInputValue(
            value,
          )
        }
      }}
      onChange={(
        _,
        value,
      ) =>
        props.onChange(
          value,
        )
      }
      renderInput={
        params => (
          <TextField
            {...params}
            label={
              props.label
            }
            required={props.required}
            error={Boolean(props.error)}
            helperText={props.error ?? 'Search canonical Users in the current Organization.'}
          />
        )
      }
    />
  )
}

function ServiceGovernanceDialog(
  props: {
    open: boolean
    busy: boolean
    mode: 'edit' | 'confirm'
    readScope: ReadScope
    detail: ComplianceOperationsInventoryDetailResponse
    mutationError: string | null
    onClose: () => void
    onSave: (form: ServiceGovernanceForm) => void
  },
) {
  const snapshot = useMemo(
    () => serviceAccountGovernanceSnapshot(props.detail), [props.detail],
  )
  const policy = useMemo(
    () => readServiceAccountSchedulePolicy(props.detail.data.reviewPolicy), [props.detail],
  )
  const confirming = props.mode === 'confirm'
  // The caller pins props.detail to the opening record and concurrency token.
  // No refresh effect resets this draft.
  const [form, setForm] = useState<ServiceGovernanceForm>(() => ({
    purpose: snapshot?.purpose ?? '',
    businessOwner: snapshot?.businessOwner ?? null,
    technicalOwner: snapshot?.technicalOwner ?? null,
    associatedApplicationService: snapshot?.associatedApplicationService ?? '',
    interactiveSignInAllowed: snapshot?.interactiveSignInAllowed === true ? 'true'
      : snapshot?.interactiveSignInAllowed === false ? 'false' : '',
    expectedPrivilegeLevel: snapshot?.expectedPrivilegeLevel ?? '',
    expectedSystems: snapshot?.expectedSystems.join(', ') ?? '',
    reviewAnchorDate: snapshot?.reviewAnchorDate || new Date().toISOString().slice(0, 10),
    // An unsupported saved cadence is shown, never silently replaced.
    reviewCadence: snapshot?.reviewCadence || policy?.defaultReviewCadenceKey || '',
    policyToken: policy?.policyToken ?? '',
    subtype: snapshot?.subtype ?? '',
    notes: snapshot?.notes ?? '',
    exceptionJustification: snapshot?.exceptionJustification ?? '',
    reason: '',
  }))
  const [submitted, setSubmitted] = useState(false)
  const [submitError, setSubmitError] = useState<string | null>(null)
  const errors = serviceAccountGovernanceFormErrors(form, policy, confirming)
  const fieldError = (key: string) => submitted ? errors[key] : undefined
  const reviewAnchorDate = form.reviewAnchorDate
  const reviewCadence = form.reviewCadence
  const policyToken = form.policyToken
  const input = useMemo(
    () => serviceAccountScheduleInput({ reviewAnchorDate, reviewCadence, policyToken }, policy),
    [reviewAnchorDate, reviewCadence, policyToken, policy],
  )
  const previewKey = input ? JSON.stringify([
    props.detail.recordId, snapshot?.concurrencyToken, input,
  ]) : null
  const [previewState, setPreviewState] = useState<{
    key: string
    value: ServiceAccountReviewSchedulePreview | null
    error: string | null
  } | null>(null)
  const preview = previewKey && previewState?.key === previewKey ? previewState.value : null
  const previewError = previewKey && previewState?.key === previewKey ? previewState.error : null

  useEffect(() => {
    if (!props.open || !input || !previewKey || !snapshot?.concurrencyToken) return
    const controller = new AbortController()
    let active = true
    const timer = window.setTimeout(() => {
      void previewComplianceServiceAccountReviewSchedule(
        props.readScope, props.detail.recordId, snapshot.concurrencyToken!,
        input, controller.signal,
      ).then(value => {
        if (active && !controller.signal.aborted) setPreviewState({ key: previewKey, value, error: null })
      }).catch(caught => {
        if (active && !controller.signal.aborted) setPreviewState({
          key: previewKey, value: null, error: complianceInventoryGovernanceErrorMessage(caught),
        })
      })
    }, 200)
    return () => {
      active = false
      window.clearTimeout(timer)
      controller.abort()
    }
  }, [props.open, props.readScope, props.detail.recordId, snapshot?.concurrencyToken, input, previewKey])

  const change = <K extends keyof ServiceGovernanceForm>(key: K, value: ServiceGovernanceForm[K]) => {
    setForm(current => ({ ...current, [key]: value }))
    setSubmitError(null)
  }
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (props.busy) return
    setSubmitted(true)
    if (Object.keys(errors).length) {
      setSubmitError('Complete the highlighted fields before submitting.')
      return
    }
    if (!preview || previewError) {
      setSubmitError(previewError ?? 'Wait for the current server-calculated schedule before submitting.')
      return
    }
    setSubmitError(null)
    props.onSave(form)
  }

  return (
    <Dialog
      open={props.open}
      onClose={() => { if (!props.busy) props.onClose() }}
      fullWidth
      maxWidth="md"
      aria-labelledby="service-account-governance-title"
    >
      <form onSubmit={submit} noValidate>
        <DialogTitle id="service-account-governance-title">
          {confirming ? 'Confirm Service Account' : 'Edit Service Account Governance'}
        </DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2.25} sx={{ pt: 1 }}>
            <Typography variant="body1">
              {confirming
                ? 'Complete the required governance details below. Governance and confirmation are saved together.'
                : 'Review ownership, purpose, and the Organization-defined review schedule.'}
            </Typography>
            {(submitError || props.mutationError) && (
              <Alert severity="error" role="alert">{submitError ?? props.mutationError}</Alert>
            )}
            <Typography variant="body2" color="text.secondary">
              Microsoft observed identity data remains read-only. This form updates only Arty governance metadata.
            </Typography>
            {!policy?.isConfigured && (
              <Alert severity="warning">
                An authorized administrator must configure allowed review periods and a default in Service Account Rules.
                No dates or policy defaults will be invented.
              </Alert>
            )}

            {confirming && (
              <TextField
                select fullWidth required label="Service Account Subtype"
                value={form.subtype} disabled={props.busy}
                error={Boolean(fieldError('subtype'))} helperText={fieldError('subtype')}
                onChange={event => change('subtype', event.target.value)}
              >
                <MenuItem value="" disabled>Select a subtype</MenuItem>
                {form.subtype && !complianceServiceAccountSubtypes.some(key => key === form.subtype) && (
                  <MenuItem value={form.subtype} disabled>Saved subtype requires a new selection</MenuItem>
                )}
                {complianceServiceAccountSubtypes.map(subtype => (
                  <MenuItem key={subtype} value={subtype}>{complianceServiceAccountSubtypeLabel(subtype)}</MenuItem>
                ))}
              </TextField>
            )}
            <TextField
              fullWidth multiline minRows={2} label="Purpose" required={confirming}
              value={form.purpose} disabled={props.busy}
              onChange={event => change('purpose', event.target.value)}
              error={Boolean(fieldError('purpose'))} helperText={fieldError('purpose')}
            />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ '& > *': { flex: 1, minWidth: 0 } }}>
              <OwnerPicker label="Business Owner" required={confirming} value={form.businessOwner}
                onChange={value => change('businessOwner', value)} readScope={props.readScope}
                disabled={props.busy} error={fieldError('businessOwner')} />
              <OwnerPicker label="Technical Owner" required={confirming} value={form.technicalOwner}
                onChange={value => change('technicalOwner', value)} readScope={props.readScope}
                disabled={props.busy} error={fieldError('technicalOwner')} />
            </Stack>
            <TextField fullWidth label="Associated Application / Service" required={confirming}
              value={form.associatedApplicationService} disabled={props.busy}
              onChange={event => change('associatedApplicationService', event.target.value)}
              error={Boolean(fieldError('associatedApplicationService'))} helperText={fieldError('associatedApplicationService')} />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ '& > *': { flex: 1 } }}>
              <TextField select fullWidth label="Interactive Sign-In Policy" required={confirming}
                value={form.interactiveSignInAllowed} disabled={props.busy}
                onChange={event => change('interactiveSignInAllowed', event.target.value as '' | 'true' | 'false')}
                error={Boolean(fieldError('interactiveSignInAllowed'))} helperText={fieldError('interactiveSignInAllowed')}>
                <MenuItem value="">Not specified</MenuItem>
                <MenuItem value="false">Interactive sign-in not allowed</MenuItem>
                <MenuItem value="true">Interactive sign-in allowed</MenuItem>
              </TextField>
              <TextField fullWidth label="Expected Privilege Level" required={confirming}
                value={form.expectedPrivilegeLevel} disabled={props.busy}
                onChange={event => change('expectedPrivilegeLevel', event.target.value)}
                error={Boolean(fieldError('expectedPrivilegeLevel'))} helperText={fieldError('expectedPrivilegeLevel')} />
            </Stack>
            <TextField fullWidth label="Expected Systems" required={confirming} value={form.expectedSystems}
              disabled={props.busy} onChange={event => change('expectedSystems', event.target.value)}
              error={Boolean(fieldError('expectedSystems'))} helperText={fieldError('expectedSystems') ?? 'Separate expected systems with commas.'} />

            <Typography variant="h6">Review schedule</Typography>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ '& > *': { flex: 1 } }}>
              <TextField fullWidth type="date" required label="Review Start Date (UTC)"
                value={form.reviewAnchorDate} disabled={props.busy}
                slotProps={{ inputLabel: { shrink: true } }}
                onChange={event => change('reviewAnchorDate', event.target.value)}
                error={Boolean(fieldError('reviewAnchorDate'))} helperText={fieldError('reviewAnchorDate')} />
              <TextField fullWidth select required label="Review Cadence" value={form.reviewCadence}
                disabled={props.busy || !policy?.isConfigured}
                onChange={event => change('reviewCadence', event.target.value)}
                error={Boolean(fieldError('reviewCadence'))} helperText={fieldError('reviewCadence') ?? 'Allowed periods come from Service Account Rules.'}>
                <MenuItem value="" disabled>Select a review period</MenuItem>
                {form.reviewCadence && !policy?.allowedCadences.some(option => option.key === form.reviewCadence) && (
                  <MenuItem value={form.reviewCadence} disabled>{form.reviewCadence} (select an allowed replacement)</MenuItem>
                )}
                {policy?.allowedCadences.map(option => <MenuItem key={option.key} value={option.key}>{option.label}</MenuItem>)}
              </TextField>
            </Stack>
            {previewError && <Alert severity="error" role="alert">{previewError}</Alert>}
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ '& > *': { flex: 1 } }}>
              <TextField fullWidth label="Next Review Date"
                value={preview?.nextReviewAtUtc.slice(0, 10) ?? (input ? 'Calculating...' : 'Select a valid schedule')}
                slotProps={{ input: { readOnly: true } }} />
              <TextField fullWidth label="Governance Expiration"
                value={preview ? preview.governanceExpiresAtUtc?.slice(0, 10) ?? 'No separate expiration' : 'Calculated from admin policy'}
                slotProps={{ input: { readOnly: true } }} />
            </Stack>
            <Typography variant="body2" color="text.secondary">
              Arty calculates dates using the established calendar recurrence rules and the selected start date.
              A completed governance review advances the next occurrence; reading a record never clears an overdue review.
              Months without the selected day are skipped by the calendar.
              Governance expiration does not disable Microsoft accounts or expire credentials.
            </Typography>
            {snapshot?.expirationOrReviewDate && (
              <Alert severity="info">
                Legacy expiration / review date: {snapshot.expirationOrReviewDate}. This historical value is preserved separately and is not used as the review start date.
              </Alert>
            )}
            <TextField fullWidth multiline minRows={2} label="Notes (optional)" value={form.notes}
              disabled={props.busy} onChange={event => change('notes', event.target.value)}
              error={Boolean(fieldError('notes'))} helperText={fieldError('notes')} />
            <TextField fullWidth multiline minRows={2} label="Exception Justification (when applicable)"
              value={form.exceptionJustification} disabled={props.busy}
              onChange={event => change('exceptionJustification', event.target.value)}
              error={Boolean(fieldError('exceptionJustification'))} helperText={fieldError('exceptionJustification')} />
            <TextField fullWidth multiline minRows={2} label="Reason (optional)" value={form.reason}
              disabled={props.busy} onChange={event => change('reason', event.target.value)}
              error={Boolean(fieldError('reason'))} helperText={fieldError('reason')} />
          </Stack>
        </DialogContent>
        <DialogActions sx={{ px: 3, py: 2 }}>
          <Button onClick={props.onClose} disabled={props.busy}>Cancel</Button>
          <Button variant="contained" type="submit" disabled={props.busy}>
            {props.busy ? 'Saving...' : confirming ? 'Save and Confirm' : 'Save Governance'}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}

function SimpleDecisionDialog(
  props: {
    open: boolean
    title: string
    description: string
    busy: boolean
    reasonRequired: boolean
    confirmLabel: string
    confirmDisabled?: boolean
    onClose:
      () => void
    onConfirm:
      (
        reason:
          string,
      ) => void
    children?:
      ReactNode
  },
) {
  const [
    reason,
    setReason,
  ] =
    useState(
      '',
    )

  if (!props.open) {
    return null
  }

  return (
    <Dialog
      open={
        props.open
      }
      onClose={
        props.busy
          ? undefined
          : props.onClose
      }
      fullWidth
      maxWidth="sm"
      aria-label={
        props.title
      }
    >
      <DialogTitle>
        {props.title}
      </DialogTitle>

      <DialogContent
        dividers
      >
        <Stack
          spacing={2}
        >
          <Typography
            variant="body2"
            color="text.secondary"
          >
            {props.description}
          </Typography>

          {props.children}

          <TextField
            label={
              props.reasonRequired
                ? 'Reason'
                : 'Reason (optional)'
            }
            value={
              reason
            }
            onChange={
              event =>
                setReason(
                  event.target.value,
                )
            }
            required={
              props.reasonRequired
            }
            disabled={
              props.busy
            }
            multiline
            minRows={3}
          />
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          onClick={
            props.onClose
          }
          disabled={
            props.busy
          }
        >
          Cancel
        </Button>

        <Button
          variant="contained"
          onClick={() =>
            props.onConfirm(
              reason,
            )
          }
          disabled={
            props.busy ||
            props.confirmDisabled ||
            (
              props.reasonRequired &&
              !reason.trim()
            )
          }
        >
          {props.confirmLabel}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

export default function
  ComplianceOperationsInventoryGovernanceActions(
    props: Props,
  ) {
  /*
   * STEP240OBR32FC3B_CLASSIFICATION_GUI
   */
  const governanceArea =
    props.detail.area ===
      'users' ||
    props.detail.area ===
      'devices' ||
    props.detail.area ===
      'service-accounts' ||
    props.detail.area ===
      'software'

  const capabilityKey =
    governanceArea
      ? `${props.detail.area}|${props.detail.recordId}`
      : null

  const [
    capabilityState,
    setCapabilityState,
  ] =
    useState<{
      key: string
      value:
        ComplianceInventoryGovernanceCapabilities
      error:
        string
        | null
    } | null>(
      null,
    )

  const capabilities =
    capabilityKey &&
    capabilityState?.key ===
      capabilityKey
      ? capabilityState.value
      : emptyCapabilities

  const capabilityError =
    capabilityKey &&
    capabilityState?.key ===
      capabilityKey
      ? capabilityState.error
      : null

  const [
    dialog,
    setDialog,
  ] =
    useState<DialogState>(
      null,
    )

  const [
    busy,
    setBusy,
  ] =
    useState(
      false,
    )

  const [
    feedback,
    setFeedback,
  ] =
    useState<{
      severity:
        'success'
        | 'error'
      message: string
    } | null>(
      null,
    )

  const versions =
    useMemo(
      () =>
        softwareVersionGovernanceTargets(
          props.detail,
        ),
      [
        props.detail,
      ],
    )

  const [
    selectedVersionId,
    setSelectedVersionId,
  ] =
    useState(
      '',
    )

  const [
    versionDecision,
    setVersionDecision,
  ] =
    useState<
      ComplianceSoftwareGovernanceDecision
    >(
      'authorize',
    )

  // STEP240OBR33CR2A_PINNED_SERVICE_DIALOG
  // Background refresh must not replace the concurrency token for an open draft.
  const serviceDialogDetail =
    dialog &&
    (
      dialog.kind === 'service-govern' ||
      dialog.kind === 'service-confirm' ||
      dialog.kind === 'service-exclude'
    )
      ? dialog.detail
      : props.detail

  const serviceSnapshot =
    useMemo(
      () =>
        serviceAccountGovernanceSnapshot(
          serviceDialogDetail,
        ),
      [
        serviceDialogDetail,
      ],
    )

  const productToken =
    useMemo(
      () =>
        softwareProductConcurrencyToken(
          props.detail,
        ),
      [
        props.detail,
      ],
    )

  const productStatus =
    useMemo(
      () =>
        softwareProductGovernanceStatus(
          props.detail,
        ),
      [
        props.detail,
      ],
    )

  const classificationSnapshot =
    useMemo(
      () =>
        classificationGovernanceSnapshot(
          props.detail,
        ),
      [
        props.detail,
      ],
    )

  const [
    selectedClassification,
    setSelectedClassification,
  ] =
    useState(
      '',
    )

  const classificationReasonRequired =
    Boolean(
      classificationSnapshot &&
      selectedClassification &&
      classificationTransitionRequiresReason(
        classificationSnapshot
          .classificationKey,
        selectedClassification,
      ),
    )
  useEffect(
    () => {
      if (!capabilityKey) {
        return
      }

      const controller =
        new AbortController()

      void getComplianceInventoryGovernanceCapabilities(
        props.readScope,
        controller.signal,
      )
        .then(
          value => {
            if (
              !controller.signal.aborted
            ) {
              setCapabilityState({
                key:
                  capabilityKey,
                value,
                error:
                  null,
              })
            }
          },
        )
        .catch(
          caught => {
            if (
              !controller.signal.aborted
            ) {
              setCapabilityState({
                key:
                  capabilityKey,
                value:
                  emptyCapabilities,
                error:
                  complianceInventoryGovernanceErrorMessage(
                    caught,
                  ),
              })
            }
          },
        )

      return () =>
        controller.abort()
    },
    [
      capabilityKey,
      props.readScope,
    ],
  )


  const run =
    useCallback(
      async (
        operation:
          () =>
            Promise<unknown>,
        successMessage:
          string,
      ) => {
        setBusy(
          true,
        )

        try {
          await operation()

          setDialog(
            null,
          )

          setFeedback({
            severity:
              'success',
            message:
              successMessage,
          })

          props.onMutated()
        }
        catch (
          caught
        ) {
          setFeedback({
            severity:
              'error',
            message:
              complianceInventoryGovernanceErrorMessage(
                caught,
              ),
          })
        }
        finally {
          setBusy(
            false,
          )
        }
      },
      [
        props,
      ],
    )

  const saveServiceGovernance = (form: ServiceGovernanceForm) => {
    if (!serviceSnapshot?.concurrencyToken) return
    const policy = readServiceAccountSchedulePolicy(serviceDialogDetail.data.reviewPolicy)
    const reviewSchedule = serviceAccountScheduleInput(form, policy)
    const confirming = dialog?.kind === 'service-confirm'
    if (!reviewSchedule || Object.keys(serviceAccountGovernanceFormErrors(form, policy, confirming)).length) {
      setFeedback({ severity: 'error', message: 'Complete the required governance fields and select a valid review schedule.' })
      return
    }
    const governance = {
      expectedConcurrencyToken: serviceSnapshot.concurrencyToken,
      purpose: nullable(form.purpose),
      businessOwnerUserId: form.businessOwner?.id ?? null,
      technicalOwnerUserId: form.technicalOwner?.id ?? null,
      associatedApplicationService: nullable(form.associatedApplicationService),
      interactiveSignInAllowed: form.interactiveSignInAllowed === '' ? null : form.interactiveSignInAllowed === 'true',
      expectedPrivilegeLevel: nullable(form.expectedPrivilegeLevel),
      expectedSystems: normalizedExpectedSystems(form.expectedSystems),
      expirationOrReviewDateUtc: null,
      reviewCadence: form.reviewCadence,
      nextReviewAtUtc: null,
      notes: nullable(form.notes),
      exceptionJustification: nullable(form.exceptionJustification),
      reason: nullable(form.reason),
      reviewSchedule,
    }

    // One request, one server-side transaction, and one post-mutation refresh.
    void run(
      () => confirming
        ? confirmComplianceServiceAccount(
            props.readScope, serviceDialogDetail.recordId,
            {
              expectedConcurrencyToken: governance.expectedConcurrencyToken,
              subtype: form.subtype,
              reason: governance.reason,
              governance,
            },
          )
        : governComplianceServiceAccount(props.readScope, serviceDialogDetail.recordId, governance),
      confirming ? 'Service Account governance was saved and the account was confirmed.'
        : 'Service Account governance was updated.',
    )
  }

  const excludeServiceAccount =
    (
      reason:
        string,
    ) => {
      if (
        !serviceSnapshot
          ?.concurrencyToken
      ) {
        return
      }

      void run(
        () =>
          excludeComplianceServiceAccount(
            props.readScope,
            props.detail.recordId,
            {
              expectedConcurrencyToken:
                serviceSnapshot.concurrencyToken!,
              reason:
                reason.trim(),
            },
          ),
        'Candidate was marked as Not a Service Account.',
      )
    }

  const governProduct =
    (
      decision:
        ComplianceSoftwareGovernanceDecision,
      reason:
        string,
    ) => {
      if (!productToken) {
        return
      }

      void run(
        () =>
          governComplianceSoftwareProduct(
            props.readScope,
            props.detail.recordId,
            decision,
            {
              expectedConcurrencyToken:
                productToken,
              reason:
                nullable(
                  reason,
                ),
            },
          ),
        decision ===
          'authorize'
          ? 'Software product was authorized.'
          : decision ===
              'exception'
            ? 'Software product exception was approved.'
            : 'Software product was marked Unauthorized.',
      )
    }

  const governVersion =
    (
      reason:
        string,
    ) => {
      const version:
        ComplianceSoftwareVersionGovernanceTarget
        | undefined =
          versions.find(
            value =>
              value.versionId ===
              selectedVersionId,
          )

      if (!version) {
        return
      }

      void run(
        () =>
          governComplianceSoftwareVersion(
            props.readScope,
            version.versionId,
            versionDecision,
            {
              expectedConcurrencyToken:
                version.concurrencyToken,
              reason:
                nullable(
                  reason,
                ),
            },
          ),
        `Software version ${version.displayVersion} governance was updated.`,
      )
    }

  const openClassification =
    () => {
      if (
        !classificationSnapshot
      ) {
        return
      }

      setSelectedClassification(
        classificationSnapshot
          .classificationKey,
      )

      setDialog({
        kind:
          'classification',
      })
    }

  const saveClassification =
    (
      reason:
        string,
    ) => {
      if (
        !classificationSnapshot ||
        !selectedClassification ||
        selectedClassification ===
          classificationSnapshot
            .classificationKey
      ) {
        return
      }

      const request = {
        expectedConcurrencyToken:
          classificationSnapshot
            .concurrencyToken,
        classificationKey:
          selectedClassification,
        reason:
          nullable(
            reason,
          ),
      }

      if (
        classificationSnapshot.area ===
          'users'
      ) {
        void run(
          () =>
            setComplianceUserClassification(
              props.readScope,
              props.detail.recordId,
              request,
            ),
          'User Asset Type classification was updated.',
        )

        return
      }

      void run(
        () =>
          setComplianceDeviceClassification(
            props.readScope,
            props.detail.recordId,
            request,
          ),
        'Device Asset Type classification was updated.',
      )
    }

  const confirmed =
    serviceSnapshot
      ?.detectionStatus
      .toLowerCase()
      .includes(
        'confirmed',
      ) ??
    false

  const excluded =
    [
      'NotServiceAccount',
      'Excluded',
      'Not a Service Account',
    ].includes(
      serviceSnapshot?.detectionStatus ?? '',
    )

  const softwareDecisionAllowed =
    (
      decision:
        ComplianceSoftwareGovernanceDecision,
      level:
        'product'
        | 'version',
    ) =>
      decision ===
        'unauthorized'
        ? capabilities
            .canSoftwareMarkUnauthorized
        : level ===
            'product'
          ? capabilities
              .canSoftwareAuthorizeProduct
          : capabilities
              .canSoftwareAuthorizeVersion

  const openServiceConfirmation = () => {
    if (busy || !capabilities.canServiceAccountsGovern || !capabilities.canServiceAccountsConfirm) return
    setFeedback(null)
    setDialog({ kind: 'service-confirm', detail: props.detail })
  }

  const openSoftwareVersionGovernance =
    () => {
      const first =
        versions[0]

      setSelectedVersionId(
        first?.versionId ??
        '',
      )

      setVersionDecision(
        capabilities
          .canSoftwareAuthorizeVersion
          ? 'authorize'
          : 'unauthorized',
      )

      setDialog({
        kind:
          'software-version',
      })
    }

  const hasClassificationActions =
    Boolean(
      classificationSnapshot &&
      (
        (
          props.detail.area ===
            'users' &&
          capabilities
            .canUsersClassify
        ) ||
        (
          props.detail.area ===
            'devices' &&
          capabilities
            .canDevicesClassify
        )
      ),
    )
  const hasServiceActions =
    props.detail.area ===
      'service-accounts' &&
    Boolean(
      serviceSnapshot
        ?.concurrencyToken &&
      (
        capabilities
          .canServiceAccountsGovern ||
        capabilities
          .canServiceAccountsConfirm ||
        capabilities
          .canServiceAccountsExclude
      ),
    )

  const hasSoftwareActions =
    props.detail.area ===
      'software' &&
    Boolean(
      productToken &&
      (
        capabilities
          .canSoftwareAuthorizeProduct ||
        capabilities
          .canSoftwareAuthorizeVersion ||
        capabilities
          .canSoftwareMarkUnauthorized
      ),
    )

  if (
    !hasClassificationActions &&
    !hasServiceActions &&
    !hasSoftwareActions &&
    !capabilityError
  ) {
    return null
  }

  return (
    <>
      <Stack
        direction="row"
        spacing={1}
        useFlexGap
        sx={{
          flexWrap:
            'wrap',
        }}
        role="group"
        aria-label="Inventory governance actions"
      >
        {hasClassificationActions && (
          <Button
            variant="outlined"
            onClick={
              openClassification
            }
            disabled={
              busy
            }
          >
            Edit Asset Type
          </Button>
        )}
        {hasServiceActions && (
          <>
            {capabilities
              .canServiceAccountsGovern && (
              <Button
                variant="outlined"
                onClick={() =>
                  setDialog({
                    kind:
                      'service-govern',
                    detail: props.detail,
                  })
                }
                disabled={
                  busy
                }
              >
                Edit Governance
              </Button>
            )}

            {capabilities
              .canServiceAccountsConfirm &&
              !confirmed &&
              !excluded && (
              <Button
                variant="contained"
                onClick={
                  openServiceConfirmation
                }
                disabled={busy || !capabilities.canServiceAccountsGovern}
              >
                <Box
                  component="span"
                  sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.75 }}
                >
                  Confirm Service Account
                  {/* STEP240OBR33CR2B2LR1_CONFIRM_INFO_ICON */}
                  <Tooltip
                    arrow
                    placement="top"
                    title={
                      <Box sx={{ maxWidth: 420, p: 0.25 }}>
                        <Typography variant="subtitle2" sx={{ fontWeight: 700, mb: 0.5 }}>
                          Complete governance details in the confirmation form.
                        </Typography>
                        <Typography variant="body2">
                          Complete Purpose, Business Owner, Technical Owner, Associated Application / Service, Review Cadence before confirming this Service Account.
                        </Typography>
                      </Box>
                    }
                  >
                    <Box
                      component="span"
                      tabIndex={0}
                      role="img"
                      aria-label="Service Account confirmation requirements"
                      sx={{ display: 'inline-flex', alignItems: 'center' }}
                      onClick={event => event.stopPropagation()}
                      onMouseDown={event => event.stopPropagation()}
                      onKeyDown={event => event.stopPropagation()}
                    >
                      <InfoOutlinedIcon fontSize="small" />
                    </Box>
                  </Tooltip>
                </Box>
              </Button>
            )}

            {capabilities
              .canServiceAccountsExclude &&
              !excluded && (
              <Button
                color="warning"
                variant="outlined"
                onClick={() =>
                  setDialog({
                    kind:
                      'service-exclude',
                    detail: props.detail,
                  })
                }
                disabled={
                  busy
                }
              >
                Not a Service Account
              </Button>
            )}
          </>
        )}

        {hasSoftwareActions && (
          <>
            {capabilities
              .canSoftwareAuthorizeProduct &&
              productStatus !==
                'Authorized' && (
              <Button
                variant="contained"
                onClick={() =>
                  setDialog({
                    kind:
                      'software-product',
                    decision:
                      'authorize',
                  })
                }
                disabled={
                  busy
                }
              >
                Authorize Product
              </Button>
            )}

            {capabilities
              .canSoftwareAuthorizeProduct &&
              productStatus !==
                'Exception' && (
              <Button
                variant="outlined"
                onClick={() =>
                  setDialog({
                    kind:
                      'software-product',
                    decision:
                      'exception',
                  })
                }
                disabled={
                  busy
                }
              >
                Approve Exception
              </Button>
            )}

            {capabilities
              .canSoftwareMarkUnauthorized &&
              productStatus !==
                'Unauthorized' && (
              <Button
                color="warning"
                variant="outlined"
                onClick={() =>
                  setDialog({
                    kind:
                      'software-product',
                    decision:
                      'unauthorized',
                  })
                }
                disabled={
                  busy
                }
              >
                Mark Unauthorized
              </Button>
            )}

            {versions.length >
              0 &&
              (
                capabilities
                  .canSoftwareAuthorizeVersion ||
                capabilities
                  .canSoftwareMarkUnauthorized
              ) && (
              <Button
                variant="outlined"
                onClick={
                  openSoftwareVersionGovernance
                }
                disabled={
                  busy
                }
              >
                Manage Version
              </Button>
            )}
          </>
        )}
      </Stack>

      {/* STEP240OBR33CR2B2LR1_CONFIRM_INFO_BOX_REMOVED */}
      {capabilityError && (
        <Alert
          severity="warning"
          variant="outlined"
          sx={{
            maxWidth:
              620,
          }}
        >
          Governance actions are unavailable: {capabilityError}
        </Alert>
      )}

      {(
        props.detail.area ===
          'users' ||
        props.detail.area ===
          'devices'
      ) && (
        <SimpleDecisionDialog
          key={
            dialog?.kind ===
              'classification'
              ? 'classification-open'
              : 'classification-closed'
          }
          open={
            dialog?.kind ===
            'classification'
          }
          title="Edit Asset Type Classification"
          description={
            classificationSnapshot
              ? `Current classification: ${classificationSnapshot.classificationKey}. This updates Arty's canonical classification and preserves classification history and Change Review lineage.`
              : 'Classification governance is unavailable for this record.'
          }
          busy={
            busy
          }
          reasonRequired={
            classificationReasonRequired
          }
          confirmLabel="Save Classification"
          confirmDisabled={
            !classificationSnapshot ||
            !selectedClassification ||
            selectedClassification ===
              classificationSnapshot
                ?.classificationKey
          }
          onClose={() =>
            setDialog(
              null,
            )
          }
          onConfirm={
            saveClassification
          }
        >
          <TextField
            select
            label="Asset Type Classification"
            value={
              selectedClassification
            }
            onChange={
              event =>
                setSelectedClassification(
                  event.target.value,
                )
            }
            disabled={
              busy
            }
            required
            helperText="Classification is Arty governance metadata. Source-observed identity and device data remain unchanged."
          >
            {classificationSnapshot
              ?.options
              .map(
                option => (
                  <MenuItem
                    key={
                      option
                    }
                    value={
                      option
                    }
                  >
                    {
                      option ===
                        'OOS'
                        ? 'OOS (Out of Scope)'
                        : option
                    }
                  </MenuItem>
                ),
              )}
          </TextField>

          {classificationReasonRequired && (
            <Alert
              severity="warning"
              variant="outlined"
            >
              A justification is required when entering or leaving the Out of Scope classification.
            </Alert>
          )}
        </SimpleDecisionDialog>
      )}
      {props.detail.area ===
        'service-accounts' && (
        <>
          {(dialog?.kind === 'service-govern' || dialog?.kind === 'service-confirm') && (
            <ServiceGovernanceDialog
              key={dialog.kind}
              open
              mode={dialog.kind === 'service-confirm' ? 'confirm' : 'edit'}
              busy={busy}
              readScope={props.readScope}
              detail={serviceDialogDetail}
              mutationError={feedback?.severity === 'error' ? feedback.message : null}
              onClose={() => { if (!busy) setDialog(null) }}
              onSave={saveServiceGovernance}
            />
          )}

          <SimpleDecisionDialog
            key={
              dialog?.kind ===
                'service-exclude'
                ? 'service-exclude-open'
                : 'service-exclude-closed'
            }
            open={
              dialog?.kind ===
              'service-exclude'
            }
            title="Mark as Not a Service Account"
            description="This removes the account from active Service Account candidates while preserving canonical identity and governance history."
            busy={
              busy
            }
            reasonRequired
            confirmLabel="Mark Not a Service Account"
            onClose={() =>
              setDialog(
                null,
              )
            }
            onConfirm={
              excludeServiceAccount
            }
          />
        </>
      )}

      {props.detail.area ===
        'software' && (
        <>
          <SimpleDecisionDialog
            key={
              dialog?.kind ===
                'software-product'
                ? 'software-product-open'
                : 'software-product-closed'
            }
            open={
              dialog?.kind ===
              'software-product'
            }
            title={
              dialog?.kind ===
                'software-product'
                ? dialog.decision ===
                    'authorize'
                  ? 'Authorize Software Product'
                  : dialog.decision ===
                      'exception'
                    ? 'Approve Software Exception'
                    : 'Mark Software Unauthorized'
                : 'Software Governance'
            }
            description={
              dialog?.kind ===
                'software-product' &&
              dialog.decision ===
                'unauthorized'
                ? 'Unauthorized Software requires a reason and the canonical server workflow maintains the linked Finding.'
                : 'This decision updates the canonical Software governance state and preserves governance history.'
            }
            busy={
              busy
            }
            reasonRequired={
              dialog?.kind ===
                'software-product' &&
              dialog.decision !==
                'authorize'
            }
            confirmLabel="Apply Decision"
            onClose={() =>
              setDialog(
                null,
              )
            }
            onConfirm={
              reason => {
                if (
                  dialog?.kind ===
                  'software-product'
                ) {
                  governProduct(
                    dialog.decision,
                    reason,
                  )
                }
              }
            }
          />

          <SimpleDecisionDialog
            key={
              dialog?.kind ===
                'software-version'
                ? 'software-version-open'
                : 'software-version-closed'
            }
            open={
              dialog?.kind ===
              'software-version'
            }
            title="Manage Software Version"
            description="Version-level governance uses the selected version's own concurrency token."
            busy={
              busy
            }
            reasonRequired={
              versionDecision !==
              'authorize'
            }
            confirmLabel="Apply Version Decision"
            confirmDisabled={
              !selectedVersionId ||
              !softwareDecisionAllowed(
                versionDecision,
                'version',
              )
            }
            onClose={() =>
              setDialog(
                null,
              )
            }
            onConfirm={
              governVersion
            }
          >
            <TextField
              select
              label="Version"
              value={
                selectedVersionId
              }
              onChange={
                event =>
                  setSelectedVersionId(
                    event.target.value,
                  )
              }
              disabled={
                busy
              }
              required
            >
              {versions.map(
                version => (
                  <MenuItem
                    key={
                      version.versionId
                    }
                    value={
                      version.versionId
                    }
                  >
                    {version.displayVersion} — {version.governanceStatus || 'Not set'}
                  </MenuItem>
                ),
              )}
            </TextField>

            <TextField
              select
              label="Decision"
              value={
                versionDecision
              }
              onChange={
                event =>
                  setVersionDecision(
                    event.target.value as
                      ComplianceSoftwareGovernanceDecision,
                  )
              }
              disabled={
                busy
              }
            >
              {softwareDecisionAllowed(
                'authorize',
                'version',
              ) && (
                <MenuItem
                  value="authorize"
                >
                  Authorized
                </MenuItem>
              )}

              {softwareDecisionAllowed(
                'exception',
                'version',
              ) && (
                <MenuItem
                  value="exception"
                >
                  Exception Approved
                </MenuItem>
              )}

              {softwareDecisionAllowed(
                'unauthorized',
                'version',
              ) && (
                <MenuItem
                  value="unauthorized"
                >
                  Unauthorized
                </MenuItem>
              )}
            </TextField>
          </SimpleDecisionDialog>
        </>
      )}

      <Snackbar
        open={
          Boolean(
            feedback,
          )
        }
        autoHideDuration={
          6000
        }
        onClose={() =>
          setFeedback(
            null,
          )
        }
        anchorOrigin={{
          vertical:
            'bottom',
          horizontal:
            'right',
        }}
      >
        <Alert
          severity={
            feedback
              ?.severity ??
            'success'
          }
          variant="filled"
          onClose={() =>
            setFeedback(
              null,
            )
          }
        >
          {feedback?.message}
        </Alert>
      </Snackbar>
    </>
  )
}
