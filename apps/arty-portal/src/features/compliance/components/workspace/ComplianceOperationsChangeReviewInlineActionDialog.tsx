import {
  useState,
} from 'react'

import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  approveComplianceChangeReview,
  complianceChangeReviewErrorMessage,
  createComplianceChangeReviewRemediationAndDecline,
  declineComplianceChangeReview,
  type ComplianceOperationsChangeReviewListItem,
} from '../../../../services/api/complianceOperationsChangeReviews'

import type {
  ComplianceRequestScope,
} from '../../security/complianceOperationsAccess'

import ComplianceOperationsChangeReviewRemediationPicker
  from './ComplianceOperationsChangeReviewRemediationPicker'

import {
  isComplianceOperationsRemediationSelectionComplete,
  type ComplianceOperationsRemediationSelection,
} from './ComplianceOperationsChangeReviewRemediationSelection'

export type ComplianceOperationsChangeReviewInlineAction =
  Readonly<{
    kind:
      | 'approve'
      | 'decline'
    item:
      ComplianceOperationsChangeReviewListItem
  }>

type Props =
  Readonly<{
    readScope:
      () =>
        ComplianceRequestScope
        | null
    scopeKey:
      string
    action:
      ComplianceOperationsChangeReviewInlineAction
      | null
    onClose:
      () => void
    onCompleted:
      (
        itemId:
          string,
        message:
          string,
      ) => void
  }>

export default function ComplianceOperationsChangeReviewInlineActionDialog(
  props: Props,
) {
  const action =
    props.action

  const item =
    action?.item ??
    null

  const [
    reason,
    setReason,
  ] =
    useState(
      '',
    )

  const [
    selectedRemediation,
    setSelectedRemediation,
  ] =
    useState<
      ComplianceOperationsRemediationSelection
      | null
    >(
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
    errorMessage,
    setErrorMessage,
  ] =
    useState<
      string
      | null
    >(
      null,
    )


  const decline =
    action?.kind ===
      'decline'

  const declineRemediationReady =
    selectedRemediation
      ? isComplianceOperationsRemediationSelectionComplete(
          selectedRemediation,
        )
      : Boolean(
          item?.linkedWork,
        )

  const runAction =
    async () => {
      if (
        !action ||
        !item
      ) {
        return
      }

      const normalizedReason =
        reason.trim()

      if (
        action.kind ===
          'decline' &&
        !normalizedReason
      ) {
        setErrorMessage(
          'A reason is required when declining a Change Review.',
        )
        return
      }

      if (
        action.kind ===
          'decline' &&
        !declineRemediationReady
      ) {
        setErrorMessage(
          'Select an existing remediation or complete the required Create New fields before declining.',
        )
        return
      }

      setBusy(
        true,
      )
      setErrorMessage(
        null,
      )

      try {
        if (
          action.kind ===
            'approve'
        ) {
          await approveComplianceChangeReview(
            props.readScope,
            {
              changeReviewId:
                item.id,
              categoryKey:
                item.categoryKey,
              expectedConcurrencyToken:
                item.concurrencyToken,
              reason:
                normalizedReason ||
                null,
            },
          )

          props.onCompleted(
            item.id,
            `${item.friendlyNumber} approved.`,
          )

          return
        }

        if (
          selectedRemediation
            ?.mode ===
            'create'
        ) {
          if (
            !isComplianceOperationsRemediationSelectionComplete(
              selectedRemediation,
            )
          ) {
            throw new Error(
              'Complete the required remediation creation fields before declining.',
            )
          }

          await createComplianceChangeReviewRemediationAndDecline(
            props.readScope,
            {
              changeReviewId:
                item.id,
              categoryKey:
                item.categoryKey,
              expectedConcurrencyToken:
                item.concurrencyToken,
              reason:
                normalizedReason,
              remediationKind:
                selectedRemediation
                  .kind,
              task:
                selectedRemediation
                  .kind ===
                  'Task'
                  ? selectedRemediation
                      .task
                  : null,
              finding:
                selectedRemediation
                  .kind ===
                  'Finding'
                  ? selectedRemediation
                      .finding
                  : null,
              poam:
                selectedRemediation
                  .kind ===
                  'POAM'
                  ? selectedRemediation
                      .poam
                  : null,
            },
          )

          props.onCompleted(
            item.id,
            `${item.friendlyNumber} declined with new ${selectedRemediation.kind === 'POAM' ? 'POA&M' : selectedRemediation.kind} remediation.`,
          )

          return
        }

        const remediation =
          selectedRemediation
            ?.mode ===
            'existing'
            ? selectedRemediation
            : item.linkedWork

        if (!remediation) {
          throw new Error(
            'A canonical remediation record is required.',
          )
        }

        await declineComplianceChangeReview(
          props.readScope,
          {
            changeReviewId:
              item.id,
            categoryKey:
              item.categoryKey,
            expectedConcurrencyToken:
              item.concurrencyToken,
            reason:
              normalizedReason,
            linkedWorkKind:
              remediation.kind,
            linkedWorkId:
              remediation.id,
          },
        )

        props.onCompleted(
          item.id,
          `${item.friendlyNumber} declined with linked remediation.`,
        )
      }
      catch (caught) {
        setErrorMessage(
          complianceChangeReviewErrorMessage(
            caught,
          ),
        )
      }
      finally {
        setBusy(
          false,
        )
      }
    }

  return (
    <Dialog
      open={
        action !==
        null
      }
      onClose={
        busy
          ? undefined
          : props.onClose
      }
      fullWidth
      maxWidth={
        decline
          ? 'md'
          : 'sm'
      }
      aria-labelledby="change-review-inline-action-title"
    >
      <DialogTitle
        id="change-review-inline-action-title"
      >
        {
          decline
            ? 'Decline Change Review'
            : 'Approve Change Review'
        }
      </DialogTitle>

      <DialogContent>
        <Stack
          spacing={2}
          sx={{
            pt:
              1,
          }}
        >
          {item && (
            <Stack
              spacing={0.5}
            >
              <Typography
                variant="subtitle1"
                sx={{
                  fontWeight:
                    800,
                }}
              >
                {item.friendlyNumber}
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
              >
                {item.title}
              </Typography>
            </Stack>
          )}

          <Alert
            severity={
              decline
                ? 'warning'
                : 'info'
            }
            variant="outlined"
          >
            {
              decline
                ? 'Declining requires a reason plus a canonical remediation. Link an authorized open record or create a new Task, Finding, or POA&M. The server revalidates all authority and concurrency before committing.'
                : 'Approval is permission-aware and concurrency-protected. The server will reject a stale or unauthorized decision.'
            }
          </Alert>

          {errorMessage && (
            <Alert
              severity="error"
              variant="outlined"
            >
              {errorMessage}
            </Alert>
          )}

          {decline &&
            item && (
            <>
              {item.linkedWork && (
                <Alert
                  severity="info"
                  variant="outlined"
                >
                  This Change Review already has linked {item.linkedWork.kind} remediation. In Link Existing mode, leave the picker empty to retain it; otherwise select a replacement or create a new remediation.
                </Alert>
              )}

              <ComplianceOperationsChangeReviewRemediationPicker
                readScope={
                  props.readScope
                }
                scopeKey={
                  props.scopeKey
                }
                changeReviewId={
                  item.id
                }
                categoryKey={
                  item.categoryKey
                }
                value={
                  selectedRemediation
                }
                disabled={
                  busy
                }
                onChange={
                  setSelectedRemediation
                }
              />
            </>
          )}

          <TextField
            label={
              decline
                ? 'Decision reason'
                : 'Reason (optional)'
            }
            required={
              decline
            }
            value={
              reason
            }
            multiline
            minRows={3}
            slotProps={{
              htmlInput: {
                maxLength:
                  4000,
              },
            }}
            disabled={
              busy
            }
            onChange={
              event =>
                setReason(
                  event.target.value,
                )
            }
          />
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          onClick={
            props.onClose
          }
          disabled={
            busy
          }
        >
          Cancel
        </Button>

        <Button
          variant="contained"
          color={
            decline
              ? 'error'
              : 'primary'
          }
          disabled={
            busy ||
            (
              decline &&
              (
                !reason.trim() ||
                !declineRemediationReady
              )
            )
          }
          onClick={() =>
            void runAction()
          }
        >
          {
            busy
              ? 'Saving...'
              : (
                  decline
                    ? 'Decline'
                    : 'Approve'
                )
          }
        </Button>
      </DialogActions>
    </Dialog>
  )
}