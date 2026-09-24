import {
  type ReactNode,
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react'

import {
  Alert,
  Autocomplete,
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

import type {
  ComplianceRequestScope,
} from '../../security/complianceOperationsAccess'

import {
  classificationGovernanceSnapshot,
  classificationTransitionRequiresReason,
  complianceServiceAccountSubtypes,
  normalizedExpectedSystems,
  optionalUtcDateFromInput,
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
  setComplianceDeviceClassification,
  setComplianceUserClassification,
  type ComplianceInventoryGovernanceCapabilities,
  type ComplianceSoftwareGovernanceDecision,
} from '../../../../services/api/complianceOperationsInventoryGovernance'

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

type ServiceGovernanceForm = {
  purpose: string
  businessOwner:
    ComplianceInventoryOwnerCandidate
    | null
  technicalOwner:
    ComplianceInventoryOwnerCandidate
    | null
  associatedApplicationService: string
  interactiveSignInAllowed:
    ''
    | 'true'
    | 'false'
  expectedPrivilegeLevel: string
  expectedSystems: string
  expirationOrReviewDate: string
  reviewCadence: string
  nextReviewDate: string
  notes: string
  exceptionJustification: string
  reason: string
}

type DialogState =
  | {
      kind:
        'classification'
    }
  | {
      kind:
        'service-govern'
    }
  | {
      kind:
        'service-confirm'
    }
  | {
      kind:
        'service-exclude'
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
            helperText="Search canonical Users in the current Organization."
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
    readScope:
      ReadScope
    detail:
      ComplianceOperationsInventoryDetailResponse
    onClose:
      () => void
    onSave:
      (
        form:
          ServiceGovernanceForm,
      ) => void
  },
) {
  const snapshot =
    useMemo(
      () =>
        serviceAccountGovernanceSnapshot(
          props.detail,
        ),
      [
        props.detail,
      ],
    )

  const initial =
    useMemo<ServiceGovernanceForm>(
      () => ({
        purpose:
          snapshot?.purpose ??
          '',
        businessOwner:
          snapshot?.businessOwner ??
          null,
        technicalOwner:
          snapshot?.technicalOwner ??
          null,
        associatedApplicationService:
          snapshot?.associatedApplicationService ??
          '',
        interactiveSignInAllowed:
          snapshot
            ?.interactiveSignInAllowed ===
            true
            ? 'true'
            : snapshot
                ?.interactiveSignInAllowed ===
                false
              ? 'false'
              : '',
        expectedPrivilegeLevel:
          snapshot?.expectedPrivilegeLevel ??
          '',
        expectedSystems:
          snapshot
            ?.expectedSystems
            .join(
              ', ',
            ) ??
          '',
        expirationOrReviewDate:
          snapshot?.expirationOrReviewDate ??
          '',
        reviewCadence:
          snapshot?.reviewCadence ??
          '',
        nextReviewDate:
          snapshot?.nextReviewDate ??
          '',
        notes:
          snapshot?.notes ??
          '',
        exceptionJustification:
          snapshot?.exceptionJustification ??
          '',
        reason:
          '',
      }),
      [
        snapshot,
      ],
    )

  const [
    form,
    setForm,
  ] =
    useState(
      initial,
    )


  const set =
    (
      key:
        keyof ServiceGovernanceForm,
      value:
        ServiceGovernanceForm[
          keyof ServiceGovernanceForm
        ],
    ) =>
      setForm(
        current =>
          ({
            ...current,
            [key]:
              value,
          }) as ServiceGovernanceForm,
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
      maxWidth="md"
      aria-labelledby="service-account-governance-dialog-title"
    >
      <DialogTitle
        id="service-account-governance-dialog-title"
      >
        Edit Arty Governance Data
      </DialogTitle>

      <DialogContent
        dividers
      >
        <Stack
          spacing={2}
          sx={{
            pt:
              0.5,
          }}
        >
          <Alert
            severity="info"
            variant="outlined"
          >
            Microsoft observed identity data remains read-only. This form updates only Arty governance metadata.
          </Alert>

          <TextField
            label="Purpose"
            value={
              form.purpose
            }
            onChange={
              event =>
                set(
                  'purpose',
                  event.target.value,
                )
            }
            disabled={
              props.busy
            }
            multiline
            minRows={2}
          />

          <Stack
            direction={{
              xs:
                'column',
              md:
                'row',
            }}
            spacing={2}
          >
            <Stack
              sx={{
                flex:
                  1,
              }}
            >
              <OwnerPicker
                label="Business Owner"
                value={
                  form.businessOwner
                }
                onChange={
                  value =>
                    set(
                      'businessOwner',
                      value,
                    )
                }
                readScope={
                  props.readScope
                }
                disabled={
                  props.busy
                }
              />
            </Stack>

            <Stack
              sx={{
                flex:
                  1,
              }}
            >
              <OwnerPicker
                label="Technical Owner"
                value={
                  form.technicalOwner
                }
                onChange={
                  value =>
                    set(
                      'technicalOwner',
                      value,
                    )
                }
                readScope={
                  props.readScope
                }
                disabled={
                  props.busy
                }
              />
            </Stack>
          </Stack>

          <TextField
            label="Associated Application / Service"
            value={
              form.associatedApplicationService
            }
            onChange={
              event =>
                set(
                  'associatedApplicationService',
                  event.target.value,
                )
            }
            disabled={
              props.busy
            }
          />

          <TextField
            select
            label="Interactive Sign-In Allowed?"
            value={
              form.interactiveSignInAllowed
            }
            onChange={
              event =>
                set(
                  'interactiveSignInAllowed',
                  event.target.value,
                )
            }
            disabled={
              props.busy
            }
          >
            <MenuItem
              value=""
            >
              Not specified
            </MenuItem>

            <MenuItem
              value="true"
            >
              Yes
            </MenuItem>

            <MenuItem
              value="false"
            >
              No
            </MenuItem>
          </TextField>

          <TextField
            label="Expected Privilege Level"
            value={
              form.expectedPrivilegeLevel
            }
            onChange={
              event =>
                set(
                  'expectedPrivilegeLevel',
                  event.target.value,
                )
            }
            disabled={
              props.busy
            }
          />

          <TextField
            label="Expected Systems"
            value={
              form.expectedSystems
            }
            onChange={
              event =>
                set(
                  'expectedSystems',
                  event.target.value,
                )
            }
            disabled={
              props.busy
            }
            helperText="Comma-separated canonical system names."
          />

          <Stack
            direction={{
              xs:
                'column',
              md:
                'row',
            }}
            spacing={2}
          >
            <TextField
              label="Expiration / Review Date"
              type="date"
              value={
                form.expirationOrReviewDate
              }
              onChange={
                event =>
                  set(
                    'expirationOrReviewDate',
                    event.target.value,
                  )
              }
              disabled={
                props.busy
              }
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
              sx={{
                flex:
                  1,
              }}
            />

            <TextField
              label="Next Review Date"
              type="date"
              value={
                form.nextReviewDate
              }
              onChange={
                event =>
                  set(
                    'nextReviewDate',
                    event.target.value,
                  )
              }
              disabled={
                props.busy
              }
              slotProps={{
                inputLabel: {
                  shrink:
                    true,
                },
              }}
              sx={{
                flex:
                  1,
              }}
            />
          </Stack>

          <TextField
            label="Review Cadence"
            value={
              form.reviewCadence
            }
            onChange={
              event =>
                set(
                  'reviewCadence',
                  event.target.value,
                )
            }
            disabled={
              props.busy
            }
            helperText="Example: Monthly, Quarterly, or Annual."
          />

          <TextField
            label="Notes"
            value={
              form.notes
            }
            onChange={
              event =>
                set(
                  'notes',
                  event.target.value,
                )
            }
            disabled={
              props.busy
            }
            multiline
            minRows={2}
          />

          <TextField
            label="Exception / Justification"
            value={
              form.exceptionJustification
            }
            onChange={
              event =>
                set(
                  'exceptionJustification',
                  event.target.value,
                )
            }
            disabled={
              props.busy
            }
            multiline
            minRows={2}
          />

          <TextField
            label="Change Reason"
            value={
              form.reason
            }
            onChange={
              event =>
                set(
                  'reason',
                  event.target.value,
                )
            }
            disabled={
              props.busy
            }
            multiline
            minRows={2}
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
            props.onSave(
              form,
            )
          }
          disabled={
            props.busy ||
            !snapshot
              ?.concurrencyToken
          }
        >
          Save Governance
        </Button>
      </DialogActions>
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

  const [
    confirmSubtype,
    setConfirmSubtype,
  ] =
    useState(
      '',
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

  const serviceSnapshot =
    useMemo(
      () =>
        serviceAccountGovernanceSnapshot(
          props.detail,
        ),
      [
        props.detail,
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

  const saveServiceGovernance =
    (
      form:
        ServiceGovernanceForm,
    ) => {
      if (
        !serviceSnapshot
          ?.concurrencyToken
      ) {
        setFeedback({
          severity:
            'error',
          message:
            'The Service Account concurrency token is unavailable. Refresh the record before editing governance.',
        })
        return
      }

      void run(
        () =>
          governComplianceServiceAccount(
            props.readScope,
            props.detail.recordId,
            {
              expectedConcurrencyToken:
                serviceSnapshot.concurrencyToken!,
              purpose:
                nullable(
                  form.purpose,
                ),
              businessOwnerUserId:
                form.businessOwner
                  ?.id ??
                null,
              technicalOwnerUserId:
                form.technicalOwner
                  ?.id ??
                null,
              associatedApplicationService:
                nullable(
                  form.associatedApplicationService,
                ),
              interactiveSignInAllowed:
                form.interactiveSignInAllowed ===
                  ''
                  ? null
                  : form.interactiveSignInAllowed ===
                    'true',
              expectedPrivilegeLevel:
                nullable(
                  form.expectedPrivilegeLevel,
                ),
              expectedSystems:
                normalizedExpectedSystems(
                  form.expectedSystems,
                ),
              expirationOrReviewDateUtc:
                optionalUtcDateFromInput(
                  form.expirationOrReviewDate,
                ),
              reviewCadence:
                nullable(
                  form.reviewCadence,
                ),
              nextReviewAtUtc:
                optionalUtcDateFromInput(
                  form.nextReviewDate,
                ),
              notes:
                nullable(
                  form.notes,
                ),
              exceptionJustification:
                nullable(
                  form.exceptionJustification,
                ),
              reason:
                nullable(
                  form.reason,
                ),
            },
          ),
        'Service Account governance was updated.',
      )
    }

  const confirmServiceAccount =
    (
      reason:
        string,
    ) => {
      if (
        !serviceSnapshot
          ?.concurrencyToken ||
        !confirmSubtype
      ) {
        return
      }

      void run(
        () =>
          confirmComplianceServiceAccount(
            props.readScope,
            props.detail.recordId,
            {
              expectedConcurrencyToken:
                serviceSnapshot.concurrencyToken!,
              subtype:
                confirmSubtype,
              reason:
                nullable(
                  reason,
                ),
            },
          ),
        'Service Account was confirmed.',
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
    serviceSnapshot
      ?.detectionStatus
      .toLowerCase()
      .includes(
        'not a service account',
      ) ??
    false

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

  const openServiceConfirmation =
    () => {
      const subtype =
        serviceSnapshot
          ?.subtype

      setConfirmSubtype(
        subtype &&
        complianceServiceAccountSubtypes
          .includes(
            subtype as
              typeof complianceServiceAccountSubtypes[number],
          )
          ? subtype
          : '',
      )

      setDialog({
        kind:
          'service-confirm',
      })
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
                disabled={
                  busy ||
                  !serviceSnapshot
                    ?.confirmationReady
                }
                title={
                  serviceSnapshot
                    ?.confirmationReady
                    ? undefined
                    : 'Complete Purpose, Business Owner, Technical Owner, Associated Application / Service, and Review Cadence before confirmation.'
                }
              >
                Confirm Service Account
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
          <ServiceGovernanceDialog
            key={
              dialog?.kind ===
                'service-govern'
                ? 'service-govern-open'
                : 'service-govern-closed'
            }
            open={
              dialog?.kind ===
              'service-govern'
            }
            busy={
              busy
            }
            readScope={
              props.readScope
            }
            detail={
              props.detail
            }
            onClose={() =>
              setDialog(
                null,
              )
            }
            onSave={
              saveServiceGovernance
            }
          />

          <SimpleDecisionDialog
            key={
              dialog?.kind ===
                'service-confirm'
                ? 'service-confirm-open'
                : 'service-confirm-closed'
            }
            open={
              dialog?.kind ===
              'service-confirm'
            }
            title="Confirm Service Account"
            description="Confirmation is a governed decision. The required governance metadata must already be complete."
            busy={
              busy
            }
            reasonRequired={
              false
            }
            confirmLabel="Confirm Service Account"
            confirmDisabled={
              !confirmSubtype
            }
            onClose={() =>
              setDialog(
                null,
              )
            }
            onConfirm={
              confirmServiceAccount
            }
          >
            <TextField
              select
              label="Subtype"
              value={
                confirmSubtype
              }
              onChange={
                event =>
                  setConfirmSubtype(
                    event.target.value,
                  )
              }
              required
              disabled={
                busy
              }
            >
              {complianceServiceAccountSubtypes.map(
                subtype => (
                  <MenuItem
                    key={
                      subtype
                    }
                    value={
                      subtype
                    }
                  >
                    {subtype}
                  </MenuItem>
                ),
              )}
            </TextField>
          </SimpleDecisionDialog>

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
