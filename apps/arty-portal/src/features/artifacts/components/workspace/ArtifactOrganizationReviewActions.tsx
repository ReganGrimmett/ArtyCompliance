// Step 237H: explicit Organization Artifact review actions.

import CheckRoundedIcon from '@mui/icons-material/CheckRounded'
import RateReviewRoundedIcon from '@mui/icons-material/RateReviewRounded'
import ReplayRoundedIcon from '@mui/icons-material/ReplayRounded'
import BlockRoundedIcon from '@mui/icons-material/BlockRounded'

import {
  Button,
  Stack,
} from '@mui/material'

import type {
  OrganizationArtifactReviewAction,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  status: string
  canSubmit: boolean
  canReview: boolean
  disabled?: boolean
  onAction: (
    action:
      OrganizationArtifactReviewAction,
  ) => void
}

export default function ArtifactOrganizationReviewActions(
  props: Props,
) {
  const canSubmitForReview =
    props.canSubmit &&
    (
      props.status ===
        'Pending' ||
      props.status ===
        'Changes Requested' ||
      props.status ===
        'Rejected'
    )

  const canDisposition =
    props.canReview &&
    props.status ===
      'In Review'

  if (
    !canSubmitForReview &&
    !canDisposition
  ) {
    return null
  }

  const submitLabel =
    props.status ===
      'Pending'
      ? 'Send to Review'
      : 'Resubmit for Review'

  return (
    <Stack
      direction="row"
      spacing={1}
      useFlexGap
      aria-label="Artifact review actions"
      data-testid="artifact-organization-review-actions"
      sx={{
        flexWrap:
          'wrap',
      }}
    >
      {canSubmitForReview && (
        <Button
          variant="contained"
          startIcon={
            <RateReviewRoundedIcon />
          }
          disabled={
            props.disabled
          }
          onClick={() =>
            props.onAction(
              'review',
            )
          }
        >
          {submitLabel}
        </Button>
      )}

      {canDisposition && (
        <>
          <Button
            variant="outlined"
            startIcon={
              <ReplayRoundedIcon />
            }
            disabled={
              props.disabled
            }
            onClick={() =>
              props.onAction(
                'request-changes',
              )
            }
          >
            Request Changes
          </Button>

          <Button
            variant="outlined"
            color="error"
            startIcon={
              <BlockRoundedIcon />
            }
            disabled={
              props.disabled
            }
            onClick={() =>
              props.onAction(
                'reject',
              )
            }
          >
            Decline
          </Button>

          <Button
            variant="contained"
            startIcon={
              <CheckRoundedIcon />
            }
            disabled={
              props.disabled
            }
            onClick={() =>
              props.onAction(
                'approve',
              )
            }
          >
            Approve
          </Button>
        </>
      )}
    </Stack>
  )
}
